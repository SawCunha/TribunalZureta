using UnityEngine;
using UnityEngine.UIElements;

namespace TribunalZureta
{
    /// <summary>Folhas, bolhas, aves: o que passa pelo cenário de cada caso.</summary>
    internal sealed class PecinhasDoCenario
    {
        private readonly VisualElement _area;
        private readonly VisualElement[] _pecas;
        private readonly float _largura, _altura, _tamanho;
        private Trajeto _trajeto;

        public PecinhasDoCenario(VisualElement area, float largura, float altura, float tamanho, int quantas)
        {
            (_largura, _altura, _tamanho) = (largura, altura, tamanho);
            _area = area;
            area.style.overflow = Overflow.Hidden;
            _pecas = new VisualElement[quantas];
            for (var i = 0; i < quantas; i++)
            {
                var peca = new VisualElement { pickingMode = PickingMode.Ignore, usageHints = UsageHints.DynamicTransform };
                peca.style.position = Position.Absolute;
                peca.style.left = peca.style.top = 0;
                peca.style.width = peca.style.height = tamanho * (0.75f + 0.5f * Mathf.Repeat(i * 0.37f, 1f));
                area.Add(peca);
                _pecas[i] = peca;
            }
        }

        public void Vestir(string casoId, Trajeto trajeto)
        {
            _trajeto = trajeto;
            var imagem = Boneco.Imagem($"Casos/{casoId}/vida");
            foreach (var peca in _pecas) peca.style.backgroundImage = imagem;
        }

        // Cada peça tem ritmo e lugar próprios, tirados do número dela: não precisa de sorteio nem de memória.
        public void Animar(float t)
        {
            _area.style.visibility = MenosMovimento.Ligado ? Visibility.Hidden : Visibility.Visible;
            if (MenosMovimento.Ligado) return;
            for (var i = 0; i < _pecas.Length; i++)
            {
                var caminho = Mathf.Repeat(t / (9f + i % 3 * 2f) + i * 0.618f, 1f);
                var lugar = Mathf.Repeat(0.13f + i * 0.382f, 1f);
                var vaivem = Mathf.Sin(t * 1.3f + i * 2f);
                float x, y, giro;
                switch (_trajeto)
                {
                    case Trajeto.Atravessa:
                        x = Mathf.Lerp(-_tamanho * 2f, _largura + _tamanho, caminho);
                        y = _altura * (0.12f + 0.4f * lugar) + _tamanho * 0.3f * vaivem;
                        giro = 8f * vaivem;
                        break;
                    case Trajeto.Sobe:
                        x = _largura * lugar + _tamanho * 0.4f * vaivem;
                        y = Mathf.Lerp(_altura + _tamanho, -_tamanho * 2f, caminho);
                        giro = 6f * vaivem;
                        break;
                    default:
                        x = _largura * lugar + _tamanho * 0.7f * vaivem;
                        y = Mathf.Lerp(-_tamanho * 2f, _altura + _tamanho, caminho);
                        giro = 22f * vaivem;
                        break;
                }
                _pecas[i].Mover(x, y);
                _pecas[i].Girar(giro);
            }
        }
    }
}
