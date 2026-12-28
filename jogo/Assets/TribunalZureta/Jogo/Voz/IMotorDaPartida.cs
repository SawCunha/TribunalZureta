using System.Threading;
using System.Threading.Tasks;

namespace TribunalZureta
{
    /// <summary>O que o julgamento usa da IA. Os testes põem outro no lugar, para não abrir os modelos.</summary>
    public interface IMotorDaPartida
    {
        /// <param name="comOuvido">Falso para quem joga por texto.</param>
        Task LigarAsync(Idioma idioma, bool comOuvido, CancellationToken cancelar);
        /// <summary>Carrega ou solta só o ouvido, com a partida em andamento. Se não der, <see cref="Ouvido"/> continua null.</summary>
        Task PedirOuvidoAsync(bool ligado, CancellationToken cancelar);
        ILinguagem Llm { get; }
        /// <summary>Null se não há voz: joga-se lendo.</summary>
        Locutor Locutor { get; }
        /// <summary>Null se ninguém pediu ou se ele falhou.</summary>
        IReconhecimentoDeVoz Ouvido { get; }
        /// <summary>Volume do que está tocando, de 0 a 1.</summary>
        float Nivel { get; }
        /// <summary>Para a voz já, quando a cena fecha.</summary>
        void Calar();
        /// <summary>Para a voz onde ela está e, depois, continua dali. Sem voz, não há o que parar.</summary>
        void Pausar(bool pausada) { }
    }
}
