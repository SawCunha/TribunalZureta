using UnityEngine;
using UnityEngine.UIElements;

namespace TribunalZureta
{
    /// <summary>Balão com três pontinhos, que aparecem um por um enquanto a LLM escreve.</summary>
    internal sealed class BalaoDePensar
    {
        private const float Espera = 0.25f; // s: resposta rápida não faz o balão piscar
        private const float Entra = 0.25f, Ciclo = 1.4f, EntrePontos = 0.28f;

        private readonly VisualElement _balao;
        private readonly VisualElement[] _pontos = new VisualElement[3];
        private float _comecou = float.PositiveInfinity;

        public BalaoDePensar(VisualElement balao)
        {
            _balao = balao;
            _balao.style.display = DisplayStyle.None;
            for (var i = 0; i < _pontos.Length; i++)
            {
                _pontos[i] = new VisualElement { pickingMode = PickingMode.Ignore, usageHints = UsageHints.DynamicTransform };
                _pontos[i].AddToClassList("balao-ponto");
                _pontos[i].style.left = 52f + i * 25f;
                _balao.Add(_pontos[i]);
            }
        }

        public void Animar(float relogio, bool pensando)
        {
            if (!pensando)
            {
                if (float.IsPositiveInfinity(_comecou)) return;
                _comecou = float.PositiveInfinity;
                _balao.style.display = DisplayStyle.None;
                return;
            }
            if (float.IsPositiveInfinity(_comecou)) _comecou = relogio + Espera;
            if (relogio < _comecou) return;
            _balao.style.display = DisplayStyle.Flex;
            var tamanho = Animacao.Mola(MenosMovimento.Ligado ? 1f : Animacao.Parte(relogio, _comecou, Entra));
            _balao.Escalar(tamanho, tamanho);
            var ciclo = Mathf.Repeat(relogio - _comecou, Ciclo);
            for (var i = 0; i < _pontos.Length; i++)
            {
                var ponto = MenosMovimento.Ligado ? 1f : Animacao.Suave(Animacao.Parte(ciclo, 0.1f + i * EntrePontos, 0.12f));
                _pontos[i].Escalar(ponto, ponto);
            }
        }
    }
}
