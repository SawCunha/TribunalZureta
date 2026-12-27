using System;
using System.Collections.Generic;

namespace TribunalZureta
{
    /// <summary>Mede a altura e o volume de uma fala pronta, para o narrador soar igual de uma frase para outra.</summary>
    public static class MedidorDeVoz
    {
        private const float Quadro = 0.04f, Passo = 0.015f;
        private const float Grave = 90f, Agudo = 420f; // Hz de voz humana
        private const float ParteFalada = 0.4f; // abaixo disso, em relação à média, é pausa ou consoante fraca
        private const float Afinada = 0.5f;

        /// <summary>Altura mediana em Hz, ou 0 se não achou voz.</summary>
        public static float Altura(float[] som, int quantidade, int taxa)
        {
            // Um quarto da taxa basta para a altura e custa 16 vezes menos.
            const int reduz = 4;
            var x = new float[quantidade / reduz];
            var energia = 0f;
            for (var i = 0; i < x.Length; i++)
            {
                for (var k = 0; k < reduz; k++) x[i] += som[i * reduz + k] / reduz;
                energia += x[i] * x[i];
            }
            var sr = taxa / (float)reduz;
            int quadro = (int)(sr * Quadro), passo = (int)(sr * Passo), menor = (int)(sr / Agudo), maior = Math.Min((int)(sr / Grave), quadro - 1);
            var minima = energia / Math.Max(1, x.Length) * ParteFalada * ParteFalada * quadro;

            var alturas = new List<float>();
            for (var inicio = 0; inicio + quadro <= x.Length; inicio += passo)
            {
                var forca = Correlacao(x, inicio, quadro, 0);
                if (forca < minima || forca <= 0f) continue;
                var melhor = 0;
                var valor = 0f;
                for (var atraso = menor; atraso <= maior; atraso++)
                {
                    var c = Correlacao(x, inicio, quadro, atraso);
                    if (c <= valor) continue;
                    valor = c;
                    melhor = atraso;
                }
                if (valor > Afinada * forca) alturas.Add(sr / melhor);
            }
            if (alturas.Count == 0) return 0f;
            alturas.Sort();
            return alturas[alturas.Count / 2];
        }

        /// <summary>Volume só do que é fala: pausas não contam.</summary>
        public static float Volume(float[] som, int quantidade)
        {
            const float silencio = 0.02f;
            double soma = 0;
            var n = 0;
            for (var i = 0; i < quantidade; i++)
            {
                if (Math.Abs(som[i]) <= silencio) continue;
                soma += som[i] * som[i];
                n++;
            }
            return n == 0 ? 0f : (float)Math.Sqrt(soma / n);
        }

        /// <summary>Distância entre duas alturas, em semitons.</summary>
        public static float Semitons(float a, float b) => a <= 0f || b <= 0f ? float.MaxValue : (float)Math.Abs(12 * Math.Log(a / b, 2));

        private static float Correlacao(float[] x, int inicio, int quadro, int atraso)
        {
            var soma = 0f;
            for (var i = inicio; i < inicio + quadro - atraso; i++) soma += x[i] * x[i + atraso];
            return soma;
        }
    }
}
