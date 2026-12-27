using System;

namespace TribunalZureta
{
    /// <summary>De que lado a testemunha está, em relação ao jogador e não ao réu: vale nos dois papéis.</summary>
    public enum LadoDaTestemunha { Favor, Neutro, Contra }

    public static class Testemunha
    {
        /// <summary>Um lado novo por julgamento, com a mesma chance para os três. O jogador não é avisado de qual saiu.</summary>
        public static LadoDaTestemunha Sortear(Random sorteio) => (LadoDaTestemunha)sorteio.Next(3);
    }
}
