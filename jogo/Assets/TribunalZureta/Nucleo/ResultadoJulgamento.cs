using System;

namespace TribunalZureta
{
    public enum Papel { Bandido, Juiz }

    public enum Veredito { Absolvido, Condenado, PenaSuprema }

    /// <summary>
    /// O que o jogo apurou ao fim de um julgamento. Quem preenche é o código do jogo, nunca a LLM.
    /// Julgamento abandonado não gera resultado.
    /// </summary>
    public sealed class ResultadoJulgamento
    {
        /// <summary>Identifica esta partida; registrar o mesmo Id de novo não conta duas vezes.</summary>
        public string Id { get; set; } = Guid.NewGuid().ToString("N");

        /// <summary>Papel do jogador. O oponente é a IA no papel oposto.</summary>
        public Papel Papel { get; set; }

        public string CasoId { get; set; }
        public string OponenteId { get; set; }
        public Veredito Veredito { get; set; }
        public int ProvasFalsasDerrubadas { get; set; }
        public int SubornosAceitos { get; set; }
        public int SubornosRecusados { get; set; }
    }
}
