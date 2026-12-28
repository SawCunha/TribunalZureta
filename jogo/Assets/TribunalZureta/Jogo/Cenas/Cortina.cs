using System;
using UnityEngine;
using UnityEngine.UIElements;

namespace TribunalZureta
{
    /// <summary>Pano que fecha antes de trocar de cena e abre na seguinte.</summary>
    internal sealed class Cortina
    {
        private const float Duracao = 0.55f, Largura = 980f; // a largura do desenho, um pouco mais que meia tela

        private readonly VisualElement _raiz, _esquerda, _direita;
        private float _aberta, _alvo; // 0 é fechada
        private Action _aoFechar;

        public Cortina(VisualElement palco, bool fechada)
        {
            _raiz = Boneco.Camada(palco);
            var pano = Boneco.Imagem("Comum/cortina");
            _esquerda = Metade(pano, true);
            _direita = Metade(pano, false);
            _aberta = _alvo = fechada ? 0f : 1f;
            Aplicar();
        }

        public bool Parada => Mathf.Approximately(_aberta, _alvo);

        public void Abrir() => _alvo = 1f;

        public void Fechar(Action aoFechar)
        {
            _alvo = 0f;
            _aoFechar = aoFechar;
        }

        public void Atualizar(float segundos)
        {
            if (Parada && _aoFechar == null) return;
            _aberta = Mathf.MoveTowards(_aberta, _alvo, segundos / Duracao);
            Aplicar();
            if (_aberta > 0f || _aoFechar == null) return;
            var acao = _aoFechar;
            _aoFechar = null;
            acao();
        }

        private void Aplicar()
        {
            var fora = Largura * Animacao.Suave(Animacao.Salto(_aberta));
            _esquerda.Mover(-fora, 0f);
            _direita.Mover(fora, 0f);
            _raiz.style.display = _aberta >= 1f ? DisplayStyle.None : DisplayStyle.Flex;
        }

        private VisualElement Metade(Background pano, bool esquerda)
        {
            var metade = new VisualElement { pickingMode = PickingMode.Ignore, usageHints = UsageHints.DynamicTransform };
            metade.style.position = Position.Absolute;
            metade.style.top = 0;
            metade.style.width = Largura;
            metade.style.height = 1080;
            metade.style.backgroundImage = pano;
            if (esquerda) metade.style.left = 0;
            else
            {
                metade.style.right = 0;
                metade.Escalar(-1f, 1f);
            }
            _raiz.Add(metade);
            return metade;
        }
    }
}
