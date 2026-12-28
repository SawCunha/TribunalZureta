using System;

namespace TribunalZureta
{
    public enum TamanhoDaBoca { Fechada, Meia, Aberta }

    /// <summary>Transforma o volume da voz no tamanho da boca. Compara com o ponto alto recente, para quem fala baixo também abrir.</summary>
    public sealed class AberturaDaBoca
    {
        /// <summary>Abaixo disto é silêncio.</summary>
        public const float Silencio = 0.015f;

        private const float ParteMeia = 0.22f, ParteAberta = 0.55f;  // do ponto alto
        private const float MenorPontoAlto = 0.05f, MeiaVida = 1.2f; // s até o ponto alto cair pela metade
        private const float TempoMinimo = 0.07f;                     // s em cada tamanho: mais rápido, a boca treme
        private const float Passo = 0.09f;                           // s de cada tamanho quando não há voz

        private float _alto = MenorPontoAlto, _faz = TempoMinimo;

        public TamanhoDaBoca Tamanho { get; private set; }

        /// <param name="nivel">De 0 a 1.</param>
        public TamanhoDaBoca Ouvir(float nivel, float segundos)
        {
            _alto = Math.Max(nivel, Math.Max(MenorPontoAlto, _alto * (float)Math.Pow(0.5, segundos / MeiaVida)));
            return Mudar(nivel <= Silencio || nivel < ParteMeia * _alto ? TamanhoDaBoca.Fechada
                : nivel < ParteAberta * _alto ? TamanhoDaBoca.Meia : TamanhoDaBoca.Aberta, segundos);
        }

        /// <summary>Sem voz para ouvir, a boca abre e fecha no tempo, passando pelo meio.</summary>
        public static TamanhoDaBoca NoTempo(float relogio)
        {
            switch ((int)(relogio / Passo) % 4)
            {
                case 0: return TamanhoDaBoca.Fechada;
                case 2: return TamanhoDaBoca.Aberta;
                default: return TamanhoDaBoca.Meia;
            }
        }

        /// <summary>Quem para de falar fecha a boca na hora.</summary>
        public TamanhoDaBoca Calar()
        {
            _faz = TempoMinimo;
            return Tamanho = TamanhoDaBoca.Fechada;
        }

        private TamanhoDaBoca Mudar(TamanhoDaBoca tamanho, float segundos)
        {
            _faz += segundos;
            if (tamanho == Tamanho || _faz < TempoMinimo) return Tamanho;
            _faz = 0f;
            return Tamanho = tamanho;
        }
    }
}
