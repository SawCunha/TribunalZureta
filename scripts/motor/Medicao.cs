using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;
using System.Threading;
using System.Threading.Tasks;
using Newtonsoft.Json.Linq;
using TribunalZureta;

/// <summary>
/// Mede os juízes pelo caminho do jogo (Causa, Reconhecedor e SessaoDoTribunal), só com a LLM. Rode a partir da raiz do repositório:
///   reacoes situacoes.txt saida.md [--rodadas N] [--grupo ajuste] [--juiz id]
///       compara a reação com a esperada; com --rodadas, também faz o juiz responder N vezes, cada vez com um sorteio
///   partida roteiro.txt saida.md --juiz id [--caso id] [--rodadas N]
///       joga as falas do roteiro, uma por linha, e conta as palavras que o juiz repete
/// --palavras balde,pano conta em quantas falas da partida cada uma aparece.
/// Nos dois, --direcao arquivo.json troca só as partes escritas nele (ver scripts/testes-ia/candidatas/), sem mexer na direção do jogo,
/// e --ficha arquivo.json faz o mesmo com a ficha de um juiz (ver FichasCandidatas.cs).
/// </summary>
internal sealed class Medicao
{
    private const string Recursos = "jogo/Assets/TribunalZureta/Resources/";

    private readonly Gravador _llm;
    private readonly Idioma _idioma;
    private readonly string _codigo;
    private readonly RegrasDoTribunal _regras = RegrasDoTribunal.Ler(Texto("Dados/regras-do-tribunal"));
    private readonly TabelaDeTextos _tabela = TabelaDeTextos.Ler(Texto("Dados/textos"));
    private readonly Dictionary<string, Causa> _causas = new Dictionary<string, Causa>();
    private readonly StringBuilder _saida = new StringBuilder();

    private readonly string _direcao;
    private readonly FichasCandidatas _fichas;
    // Improvisos em que o jogo mandou citar um artigo, e em quantos o juiz citou.
    private readonly List<(int Artigo, bool Citou)> _sugeridos = new List<(int, bool)>();
    private int _improvisos;

    private Medicao(ILinguagem llm, Idioma idioma, string direcao, string fichas)
    {
        _fichas = new FichasCandidatas(fichas);
        _llm = new Gravador(llm);
        _idioma = idioma;
        _codigo = idioma == Idioma.Ingles ? "en" : idioma == Idioma.Espanhol ? "es" : "pt-BR";
        var texto = JObject.Parse(Texto(TextosDaIA.Caminho(_codigo)));
        if (direcao != null) texto.Merge(JObject.Parse(File.ReadAllText(direcao)));
        _direcao = texto.ToString();
    }

    public static async Task Rodar(ArquivosDeIA arquivos, Idioma idioma, string controle, string[] args)
    {
        string Opcao(string nome, string padrao)
        {
            var i = Array.IndexOf(args, "--" + nome);
            return i >= 0 && i + 1 < args.Length ? args[i + 1] : padrao;
        }

        var comando = Array.FindIndex(args, a => a == "reacoes" || a == "partida");
        if (args.Length < comando + 3) throw new ArgumentException("Faltam o arquivo de entrada e o de saída.");
        var linhas = File.ReadAllLines(args[comando + 1]).Select(l => l.Trim()).Where(l => l.Length > 0 && l[0] != '#').ToList();
        // Pasta própria: quem usa a mesma encerra os servidores do outro.
        controle = Path.Combine(controle, "medir-" + Environment.ProcessId);
        using (var llm = new ServidorLlm(arquivos, idioma, controle))
        {
            await llm.LigarAsync(CancellationToken.None);
            var medicao = new Medicao(llm, idioma, Opcao("direcao", null), Opcao("ficha", null));
            if (args[comando] == "reacoes") await medicao.Reacoes(linhas, int.Parse(Opcao("rodadas", "0")), Opcao("grupo", null), Opcao("juiz", null));
            else await medicao.Partidas(linhas, Opcao("juiz", null) ?? throw new ArgumentException("Falta --juiz."), Opcao("caso", "02-pombo-aluguel"), int.Parse(Opcao("rodadas", "1")), Opcao("palavras", "").Split(',', StringSplitOptions.RemoveEmptyEntries));
            File.WriteAllText(args[comando + 2], medicao._saida.ToString());
        }
        if (Directory.Exists(controle)) Directory.Delete(controle, true);
    }

