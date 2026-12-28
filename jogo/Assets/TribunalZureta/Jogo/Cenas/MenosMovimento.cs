using Unity.Scripting.LifecycleManagement;

namespace TribunalZureta
{
    /// <summary>
    /// O único lugar que diz se a tela deve se mexer menos: sem tremor, pulo nem pisca. Ainda não há opção para o jogador ligar.
    /// Quem anima mostra a mesma informação parada.
    /// </summary>
    public static partial class MenosMovimento
    {
        [AutoStaticsCleanup] public static bool Ligado { get; set; }
    }
}
