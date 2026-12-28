using UnityEngine;
using UnityEngine.UIElements;

namespace TribunalZureta
{
    /// <summary>O nome da boa jogada, que bate acima da legenda, na altura do peito do juiz, junto com o martelo e some sozinho.</summary>
    internal sealed class CarimboNaTela
    {
        private const float Queda = 0.12f, Fica = 2.4f, Saida = 0.2f; // s
        private const float DeLonge = 2.2f, Inclinado = -3f;

        private readonly Label _texto;
        private float _bate = float.NegativeInfinity;
        private bool _ligado;

        public CarimboNaTela(VisualElement tela)
        {
            _texto = tela.Q<Label>("carimbo");
            _texto.usageHints = UsageHints.DynamicTransform;
            _texto.Girar(Inclinado);
            _texto.style.display = DisplayStyle.None;
        }

        /// <param name="quando">Instante em que ele encosta, no relógio da tela.</param>
        public void Bater(string texto, float quando)
        {
            _texto.text = texto;
            _bate = quando;
            _ligado = true;
        }

        public void Tirar()
        {
            _ligado = false;
            _texto.style.display = DisplayStyle.None;
        }

        public void Animar(float relogio)
        {
            if (!_ligado || relogio < _bate - Queda) return;
            if (relogio >= _bate + Fica + Saida)
            {
                Tirar();
                return;
            }
            var tamanho = MenosMovimento.Ligado ? 1f
                : relogio < _bate ? Mathf.Lerp(DeLonge, 1f, Animacao.Parte(relogio, _bate - Queda, Queda))
                : 1f - Animacao.Suave(Animacao.Parte(relogio, _bate + Fica, Saida));
            _texto.Escalar(tamanho, tamanho);
            _texto.style.display = DisplayStyle.Flex;
        }
    }
}
