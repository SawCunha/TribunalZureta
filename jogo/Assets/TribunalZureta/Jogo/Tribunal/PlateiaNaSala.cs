using UnityEngine;
using UnityEngine.UIElements;

namespace TribunalZureta
{
    /// <summary>
    /// A plateia no canto direito da sala, com as placas de polegar. Para mudar de lado, ela se abaixa atrás do balcão e volta com outra cara,
    /// e a plaqueta diz o mesmo por escrito.
    /// </summary>
    internal sealed class PlateiaNaSala
    {
        private const float Descida = 0.25f, Subida = 0.45f, Festa = 1.3f; // s
        private const float Escondida = 390f, Pulo = 24f; // px

        private readonly VisualElement _lugar;
        private readonly Label _plaqueta;
        private readonly Boneco _publico;
        private OpiniaoDaPlateia? _pedida, _naSala;
        private float _desce = float.NegativeInfinity, _sobe = float.NegativeInfinity, _festeja = float.NegativeInfinity;
        private bool _descendo, _calada = true;

        public PlateiaNaSala(VisualElement tela)
        {
            _lugar = tela.Q("plateia");
            _plaqueta = tela.Q<Label>("plateia-plaqueta");
            _publico = new Boneco(_lugar) { Movimento = Movimento.Respira };
            _lugar.usageHints = UsageHints.DynamicTransform;
            Sumir();
        }

        /// <param name="opiniao">Null: a plateia sai da sala, de uma vez.</param>
        public void Mostrar(OpiniaoDaPlateia? opiniao)
        {
            _pedida = opiniao;
            if (opiniao == null) Sumir();
        }

        /// <summary>O "Ooooh" de uma boa jogada. Quem mudou de lado por causa dela espera o fim.</summary>
        public void Festejar(float quando)
        {
            if (_naSala == null) return;
            _festeja = quando;
            _calada = false;
        }

        /// <returns>True no quadro em que o "Ooooh" começa.</returns>
        public bool Animar(float relogio)
        {
            if (_pedida == null) return false;
            var parte = (relogio - _festeja) / Festa;
            var festejando = parte >= 0f && parte < 1f;
            if (_pedida != _naSala && !_descendo && (parte >= 1f || _naSala == null))
            {
                _descendo = true;
                _desce = _naSala == null || MenosMovimento.Ligado ? float.NegativeInfinity : relogio;
            }
            if (_descendo && relogio >= _desce + Descida)
            {
                _descendo = false;
                Vestir(_pedida.Value);
                _sobe = relogio;
            }

            var altura = 0f;
            if (!MenosMovimento.Ligado)
            {
                altura = _descendo ? Escondida * Animacao.Suave(Animacao.Parte(relogio, _desce, Descida))
                    : Escondida * (1f - Animacao.Mola(Animacao.Parte(relogio, _sobe, Subida)));
                if (festejando) altura -= Pulo * (1f - parte) * Mathf.Abs(Mathf.Sin(parte * 3f * Mathf.PI));
                _publico.Mexer(relogio * 0.9f + 1.3f);
            }
            _lugar.Mover(0f, altura);
            _publico.Trocar(festejando);

            if (_calada || !festejando) return false;
            return _calada = true;
        }

        private void Vestir(OpiniaoDaPlateia opiniao)
        {
            _naSala = opiniao;
            var desenho = "Comum/Plateia/" + opiniao.ToString().ToLowerInvariant();
            _publico.Vestir(desenho, desenho + "-ooh");
            _plaqueta.text = Textos.De("partida.plateia." + opiniao);
            _lugar.style.display = _plaqueta.style.display = DisplayStyle.Flex;
        }

        private void Sumir()
        {
            _naSala = null;
            _descendo = false;
            _calada = true;
            _festeja = float.NegativeInfinity;
            _lugar.style.display = _plaqueta.style.display = DisplayStyle.None;
        }
    }
}
