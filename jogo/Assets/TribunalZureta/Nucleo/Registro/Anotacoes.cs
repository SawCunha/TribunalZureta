using System.Collections.Generic;

namespace TribunalZureta
{
    /// <summary>Uma vez em que a partida foi jogada. Quem sai e continua outro dia tem mais de uma.</summary>
    public sealed class SessaoJogada
    {
        /// <summary>UTC em ISO 8601.</summary>
        public string Inicio { get; set; }

        /// <summary>Do primeiro texto lido até a última gravação do registro, com as pausas do jogador.</summary>
        public double Segundos { get; set; }
    }

    /// <summary>Como o réu respondeu.</summary>
    public sealed class VezDoReu
    {
        /// <summary>O <see cref="Julgamento.Acoes"/> de quando ele respondeu.</summary>
        public int Acao { get; set; }

        /// <summary>De quando a vez abriu até a fala ficar pronta. Inclui ler papéis e, na voz, falar e transcrever.</summary>
        public double Segundos { get; set; }
        public FormaDeResposta Por { get; set; }

        /// <summary>Só serve à defesa recusada, a única fala que o diário não guarda.</summary>
        public string Texto { get; set; }
    }

    /// <summary>Uma fala que a IA fez pelo juiz. Os bordões e o que o narrador lê são textos prontos e ficam de fora.</summary>
    public sealed class FalaDoJuiz
    {
        /// <summary>O <see cref="Julgamento.Acoes"/> de antes de ele falar.</summary>
        public int Acao { get; set; }

        /// <summary>Ele responde à ação deste número. Falso quando fala antes dela, como ao abrir a sessão ou comentar uma prova.</summary>
        public bool Responde { get; set; }
        public string Texto { get; set; }

        /// <summary>Até a primeira frase, com tudo o que a IA pensou antes. Null se ele não disse nada.</summary>
        public double? AteComecar { get; set; }

        /// <summary>Até terminar de falar ou, sem voz, até dar tempo de ler.</summary>
        public double Segundos { get; set; }

        /// <summary>A IA falhou, e o texto pode estar pela metade.</summary>
        public bool Falhou { get; set; }
    }

    /// <summary>O que as regras não sabem e só a cena pode contar ao <see cref="RegistroDaPartida"/>.</summary>
    public sealed class Anotacoes
    {
        public string VersaoDoJogo { get; set; }

        /// <summary>Código do idioma em que a IA julga, como "pt-BR".</summary>
        public string Idioma { get; set; }
        public string NomeDoCaso { get; set; }

        /// <summary>Id do juiz → nome.</summary>
        public IReadOnlyDictionary<string, string> Nomes { get; set; }

        /// <summary>Partidas deste caso que o jogador já tinha terminado, e se já o tinha vencido.</summary>
        public int PartidasAntes { get; set; }
        public bool JaVencido { get; set; }

        public List<SessaoJogada> Sessoes { get; set; } = new List<SessaoJogada>();
        public List<VezDoReu> Reu { get; set; } = new List<VezDoReu>();
        public List<FalaDoJuiz> Juiz { get; set; } = new List<FalaDoJuiz>();
    }
}
