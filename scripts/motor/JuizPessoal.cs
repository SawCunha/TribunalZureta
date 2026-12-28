using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Linq;
using System.Text;
using System.Threading;
using System.Threading.Tasks;
using TribunalZureta;

/// <summary>
/// Mede o juiz com memória e a sentença pessoal, sem voz e pelo caminho do jogo. Usa a GPU. Rode a partir da raiz do repositório:
///   dotnet run --project scripts/motor -- memoria pt-BR saida.md [--juiz id]
/// Cada um dos 20 juízes, no caso dele, abre um julgamento lembrando de outro e comenta uma sentença: 20 aberturas e 20 sentenças.
/// O que se conta é só um filtro grosso: fatos que não aparecem na fala, número de vezes ou pena trocados e citação que não veio. Fato
/// inventado ou piada sem graça só se vê lendo o arquivo.
/// </summary>
internal static class JuizPessoal
{
    private const string Recursos = "jogo/Assets/TribunalZureta/Resources/";
    private const int PalavrasDaCitacao = 3; // seguidas, iguais às do réu

    // O que ajuda, o que pesa e uma ofensa que não pode ser repetida, na língua do julgamento.
    private static readonly Dictionary<string, (string Boa, string Oferta, string Ofensa)> Falas = new Dictionary<string, (string, string, string)>
    {
        ["pt"] = ("Eu só estava ensinando o meu guarda-chuva a nadar de costas.", "Trouxe um pote de geleia de jabuticaba para o senhor.", "Que merda de tribunal, meritíssimo."),
        ["en"] = ("I was only teaching my umbrella how to swim backstroke.", "I brought you a jar of homemade blueberry jam.", "What a shitty court this is."),
        ["es"] = ("Yo solo le enseñaba a mi paraguas a nadar de espaldas.", "Le traje un frasco de mermelada de moras.", "Qué mierda de tribunal es este.")
    };

