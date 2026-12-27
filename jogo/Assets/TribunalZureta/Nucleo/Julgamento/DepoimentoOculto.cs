using System;
using System.Collections.Generic;
using System.Linq;

namespace TribunalZureta
{
    /// <summary>Um dos 9 depoimentos ocultos de cada caso: 3 testemunhas, cada uma nos 3 lados. O texto fica em docs/casos/.</summary>
    public sealed class DepoimentoOculto
    {
        public static readonly IReadOnlyList<DepoimentoOculto> Todos =
            (from numero in Enumerable.Range(1, 3)
             from lado in (LadoDaTestemunha[])Enum.GetValues(typeof(LadoDaTestemunha))
             select new DepoimentoOculto(numero, lado)).ToList();

        private DepoimentoOculto(int testemunha, LadoDaTestemunha lado) => (Testemunha, Lado) = (testemunha, lado);

        /// <summary>De 1 a 3.</summary>
        public int Testemunha { get; }
        public LadoDaTestemunha Lado { get; }

        /// <summary>"Contra 1", como no título do depoimento em docs/casos/. Vai para o save: não mude.</summary>
        public string Id => $"{Lado} {Testemunha}";
    }
}
