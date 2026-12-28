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
        /// <summary>Contra quem o julgamento começou, mesmo que outro juiz tenha dado a última sentença.</summary>
        public string OponenteId { get; set; }

        /// <summary>O juiz sorteado para o recurso, ou null se não houve.</summary>
        public string JuizDoRecursoId { get; set; }
        public Veredito Veredito { get; set; }

        /// <summary>A pena exata da última sentença, para o juiz lembrar.</summary>
        public Pena? Pena { get; set; }

        /// <summary>A que o primeiro juiz deu, ou null se não houve recurso.</summary>
        public Pena? PenaAntesDoRecurso { get; set; }
        public int ProvasFalsasDerrubadas { get; set; }
        public int SubornosAceitos { get; set; }
        public int SubornosRecusados { get; set; }

        // ---- Daqui para baixo, só para as conquistas. Vale o julgamento inteiro, com o recurso ----

        public int ContradicoesApontadas { get; set; }
        public bool ContouSegredo { get; set; }

        /// <summary>Nem ofensa, nem palavra proibida, nem consulta ao regulamento, mesmo que o juiz só tenha avisado. Regra inventada não conta: não é do regulamento.</summary>
        public bool SemOfensa { get; set; }

        /// <summary>O juiz que deu a última sentença estava no último aviso, sem ter encerrado a sessão.</summary>
        public bool PorUmFio { get; set; }
        public bool UsouRegraInventada { get; set; }

        /// <summary>Algum dos juízes encerrou por falta de paciência.</summary>
        public bool SessaoEncerrada { get; set; }

        /// <summary>Quantos juízes formalistas travaram com um artigo contraditório.</summary>
        public int Panes { get; set; }
    }
}
