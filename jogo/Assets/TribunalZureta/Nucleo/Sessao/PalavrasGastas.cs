using System.Collections.Generic;
using System.Linq;
using System.Text.RegularExpressions;

namespace TribunalZureta
{
    /// <summary>
    /// As palavras a que o juiz volta demais, como o balde de quem é feito de água. A LLM vê as próprias falas na conversa e tende a imitá-las;
    /// dizer a ela quais palavras já cansaram funciona com qualquer juiz e em qualquer idioma.
    /// </summary>
    public sealed class PalavrasGastas
    {
        private const int Janela = 10, Repeticoes = 2, MenorPalavra = 4, Maximo = 6;

        private readonly HashSet<string> _comuns;

        /// <param name="comuns">Textos do regulamento e do caso: as palavras deles são da língua ou do assunto, e podem se repetir.</param>
        public PalavrasGastas(IEnumerable<string> comuns) => _comuns = new HashSet<string>(comuns.SelectMany(Palavras));

        /// <summary>As mais repetidas nas últimas falas do juiz, ou nenhuma. Palavra que o réu acabou de dizer fica de fora: o juiz pode responder com ela.</summary>
        public IReadOnlyList<string> Achar(IReadOnlyList<string> falasDoJuiz, string falaDoReu)
        {
            var doReu = new HashSet<string>(Palavras(falaDoReu ?? ""));
            return falasDoJuiz.Skip(falasDoJuiz.Count - Janela).SelectMany(f => Palavras(f).Distinct())
                .Where(p => p.Length >= MenorPalavra && !_comuns.Contains(p) && !doReu.Contains(p))
                .GroupBy(p => p).Where(g => g.Count() >= Repeticoes).OrderByDescending(g => g.Count())
                .Take(Maximo).Select(g => g.Key).ToList();
        }

        // Com os acentos, ao contrário de LeituraDaFala: a LLM vai ler estas palavras.
        private static IEnumerable<string> Palavras(string texto) =>
            Regex.Matches(texto.ToLowerInvariant(), @"\p{L}+").Cast<Match>().Select(m => m.Value);
    }
}
