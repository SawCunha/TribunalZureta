using System;
using UnityEngine;
using UnityEngine.UIElements;

namespace TribunalZureta
{
    /// <summary>Avisa que a IA está carregando: um selo no canto durante a abertura e a tela inteira por cima do menu.</summary>
    internal sealed class TelaDeCarregamento
    {
        private const float TempoMinimo = 1f; // s; mais rápido que isso, a tela só piscaria
        private const float Volta = 1.6f; // s que a barra leva para ir e voltar

        private readonly VisualElement _raiz, _raios, _barra, _selo;
        private readonly Label _texto;
        private readonly Boneco _boneco;
        private readonly Func<CargaDaIA> _carga;
        private float _relogio;

        public TelaDeCarregamento(VisualElement tela, Func<CargaDaIA> carga)
        {
            _carga = carga;
            _raiz = tela.Q("carregamento");
            _selo = tela.Q("carregamento-selo");
            _raios = _raiz.Q("carregamento-raios");
            _barra = _raiz.Q("carregamento-barra");
            _texto = _raiz.Q<Label>("carregamento-texto");
            var figura = _raiz.Q(className: "quadro-figura");
            _raios.usageHints = _barra.usageHints = figura.usageHints = UsageHints.DynamicTransform;
            _boneco = new Boneco(figura) { Movimento = Movimento.Respira };
            _boneco.VestirPersonagem("automacio-parafuncio", "calmo");

            // Com a tela aberta, o menu de trás não recebe nenhum comando.
            tela.RegisterCallback<KeyDownEvent>(Segurar, TrickleDown.TrickleDown);
            tela.RegisterCallback<PointerDownEvent>(Segurar, TrickleDown.TrickleDown);
            tela.RegisterCallback<NavigationMoveEvent>(Segurar, TrickleDown.TrickleDown);
            tela.RegisterCallback<NavigationSubmitEvent>(Segurar, TrickleDown.TrickleDown);
            tela.RegisterCallback<NavigationCancelEvent>(Segurar, TrickleDown.TrickleDown);
        }

        public bool Aberta { get; private set; }

        public void Atualizar(float segundos, bool naAbertura)
        {
            var carga = _carga();
            _selo.EnableInClassList("carregamento-selo--visivel", naAbertura && carga != CargaDaIA.Parada);
            if (naAbertura) return;
            if (carga != CargaDaIA.Parada && !Aberta) Abrir(carga);
            if (!Aberta) return;

            _relogio += segundos;
            _raios.Girar(MenosMovimento.Ligado ? 0f : _relogio * 4f);
            _boneco.Mexer(_relogio);
            var ida = 0.5f - 0.5f * Mathf.Cos(_relogio / Volta * 2f * Mathf.PI);
            _barra.style.translate = new Translate(Length.Percent(ida * 200f), 0); // a barra tem um terço do trilho
            if (carga == CargaDaIA.Parada && _relogio >= TempoMinimo) Fechar();
        }

        private void Abrir(CargaDaIA carga)
        {
            Aberta = true;
            _relogio = 0f;
            _texto.text = Textos.De(carga == CargaDaIA.TrocandoDeIdioma ? "carregamento.idioma" : "carregamento.abrindo");
            _raiz.AddToClassList("carregamento--aberto");
        }

        private void Fechar()
        {
            Aberta = false;
            _raiz.RemoveFromClassList("carregamento--aberto");
        }

        private void Segurar(EventBase e)
        {
            if (!Aberta) return;
            e.StopImmediatePropagation();
            _raiz.focusController.IgnoreEvent(e);
        }
    }
}
