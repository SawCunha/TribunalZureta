using System;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.Controls;
using UnityEngine.UIElements;

namespace TribunalZureta
{
    /// <summary>As ações rápidas em fichas, cada uma com o seu botão. Só funciona a ação que alguém ligou; as outras ficam apagadas.</summary>
    public sealed class BarraDeAcoes
    {
        private sealed class Ficha
        {
            public Button Corpo;
            public Label Botao;
            public Action Dono;
        }

        private readonly VisualElement _raiz, _aoLado;
        private readonly Ficha[] _fichas = new Ficha[BotoesDeAcao.Acoes.Count];
        private bool _suspensa;
        private AcaoRapida? _menos;
        private Aparelho _aparelho;
        private Keyboard _teclado;
        private Gamepad _controle;
        private int _versao;

        /// <param name="ligarFoco">Som e seleção da tela; o segundo valor diz se passar o mouse já seleciona.</param>
        /// <param name="aoLado">Quem recebe a seleção à direita da última ficha.</param>
        public BarraDeAcoes(VisualElement raiz, Action<VisualElement, bool> ligarFoco, VisualElement aoLado)
        {
            _raiz = raiz;
            _aoLado = aoLado;
            foreach (var acao in BotoesDeAcao.Acoes) CriarFicha(acao, ligarFoco);
            Navegacao.Guiar(aoLado, d => d == NavigationMoveEvent.Direction.Left ? Vizinha(_fichas.Length, -1) : null);

            // Quem chegou até aqui pelo controle já vê os botões dele.
            if (Gamepad.current != null && (Keyboard.current == null || Gamepad.current.lastUpdateTime > Keyboard.current.lastUpdateTime)) _aparelho = Aparelho.Controle;
            MostrarBotoes();
        }

        /// <summary>A primeira ficha que funciona, ou null.</summary>
        public VisualElement Primeira => Vizinha(-1, 1);

        /// <summary>Diz o que a ação faz. O botão rápido, o clique e o confirmar chamam a mesma coisa; null apaga a ficha.</summary>
        public void Ligar(AcaoRapida acao, Action dono)
        {
            var ficha = _fichas[(int)acao];
            ficha.Dono = dono;
            var tinhaFoco = _raiz.focusController?.focusedElement == ficha.Corpo;
            ficha.Corpo.SetEnabled(dono != null);
            if (dono == null && tinhaFoco) (Primeira ?? _aoLado).Focus();
        }

        /// <summary>Tira da barra a ação que esta partida não usa. As outras ocupam o lugar dela.</summary>
        public void Mostrar(AcaoRapida acao, bool visivel)
        {
            if (!visivel) Ligar(acao, null);
            _fichas[(int)acao].Corpo.style.display = visivel ? DisplayStyle.Flex : DisplayStyle.None;
        }

        /// <summary>True recusa o clique ou o confirmar numa ficha. Os botões rápidos não passam por aqui. Null aceita todos.</summary>
        public Func<bool> IgnorarToque { get; set; }

        /// <summary>Nenhuma ação vale até <see cref="Retomar"/>.</summary>
        /// <param name="menos">A única que continua valendo, como a que fecha o que ela mesma abriu.</param>
        public void Suspender(AcaoRapida? menos = null)
        {
            _suspensa = true;
            _menos = menos;
        }

        public void Retomar() => _suspensa = false;

        /// <summary>Chame a cada quadro, mesmo suspensa: ela também acompanha o aparelho em uso.</summary>
        public void Atualizar()
        {
            var aparelho = EmUso();
            if (aparelho != _aparelho || _versao != BotoesDeAcao.Versao || _teclado != Keyboard.current || _controle != Gamepad.current)
            {
                _aparelho = aparelho;
                MostrarBotoes();
            }

            if (Digitando()) return;
            for (var i = 0; i < _fichas.Length; i++)
            {
                var acao = (AcaoRapida)i;
                if (!Vale(acao) || !BotoesDeAcao.Apertou(acao)) continue;
                Acionar(acao);
                return; // a ação pode ter suspendido as outras
            }
        }

        private bool Vale(AcaoRapida acao) => _fichas[(int)acao].Dono != null && (!_suspensa || acao == _menos);

        private void Acionar(AcaoRapida acao)
        {
            if (Vale(acao)) _fichas[(int)acao].Dono();
        }

        private bool Digitando()
        {
            for (var alvo = _raiz.focusController?.focusedElement as VisualElement; alvo != null; alvo = alvo.parent)
                if (alvo is TextField) return true;
            return false;
        }

        // Só botão apertado conta: alavanca e sensores do controle mandam sinais mesmo parados.
        private Aparelho EmUso()
        {
            var teclado = Keyboard.current;
            var controle = Gamepad.current;
            if (controle == null) return Aparelho.Teclado;
            if (teclado == null) return Aparelho.Controle;
            if (teclado.anyKey.wasPressedThisFrame) return Aparelho.Teclado;
            var botoes = controle.allControls;
            for (var i = 0; i < botoes.Count; i++)
                if (botoes[i] is ButtonControl botao && botao.wasPressedThisFrame) return Aparelho.Controle;
            return _aparelho;
        }

        private void MostrarBotoes()
        {
            _teclado = Keyboard.current;
            _controle = Gamepad.current;
            _versao = BotoesDeAcao.Versao;
            for (var i = 0; i < _fichas.Length; i++)
            {
                var botao = _fichas[i].Botao;
                botao.text = BotoesDeAcao.Nome((AcaoRapida)i, _aparelho);
                botao.EnableInClassList("ficha-botao--controle", _aparelho == Aparelho.Controle);
                botao.EnableInClassList("ficha-botao--longo", botao.text.Length > 3); // "Page Down"
            }
        }

        private void CriarFicha(AcaoRapida acao, Action<VisualElement, bool> ligarFoco)
        {
            var nome = acao.ToString().ToLowerInvariant();
            var corpo = new Button { name = "acao-" + nome };
            corpo.AddToClassList("ficha");
            corpo.clicked += () => { if (IgnorarToque?.Invoke() != true) Acionar(acao); };

            var desenho = new VisualElement { pickingMode = PickingMode.Ignore };
            desenho.AddToClassList("ficha-desenho");
            corpo.Add(desenho);
            var simbolo = new VisualElement { pickingMode = PickingMode.Ignore };
            simbolo.AddToClassList("ficha-simbolo");
            simbolo.style.backgroundImage = Boneco.Imagem("Acoes/" + nome);
            desenho.Add(simbolo);
            var botao = new Label { name = "botao-" + nome, pickingMode = PickingMode.Ignore };
            botao.AddToClassList("ficha-botao");
            desenho.Add(botao);
            var rotulo = new Label(Textos.De("acao." + nome)) { name = "nome-" + nome, pickingMode = PickingMode.Ignore };
            rotulo.AddToClassList("ficha-nome");
            corpo.Add(rotulo);

            corpo.SetEnabled(false);
            _raiz.Add(corpo);
            _fichas[(int)acao] = new Ficha { Corpo = corpo, Botao = botao };
            ligarFoco(corpo, true);
            Navegacao.Guiar(corpo, d =>
                d == NavigationMoveEvent.Direction.Left ? Vizinha((int)acao, -1)
                : d == NavigationMoveEvent.Direction.Right ? Vizinha((int)acao, 1) ?? _aoLado : null);
        }

        // Pula as apagadas.
        private VisualElement Vizinha(int de, int passo)
        {
            for (var i = de + passo; i >= 0 && i < _fichas.Length; i += passo)
                if (_fichas[i].Dono != null) return _fichas[i].Corpo;
            return null;
        }
    }
}
