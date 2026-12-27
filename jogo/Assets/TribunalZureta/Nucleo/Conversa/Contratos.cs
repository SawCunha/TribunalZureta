using System;
using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;

namespace TribunalZureta
{
    public enum Idioma { Portugues, Ingles, Espanhol }

    public static class Idiomas
    {
        /// <summary>Do código usado nas opções do jogo ("pt-BR", "en", "es").</summary>
        public static Idioma DoCodigo(string codigo) =>
            codigo.StartsWith("pt", StringComparison.OrdinalIgnoreCase) ? Idioma.Portugues
            : codigo.StartsWith("es", StringComparison.OrdinalIgnoreCase) ? Idioma.Espanhol
            : Idioma.Ingles;
    }

    public enum Autor { Sistema, Jogador, Ia }

    public sealed class Mensagem
    {
        public Mensagem(Autor autor, string texto)
        {
            Autor = autor;
            Texto = texto ?? throw new ArgumentNullException(nameof(texto));
        }

        public Autor Autor { get; }
        public string Texto { get; }
    }

    public sealed class OpcoesDeGeracao
    {
        public float Temperatura { get; set; } = 0.6f;
        public float TopP { get; set; } = 0.9f;
        public int MaxTokens { get; set; } = 90;
        /// <summary>Null sorteia. Fixe nos testes para repetir a mesma resposta.</summary>
        public int? Semente { get; set; }
        /// <summary>Gramática GBNF: a resposta só pode ter o formato descrito nela.</summary>
        public string Gramatica { get; set; }
        /// <summary>Pergunta avulsa, fora da conversa: usa outra memória, para não apagar a da conversa.</summary>
        public bool Avulsa { get; set; }
    }

    /// <summary>Modelo de linguagem (LLM).</summary>
    public interface ILinguagem
    {
        /// <param name="aoReceber">Recebe cada pedaço de texto; devolver false encerra a geração.</param>
        Task GerarAsync(IReadOnlyList<Mensagem> mensagens, OpcoesDeGeracao opcoes, Func<string, bool> aoReceber, CancellationToken cancelar);
    }

    /// <summary>Quem fala e com que tom.</summary>
    public sealed class Voz
    {
        /// <param name="arquivo">Caminho do arquivo ".embedding.npy" com o timbre.</param>
        /// <param name="tom">Controles do ZONOS3, como "emotions.angry"; null é o tom neutro.</param>
        /// <param name="disfarcada">Esconde de quem é a voz; ver <see cref="DisfarceDeVoz"/>. É a voz das testemunhas.</param>
        /// <param name="alturaFixa">Altura da voz em Hz. Prende altura, volume e ritmo, ao custo de a frase começar depois: só para textos prontos.</param>
        /// <param name="aoVivo">Para a conversa: aproveita o volume e o ritmo presos, mas fala enquanto gera e não refaz a frase que fugiu da altura.</param>
        public Voz(string arquivo, Idioma idioma, IReadOnlyDictionary<string, float> tom = null, int semente = 7, bool disfarcada = false, float? alturaFixa = null, bool aoVivo = false)
        {
            Arquivo = arquivo ?? throw new ArgumentNullException(nameof(arquivo));
            Idioma = idioma;
            Tom = tom;
            Semente = semente;
            Disfarcada = disfarcada;
            AlturaFixa = alturaFixa;
            AoVivo = aoVivo;
        }

        public string Arquivo { get; }
        public Idioma Idioma { get; }
        public IReadOnlyDictionary<string, float> Tom { get; }
        public int Semente { get; }
        public bool Disfarcada { get; }
        public float? AlturaFixa { get; }
        public bool AoVivo { get; }

        /// <summary>O mesmo personagem em outro tom: bravo, sob pressão, irônico...</summary>
        public Voz Com(IReadOnlyDictionary<string, float> tom) => new Voz(Arquivo, Idioma, tom, Semente, Disfarcada, AlturaFixa, AoVivo);

        /// <summary>Outra tomada da mesma voz.</summary>
        internal Voz ComSemente(int semente) => new Voz(Arquivo, Idioma, Tom, semente, Disfarcada, AlturaFixa, AoVivo);
    }

    /// <summary>Texto para fala (TTS). Entrega áudio mono em <see cref="TaxaDeAmostragem"/>.</summary>
    public interface ISinteseDeVoz
    {
        int TaxaDeAmostragem { get; }

        /// <param name="aoReceber">Recebe o vetor e quantas amostras valem. O vetor é reutilizado: copie o que for guardar.</param>
        Task SintetizarAsync(string texto, Voz voz, Func<float[], int, Task> aoReceber, CancellationToken cancelar);
    }

    /// <summary>Destino do áudio. Quem toca é o jogo; nos testes, um arquivo ou nada.</summary>
    public interface ISaidaDeAudio
    {
        /// <summary>Espera quando a fila está cheia, para a voz não correr muito à frente do que se ouve.</summary>
        Task EscreverAsync(float[] amostras, int inicio, int quantidade, CancellationToken cancelar);

        /// <summary>Chama a ação quando a reprodução chegar ao ponto atual da fila.</summary>
        void Marcar(Action acao);

        /// <summary>Espera tocar tudo e chamar todas as marcas.</summary>
        Task EsperarFimAsync(CancellationToken cancelar);

        /// <summary>Cala agora: descarta o áudio e as marcas que faltavam.</summary>
        void Limpar();
    }

    /// <summary>Fala para texto (STT).</summary>
    public interface IReconhecimentoDeVoz
    {
        /// <summary>Começa a ouvir. Só há uma escuta por vez.</summary>
        IEscuta Escutar(Idioma idioma);
    }

    public interface IEscuta : IDisposable
    {
        /// <summary>Entrega áudio mono do microfone, em 16 kHz. Não bloqueia.</summary>
        void Receber(float[] amostras);

        /// <summary>O que já foi entendido, para mostrar enquanto o jogador fala.</summary>
        string Parcial { get; }

        bool Falou { get; }

        /// <summary>O jogador falou e já está em silêncio.</summary>
        bool FimDaFala { get; }

        /// <summary>Encerra e devolve o texto final, vazio se ninguém falou.</summary>
        Task<string> TerminarAsync(CancellationToken cancelar);
    }

    /// <summary>LLM, voz ou ouvido falhou. A mensagem é técnica: vai para o log, não para a tela.</summary>
    public sealed class FalhaDeMotorException : Exception
    {
        public FalhaDeMotorException(string mensagem, Exception causa = null) : base(mensagem, causa) { }
    }
}
