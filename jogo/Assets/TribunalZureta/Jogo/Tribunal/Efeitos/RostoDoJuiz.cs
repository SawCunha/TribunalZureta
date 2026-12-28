using UnityEngine;
using UnityEngine.UIElements;

namespace TribunalZureta
{
    /// <summary>Troca a expressão de quem julga com um amassadinho: o desenho novo entra no ponto mais baixo.</summary>
    internal sealed class RostoDoJuiz
    {
        internal const float Troca = 0.15f; // s
        private const float Amasso = 0.12f;

        private readonly VisualElement _lugar;
        private readonly Boneco _juiz;
        private string _id, _expressao, _pedida;
        private float _comecou = float.NegativeInfinity;

        public RostoDoJuiz(VisualElement lugar, Boneco juiz) => (_lugar, _juiz) = (lugar, juiz);

        public void Trocar(string id, string expressao, float relogio)
        {
            if (id == _id && expressao == (_pedida ?? _expressao)) return;
            _pedida = expressao;
            if (id == _id && !MenosMovimento.Ligado)
            {
                _comecou = relogio;
                return;
            }
            _id = id;
            _comecou = float.NegativeInfinity;
            Vestir();
        }

        public void Animar(float relogio)
        {
            var parte = Animacao.Parte(relogio, _comecou, Troca);
            if (_pedida != null && parte >= 0.5f) Vestir();
            var amasso = MenosMovimento.Ligado || parte >= 1f ? 0f : Amasso * Mathf.Sin(parte * Mathf.PI);
            _lugar.Escalar(1f + amasso * 0.7f, 1f - amasso);
        }

        private void Vestir()
        {
            _expressao = _pedida;
            _pedida = null;
            MedicaoDoDesenho.Marcar(MedicaoDoDesenho.TrocouAExpressao);
            _juiz.VestirPersonagem(_id, _expressao);
        }
    }
}
