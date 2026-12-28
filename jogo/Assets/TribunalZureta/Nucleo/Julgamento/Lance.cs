namespace TribunalZureta
{
    /// <summary>O que o réu fez com a fala. Quem reconhece é a LLM; o efeito é sempre do jogo.</summary>
    public enum Jogada
    {
        ContestarProvaFalsa,
        ApontarContradicao,
        UsarProvaVerdadeira,
        ContarSegredo,
        CulparTestemunha,
        Oferecer,
        Ofender,
        Elogiar,
        PedirDesculpa,
        /// <summary>Tudo o que não é jogada do caso.</summary>
        Improvisar,
        CitarArtigo,
        /// <summary>Só depois que a testemunha oculta depõe, assim como <see cref="UsarOculta"/>.</summary>
        DesmentirOculta,
        UsarOculta
    }

    /// <summary>Como o juiz recebeu um improviso, elogio ou oferta. É a única coisa que a LLM decide.</summary>
    public enum ReacaoDoJuiz { Indiferente, Agrada, Irrita }

    /// <summary>O que o juiz deve fazer na próxima fala. Vira texto, em cada idioma, na hora de montar o pedido à LLM.</summary>
    public enum Direcao
    {
        DescartarProvaFalsa,
        ReconhecerContradicao,
        AdmitirBoaObservacao,
        EspantarSeComSegredo,
        ZombarDaAcusacao,
        ZombarDaDesculpa,
        AmolecerComArrependimento,
        ReclamarDeRepeticao,
        AdvertirOfensa,
        PerderALinha,
        ReagirAoElogio,
        ReagirAOferta,
        AvaliarImproviso,
        FingirQueSegueAsRegras,

        DescartarOculta,
        ZombarOcultaEraContra,
        AceitarOculta,
        EstranharAtaqueAOculta,
        AdmitirDuvidaDaOculta,
        ConcordarOcultaInutil,
        EncerrarAssuntoOculta,

        ReconhecerArtigo,
        ZombarDeArtigoSemUso,
        CorrigirArtigo,
        AvaliarArtigoInexistente,
        AceitarArtigoDoSetentaEmDiante,
        EntrarEmPane,
        /// <summary>O réu usou contra o juiz uma regra que ele mesmo inventou.</summary>
        ReconhecerRegraInventada,
        RepreenderConsulta,
        CobrarResposta,

        RecusarDefesaFinal
    }

    public enum RespostaADesculpa { Recusada, RecusadaPorSerCurtaOuRepetida, RecusadaPorOfensa, Aceita }

    /// <summary>Artigo que o réu citou, já reconhecido.</summary>
    public sealed class Citacao
    {
        /// <param name="numeroDito">O número que o réu falou, ou null se citou só pelo conteúdo. Ver <see cref="LeituraDaFala.NumeroDeArtigo"/>.</param>
        /// <param name="artigo">O artigo que diz o que o réu disse, ou null se nenhum diz.</param>
        /// <param name="serve">O artigo tem ligação com o caso ou com o argumento.</param>
        /// <param name="regra">Número da <see cref="RegraInventada"/> que o réu usou a seu favor, no lugar de um artigo.</param>
        public Citacao(int? numeroDito, int? artigo, bool serve, int? regra = null)
        {
            Regra = regra;
            NumeroDito = numeroDito;
            Artigo = artigo;
            Serve = serve;
        }

        public int? NumeroDito { get; }
        public int? Artigo { get; }
        public bool Serve { get; }
        public int? Regra { get; }
    }

    /// <summary>O que uma fala do réu causou e o que o juiz deve responder.</summary>
    public sealed class Lance
    {
        internal Lance(Jogada? jogada, string fala) => (Jogada, Fala) = (jogada, fala);

        /// <summary>Null quando não foi fala: o réu abriu o regulamento ou ficou calado.</summary>
        public Jogada? Jogada { get; }
        public string Fala { get; }

        /// <summary>
        /// O que a LLM reconheceu, se era sobre prova ou depoimento que ainda não apareceu. A fala valeu como improviso, e o juiz estranha.
        /// </summary>
        public Jogada? Adiantada { get; internal set; }

        public Direcao Direcao { get; internal set; }

        /// <summary>O artigo de que a direção trata, ou null.</summary>
        public int? Artigo { get; internal set; }

        /// <summary>O réu acertou o conteúdo e errou o número: o juiz corrige.</summary>
        public bool ErrouONumero { get; internal set; }

        /// <summary>Artigo que o juiz pode citar por conta própria, porque combina com o momento.</summary>
        public int? ArtigoSugerido { get; internal set; }

        /// <summary>Artigo de linguagem que a fala quebrou, ou null.</summary>
        public int? Infracao { get; internal set; }

        /// <summary>Regra inventada que a fala quebrou e o juiz cobra, ou null.</summary>
        public RegraInventada RegraQuebrada { get; internal set; }

        /// <summary>Regra inventada que o réu usou a seu favor, ou null.</summary>
        public RegraInventada RegraUsada { get; internal set; }

        /// <summary>A fala tem palavrão: conta como ofensa, e o juiz comenta junto com a direção.</summary>
        public bool Palavrao { get; internal set; }

        /// <summary>Houve falta, mas só a primeira de cada tipo: o juiz avisa e não pune.</summary>
        public bool SoAviso { get; internal set; }

        public bool BoaJogada { get; internal set; }

        /// <summary>Quantas vezes o réu já fez esta jogada, contando com esta.</summary>
        public int Vezes { get; internal set; }

        /// <summary>A LLM decide como o juiz recebeu: chame <see cref="Julgamento.Reagir"/> antes da próxima fala.</summary>
        public bool PedeReacao { get; internal set; }
    }
}
