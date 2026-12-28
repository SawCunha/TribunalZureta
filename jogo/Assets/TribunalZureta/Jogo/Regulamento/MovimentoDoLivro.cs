using UnityEngine;
using UnityEngine.UIElements;

namespace TribunalZureta
{
    /// <summary>O livro que cai fechado, abre e vira a folha. As peças são as de Regulamento.uxml.</summary>
    internal sealed class MovimentoDoLivro
    {
        private const float DuracaoDaEntrada = 0.9f, DuracaoDaFolha = 0.35f;

        private readonly VisualElement _fundo, _livro, _esquerda, _capa, _folha;
        private float _entrada, _virada = 1f;
        private bool _paraFrente;

        public MovimentoDoLivro(VisualElement raiz)
        {
            _fundo = raiz.Q("livro-fundo");
            _livro = raiz.Q("livro");
            _esquerda = raiz.Q("livro-esquerda");
            _capa = raiz.Q("livro-capa");
            _folha = raiz.Q("folha");
            foreach (var peca in new[] { _livro, _esquerda, _capa, _folha }) peca.usageHints = UsageHints.DynamicTransform;
        }

        public void Abrir()
        {
            _entrada = 0f;
            _virada = 1f;
            _fundo.style.display = DisplayStyle.Flex;
            Entrar(0f); // o primeiro quadro já sai com o livro fechado
        }

        public void Fechar() => _fundo.style.display = DisplayStyle.None;

        public void Virar(bool paraFrente)
        {
            _paraFrente = paraFrente;
            _virada = 0f;
        }

        public void Animar(float segundos)
        {
            if (_entrada < 1f)
            {
                _entrada = Mathf.Min(1f, _entrada + segundos / DuracaoDaEntrada);
                Entrar(_entrada * DuracaoDaEntrada);
            }
            _virada = Mathf.Min(1f, _virada + segundos / DuracaoDaFolha);
            var virada = Animacao.Suave(Animacao.Salto(_virada));
            _folha.Escalar(Mathf.Cos(Mathf.PI * (_paraFrente ? virada : 1f - virada)), 1f);
            _folha.style.visibility = _virada < 1f ? Visibility.Visible : Visibility.Hidden;
        }

        // O livro cai fechado no meio da tela; a capa gira na lombada e vira o lado esquerdo.
        private void Entrar(float t)
        {
            var queda = MenosMovimento.Ligado ? 1f : Animacao.Mola(Animacao.Parte(t, 0f, 0.35f));
            var abertura = Animacao.Suave(MenosMovimento.Ligado ? 1f : Animacao.Parte(t, 0.4f, 0.5f));
            _fundo.style.opacity = Animacao.Parte(t, 0f, 0.15f);
            _livro.Mover(-370f * (1f - abertura), -900f * (1f - queda));
            _livro.Girar(-9f * (1f - queda));
            _capa.Escalar(Mathf.Max(0f, Mathf.Cos(Mathf.PI * abertura)), 1f);
            _capa.style.visibility = abertura < 0.5f ? Visibility.Visible : Visibility.Hidden;
            _esquerda.Escalar(Mathf.Max(0f, -Mathf.Cos(Mathf.PI * abertura)), 1f);
        }
    }
}
