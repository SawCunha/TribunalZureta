using System.Collections.Generic;

namespace TribunalZureta
{
    /// <summary>
    /// O que um juiz lembra do réu, tirado do histórico do save: só o que é público. Conta todo julgamento em que ele deu uma sentença, tanto
    /// a do recurso quanto a condenação de que o réu recorreu.
    /// </summary>
    public sealed class MemoriaDoJuiz
    {
        private MemoriaDoJuiz(int vezes, string casoId, Veredito veredito, Pena? pena) => (Vezes, CasoId, Veredito, Pena) = (vezes, casoId, veredito, pena);

        public int Vezes { get; }

        /// <summary>O último caso que ele julgou.</summary>
        public string CasoId { get; }

        /// <summary>A sentença que ele deu nesse caso, mesmo que outro juiz a tenha mudado depois.</summary>
        public Veredito Veredito { get; }

        /// <summary>Null se foi condenação de um save que ainda não guardava a pena.</summary>
        public Pena? Pena { get; }

        /// <returns>Null se os dois nunca se viram.</returns>
        public static MemoriaDoJuiz De(IEnumerable<Registro> historico, Papel papel, string juizId)
        {
            MemoriaDoJuiz memoria = null;
            foreach (var r in historico)
            {
                if (r.Papel != papel) continue;
                // No recurso, o primeiro juiz tinha condenado: sem isso, não há de que recorrer.
                var recorreram = r.JuizDoRecursoId != null && r.OponenteId == juizId;
                if (!recorreram && (r.JuizDoRecursoId ?? r.OponenteId) != juizId) continue;
                var veredito = recorreram ? Veredito.Condenado : r.Veredito;
                var pena = recorreram ? r.PenaAntesDoRecurso
                    : veredito == Veredito.Absolvido ? TribunalZureta.Pena.Absolvido
                    : veredito == Veredito.PenaSuprema ? TribunalZureta.Pena.Suprema : r.Pena;
                memoria = new MemoriaDoJuiz((memoria?.Vezes ?? 0) + 1, r.CasoId, veredito, pena);
            }
            return memoria;
        }
    }
}
