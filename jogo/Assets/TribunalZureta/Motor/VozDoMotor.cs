using System;
using System.Threading;
using System.Threading.Tasks;

namespace TribunalZureta
{
    /// <summary>A voz que o motor tiver na hora de cada frase. Deixa um só <see cref="Locutor"/> servir à partida inteira, com a voz entrando e saindo.</summary>
    public sealed class VozDoMotor : ISinteseDeVoz
    {
        private readonly Func<ISinteseDeVoz> _agora;

        /// <param name="agora">Null enquanto a voz não carrega.</param>
        public VozDoMotor(Func<ISinteseDeVoz> agora) => _agora = agora ?? throw new ArgumentNullException(nameof(agora));

        public int TaxaDeAmostragem => ServidorVoz.Taxa;

        public Task SintetizarAsync(string texto, Voz voz, Func<float[], int, Task> aoReceber, CancellationToken cancelar)
        {
            var sintese = _agora();
            return sintese == null ? Task.FromException(new FalhaDeMotorException("A voz está desligada.")) : sintese.SintetizarAsync(texto, voz, aoReceber, cancelar);
        }
    }
}
