using Unity.Scripting.LifecycleManagement;

namespace TribunalZureta
{
    /// <summary>O que uma cena precisa contar para a próxima.</summary>
    [AutoStaticsCleanup]
    public static partial class Partida
    {
        public const string CenaMenu = "Menu", CenaSelecao = "Selecao", CenaTribunal = "Tribunal";

        /// <summary>Papel do jogador. A IA faz sempre o outro.</summary>
        public static Papel Papel { get; set; } = Papel.Bandido;

        /// <summary>Ids em conteudo.json; null enquanto o jogador não escolhe.</summary>
        public static string CasoId { get; set; }
        public static string OponenteId { get; set; }

        /// <summary>
        /// Testemunha oculta sorteada na seleção. A tela não mostra o lado dela: o jogador descobre pelo depoimento.
        /// A cena do tribunal só julga se ela vier preenchida, e a gasta ao começar.
        /// </summary>
        public static DepoimentoOculto Depoimento { get; set; }

        /// <summary>Quem volta ao menu não vê a abertura de novo.</summary>
        public static bool JaViuAbertura { get; set; }
    }
}
