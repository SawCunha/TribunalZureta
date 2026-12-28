using System;
using UnityEngine.UIElements;

namespace TribunalZureta
{
    /// <summary>Corrige a busca automática da Unity, que só acha o vizinho de baixo se ele estiver na mesma coluna.</summary>
    internal static class Navegacao
    {
        public static void BaixoVaiPara(VisualElement origem, Func<Focusable> destino) => VaiPara(origem, NavigationMoveEvent.Direction.Down, destino);
        public static void CimaVaiPara(VisualElement origem, Func<Focusable> destino) => VaiPara(origem, NavigationMoveEvent.Direction.Up, destino);

        private static void VaiPara(VisualElement origem, NavigationMoveEvent.Direction direcao, Func<Focusable> destino) =>
            origem.RegisterCallback<NavigationMoveEvent>(e =>
            {
                if (e.direction != direcao) return;
                destino().Focus();
                e.StopPropagation();
                origem.focusController.IgnoreEvent(e);
            });

        /// <summary>Troca a busca automática nas quatro direções. Sem destino (null), a seleção fica onde está.</summary>
        public static void Guiar(VisualElement origem, Func<NavigationMoveEvent.Direction, Focusable> destino) =>
            origem.RegisterCallback<NavigationMoveEvent>(e =>
            {
                if (e.direction == NavigationMoveEvent.Direction.Next || e.direction == NavigationMoveEvent.Direction.Previous) return;
                destino(e.direction)?.Focus();
                e.StopPropagation();
                origem.focusController.IgnoreEvent(e);
            });
    }
}