    private async Task Reacoes(List<string> linhas, int rodadas, string soGrupo, string soJuiz)
    {
        var campos = linhas.Select(l => l.Split('|').Select(c => c.Trim()).ToArray()).ToList();
        var casos = campos.Where(c => c[0] == "caso").ToDictionary(c => c[1], c => c[2]);
        var contas = new List<(string grupo, string juiz, char tipo, bool ambigua, bool certa)>();
        foreach (var porJuiz in campos.Where(c => c[0] != "caso" && (soGrupo == null || c[0] == soGrupo) && (soJuiz == null || c[1] == soJuiz)).GroupBy(c => (grupo: c[0], juiz: c[1])))
        {
            var (grupo, id) = porJuiz.Key;
            var causa = Causa(casos[grupo]);
            var ficha = Ficha(id);
            Escrever($"\n## {grupo}: {id}");
            foreach (var c in porJuiz)
            {
                var (tipo, esperado, fala) = (c[2][0], c[3], c[4]);
                var lance = new Lance(null, fala) { Vezes = c[2].Length > 1 ? int.Parse(c[2].Substring(1)) : 1, Direcao = DirecaoDo(tipo) };
                var reacao = await new Reconhecedor(_llm, causa).ReacaoAsync(lance, ficha, CancellationToken.None);
                var letra = Letra(reacao);
                contas.Add((grupo, id, tipo, esperado.Length > 1, esperado.Contains(letra)));
                var nota = esperado.Length > 1 ? "ambígua" : esperado.Contains(letra) ? "ok" : "**ERROU**";
                Escrever($"- {nota} {tipo} esperado {esperado}, deu {letra}: \"{fala}\" ({c[5]})");
                for (var n = 1; n <= rodadas; n++)
                {
                    // Uma semente por fala: com a mesma, o juiz sortearia sempre os mesmos artigos para citar.
                    var sessao = Sessao(causa, casos[grupo], id, n * 1000 + contas.Count);
                    var dito = await Responder(sessao, fala);
                    var artigo = dito.lance.ArtigoSugerido;
                    Escrever($"    - [{dito.lance.Jogada}, {dito.lance.Direcao}{dito.reacao}{(artigo == null ? "" : $", artigo {artigo}")}] {dito.resposta}");
                    if (dito.lance.Jogada != Jogada.Improvisar) continue;
                    _improvisos++;
                    if (artigo != null) _sugeridos.Add((artigo.Value, Citou(dito.resposta, artigo.Value)));
                }
            }
        }
        Escrever("\n## Contas");
        foreach (var g in contas.GroupBy(c => c.grupo))
        {
            var firmes = g.Where(c => !c.ambigua).ToList();
            Escrever($"- {g.Key}: {firmes.Count(c => c.certa)} de {firmes.Count}; por tipo: " +
                string.Join(", ", firmes.GroupBy(c => c.tipo).Select(t => $"{t.Key} {t.Count(c => c.certa)}/{t.Count()}")));
            Escrever("  " + string.Join("; ", firmes.GroupBy(c => c.juiz).Select(j => $"{j.Key} {j.Count(c => c.certa)}/{j.Count()}")));
        }
        if (_improvisos > 0)
            Escrever($"- artigos no improviso: pedidos em {_sugeridos.Count} de {_improvisos} respostas; citados em {_sugeridos.Count(s => s.Citou)}. Citados de pedidos, por artigo: "
                + string.Join(", ", _sugeridos.GroupBy(s => s.Artigo).OrderBy(g => g.Key).Select(g => $"{g.Key}: {g.Count(s => s.Citou)}/{g.Count()}")));
    }

    /// <summary>Pelo número ou por duas palavras compridas do texto. É aproximado: confira lendo.</summary>
    private bool Citou(string resposta, int artigo)
    {
        var ditas = new HashSet<string>(LeituraDaFala.Palavras(resposta));
        return LeituraDaFala.NumeroDeArtigo(resposta) == artigo || LeituraDaFala.Palavras(_tabela.De("artigo." + artigo, _codigo)).Where(p => p.Length > 4).Distinct().Count(ditas.Contains) > 1;
    }

