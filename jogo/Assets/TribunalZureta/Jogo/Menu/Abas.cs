using System.Collections.Generic;
using System.Linq;
using UnityEngine.UIElements;

namespace TribunalZureta
{
    /// <summary>
    /// Abas de uma placa: cada botão da faixa mostra o painel de mesma posição. Para os lados troca de aba, para baixo entra nela e,
    /// da primeira linha, para cima volta. Aba de painel vazio não aparece.
    /// </summary>
    internal sealed class Abas
    {
        private readonly List<(Button Botao, VisualElement Painel)> _abas = new List<(Button, VisualElement)>();
        private int _atual;

        public Abas(VisualElement faixa, VisualElement paineis)
        {
            var botoes = faixa.Query<Button>().ToList();
            for (var i = 0; i < botoes.Count; i++)
            {
                var (botao, painel) = (botoes[i], paineis[i]);
                var vazia = painel.childCount == 0;
                botao.style.display = vazia ? DisplayStyle.None : DisplayStyle.Flex;
                painel.style.display = DisplayStyle.None;
                if (vazia) continue;

                var aba = _abas.Count;
                _abas.Add((botao, painel));
                botao.clicked += () => Abrir(aba);
                Navegacao.Guiar(botao, direcao => direcao switch
                {
                    NavigationMoveEvent.Direction.Left => Vizinha(aba - 1),
                    NavigationMoveEvent.Direction.Right => Vizinha(aba + 1),
                    NavigationMoveEvent.Direction.Down => Primeiro,
                    _ => null
                });
                painel.RegisterCallback<NavigationMoveEvent>(e =>
                {
                    var alvo = (VisualElement)e.target;
                    if (e.direction != NavigationMoveEvent.Direction.Up || alvo != Primeiro && !Primeiro.Contains(alvo)) return;
                    _abas[_atual].Botao.Focus();
                    e.StopPropagation();
                    painel.focusController.IgnoreEvent(e);
                });
            }
        }

        /// <returns>A primeira linha da aba, para receber a seleção.</returns>
        public Focusable Abrir(int aba)
        {
            _atual = aba;
            for (var i = 0; i < _abas.Count; i++)
            {
                _abas[i].Botao.EnableInClassList("aba--atual", i == aba);
                _abas[i].Painel.style.display = i == aba ? DisplayStyle.Flex : DisplayStyle.None;
            }
            return Primeiro;
        }

        private VisualElement Primeiro => _abas[_atual].Painel.Query<VisualElement>().Where(e => e.focusable && (e is SliderInt || e is Seletor || e is Button)).First();

        private Focusable Vizinha(int aba)
        {
            if (aba < 0 || aba >= _abas.Count) return null;
            Abrir(aba);
            return _abas[aba].Botao;
        }
    }
}
