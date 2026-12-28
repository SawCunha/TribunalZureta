using System;
using Unity.Scripting.LifecycleManagement;
using UnityEngine;

namespace TribunalZureta
{
    /// <summary>Aplica a resolução escolhida ao abrir o jogo e cuida dela em todas as cenas. No editor e em batch, a tela é de mentira.</summary>
    public sealed partial class TelaDoJogo : MonoBehaviour
    {
        [AutoStaticsCleanup] private static ControleDeTela _controle;

        private bool _soltou; // o jogo está rodando mesmo sem foco, por causa do teste
        private bool _rodavaSemFoco;

        /// <summary>Os testes trocam.</summary>
        public static ControleDeTela Controle
        {
            get => _controle ??= new ControleDeTela(new TelaSimulada(), default, _ => { }, RitmoDeQuadros.Recalcular);
            set => _controle = value;
        }

        // Antes da primeira imagem. A Unity já abre com o tamanho da última vez: quase sempre, não há nada a trocar.
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSplashScreen)]
        private static void Abrir()
        {
            if (Application.isEditor || Application.isBatchMode) return;
            Controle = new ControleDeTela(new TelaDaUnity(), EscolhaDeTela.Ler(Opcoes.Tela), Guardar, RitmoDeQuadros.Recalcular);
            if (PediuPorComando()) Controle.AceitarComoEsta();
            else Controle.Abrir();
        }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
        private static void Vigiar() => DontDestroyOnLoad(new GameObject("tela do jogo", typeof(TelaDoJogo)));

        private static void Guardar(EscolhaDeTela escolha)
        {
            Opcoes.Tela = escolha.Escrever();
            Opcoes.Salvar();
        }

        // -screen-width, -screen-height, -screen-fullscreen e -window-mode, da Unity: também servem de saída a quem ficou sem imagem.
        private static bool PediuPorComando() =>
            Array.Exists(Environment.GetCommandLineArgs(), a => a.StartsWith("-screen-", StringComparison.Ordinal) || a == "-window-mode");

        private void Update()
        {
            // Sem foco, o jogo pausa, e a contagem não desfaria a troca.
            if (Controle.EmTeste != _soltou)
            {
                _soltou = Controle.EmTeste;
                if (_soltou) _rodavaSemFoco = Application.runInBackground;
                Application.runInBackground = _soltou || _rodavaSemFoco;
            }
            Controle.Atualizar(Time.realtimeSinceStartupAsDouble);
            RitmoDeQuadros.Vigiar(Time.unscaledDeltaTime);
        }

        private void OnApplicationFocus(bool comFoco)
        {
            if (comFoco) RitmoDeQuadros.TentarDeNovo();
        }
    }
}
