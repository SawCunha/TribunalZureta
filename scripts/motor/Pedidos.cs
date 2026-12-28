using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using TribunalZureta;

/// <summary>
/// Vale a pena reconhecer a fala com dois pedidos juntos? Só mede: o jogo continua com um depois do outro.
///   pedidos roteiro.txt [--falas N] [--rodadas N] [--idioma pt|en|es]
/// Na fila, como no jogo, a jogada e a regra inventada dividem o espaço das perguntas avulsas. Juntas, a regra toma o espaço da conversa,
/// e a LLM precisa reler a conversa para responder: por isso a conta vai até a primeira frase do juiz. Rode a partir da raiz do repositório.
/// </summary>
internal static class Pedidos
{
    private const string Recursos = "jogo/Assets/TribunalZureta/Resources/", Caso = "02-pombo-aluguel";

    private sealed class Medida
    {
        public double Reconhecer, PrimeiraFrase;
        public string Escolha;
        public double Total => Reconhecer + PrimeiraFrase;
    }

    public static async Task Comparar(ArquivosDeIA arquivos, Idioma idioma, string controle, string roteiro, int quantas, int rodadas)
    {
        var codigo = idioma == Idioma.Ingles ? "en" : idioma == Idioma.Espanhol ? "es" : "pt-BR";
        var falas = File.ReadAllLines(roteiro).Select(l => l.Trim()).Where(l => l.Length > 0 && l[0] != '#').Take(quantas).ToList();
        var regras = RegrasDoTribunal.Ler(Texto("Dados/regras-do-tribunal"));
        var tabela = TabelaDeTextos.Ler(Texto("Dados/textos"));
        var caso = TextosDoCaso.Ler(Texto(TextosDoCaso.Caminho(Caso, codigo)), regras);
        var causa = new Causa(TextosDaIA.Ler(Texto(TextosDaIA.Caminho(codigo))), caso, n => tabela.De("artigo." + n, codigo), DepoimentoOculto.Todos[0]);
        var juizId = JuizDoCaso();
        var ficha = FichaDoJuiz.Ler(Texto(FichaDoJuiz.Caminho(juizId, codigo)));
        var inventadas = new[] { new RegraInventada(1, idioma == Idioma.Ingles ? "The defendant must mention an umbrella in every answer." : idioma == Idioma.Espanhol ? "El acusado debe mencionar un paraguas en cada respuesta." : "O réu deve citar um guarda-chuva em toda resposta.") };

        // Pasta própria: quem usa a mesma encerra os servidores do outro.
        controle = Path.Combine(controle, "pedidos-" + Environment.ProcessId);
        var medidas = new Dictionary<bool, List<Medida>> { [false] = new List<Medida>(), [true] = new List<Medida>() };
        using (var llm = new ServidorLlm(arquivos, idioma, controle))
        {
            await llm.LigarAsync(CancellationToken.None);
            await Jogar(false, 0, falas.Take(2)); // aquece: os shaders e as instruções
            await Jogar(true, 0, falas.Take(2));
            foreach (var lista in medidas.Values) lista.Clear();
            for (var rodada = 1; rodada <= rodadas; rodada++)
                foreach (var juntas in rodada % 2 == 1 ? new[] { false, true } : new[] { true, false })
                    await Jogar(juntas, rodada, falas);

            async Task Jogar(bool juntas, int semente, IEnumerable<string> ditas)
            {
                var reconhecedor = new Reconhecedor(llm, causa);
                var noEspacoDaConversa = new Reconhecedor(new EspacoDaConversa(llm), causa);
                var interprete = new Interprete { Nome = ficha.Nome, Papel = Papel.Juiz, Idioma = idioma, Instrucoes = causa.Instrucoes(ficha, juizId, false, false, false, null, inventadas) };
                interprete.Geracao.Semente = semente * 100;
                var conversa = new Conversa(llm, interprete);
                foreach (var fala in ditas)
                {
                    var relogio = Stopwatch.StartNew();
                    Jogada jogada;
                    (int? usada, int? quebrada) regra;
                    if (juntas)
                    {
                        var primeira = reconhecedor.LerAsync(fala, false, CancellationToken.None);
                        var segunda = noEspacoDaConversa.RegraAsync(fala, inventadas, CancellationToken.None);
                        await Task.WhenAll(primeira, segunda);
                        (jogada, regra) = ((await primeira).Jogada, await segunda);
                    }
                    else
                    {
                        jogada = (await reconhecedor.LerAsync(fala, false, CancellationToken.None)).Jogada;
                        regra = await reconhecedor.RegraAsync(fala, inventadas, CancellationToken.None);
                    }
                    var medida = new Medida { Reconhecer = relogio.Elapsed.TotalSeconds, Escolha = $"{jogada}, regra {(regra.usada != null ? "usada" : regra.quebrada != null ? "quebrada" : "fora")}" };
                    relogio.Restart();
                    await conversa.ResponderAsync(fala, null, null, _ => { if (medida.PrimeiraFrase == 0) medida.PrimeiraFrase = relogio.Elapsed.TotalSeconds; }, CancellationToken.None);
                    medidas[juntas].Add(medida);
                }
            }
        }
        if (Directory.Exists(controle)) Directory.Delete(controle, true);

        Console.WriteLine($"\n{falas.Count} falas, {rodadas} rodadas, {codigo}. Medianas em segundos; entre parênteses, o pior.");
        Console.WriteLine($"{"",-8}{"reconhecer",18}{"primeira frase",18}{"total",18}");
        foreach (var juntas in new[] { false, true })
        {
            var m = medidas[juntas];
            Console.WriteLine($"{(juntas ? "juntas" : "fila"),-8}{Resumo(m, x => x.Reconhecer),18}{Resumo(m, x => x.PrimeiraFrase),18}{Resumo(m, x => x.Total),18}");
        }
        var diferentes = Enumerable.Range(0, falas.Count).Where(i => Escolhas(false, i) != Escolhas(true, i)).ToList();
        Console.WriteLine($"Escolhas diferentes: {diferentes.Count} de {falas.Count}");
        foreach (var i in diferentes) Console.WriteLine($"  \"{falas[i]}\": fila {Escolhas(false, i)}; juntas {Escolhas(true, i)}");

        // As duas ordens da rodada têm as mesmas falas, na mesma posição.
        string Escolhas(bool juntas, int i) => string.Join(" / ", Enumerable.Range(0, rodadas).Select(r => medidas[juntas][r * falas.Count + i].Escolha).Distinct().OrderBy(e => e, StringComparer.Ordinal));
    }

    private static string Resumo(List<Medida> medidas, Func<Medida, double> campo)
    {
        var valores = medidas.Select(campo).OrderBy(v => v).ToList();
        return $"{(valores[(valores.Count - 1) / 2] + valores[valores.Count / 2]) / 2:0.00} ({valores[valores.Count - 1]:0.00})";
    }

    private static string JuizDoCaso() => Catalogo.Ler(Texto("Dados/conteudo"), Texto("Dados/conquistas")).Casos.First(c => c.Id == Caso).Juiz;
    private static string Texto(string caminho) => File.ReadAllText(Recursos + caminho + ".json");

    /// <summary>Manda as perguntas avulsas para o espaço em que a LLM guarda a conversa.</summary>
    private sealed class EspacoDaConversa : ILinguagem
    {
        private readonly ILinguagem _llm;
        public EspacoDaConversa(ILinguagem llm) => _llm = llm;

        public Task GerarAsync(IReadOnlyList<Mensagem> mensagens, OpcoesDeGeracao opcoes, Func<string, bool> aoReceber, CancellationToken cancelar)
        {
            opcoes.Avulsa = false;
            return _llm.GerarAsync(mensagens, opcoes, aoReceber, cancelar);
        }
    }
}
