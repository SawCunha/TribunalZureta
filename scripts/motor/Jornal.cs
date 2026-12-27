using System;
using System.Diagnostics;
using System.IO;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using TribunalZureta;

/// <summary>As manchetes que a LLM escreve na tela de carregamento: -- jornal pt-BR|en|es|es-ES [NN ...]</summary>
internal static class Jornal
{
    public static async Task Escrever(ArquivosDeIA arquivos, string raiz, string idioma, string[] casos, string controle)
    {
        var dados = Path.Combine(raiz, "jogo/Assets/TribunalZureta/Resources");
        string Texto(string caminho) => File.ReadAllText(Path.Combine(dados, caminho + ".json"));
        var regras = RegrasDoTribunal.Ler(Texto("Dados/regras-do-tribunal"));
        var textos = TextosDaIA.Ler(Texto(TextosDaIA.Caminho(idioma))).Jornal;
        using var llm = new ServidorLlm(arquivos, Idiomas.DoCodigo(idioma), controle);
        await llm.LigarAsync(CancellationToken.None);
        foreach (var pasta in Directory.GetDirectories(Path.Combine(dados, "Casos")).Select(Path.GetFileName).OrderBy(p => p))
        {
            if (casos.Length > 0 && !casos.Contains(pasta.Substring(0, 2))) continue;
            var caso = TextosDoCaso.Ler(Texto(TextosDoCaso.Caminho(pasta, idioma)), regras);
            Console.WriteLine("\n## " + pasta);
            var relogio = Stopwatch.StartNew();
            var quantas = await Redator.EscreverAsync(llm, textos, caso, false, m => Console.WriteLine($"  {relogio.Elapsed.TotalSeconds:0.0} s  {m.Titulo} | {m.Linha}"), CancellationToken.None);
            Console.WriteLine($"  {quantas} de 3 em {relogio.Elapsed.TotalSeconds:0.0} s");
        }
    }
}
