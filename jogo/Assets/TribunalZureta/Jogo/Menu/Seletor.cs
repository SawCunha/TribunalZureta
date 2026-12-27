using System;
using UnityEngine.UIElements;

namespace TribunalZureta
{
    /// <summary>Linha de opções: esquerda e direita trocam o valor, no teclado, no controle ou nas setas com o mouse.</summary>
    [UxmlElement]
    public partial class Seletor : VisualElement
    {
        private readonly Label _rotulo = new Label();
        private readonly Label _valor = new Label();
        private Action _acao;
        private string[] _valores = Array.Empty<string>();

        public event Action<int> Mudou;

        public int Indice { get; private set; }
        public string Valor => _valor.text;

        [UxmlAttribute]
        public string Rotulo
        {
            get => _rotulo.text;
            set => _rotulo.text = value;
        }

        public Seletor()
        {
            focusable = true;
            AddToClassList("seletor");
            _rotulo.AddToClassList("seletor-rotulo");
            _valor.AddToClassList("seletor-valor");
            Add(_rotulo);
            Add(CriarSeta("<", -1));
            Add(_valor);
            Add(CriarSeta(">", 1));
            RegisterCallback<NavigationMoveEvent>(AoMover);
            RegisterCallback<NavigationSubmitEvent>(_ => Confirmar());
            _valor.RegisterCallback<ClickEvent>(_ => _acao?.Invoke());
        }

        private void Confirmar()
        {
            if (_acao != null) _acao();
            else Avancar(1);
        }

        /// <summary>Troca a lista e o valor atual sem avisar <see cref="Mudou"/>.</summary>
        public void Definir(string[] valores, int indice)
        {
            _acao = null;
            RemoveFromClassList("seletor--acao");
            _valores = valores;
            Indice = indice;
            _valor.text = valores[indice];
        }

        /// <summary>Vira um botão: sem setas, e confirmar ou clicar executa a ação.</summary>
        public void DefinirAcao(string texto, Action acao)
        {
            _valores = Array.Empty<string>();
            _acao = acao;
            _valor.text = texto;
            AddToClassList("seletor--acao");
        }

        private Label CriarSeta(string texto, int passo)
        {
            var seta = new Label(texto);
            seta.AddToClassList("seletor-seta");
            seta.RegisterCallback<ClickEvent>(_ => Avancar(passo));
            return seta;
        }

        private void AoMover(NavigationMoveEvent e)
        {
            var passo = e.direction == NavigationMoveEvent.Direction.Left ? -1 : e.direction == NavigationMoveEvent.Direction.Right ? 1 : 0;
            if (passo == 0) return;
            Avancar(passo);
            e.StopPropagation();
            focusController.IgnoreEvent(e); // o foco fica nesta linha
        }

        private void Avancar(int passo)
        {
            if (_valores.Length < 2) return;
            Indice = (Indice + passo + _valores.Length) % _valores.Length;
            _valor.text = _valores[Indice];
            Mudou?.Invoke(Indice);
        }
    }
}