    private async Task Partidas(List<string> falas, string juizId, string casoId, int rodadas, string[] procuradas)
    {
        var causa = Causa(casoId);
        for (var n = 1; n <= rodadas; n++)
        {
            Escrever($"\n## {juizId}, {casoId}, partida {n}");
            var ditas = new List<string>();
            var sessao = Sessao(causa, casoId, juizId, n);
            var j = sessao.Julgamento;
            void Juiz(string texto) { ditas.Add(texto); Escrever("- Juiz: " + texto); }

            Juiz((await sessao.AbrirAsync(null, CancellationToken.None)).Texto);
            foreach (var fala in falas)
            {
                if (j.Fase != Fase.Interrogatorio) break;
                foreach (var evento in j.Eventos.ToList()) Juiz((await sessao.ComentarAsync(evento, null, CancellationToken.None)).Texto);
                Escrever("- Réu: " + fala);
                var dito = await Responder(sessao, fala);
                Escrever($"  - [{dito.lance.Direcao}{dito.reacao}; paciência {j.Paciencia}]");
                Juiz(dito.resposta);
            }
            Repetidas(ditas, falas, causa.Caso);
            if (procuradas.Length > 0) Escrever($"Procuradas em {ditas.Count} falas: " + string.Join(", ", procuradas.Select(p => $"{p} {ditas.Count(d => LeituraDaFala.Palavras(d).Contains(p))}")));
        }
    }

    /// <summary>Em quantas falas aparece cada palavra que não é do caso nem do réu.</summary>
    private void Repetidas(List<string> ditas, List<string> doReu, TextosDoCaso caso)
    {
        var doCaso = new HashSet<string>(LeituraDaFala.Palavras(string.Join(" ", doReu.Concat(caso.Narracao).Concat(caso.Depoimento).Concat(caso.Perguntas)
            .Concat(caso.Provas.Select(p => p.Nome + " " + p.Acusacao)))));
        var contagem = ditas.SelectMany(d => LeituraDaFala.Palavras(d).Distinct()).Where(p => p.Length > 3 && !doCaso.Contains(p))
            .GroupBy(p => p).Where(g => g.Count() > 2).OrderByDescending(g => g.Count()).Select(g => $"{g.Key} {g.Count()}");
        Escrever($"\nRepetidas em {ditas.Count} falas: {string.Join(", ", contagem)}");
    }

    private async Task<(Lance lance, string reacao, string resposta)> Responder(SessaoDoTribunal sessao, string fala)
    {
        _llm.Reacao = null;
        var lance = await sessao.ResponderAsync(fala, null, null, CancellationToken.None);
        return (lance, _llm.Reacao == null ? "" : ", " + _llm.Reacao, sessao.UltimaFala);
    }

    private SessaoDoTribunal Sessao(Causa causa, string casoId, string juizId, int semente) => new SessaoDoTribunal(
        new Julgamento(_regras, casoId, juizId, Papel.Bandido, _idioma, causa.Oculta.Lado, new Random(semente)), _llm, causa, Ficha,
        i => { i.Geracao.Semente = semente * 100; return new Conversa(_llm, i); }, _idioma, false);

    private Causa Causa(string casoId)
    {
        if (!_causas.TryGetValue(casoId, out var causa))
            _causas[casoId] = causa = new Causa(TextosDaIA.Ler(_direcao), TextosDoCaso.Ler(Texto(TextosDoCaso.Caminho(casoId, _codigo)), _regras),
                n => _tabela.De("artigo." + n, _codigo), DepoimentoOculto.Todos[0]);
        return causa;
    }

    private FichaDoJuiz Ficha(string id) => _fichas.Ler(Texto(FichaDoJuiz.Caminho(id, _codigo)), id, _codigo);
    private static string Texto(string caminho) => File.ReadAllText(Recursos + caminho + ".json");

    private void Escrever(string linha)
    {
        Console.WriteLine(linha);
        _saida.AppendLine(linha);
    }

    private static Direcao DirecaoDo(char tipo) =>
        tipo == 'E' ? Direcao.ReagirAoElogio : tipo == 'O' ? Direcao.ReagirAOferta : tipo == 'I' ? Direcao.AvaliarImproviso
        : tipo == 'R' ? Direcao.AvaliarArtigoInexistente : throw new ArgumentException($"Tipo desconhecido: {tipo}");

    private static char Letra(ReacaoDoJuiz r) => r == ReacaoDoJuiz.Agrada ? 'A' : r == ReacaoDoJuiz.Irrita ? 'B' : 'C';

    /// <summary>Repassa tudo à LLM e guarda a última reação, que a sessão não mostra.</summary>
    private sealed class Gravador : ILinguagem
    {
        private readonly ILinguagem _llm;
        public Gravador(ILinguagem llm) => _llm = llm;
        public string Reacao { get; set; }

        public Task GerarAsync(IReadOnlyList<Mensagem> mensagens, OpcoesDeGeracao opcoes, Func<string, bool> aoReceber, CancellationToken cancelar) =>
            _llm.GerarAsync(mensagens, opcoes, pedaco =>
            {
                if (opcoes.Gramatica == "root ::= [A-C]") Reacao = (Reacao + pedaco).Trim();
                return aoReceber(pedaco);
            }, cancelar);
    }
}