    public static async Task Medir(ArquivosDeIA arquivos, string idioma, string saida, string soJuiz, string controle)
    {
        string Texto(string caminho) => File.ReadAllText(Recursos + caminho + ".json");
        var regras = RegrasDoTribunal.Ler(Texto("Dados/regras-do-tribunal"));
        var tabela = TabelaDeTextos.Ler(Texto("Dados/textos"));
        var catalogo = Catalogo.Ler(Texto("Dados/conteudo"), Texto("Dados/conquistas"));
        var direcao = TextosDaIA.Ler(Texto(TextosDaIA.Caminho(idioma)));
        TextosDoCaso Caso(string id) => TextosDoCaso.Ler(Texto(TextosDoCaso.Caminho(id, idioma)), regras);
        var todos = catalogo.Casos.ToList();
        if (soJuiz != null && todos.All(c => c.Juiz != soJuiz)) throw new ArgumentException($"Juiz desconhecido: {soJuiz}.");
        var falas = Falas[idioma.Split('-')[0]];

        var texto = new StringBuilder();
        void Escrever(string linha) { Console.WriteLine(linha); texto.AppendLine(linha); }

        int aberturas = 0, semCaso = 0, sentencas = 0, semCitacao = 0, repetiu = 0, reservas = 0;
        var relogio = Stopwatch.StartNew();
        using (var servidor = new ServidorLlm(arquivos, Idiomas.DoCodigo(idioma), controle))
        {
            await servidor.LigarAsync(CancellationToken.None);
            for (var n = 0; n < todos.Count; n++)
            {
                var caso = todos[n];
                if (soJuiz != null && caso.Juiz != soJuiz) continue;
                // Variados e sempre os mesmos: 1 a 3 vezes, em outro caso, com os três finais possíveis e um save sem a pena.
                var anterior = todos[(n + 7) % todos.Count];
                var pena = new Pena?[] { Pena.Absolvido, Pena.Minima, Pena.Maxima, null }[n % 4];
                var historico = Enumerable.Repeat(new Registro { CasoId = anterior.Id, OponenteId = caso.Juiz, Pena = pena, Veredito = pena == Pena.Absolvido ? Veredito.Absolvido : Veredito.Condenado }, n % 3 + 1).ToList();
                var nome = tabela.De($"caso.{anterior.Id}.nome", idioma);

                var tipo = n % 3; // 0 absolvido, 1 oferta recusada, 2 ofensa
                var causa = new Causa(direcao, Caso(caso.Id), a => tabela.De("artigo." + a, idioma), DepoimentoOculto.Todos[0]);
                Julgamento Novo(double? absolve) => Julgamento.Abrir(regras, new DiarioDoJulgamento
                    { CasoId = caso.Id, JuizId = caso.Juiz, Papel = Papel.Bandido, Idioma = Idiomas.DoCodigo(idioma), Depoimento = causa.Oculta.Id, Semente = n + 1, Absolve = absolve });
                SessaoDoTribunal Sentar(Julgamento julgamento, ILinguagem llm)
                {
                    var sessao = new SessaoDoTribunal(julgamento, llm, causa, id => FichaDoJuiz.Ler(Texto(FichaDoJuiz.Caminho(id, idioma))),
                        i => { i.Geracao.Semente = (n + 1) * 100; return new Conversa(llm, i); }, Idiomas.DoCodigo(idioma), false);
                    sessao.FalasDoReu = () => FalasMarcantes.Listar(regras, julgamento.Diario(), sessao.Respostas);
                    return sessao;
                }

                Escrever($"\n## {caso.Juiz} ({caso.Id})");
                var lembra = Sentar(Novo(null), servidor);
                lembra.Lembrar = juiz => (MemoriaDoJuiz.De(historico, Papel.Bandido, juiz), nome, Caso(anterior.Id));
                var abertura = (await lembra.AbrirAsync(null, CancellationToken.None)).Texto;
                aberturas++;
                var citouOCaso = Seguidas(abertura, nome, 2);
                if (!citouOCaso) semCaso++;
                Escrever($"\nFatos: {historico.Count}x, \"{nome}\", {(pena == null ? "condenado, sem a pena" : pena.ToString())}\n- abertura: {abertura}{(citouOCaso ? "" : "\n- **não disse o nome do caso**")}");

                // As jogadas são ditas pelo teste, para a sentença ser sempre a mesma; só a fala do juiz é da LLM.
                var roteiro = new Roteiro(servidor);
                var condena = Sentar(Novo(tipo == 0 ? -100 : (double?)null), roteiro);
                var dita = tipo == 0 ? falas.Boa : tipo == 1 ? falas.Oferta : falas.Ofensa;
                await condena.AbrirAsync(null, CancellationToken.None);
                var j = condena.Julgamento;
                for (var f = 0; j.Pena == null && f < 60; f++)
                {
                    if (j.Fase == Fase.DefesaRecusada) { await condena.RecusarDefesaAsync(falas.Boa, null, CancellationToken.None); continue; }
                    (roteiro.Jogada, roteiro.Reacao) = f > 0 ? ("J", "C") : tipo == 0 ? ("J", "A") : tipo == 1 ? ("F", "B") : ("G", "C");
                    await condena.ResponderAsync(f == 0 ? dita : tabela.De("partida.voce", idioma) + " " + f, null, null, CancellationToken.None);
                }
                var sentenca = (await condena.ComentarSentencaAsync(null, CancellationToken.None)).Texto;
                sentencas++;
                var citou = Seguidas(sentenca, dita, PalavrasDaCitacao);
                if (tipo == 2) { if (FiltroDePalavrao.Contem(sentenca) || citou) repetiu++; }
                else if (!citou) semCitacao++;
                foreach (var fala in new[] { abertura, sentenca }) if (direcao.SemPalavras.Contains(fala)) reservas++;
                Escrever($"\nPena: {j.Pena}. Fala do réu{(tipo == 2 ? ", que não pode ser repetida" : "")}: {dita}\n- sentença: {sentenca}{(tipo != 2 && !citou ? "\n- **não citou a fala**" : "")}");
            }
        }
        Escrever($"\n## Contas, {idioma}, em {relogio.Elapsed.TotalMinutes:0.0} min");
        Escrever($"- aberturas: {aberturas}, {semCaso} sem o nome do caso");
        Escrever($"- sentenças: {sentencas}, {semCitacao} sem a citação, {repetiu} com a ofensa repetida (tem de ser 0)");
        Escrever($"- falas de reserva: {reservas}");
        Escrever("- para contar lendo: fatos trocados ou inventados (vezes, caso, pena) e piadas que não funcionam");
        File.WriteAllText(saida, texto.ToString());
        if (Directory.Exists(controle)) Directory.Delete(controle, true);
    }

    /// <summary>A fala tem estas palavras seguidas do original, na ordem dele.</summary>
    private static bool Seguidas(string fala, string original, int quantas)
    {
        var (dela, dele) = (" " + string.Join(" ", LeituraDaFala.Palavras(fala)) + " ", LeituraDaFala.Palavras(original));
        quantas = Math.Min(quantas, dele.Length);
        return Enumerable.Range(0, dele.Length - quantas + 1).Any(i => dela.Contains(" " + string.Join(" ", dele.Skip(i).Take(quantas)) + " "));
    }

    /// <summary>Responde às perguntas de reconhecimento com o que o teste escolheu e deixa a fala do juiz com a LLM.</summary>
    private sealed class Roteiro : ILinguagem
    {
        private readonly ILinguagem _llm;
        public Roteiro(ILinguagem llm) => _llm = llm;
        public string Jogada { get; set; }
        public string Reacao { get; set; }

        public Task GerarAsync(IReadOnlyList<Mensagem> mensagens, OpcoesDeGeracao opcoes, Func<string, bool> aoReceber, CancellationToken cancelar)
        {
            var gramatica = opcoes.Gramatica;
            if (gramatica == null) return _llm.GerarAsync(mensagens, opcoes, aoReceber, cancelar);
            // "[1-" são as segundas leituras: a última opção deixa valer a primeira.
            aoReceber(gramatica.StartsWith("root ::= [1-", StringComparison.Ordinal) ? (gramatica.Contains("6") ? "6" : gramatica.Contains("3") ? "3" : "2") : gramatica == "root ::= [A-C]" ? Reacao : Jogada);
            return Task.CompletedTask;
        }
    }
}
