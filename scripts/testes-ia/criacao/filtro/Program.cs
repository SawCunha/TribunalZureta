using System;
using System.IO;
using System.Linq;
using System.Text;
using Newtonsoft.Json;
using Newtonsoft.Json.Linq;
using TribunalZureta;

/// <summary>
/// Uma pergunta em JSON por linha, uma resposta por linha:
///   {"textos": [...]}                            -> {"barrados": [posições]}
///   {"caso": "...", "idioma": "en", "lado": "Contra"} -> {"erro": null ou o motivo}
/// Rode a partir da raiz do repositório.
/// </summary>
internal static class Program
{
    private const string Recursos = "jogo/Assets/TribunalZureta/Resources/";

    private static void Main()
    {
        Console.InputEncoding = Console.OutputEncoding = new UTF8Encoding(false);
        string linha;
        while ((linha = Console.ReadLine()) != null)
        {
            var pergunta = JObject.Parse(linha);
            var resposta = pergunta["textos"] is JArray textos
                ? new JObject { ["barrados"] = new JArray(Enumerable.Range(0, textos.Count).Where(i => !FiltroDePalavrao.PodeSerDita((string)textos[i], false))) }
                : new JObject { ["erro"] = Abrir((string)pergunta["caso"], (string)pergunta["idioma"], (string)pergunta["lado"]) };
            Console.WriteLine(resposta.ToString(Formatting.None));
            Console.Out.Flush();
        }
    }

    /// <summary>Lê o caso com as classes do jogo e monta o que o juiz e o reconhecedor de jogadas recebem dele.</summary>
    private static string Abrir(string json, string idioma, string lado)
    {
        try
        {
            var caso = Json.Ler<CasoInventado>(json);
            if (caso == null || !caso.Completo) return "falta o nome, um dos desenhos ou os textos";
            var regras = RegrasDoTribunal.Ler(Texto("Dados/regras-do-tribunal"));
            var textos = TextosDaIA.Ler(Texto(TextosDaIA.Caminho(idioma)));
            var oculta = DepoimentoOculto.Todos.First(d => d.Testemunha == 1 && d.Lado.ToString() == lado);
            var causa = new Causa(textos, caso.Textos, n => "artigo " + n, oculta);
            var juiz = caso.Textos.Ganchos.Keys.Single();
            var instrucoes = causa.Instrucoes(FichaDoJuiz.Ler(Texto(FichaDoJuiz.Caminho(juiz, idioma))), juiz, false, true, true);
            if (!instrucoes.Contains(caso.Textos.Ganchos[juiz]) || !instrucoes.Contains(caso.Textos.Depoimento[0])) return "o juiz não recebeu o caso inteiro";
            if (instrucoes.Contains(caso.Textos.Segredo)) return "o juiz recebeu o segredo";
            if (caso.Textos.NumeroDaFalsa < 1 || caso.Textos.Provas.Count != regras.Roteiro.Provas || caso.Textos.Perguntas.Count != regras.Roteiro.Assuntos) return "quantidade de provas ou de perguntas";
            foreach (var final in new[] { "vitoria", "minima", "maxima", "recurso", "vitoria-recurso", "derrota-recurso" })
                if (string.IsNullOrWhiteSpace(caso.Textos.Desfechos[final])) return "falta o final " + final;
            return null;
        }
        catch (Exception e) { return e.GetType().Name + ": " + e.Message; }
    }

    private static string Texto(string caminho) => File.ReadAllText(Recursos + caminho + ".json");
}
