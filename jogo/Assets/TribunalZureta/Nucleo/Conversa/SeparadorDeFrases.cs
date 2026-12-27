using System;
using System.Collections.Generic;
using System.Text;

namespace TribunalZureta
{
    /// <summary>
    /// Junta os pedaços que chegam da LLM e devolve frases inteiras, prontas para filtrar e falar.
    /// Tira o que não se fala: gestos entre parênteses ou colchetes, asteriscos e aspas.
    /// </summary>
    public sealed class SeparadorDeFrases
    {
        private static readonly HashSet<string> Abreviacoes = new HashSet<string>(StringComparer.OrdinalIgnoreCase)
        {
            "sr", "sra", "srs", "srta", "dr", "dra", "art", "exa", "exmo", "mm", "prof", "profa", "av", "pág",
            "mr", "mrs", "ms", "st", "vs", "ud", "uds", "lic"
        };

        private readonly StringBuilder _frase = new StringBuilder();
        private int _aberturas;

        public static List<string> Dividir(string texto)
        {
            var separador = new SeparadorDeFrases();
            var frases = separador.Juntar(texto);
            var resto = separador.Terminar();
            if (resto.Length > 0) frases.Add(resto);
            return frases;
        }

        /// <summary>Devolve as frases que este pedaço completou.</summary>
        public List<string> Juntar(string pedaco)
        {
            var prontas = new List<string>();
            foreach (var c in pedaco)
            {
                if (c == '(' || c == '[') { _aberturas++; continue; }
                if (c == ')' || c == ']') { if (_aberturas > 0) _aberturas--; continue; }
                if (_aberturas > 0 || c == '*' || c == '"' || c == '“' || c == '”' || c == '«' || c == '»') continue;

                if (!char.IsWhiteSpace(c))
                {
                    // "A comissão (não é suborno)!" deixaria um espaço antes da exclamação.
                    if (".,;:!?".IndexOf(c) >= 0 && _frase.Length > 0 && _frase[_frase.Length - 1] == ' ') _frase.Length--;
                    _frase.Append(c);
                    continue;
                }

                // O fim só é certo quando vem um espaço: "3.5" e "..." ainda podiam continuar.
                if (TerminaFrase()) prontas.Add(Retirar());
                else if (_frase.Length > 0 && _frase[_frase.Length - 1] != ' ') _frase.Append(' ');
            }
            return prontas;
        }

        /// <summary>Devolve o que sobrou, com ou sem ponto final.</summary>
        public string Terminar()
        {
            _aberturas = 0;
            return Retirar();
        }

        /// <summary>Falso para uma frase cortada no meio pelo limite de tokens.</summary>
        public static bool EstaCompleta(string frase) =>
            frase.Length > 0 && ".!?…".IndexOf(frase[frase.Length - 1]) >= 0;

        private string Retirar()
        {
            var frase = _frase.ToString().Trim();
            _frase.Clear();
            return frase;
        }

        private bool TerminaFrase()
        {
            var n = _frase.Length;
            if (n == 0) return false;
            var ultimo = _frase[n - 1];
            if (ultimo == '!' || ultimo == '?') return true;
            if (ultimo != '.') return false;
            // Reticências não encerram: o personagem engasga no meio da frase.
            if (n > 1 && _frase[n - 2] == '.') return false;

            var inicio = n - 1;
            while (inicio > 0 && char.IsLetter(_frase[inicio - 1])) inicio--;
            return !Abreviacoes.Contains(_frase.ToString(inicio, n - 1 - inicio));
        }
    }
}
