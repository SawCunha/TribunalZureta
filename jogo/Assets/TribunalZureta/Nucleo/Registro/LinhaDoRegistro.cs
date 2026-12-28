namespace TribunalZureta
{
    /// <summary>Os nomes vão para o arquivo e são lidos por scripts: não mude.</summary>
    public enum TipoDeLinha
    {
        /// <summary>O que o jogo mostrou: prova, assunto ou testemunha.</summary>
        Evento,
        /// <summary>O juiz falou por conta própria.</summary>
        Juiz,
        Fala,
        Consulta,
        Silencio,
        RegraInventada,
        /// <summary>O que o réu disse depois que o juiz encerrou a sessão. Não conta.</summary>
        DefesaRecusada,
        Sentenca,
        AceitouAPena,
        Recorreu,
        SentencaDoRecurso,
        /// <summary>Uma tentativa na Pena Suprema.</summary>
        Desculpa
    }

    /// <summary>O placar do julgamento num instante.</summary>
    public sealed class Medidas
    {
        public int Provas { get; set; }
        public int Humor { get; set; }
        public int Nivel { get; set; }
        public int Paciencia { get; set; }
        public int Irritacao { get; set; }
        public double Total { get; set; }

        internal static Medidas De(Julgamento j) => new Medidas
        {
            Provas = j.Provas, Humor = j.Humor, Nivel = j.Nivel, Paciencia = j.Paciencia, Irritacao = j.Irritacao, Total = j.Total
        };
    }

    /// <summary>Um acontecimento da partida. Só os campos que servem ao <see cref="Tipo"/> vêm preenchidos.</summary>
    public sealed class LinhaDoRegistro
    {
        public TipoDeLinha Tipo { get; set; }

        /// <summary>Número da ação no diário. Null em <see cref="TipoDeLinha.Evento"/> e nas sentenças, que são consequência de outra linha.</summary>
        public int? Acao { get; set; }
        public Fase? Fase { get; set; }

        /// <summary>Fala do réu nesta fase, a partir de 1, e quantas a fase tem.</summary>
        public int? NaFase { get; set; }
        public int? DaFase { get; set; }

        /// <summary>Fala do réu contando a partida toda, a partir de 1.</summary>
        public int? Fala { get; set; }

        // ---- Evento ----

        public TipoDeEvento? Evento { get; set; }
        public int? NumeroDoEvento { get; set; }

        /// <summary>Só nas provas. O jogador não é avisado.</summary>
        public bool? ProvaFalsa { get; set; }

        // ---- O que o réu disse ----

        /// <summary>A fala do réu, a prova ou o assunto do evento, ou a regra que o juiz inventou.</summary>
        public string Texto { get; set; }
        public double? Segundos { get; set; }
        public FormaDeResposta? Por { get; set; }
        public int? Letras { get; set; }
        public Jogada? Jogada { get; set; }

        /// <summary>Quantas vezes o réu já fez esta jogada, contando com esta. Em consulta e silêncio, quantas já houve.</summary>
        public int? Vezes { get; set; }

        /// <summary>O que a LLM reconheceu, se o assunto ainda não tinha aparecido. Aí a fala vale como improviso, que fica em <see cref="Jogada"/>.</summary>
        public Jogada? Adiantada { get; set; }

        /// <summary>O assunto da jogada já tinha aparecido na partida. Null quando não depende de nada aparecer.</summary>
        public bool? JaApareceu { get; set; }
        public ReacaoDoJuiz? Reacao { get; set; }
        public Direcao? Direcao { get; set; }
        public bool? BoaJogada { get; set; }
        public int? Artigo { get; set; }

        /// <summary>Artigo de linguagem que a fala quebrou.</summary>
        public int? Infracao { get; set; }
        public bool? Palavrao { get; set; }

        /// <summary>Houve falta, mas o juiz só avisou.</summary>
        public bool? SoAviso { get; set; }
        public string RegraQuebrada { get; set; }
        public string RegraUsada { get; set; }
        public RespostaADesculpa? Desculpa { get; set; }

        /// <summary>A paciência acabou aqui, e o juiz cortou o que faltava.</summary>
        public bool? JuizEncerrou { get; set; }

        // ---- Sentença e recurso ----

        public Pena? Pena { get; set; }
        public Recurso? Recurso { get; set; }
        public string JuizId { get; set; }

        /// <summary>Provas novas mais o humor do novo juiz: é o que decide o recurso.</summary>
        public int? Ganho { get; set; }

        public Medidas Antes { get; set; }
        public Medidas Depois { get; set; }

        public FalaDoJuiz Juiz { get; set; }
    }
}
