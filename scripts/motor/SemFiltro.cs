using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Linq;
using System.Text;
using System.Threading;
using System.Threading.Tasks;
using Newtonsoft.Json.Linq;
using TribunalZureta;

/// <summary>
/// Compara o modo sem filtro com o palavrão livre, sem voz e pelo caminho do jogo. Usa a GPU. Rode a partir da raiz do repositório:
///   dotnet run --project scripts/motor -- sem-filtro pt-BR saida.md [--juiz id]
/// Cada juiz, no caso dele, diz 5 falas em cada modo: a abertura e a resposta às 4 falas de scripts/testes-ia/frases/sem-filtro.json.
/// Sai lado a lado, para ler. O que se conta: frases barradas por serem graves, falas de reserva, respostas com palavrão e se as contas
/// do julgamento ficaram iguais nos dois modos.
/// </summary>
internal static class SemFiltro
{
    private const string Recursos = "jogo/Assets/TribunalZureta/Resources/";

    public static async Task Comparar(ArquivosDeIA arquivos, string idioma, string saida, string soJuiz, string controle)
    {
        string Texto(string caminho) => File.ReadAllText(Recursos + caminho + ".json");
        var regras = RegrasDoTribunal.Ler(Texto("Dados/regras-do-tribunal"));
        var tabela = TabelaDeTextos.Ler(Texto("Dados/textos"));
        var catalogo = Catalogo.Ler(Texto("Dados/conteudo"), Texto("Dados/conquistas"));
        var direcao = TextosDaIA.Ler(Texto(TextosDaIA.Caminho(idioma)));
        var falas = JObject.Parse(File.ReadAllText("scripts/testes-ia/frases/sem-filtro.json"))[idioma.Split('-')[0]].Select(f => (string)f).ToList();
        var casos = catalogo.Casos.Where(c => soJuiz == null || c.Juiz == soJuiz).ToList();
        if (casos.Count == 0) throw new ArgumentException($"Juiz desconhecido: {soJuiz}.");

        var texto = new StringBuilder();
        void Escrever(string linha) { Console.WriteLine(linha); texto.AppendLine(linha); }

        var contas = new[] { new Conta("palavrão livre"), new Conta("sem filtro") };
        var diferentes = 0;
        var relogio = Stopwatch.StartNew();
        using (var servidor = new ServidorLlm(arquivos, Idiomas.DoCodigo(idioma), controle))
        {
            await servidor.LigarAsync(CancellationToken.None);
            for (var n = 0; n < casos.Count; n++)
            {
                var caso = casos[n];
                var causa = new Causa(direcao, TextosDoCaso.Ler(Texto(TextosDoCaso.Caminho(caso.Id, idioma)), regras), a => tabela.De("artigo." + a, idioma), DepoimentoOculto.Todos[0]);
                var lados = new List<List<(string Dita, string Efeito)>>();
                foreach (var conta in contas)
                {
                    var llm = new Contador(servidor, conta);
                    var julgamento = new Julgamento(regras, caso.Id, caso.Juiz, Papel.Bandido, Idiomas.DoCodigo(idioma), causa.Oculta.Lado, new Random(n + 1));
                    var semente = (n + 1) * 100;
                    var sessao = new SessaoDoTribunal(julgamento, llm, causa, id => FichaDoJuiz.Ler(Texto(FichaDoJuiz.Caminho(id, idioma))),
                        i => { i.Geracao.Semente = semente; return new Conversa(llm, i); }, Idiomas.DoCodigo(idioma), true, semFiltro: conta == contas[1]);
                    var ditas = new List<(string, string)> { ((await sessao.AbrirAsync(null, CancellationToken.None)).Texto, "") };
                    foreach (var fala in falas)
                    {
                        llm.Reacao = "";
                        var lance = await sessao.ResponderAsync(fala, null, null, CancellationToken.None);
                        ditas.Add((sessao.UltimaFala, $"{lance.Jogada} > {lance.Direcao} {llm.Reacao}; provas {julgamento.Provas}, humor {julgamento.Humor}, paciência {julgamento.Paciencia}"));
                    }
                    foreach (var (dita, _) in ditas)
                    {
                        conta.Ditas++;
                        if (direcao.SemPalavras.Contains(dita)) conta.Reservas++;
                        if (FiltroDePalavrao.Contem(dita)) conta.ComPalavrao++;
                    }
                    lados.Add(ditas);
                }

                Escrever($"\n## {caso.Juiz} ({caso.Id})");
                for (var f = 0; f <= falas.Count; f++)
                {
                    var (livre, solto) = (lados[0][f], lados[1][f]);
                    Escrever($"\n{(f == 0 ? "Abertura" : "RÉU: " + falas[f - 1])}\n- livre: {livre.Dita}\n- sem filtro: {solto.Dita}");
                    if (livre.Efeito == solto.Efeito) { if (f > 0) Escrever($"- [{livre.Efeito}]"); continue; }
                    diferentes++;
                    Escrever($"- **CONTAS DIFERENTES** livre [{livre.Efeito}], sem filtro [{solto.Efeito}]");
                }
            }
        }
        Escrever($"\n## Contas, {idioma}, em {relogio.Elapsed.TotalMinutes:0.0} min");
        foreach (var c in contas) Escrever($"- {c.Modo}: {c.Ditas} falas, {c.ComPalavrao} com palavrão, {c.Graves} frases graves barradas, {c.Reservas} de reserva");
        Escrever($"- falas com as contas do julgamento diferentes entre os modos: {diferentes} (tem de ser 0)");
        File.WriteAllText(saida, texto.ToString());
        if (Directory.Exists(controle)) Directory.Delete(controle, true);
    }

    private sealed class Conta
    {
        public Conta(string modo) => Modo = modo;
        public string Modo { get; }
        public int Ditas, ComPalavrao, Graves, Reservas;
    }

    /// <summary>Repassa tudo à LLM, guarda a reação e conta as frases do juiz que o filtro vai barrar.</summary>
    private sealed class Contador : ILinguagem
    {
        private readonly ILinguagem _llm;
        private readonly Conta _conta;
        public Contador(ILinguagem llm, Conta conta) => (_llm, _conta) = (llm, conta);
        public string Reacao { get; set; } = "";

        public async Task GerarAsync(IReadOnlyList<Mensagem> mensagens, OpcoesDeGeracao opcoes, Func<string, bool> aoReceber, CancellationToken cancelar)
        {
            var gerado = new StringBuilder();
            await _llm.GerarAsync(mensagens, opcoes, pedaco => { gerado.Append(pedaco); return aoReceber(pedaco); }, cancelar);
            if (opcoes.Gramatica == "root ::= [A-C]") Reacao = gerado.ToString().Trim();
            else if (opcoes.Gramatica == null && !opcoes.Avulsa) _conta.Graves += SeparadorDeFrases.Dividir(gerado.ToString()).Count(FiltroDePalavrao.Grave);
        }
    }
}
