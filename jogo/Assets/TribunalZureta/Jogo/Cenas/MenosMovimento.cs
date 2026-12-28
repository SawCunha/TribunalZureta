using Unity.Scripting.LifecycleManagement;
using UnityEngine;

namespace TribunalZureta
{
    /// <summary>
    /// O único lugar que diz se a tela deve se mexer menos: sem tremor, queda, pisca, passeio de câmera nem partículas.
    /// Quem anima mostra a mesma informação parada. O jogador liga em <see cref="Opcoes.MenosMovimento"/>.
    /// </summary>
    public static partial class MenosMovimento
    {
        [AutoStaticsCleanup] public static bool Ligado { get; set; }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
        private static void Ler() => Ligado = Opcoes.MenosMovimento;
    }
}
