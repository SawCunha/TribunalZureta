using System;
using System.IO;
using Newtonsoft.Json.Linq;
using TribunalZureta;

/// <summary>
/// Um conjunto de regras a testar: o arquivo do jogo com as diferenças de outro por cima. O segundo pode ter só o que muda;
/// null apaga o que o do jogo traz, como o limite por caso.
/// </summary>
internal sealed class Candidata
{
    private readonly JObject _arvore;

    private Candidata(string nome, JObject arvore, bool trava)
    {
        (Nome, _arvore, Trava) = (nome, arvore, trava);
        Regras = RegrasDoTribunal.Ler(arvore.ToString());
    }

    public string Nome { get; }

    /// <summary>Como no jogo: jogada sobre prova ou depoimento que ainda não apareceu vira improviso.</summary>
    public bool Trava { get; }
    public RegrasDoTribunal Regras { get; }

    public static Candidata Ler(string regrasDoJogo, string arquivo, bool trava)
    {
        var arvore = JObject.Parse(File.ReadAllText(regrasDoJogo));
        if (arquivo != null)
            arvore.Merge(JObject.Parse(File.ReadAllText(arquivo)), new JsonMergeSettings { MergeArrayHandling = MergeArrayHandling.Replace, MergeNullValueHandling = MergeNullValueHandling.Merge });
        return new Candidata(arquivo == null ? "regras do jogo" : Path.GetFileNameWithoutExtension(arquivo), arvore, trava);
    }

    /// <summary>As mesmas regras com um limite único, sem limite por caso nem ajuda.</summary>
    public Candidata SoComLimite(double absolve)
    {
        var arvore = (JObject)_arvore.DeepClone();
        var balanco = (JObject)arvore["balanco"];
        balanco["absolve"] = absolve;
        balanco.Remove("absolvePorCaso");
        balanco.Remove("ajudaPorDerrota");
        return new Candidata(Nome, arvore, Trava);
    }
}
