using UnityEngine;

namespace TribunalZureta
{
    /// <summary>Quadros por segundo fixos, para o jogo não disputar a GPU com a LLM.</summary>
    public static class RitmoDeQuadros
    {
        public const int QuadrosPorSegundo = 60;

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
