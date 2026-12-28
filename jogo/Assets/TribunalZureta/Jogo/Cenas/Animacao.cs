using UnityEngine;
using UnityEngine.UIElements;

namespace TribunalZureta
{
    /// <summary>Contas de animação. Recebem o relógio da tela e só mudam translate, scale e rotate.</summary>
    internal static class Animacao
    {
        /// <summary>Quanto já passou de um trecho, de 0 a 1.</summary>
        public static float Parte(float relogio, float inicio, float duracao) => Mathf.Clamp01((relogio - inicio) / duracao);

        /// <summary>Com <see cref="MenosMovimento"/>, o trecho não passa pelo meio: quem ia entrar já aparece no lugar.</summary>
        public static float Salto(float p) => MenosMovimento.Ligado ? (p > 0f ? 1f : 0f) : p;

        /// <summary>Chega passando um pouco do ponto e volta.</summary>
        public static float Mola(float p)
        {
            p = Salto(p) - 1f;
            return 1f + p * p * (2.7f * p + 1.7f);
        }

        /// <summary>Cai e quica.</summary>
        public static float Quique(float p) =>
            MenosMovimento.Ligado ? Salto(p)
            : p < 0.6f ? p * p / 0.36f
            : p < 0.85f ? 1f - 0.12f * (1f - Mathf.Pow((p - 0.725f) / 0.125f, 2f))
            : 1f - 0.03f * (1f - Mathf.Pow((p - 0.925f) / 0.075f, 2f));

        public static float Suave(float p) => p * p * (3f - 2f * p);

        public static void Escalar(this VisualElement alvo, float x, float y) => alvo.style.scale = new Scale(new Vector2(x, y));
        public static void Mover(this VisualElement alvo, float x, float y) => alvo.style.translate = new Translate(x, y);
        public static void Girar(this VisualElement alvo, float graus) => alvo.style.rotate = new Rotate(graus);

        public static void Mexer(VisualElement alvo, Movimento movimento, float t)
        {
            if (MenosMovimento.Ligado)
            {
                alvo.Mover(0f, 0f);
                alvo.Girar(0f);
                alvo.Escalar(1f, 1f);
                return;
            }
            var onda = Mathf.Sin(t * 2.2f);
            switch (movimento)
            {
                case Movimento.Respira:
                    alvo.Escalar(1f - 0.012f * onda, 1f + 0.022f * onda);
                    break;
                case Movimento.Danca:
                    alvo.Girar(3.5f * onda);
                    alvo.Mover(0f, -5f * Mathf.Abs(onda));
                    break;
                case Movimento.Pula:
                    var ciclo = Mathf.Repeat(t, 2.4f) / 0.5f; // um salto de meio segundo, depois descansa
                    var altura = ciclo < 1f ? 4f * ciclo * (1f - ciclo) : 0f;
                    var amasso = ciclo >= 1f && ciclo < 1.5f ? 0.07f * Mathf.Sin((ciclo - 1f) * 2f * Mathf.PI) : 0f;
                    alvo.Mover(0f, -28f * altura);
                    alvo.Escalar(1f + amasso, 1f - amasso);
                    break;
                case Movimento.Treme:
                    var forca = Mathf.Max(0f, Mathf.Sin(t * 1.4f)); // vai e vem: tremer sem parar cansa a vista
                    alvo.Girar(1.6f * forca * Mathf.Sin(t * 38f));
                    break;
                case Movimento.Flutua:
                    alvo.Mover(4f * Mathf.Sin(t * 0.9f), -8f + 8f * Mathf.Sin(t * 1.6f));
                    break;
                case Movimento.Pulsa:
                    alvo.Escalar(1f + 0.03f * onda, 1f + 0.03f * onda);
                    break;
                case Movimento.Pendula:
                    alvo.Girar(4f * Mathf.Sin(t * 1.7f));
                    break;
            }
        }
    }
}
