using UnityEngine;
using UnityEngine.UIElements;

namespace TribunalZureta
{
    /// <summary>A testemunha encolhe e sua quando apontam uma contradição no depoimento dela.</summary>
    internal sealed class SustoDaTestemunha
    {
        private const float Duracao = 2f, Encolhe = 0.14f, Volta = 0.3f; // s
        private const float Pingo = 0.8f, Escorre = 54f;                 // s, px
        private const float Largura = 0.92f, Altura = 0.82f;

        private readonly VisualElement _lugar;
        private readonly VisualElement[] _gotas;
        private float _comeca = float.PositiveInfinity;

        /// <param name="lugar">Onde a testemunha está, de 380 px de lado; ela encolhe até os pés.</param>
        /// <param name="sua">Falso para quem mandou uma carta: papel só encolhe.</param>
        public SustoDaTestemunha(VisualElement lugar, bool sua)
        {
            _lugar = lugar;
            _gotas = !sua ? new VisualElement[0] : new[]
            {
                EfeitosDaSala.Pedaco(lugar, "suor", 62f, 70f, 38f, 48f),
                EfeitosDaSala.Pedaco(lugar, "suor", 318f, 52f, 42f, 52f),
                EfeitosDaSala.Pedaco(lugar, "suor", 346f, 128f, 32f, 40f)
            };
        }

        public void Assustar(float quando) => _comeca = quando;

        public void Animar(float relogio)
        {
            var t = relogio - _comeca;
            if (float.IsInfinity(_comeca) || t < 0f) return;
            if (t >= Duracao)
            {
                _comeca = float.PositiveInfinity;
                _lugar.Escalar(1f, 1f);
                foreach (var gota in _gotas) gota.style.visibility = Visibility.Hidden;
                return;
            }
            var susto = MenosMovimento.Ligado ? 1f
                : t < Duracao - Volta ? Animacao.Mola(Animacao.Parte(t, 0f, Encolhe))
                : 1f - Animacao.Mola(Animacao.Parte(t, Duracao - Volta, Volta));
            _lugar.Escalar(1f - (1f - Largura) * susto, 1f - (1f - Altura) * susto);
            for (var i = 0; i < _gotas.Length; i++)
            {
                var parte = MenosMovimento.Ligado ? 0.4f : Mathf.Repeat(t / Pingo + i * 0.34f, 1f);
                var tamanho = parte < 0.2f ? parte * 5f : parte < 0.75f ? 1f : (1f - parte) * 4f;
                _gotas[i].Mover(0f, Escorre * parte * parte);
                _gotas[i].Escalar(tamanho, tamanho);
                _gotas[i].style.visibility = Visibility.Visible;
            }
        }
    }
}
