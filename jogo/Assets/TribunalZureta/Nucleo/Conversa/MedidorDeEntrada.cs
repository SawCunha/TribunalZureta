using System;
using System.Collections.Generic;

namespace TribunalZureta
{
    public enum VolumeDeEntrada { Nulo, Baixo, Bom, Estourando }

    /// <summary>Diz se o microfone está bom pelo som que chega dele, em 16 kHz. Não sabe se é voz.</summary>
    public sealed class MedidorDeEntrada
    {
        // Ainda sem conferir com microfone de verdade. Volume médio de 30 ms, em que 1 é o máximo do aparelho.
        public const float Silencio = 0.003f; // -50 dB: chiado de um microfone parado
        public const float Fraco = 0.02f;     // -34 dB
        public const float Teto = 0.985f;     // daqui para cima, a onda chega cortada
        private const int AmostrasNoTeto = 160; // 10 ms ao todo: um estalo só não conta

        private const int Janela = 480; // 30 ms
        private const int JanelasDeFala = 10; // 300 ms: uma batida na mesa não passa por voz
        private const float PisoDaBarra = -60f; // dB

        private readonly List<float> _janelas = new List<float>();
        private float _energia;
        private int _naJanela, _noTeto;

        /// <summary>Volume médio dos últimos 30 ms completos.</summary>
        public float Nivel { get; private set; }

        /// <summary>A maior amostra até agora.</summary>
        public float Pico { get; private set; }

        /// <summary>Quanto da barra encher, de 0 a 1. Em decibéis, como o ouvido percebe: sem isso, a fala normal mal a moveria.</summary>
        public float Barra => Nivel <= 0f ? 0f : Math.Min(1f, Math.Max(0f, 1f - 20f * (float)Math.Log10(Nivel) / PisoDaBarra));

        public VolumeDeEntrada Volume
        {
            get
            {
                if (_janelas.Count == 0) return VolumeDeEntrada.Nulo;
                var ordenadas = new List<float>(_janelas);
                ordenadas.Sort();
                var fala = ordenadas[Math.Max(0, ordenadas.Count - JanelasDeFala)];
                return fala < Silencio ? VolumeDeEntrada.Nulo
                    : _noTeto >= AmostrasNoTeto ? VolumeDeEntrada.Estourando
                    : fala < Fraco ? VolumeDeEntrada.Baixo
                    : VolumeDeEntrada.Bom;
            }
        }

        public void Receber(float[] amostras, int quantidade)
        {
            for (var i = 0; i < quantidade; i++)
            {
                var forca = Math.Abs(amostras[i]);
                if (forca > Pico) Pico = forca;
                if (forca >= Teto) _noTeto++;
                _energia += forca * forca;
                if (++_naJanela < Janela) continue;
                Nivel = (float)Math.Sqrt(_energia / Janela);
                _janelas.Add(Nivel);
                _energia = 0f;
                _naJanela = 0;
            }
        }
    }
}
