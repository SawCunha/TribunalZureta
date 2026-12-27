using System;
using System.Collections.Generic;

namespace TribunalZureta
{
    /// <summary>História de um juiz, contada quando ele absolve o jogador pela primeira vez.</summary>
    public sealed class Historia
    {
        public string Titulo { get; set; }

        /// <summary>Um item por parágrafo.</summary>
        public List<string> Texto { get; set; }

        /// <summary>Caminho em Resources.</summary>
        public static string Caminho(string juizId) => $"Personagens/{juizId}/historia";

        /// <summary>Sem o texto da região, vale o da língua: "es-MX" lê "es".</summary>
        public static Historia Ler(string json, string idioma)
        {
            var idiomas = Json.Ler<Dictionary<string, Historia>>(json);
            Historia historia = null;
            if (idiomas != null && !idiomas.TryGetValue(idioma, out historia)) idiomas.TryGetValue(idioma.Split('-')[0], out historia);
            if (string.IsNullOrWhiteSpace(historia?.Titulo) || historia.Texto == null || historia.Texto.Count == 0)
                throw new FormatException($"História sem título ou texto em '{idioma}'.");
            return historia;
        }
    }
}
