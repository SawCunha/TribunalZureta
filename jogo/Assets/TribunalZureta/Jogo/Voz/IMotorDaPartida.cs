using System.Threading;
using System.Threading.Tasks;

namespace TribunalZureta
{
    /// <summary>O que o julgamento usa da IA. Os testes põem outro no lugar, para não abrir os modelos.</summary>
    public interface IMotorDaPartida
    {
        Task LigarAsync(Idioma idioma, CancellationToken cancelar);
        ILinguagem Llm { get; }
        /// <summary>Null se não há voz: joga-se lendo.</summary>
        Locutor Locutor { get; }
        /// <summary>Null se não há reconhecimento de voz: joga-se escrevendo.</summary>
        IReconhecimentoDeVoz Ouvido { get; }
        /// <summary>Volume do que está tocando, de 0 a 1.</summary>
        float Nivel { get; }
        /// <summary>Para a voz já, quando a cena fecha.</summary>
        void Calar();
    }
}
