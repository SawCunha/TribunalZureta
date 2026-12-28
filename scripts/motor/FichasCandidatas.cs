using System;
using System.Collections.Generic;
using System.IO;
using Newtonsoft.Json.Linq;
using TribunalZureta;

/// <summary>
/// Troca trechos da ficha de um juiz só durante a medição, sem mexer na ficha do jogo. Um arquivo por mudança, em scripts/testes-ia/candidatas/fichas/:
///   { "dubitonio-talvezes": { "pt-BR": { "antes": "trecho da ficha", "depois": "trecho novo" } } }
/// --ficha a.json,b.json aplica as duas, na ordem.
/// </summary>
internal sealed class FichasCandidatas
{
    private readonly List<JObject> _trocas = new List<JObject>();

    /// <param name="arquivos">Separados por vírgula; null para as fichas do jogo.</param>
    public FichasCandidatas(string arquivos)
    {
        foreach (var arquivo in arquivos?.Split(',', StringSplitOptions.RemoveEmptyEntries) ?? Array.Empty<string>()) _trocas.Add(JObject.Parse(File.ReadAllText(arquivo)));
    }

    public FichaDoJuiz Ler(string json, string juiz, string idioma)
    {
        var ficha = JObject.Parse(json);
        foreach (var troca in _trocas)
        {
            if (!(troca[juiz]?[idioma] is JObject t)) continue;
            var (texto, antes) = ((string)ficha["ficha"], (string)t["antes"]);
            var i = texto.IndexOf(antes, StringComparison.Ordinal);
            // Sem isto, uma ficha que já mudou seria medida como se fosse a candidata.
            if (i < 0 || texto.IndexOf(antes, i + 1, StringComparison.Ordinal) >= 0) throw new FormatException($"O trecho de {juiz} ({idioma}) tem de aparecer uma vez na ficha: \"{antes}\"");
            ficha["ficha"] = texto.Remove(i, antes.Length).Insert(i, (string)t["depois"]);
        }
        return FichaDoJuiz.Ler(ficha.ToString());
    }
}
