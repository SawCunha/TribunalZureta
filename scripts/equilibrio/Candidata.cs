using System;
using System.Collections.Concurrent;
using System.Collections.Generic;
using System.IO;
using Newtonsoft.Json.Linq;
using TribunalZureta;

/// <summary>
/// Um conjunto de regras a testar: o arquivo do jogo com as diferenças de outro por cima. O segundo pode ter só o que muda.
/// Modela aqui o que o Nucleo ainda não tem (itens 6 e 7 do plano da 1.1.0), com estas chaves opcionais em "balanco":
///   "absolvePorCaso": { "07-sofa-velocidade": 6 }           limite de absolvição do caso, no lugar de "absolve"
///   "ajudaPorDerrota": { "desconto": 1, "minimo": 4 }       quanto o limite cai a cada derrota no caso, e até onde
/// O Nucleo ignora as duas: cada limite vira uma cópia das regras com outro "absolve", que também vale no recurso.
/// </summary>
internal sealed class Candidata
{
    private readonly JObject _arvore;
    private readonly ConcurrentDictionary<double, RegrasDoTribunal> _porLimite = new ConcurrentDictionary<double, RegrasDoTribunal>();
    private readonly Dictionary<string, double> _porCaso;
    private readonly double _desconto, _minimo;

    private Candidata(string nome, JObject arvore, bool trava)
    {
        (Nome, _arvore, Trava) = (nome, arvore, trava);
        var balanco = arvore["balanco"];
        _porCaso = balanco["absolvePorCaso"]?.ToObject<Dictionary<string, double>>() ?? new Dictionary<string, double>();
        _desconto = balanco["ajudaPorDerrota"]?.Value<double>("desconto") ?? 0;
        _minimo = balanco["ajudaPorDerrota"]?.Value<double>("minimo") ?? 0;
        Regras = ComLimite(balanco.Value<double>("absolve"));
        if (_desconto < 0 || _desconto > 0 && _minimo <= Regras.Balanco.Minima) throw new FormatException("A ajuda por derrota tem de parar acima da pena mínima.");
    }

    public string Nome { get; }

    /// <summary>Jogada sobre prova ou depoimento que ainda não apareceu vira improviso. O Nucleo só faz isso com a testemunha oculta.</summary>
    public bool Trava { get; }
    public RegrasDoTribunal Regras { get; }
    public bool TemAjuda => _desconto > 0;
    public IEnumerable<string> CasosComLimite => _porCaso.Keys;

    public static Candidata Ler(string regrasDoJogo, string arquivo, bool trava)
    {
        var arvore = JObject.Parse(File.ReadAllText(regrasDoJogo));
        if (arquivo != null)
            arvore.Merge(JObject.Parse(File.ReadAllText(arquivo)), new JsonMergeSettings { MergeArrayHandling = MergeArrayHandling.Replace });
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

    public double Limite(string casoId, int derrotas = 0)
    {
        var limite = _porCaso.TryGetValue(casoId, out var proprio) ? proprio : Regras.Balanco.Absolve;
        return Math.Min(limite, Math.Max(_minimo, limite - _desconto * derrotas));
    }

    public RegrasDoTribunal ComLimite(double absolve) => _porLimite.GetOrAdd(absolve, limite =>
    {
        var arvore = (JObject)_arvore.DeepClone();
        arvore["balanco"]["absolve"] = limite;
        return RegrasDoTribunal.Ler(arvore.ToString());
    });
}
