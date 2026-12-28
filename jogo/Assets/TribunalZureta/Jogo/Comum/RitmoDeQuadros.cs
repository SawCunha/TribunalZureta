using UnityEngine;

namespace TribunalZureta
{
    /// <summary>Quadros por segundo fixos, para o jogo não disputar a GPU com a LLM.</summary>
    public static class RitmoDeQuadros
    {
        public const int QuadrosPorSegundo = 30;

        /// <summary>O maior passo de uma animação, em segundos: três quadros. Um quadro só atrasado ainda conta inteiro.</summary>
        public const float MaiorPasso = 3f / QuadrosPorSegundo;

        /// <summary>
        /// Quanto uma animação anda neste quadro. Uma travada no carregamento não pode pular a entrada de uma tela.
        /// O que acompanha som ou conta o tempo do jogador usa Time.unscaledDeltaTime.
        /// </summary>
        public static float Passo => Limitar(Time.unscaledDeltaTime);

        public static float Limitar(float segundos) => Mathf.Min(segundos, MaiorPasso);

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
        private static void Aplicar() => Recalcular();

        /// <summary>Chamado ao abrir e por <see cref="TelaDoJogo"/> depois de cada troca de resolução, de modo de tela ou de monitor.</summary>
        public static void Recalcular()
        {
            // Com VSync, a Unity ignora o targetFrameRate e segue o monitor (144 Hz viraria 144 quadros).
            QualitySettings.vSyncCount = 0;
            Application.targetFrameRate = QuadrosPorSegundo;
        }
    }
}
