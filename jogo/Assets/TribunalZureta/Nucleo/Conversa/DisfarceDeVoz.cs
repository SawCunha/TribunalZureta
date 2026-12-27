using System;

namespace TribunalZureta
{
    /// <summary>
    /// Engrossa a voz como nas entrevistas de testemunha protegida: muda a altura e o timbre, sem mudar a duração.
    /// Funciona aos pedaços, durante a fala. Use um por frase.
    /// </summary>
    public sealed class DisfarceDeVoz
    {
        private const float Altura = 0.72f; // 1 é a voz original; menos que 0,65 já atrapalha entender
        private const float Janela = 0.06f;

        private readonly float[] _memoria;
        private readonly int _janela;
        private int _escrita;
        private double _atraso;

        public DisfarceDeVoz(int taxaDeAmostragem)
        {
            _janela = (int)Math.Round(taxaDeAmostragem * Janela);
            _memoria = new float[_janela + 2];
        }

        /// <summary>Amostras que faltam sair depois do último pedaço: termine com um silêncio deste tamanho.</summary>
        public int Sobra => _janela / 2;

        /// <summary>Troca o áudio no próprio vetor.</summary>
        public void Aplicar(float[] amostras, int quantidade)
        {
            for (var i = 0; i < quantidade; i++)
            {
                _memoria[_escrita] = amostras[i];
                // Duas leituras atrasadas em meia janela uma da outra: enquanto uma volta ao começo, só a outra se ouve.
                var outro = _atraso + _janela / 2.0;
                if (outro >= _janela) outro -= _janela;
                var peso = Math.Sin(Math.PI * _atraso / _janela);
                peso *= peso;
                amostras[i] = (float)(Ler(_atraso) * peso + Ler(outro) * (1 - peso));

                _atraso += 1 - Altura;
                if (_atraso >= _janela) _atraso -= _janela;
                if (++_escrita == _memoria.Length) _escrita = 0;
            }
        }

        private double Ler(double atraso)
        {
            var inteiro = (int)atraso;
            var perto = _escrita - inteiro;
            if (perto < 0) perto += _memoria.Length;
            var longe = perto == 0 ? _memoria.Length - 1 : perto - 1;
            return _memoria[perto] + (_memoria[longe] - _memoria[perto]) * (atraso - inteiro);
        }
    }
}
