using Unity.Scripting.LifecycleManagement;
using UnityEngine;
using UnityEngine.Rendering;

namespace TribunalZureta
{
    /// <summary>
    /// Os quadros por segundo do jogo, para ele não disputar a GPU com a LLM: com o VSync, uma fração da taxa do monitor (<see cref="RitmoDoMonitor"/>);
    /// sem ele, ou sem conseguir ler a taxa, um limite fixo.
    /// </summary>
    [AutoStaticsCleanup]
    public static partial class RitmoDeQuadros
    {
        public const int QuadrosPorSegundo = 30;

        /// <summary>O maior passo de uma animação, em segundos: três quadros. Um quadro só atrasado ainda conta inteiro.</summary>
        public const float MaiorPasso = 3f / QuadrosPorSegundo;

        private static VigiaDoVSync _vigia = new VigiaDoVSync();
        private static bool _desistiu;
        private static (int quadros, bool vsync)? _medicao;

        /// <summary>O ritmo do VSync agora. Desligado quando vale o limite fixo.</summary>
        public static RitmoDoMonitor Atual { get; private set; }

        /// <summary>
        /// Quanto uma animação anda neste quadro. Uma travada no carregamento não pode pular a entrada de uma tela.
        /// O que acompanha som ou conta o tempo do jogador usa Time.unscaledDeltaTime.
        /// </summary>
        public static float Passo => Limitar(Time.unscaledDeltaTime);

        public static float Limitar(float segundos) => Mathf.Min(segundos, MaiorPasso);

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
        private static void Aplicar() => Recalcular();

        /// <summary>
        /// Chamado ao abrir, quando a opção muda e por <see cref="TelaDoJogo"/> depois de cada troca de resolução, de modo de tela ou de monitor.
        /// </summary>
        public static void Recalcular()
        {
            _desistiu = false;
            Usar();
        }

        /// <summary>A medição do desenho escolhe o ritmo, e a opção do jogador não vale.</summary>
        public static void Medir(int quadros, bool vsync)
        {
            _medicao = (quadros, vsync);
            Recalcular();
        }

        /// <summary>Uma vez por quadro. Se o VSync não segura o jogo, volta ao limite fixo.</summary>
        public static void Vigiar(float segundos)
        {
            if (!_vigia.Correu(segundos, Atual)) return;
            _desistiu = true;
            Usar();
        }

        /// <summary>O jogo voltou a ter foco. Escondido ou minimizado, o VSync pode ter deixado de segurar só por isso.</summary>
        public static void TentarDeNovo()
        {
            if (_desistiu) Recalcular();
        }

        private static void Usar()
        {
            var meta = _medicao?.quadros ?? QuadrosPorSegundo;
            var quer = _medicao?.vsync ?? Opcoes.VSync;
            Atual = RitmoDoMonitor.Calcular(quer && !_desistiu ? TelaDoJogo.Controle.Hz : 0, meta);
            _vigia.Zerar();
            // Com VSync, a Unity ignora o targetFrameRate; ele fica pronto para quando o VSync sair.
            Application.targetFrameRate = meta;
            QualitySettings.vSyncCount = Atual.Sincronias;
            OnDemandRendering.renderFrameInterval = Atual.Intervalo;
        }
    }
}
