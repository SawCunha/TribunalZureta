using UnityEngine;
using UnityEngine.UIElements;

namespace TribunalZureta
{
    /// <summary>Confete para quem venceu, e folhas carimbadas para quem perdeu. Cada peça cai duas vezes e some.</summary>
    internal sealed class PapeisDoDesfecho
    {
        internal const int Confetes = 32, Folhas = 9;
        private const float Espera = 0.5f, Quedas = 2f;
        private const int Cores = 5; // .confete--0 a .confete--4, em Cenas.uss

        private readonly VisualElement _area;
        private readonly VisualElement[] _confetes = new VisualElement[Confetes], _folhas = new VisualElement[Folhas];
        private VisualElement[] _caindo;
        private float _comecou;

        public PapeisDoDesfecho(VisualElement tela)
        {
            var quadro = tela.Q("desfecho-quadro");
            _area = Boneco.Camada(quadro.parent);
            _area.name = "desfecho-papeis";
            _area.PlaceInFront(quadro);
            _area.style.display = DisplayStyle.None;
            for (var i = 0; i < Confetes; i++)
            {
                var lado = 18f + 6f * (i % 3);
                _confetes[i] = EfeitosDaSala.Pedaco(_area, null, 0f, 0f, lado, lado * (i % 2 == 0 ? 0.6f : 1f));
                _confetes[i].AddToClassList("confete");
                _confetes[i].AddToClassList("confete--" + i % Cores);
            }
            for (var i = 0; i < Folhas; i++) _folhas[i] = EfeitosDaSala.Pedaco(_area, "folha", 0f, 0f, 102f, 126f);
        }

        public void Cair(bool venceu, float relogio)
        {
            foreach (var peca in _confetes) peca.style.visibility = Visibility.Hidden;
            foreach (var peca in _folhas) peca.style.visibility = Visibility.Hidden;
            _caindo = venceu ? _confetes : _folhas;
            _comecou = relogio + Espera;
            _area.style.display = DisplayStyle.Flex;
        }

        // Lugar e ritmo saem do número da peça, como em PecinhasDoCenario.
        public void Animar(float relogio)
        {
            if (_caindo == null || relogio < _comecou) return;
            var confete = _caindo == _confetes;
            var naTela = false;
            for (var i = 0; i < _caindo.Length; i++)
            {
                var peca = _caindo[i];
                var lugar = Mathf.Repeat(0.09f + i * 0.618f, 1f);
                if (MenosMovimento.Ligado)
                {
                    // Espalhados e parados nos lados, sem tapar a cena.
                    peca.Mover(lugar < 0.5f ? 40f + lugar * 560f : 1880f - (1f - lugar) * 560f, 110f + 720f * Mathf.Repeat(i * 0.382f, 1f));
                    peca.Girar(-24f + 48f * Mathf.Repeat(i * 0.27f, 1f));
                    peca.Escalar(1f, 1f);
                    peca.style.visibility = Visibility.Visible;
                    naTela = true;
                    continue;
                }
                var t = relogio - _comecou - Mathf.Repeat(i * 0.382f, 1f) * (confete ? 1.6f : 2.4f);
                var queda = t / (confete ? 3f + i % 4 * 0.4f : 4.2f + i % 3 * 0.5f);
                var cai = queda >= 0f && queda < Quedas;
                peca.style.visibility = cai ? Visibility.Visible : Visibility.Hidden;
                naTela |= queda < Quedas;
                if (!cai) continue;
                var vaivem = Mathf.Sin(t * (confete ? 2.6f : 1.7f) + i * 2f);
                peca.Mover(60f + 1800f * lugar + (confete ? 34f : 70f) * vaivem, Mathf.Lerp(-90f, 1170f, Mathf.Repeat(queda, 1f)));
                peca.Girar(confete ? t * (i % 2 == 0 ? 130f : -110f) + i * 40f : 16f * vaivem);
                peca.Escalar(1f, confete ? Mathf.Cos(t * 5f + i) : 1f); // o confete vira no ar
            }
            if (naTela) return;
            _caindo = null;
            _area.style.display = DisplayStyle.None;
        }
    }
}
