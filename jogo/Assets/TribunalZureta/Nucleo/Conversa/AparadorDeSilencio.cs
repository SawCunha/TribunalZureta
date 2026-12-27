using System;

namespace TribunalZureta
{
    /// <summary>Tira o silêncio das pontas de uma fala enquanto ela chega, para as pausas terem sempre o tamanho pedido.</summary>
    public sealed class AparadorDeSilencio
    {
        private const float Limite = 0.01f;

        private readonly int _folga;
        private float[] _guardado = new float[16384];
        private int _quantidade;
        private int _entregues;
        private bool _comecou;
        private bool _encerrado;
        private long _faladas;
        private int _pausaMaxima = int.MaxValue;
        private long _minimoFalado;

        /// <param name="folga">Amostras de silêncio mantidas em cada ponta, para não cortar o som.</param>
        public AparadorDeSilencio(int folga) => _folga = folga;

        /// <summary>Descarta o que vier depois de um silêncio longo, se a fala já durou o bastante para ter acabado.</summary>
        public void EncerrarNaPausa(int pausa, int minimoFalado)
        {
            _pausaMaxima = pausa;
            _minimoFalado = minimoFalado;
        }

        /// <summary>Áudio pronto após cada chamada: as primeiras <see cref="Prontas"/> amostras a partir de <see cref="Inicio"/>.</summary>
        public float[] Amostras => _guardado;
        public int Inicio { get; private set; }
        public int Prontas { get; private set; }

        public void Juntar(float[] amostras, int quantidade)
        {
            Descartar();
            if (_encerrado) return;
            if (_quantidade + quantidade > _guardado.Length)
                Array.Resize(ref _guardado, Math.Max(_guardado.Length * 2, _quantidade + quantidade));
            Array.Copy(amostras, 0, _guardado, _quantidade, quantidade);
            var novo = _quantidade;
            _quantidade += quantidade;

            if (_comecou && _faladas >= _minimoFalado)
            {
                // No início do que está guardado só há silêncio: tudo até o último som já foi entregue.
                var som = novo;
                while (som < _quantidade && Math.Abs(_guardado[som]) <= Limite) som++;
                if (som < _quantidade && som >= _pausaMaxima)
                {
                    _encerrado = true;
                    _entregues = _quantidade;
                    Prontas = Math.Min(_folga, som);
                    return;
                }
            }

            var ultimo = _quantidade - 1;
            while (ultimo >= novo && Math.Abs(_guardado[ultimo]) <= Limite) ultimo--;
            if (ultimo < novo)
            {
                // Só silêncio: antes da fala, guarda apenas a folga; no meio, espera para saber se a fala continua.
                if (!_comecou && _quantidade > _folga) _entregues = _quantidade - _folga;
                return;
            }

            if (!_comecou)
            {
                var primeiro = novo;
                while (Math.Abs(_guardado[primeiro]) <= Limite) primeiro++;
                Inicio = Math.Max(0, primeiro - _folga);
                _comecou = true;
            }
            _entregues = ultimo + 1;
            Prontas = _entregues - Inicio;
            _faladas += Prontas;
        }

        public void Terminar()
        {
            Descartar();
            Prontas = _comecou ? Math.Min(_quantidade, _folga) : 0;
            _entregues = _quantidade;
        }

        private void Descartar()
        {
            _quantidade -= _entregues;
            Array.Copy(_guardado, _entregues, _guardado, 0, _quantidade);
            _entregues = 0;
            Inicio = 0;
            Prontas = 0;
        }
    }
}
