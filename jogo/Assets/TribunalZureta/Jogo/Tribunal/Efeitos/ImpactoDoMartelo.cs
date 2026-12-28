using UnityEngine;
using UnityEngine.UIElements;

namespace TribunalZureta
{
    /// <summary>O que a martelada levanta da bancada: poeira sempre, estrelinhas na média, e papéis também na forte.</summary>
    internal sealed class ImpactoDoMartelo
    {
        private const float Duracao = 0.6f, X = 1290f, Y = 508f; // onde o martelo encosta

        private readonly struct Pedaco
        {
            public readonly VisualElement Peca;
            public readonly ForcaDoMartelo Desde;
            public readonly float Longe, Alto, Giro;

            public Pedaco(VisualElement peca, ForcaDoMartelo desde, float longe, float alto, float giro) =>
                (Peca, Desde, Longe, Alto, Giro) = (peca, desde, longe, alto, giro);
        }

        private readonly Pedaco[] _pedacos;
        private float _bateu = float.NegativeInfinity;
        private bool _naTela;

        public ImpactoDoMartelo(VisualElement martelo)
        {
            var area = new VisualElement { name = "impacto", pickingMode = PickingMode.Ignore };
            martelo.parent.Insert(martelo.parent.IndexOf(martelo) + 1, area);
            Pedaco Novo(string desenho, float lado, ForcaDoMartelo desde, float longe, float alto, float giro) =>
                new Pedaco(EfeitosDaSala.Pedaco(area, desenho, X, Y, lado, lado), desde, longe, alto, giro);
            _pedacos = new[]
            {
                Novo("poeira", 74f, ForcaDoMartelo.Fraco, -88f, 14f, -20f),
                Novo("poeira", 62f, ForcaDoMartelo.Fraco, 78f, 10f, 24f),
                Novo("poeira", 52f, ForcaDoMartelo.Fraco, -34f, 44f, 12f),
                Novo("estrela", 46f, ForcaDoMartelo.Medio, -150f, 110f, -160f),
                Novo("estrela", 36f, ForcaDoMartelo.Medio, -72f, 170f, 120f),
                Novo("estrela", 40f, ForcaDoMartelo.Medio, 66f, 150f, 170f),
                Novo("estrela", 32f, ForcaDoMartelo.Medio, 128f, 84f, -130f),
                Novo("papel", 66f, ForcaDoMartelo.Forte, -230f, 120f, -210f),
                Novo("papel", 58f, ForcaDoMartelo.Forte, -120f, 200f, 150f),
                Novo("papel", 54f, ForcaDoMartelo.Forte, 40f, 210f, 240f)
            };
        }

        public void Bater(ForcaDoMartelo forca, float relogio)
        {
            _bateu = relogio;
            _naTela = true;
            foreach (var pedaco in _pedacos) pedaco.Peca.style.visibility = forca >= pedaco.Desde ? Visibility.Visible : Visibility.Hidden;
        }

        public void Animar(float relogio)
        {
            if (!_naTela) return;
            var parte = Animacao.Parte(relogio, _bateu, Duracao);
            if (parte >= 1f)
            {
                _naTela = false;
                foreach (var pedaco in _pedacos) pedaco.Peca.style.visibility = Visibility.Hidden;
                return;
            }
            if (MenosMovimento.Ligado) parte = 0.4f; // já espalhado, e parado até sumir
            var saiu = 1f - (1f - parte) * (1f - parte);
            var tamanho = parte < 0.2f ? 0.4f + 3f * parte : parte < 0.6f ? 1f : (1f - parte) / 0.4f;
            foreach (var pedaco in _pedacos)
            {
                pedaco.Peca.Mover(pedaco.Longe * saiu, -pedaco.Alto * Mathf.Sin(parte * 0.8f * Mathf.PI));
                pedaco.Peca.Girar(pedaco.Giro * saiu);
                pedaco.Peca.Escalar(tamanho, tamanho);
            }
        }
    }
}
