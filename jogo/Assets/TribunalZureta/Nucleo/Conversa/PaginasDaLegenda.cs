using System;
using System.Collections.Generic;

namespace TribunalZureta
{
    /// <summary>Divide uma fala longa em pedaços que cabem na legenda, para letra grande não cortar nada.</summary>
    public static class PaginasDaLegenda
    {
        /// <summary>
        /// Onde cada página começa. Quando o texto só cresce no fim, as páginas cheias não mudam de lugar: quem está lendo uma não se perde.
        /// </summary>
        /// <param name="limite">Letras que cabem numa página.</param>
        public static List<int> Inicios(string texto, int limite)
        {
            if (limite < 1) throw new ArgumentOutOfRangeException(nameof(limite));
            var inicios = new List<int> { 0 };
            var inicio = 0;
            while (texto.Length - inicio > limite)
            {
                inicio = Corte(texto, inicio, limite);
                inicios.Add(inicio);
            }
            return inicios;
        }

        public static string Pagina(string texto, IReadOnlyList<int> inicios, int pagina)
        {
            var fim = pagina + 1 < inicios.Count ? inicios[pagina + 1] : texto.Length;
            return texto.Substring(inicios[pagina], fim - inicios[pagina]).Trim();
        }

        // De preferência no fim de uma frase, se ela já encheu meia página; senão, entre duas palavras.
        private static int Corte(string texto, int inicio, int limite)
        {
            var espaco = 0;
            for (var i = inicio + limite; i > inicio; i--)
            {
                if (texto[i] != ' ') continue;
                if (espaco == 0) espaco = i;
                if (i < inicio + limite / 2) break;
                if (".!?…".IndexOf(texto[i - 1]) >= 0) return i + 1;
            }
            return espaco > 0 ? espaco + 1 : inicio + limite;
        }
    }
}
