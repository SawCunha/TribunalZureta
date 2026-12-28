using System;
using System.Threading;
using System.Threading.Tasks;

namespace TribunalZureta
{
    /// <summary>Fica entre o microfone e o ouvido da IA: mede o som e guarda os primeiros segundos, só na memória. Sem ouvido, funciona igual, sem texto.</summary>
    public sealed class EscutaDeTeste : IEscuta
    {
        public const int Taxa = 16000;

        private readonly IEscuta _ouvido;
        private readonly float[] _gravado;

        /// <param name="ouvido">Null se a IA não está pronta. Passa a ser desta escuta, que o fecha.</param>
        public EscutaDeTeste(IEscuta ouvido, float segundos)
        {
            _ouvido = ouvido;
            _gravado = new float[(int)(segundos * Taxa)];
        }

        public MedidorDeEntrada Medidor { get; } = new MedidorDeEntrada();
        public int Gravadas { get; private set; }
        public bool Cheia => Gravadas == _gravado.Length;
        public bool ComOuvido => _ouvido != null;

        public string Parcial => _ouvido?.Parcial ?? "";
        public bool Falou => _ouvido != null && _ouvido.Falou;
        public bool FimDaFala => _ouvido != null && _ouvido.FimDaFala;

        public void Receber(float[] amostras)
        {
            var cabem = Math.Min(amostras.Length, _gravado.Length - Gravadas);
            if (cabem == 0) return;
            Array.Copy(amostras, 0, _gravado, Gravadas, cabem);
            Gravadas += cabem;
            Medidor.Receber(amostras, cabem);
            _ouvido?.Receber(amostras);
        }

        public float[] Copiar()
        {
            var copia = new float[Gravadas];
            Array.Copy(_gravado, copia, Gravadas);
            return copia;
        }

        public Task<string> TerminarAsync(CancellationToken cancelar) => _ouvido == null ? Task.FromResult("") : _ouvido.TerminarAsync(cancelar);

        public void Dispose()
        {
            Array.Clear(_gravado, 0, _gravado.Length);
            Gravadas = 0;
            _ouvido?.Dispose();
        }
    }
}
