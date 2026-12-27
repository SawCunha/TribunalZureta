using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UIElements;

namespace TribunalZureta
{
    /// <summary>Placa que mostra e troca os botões das ações rápidas (<see cref="BotoesDeAcao"/>).</summary>
    public sealed class TelaDeBotoes
    {
        private const int NomeCurto = 7; // letras que cabem no tamanho normal

        private sealed class Campo
        {
            public AcaoRapida Acao;
            public Aparelho Aparelho;
            public Button Botao;
            public Label Nome;
        }

        private readonly List<Campo> _campos = new List<Campo>(); // teclado e controle de cada ação, em sequência
        private readonly Label _dica, _colunaDoControle;
        private readonly Button _restaurar, _voltar;
        private readonly Action _aoMudar;
        private Campo _esperando;
        private int _desde, _fim = -10; // quadros em que a espera começou e terminou
        private Gamepad _controle;
        private string _chaveDaDica = "botoes.dica";

        /// <param name="aoMudar">Dá um retorno sonoro.</param>
        public TelaDeBotoes(VisualElement raiz, Action aoMudar)
        {
            _aoMudar = aoMudar;
            _dica = raiz.Q<Label>("botoes-dica");
            _colunaDoControle = raiz.Q<Label>("botoes-coluna-controle");
            _restaurar = raiz.Q<Button>("botoes-restaurar");
            _voltar = raiz.Q<Button>("botoes-voltar");

            var linhas = raiz.Q("botoes-linhas");
            foreach (var acao in BotoesDeAcao.Acoes) linhas.Add(CriarLinha(acao));
            _restaurar.clicked += Restaurar;
            Navegacao.Guiar(_restaurar, direcao => direcao switch
            {
                NavigationMoveEvent.Direction.Up => _campos[_campos.Count - 2].Botao,
                NavigationMoveEvent.Direction.Right => _voltar,
                _ => null
            });
            Navegacao.Guiar(_voltar, direcao => direcao switch
            {
                NavigationMoveEvent.Direction.Up => _campos[_campos.Count - 1].Botao,
                NavigationMoveEvent.Direction.Left => _restaurar,
                _ => null
            });

            // O botão que está sendo escolhido também chega aqui como comando da interface.
            raiz.RegisterCallback<NavigationMoveEvent>(Barrar, TrickleDown.TrickleDown);
            raiz.RegisterCallback<NavigationSubmitEvent>(Barrar, TrickleDown.TrickleDown);
            raiz.RegisterCallback<KeyDownEvent>(Barrar, TrickleDown.TrickleDown);
            raiz.RegisterCallback<PointerDownEvent>(e =>
            {
                if (!CancelarEspera()) return;
                e.StopImmediatePropagation();
                raiz.focusController.IgnoreEvent(e);
            }, TrickleDown.TrickleDown);
            Traduzir();
        }

        public bool Esperando => _esperando != null;

        /// <summary>Prepara a placa para abrir.</summary>
        /// <returns>O primeiro campo, para receber a seleção.</returns>
        public Focusable Mostrar()
        {
            CancelarEspera();
            Avisar("botoes.dica");
            Traduzir();
            return _campos[0].Botao;
        }

        /// <summary>Refaz os textos que dependem do botão ou do aparelho; os fixos são traduzidos por <see cref="Textos.Traduzir"/>.</summary>
        public void Traduzir()
        {
            _controle = Gamepad.current;
            _colunaDoControle.text = Textos.De(_controle == null ? "botoes.sem-controle" : "botoes.controle");
            _colunaDoControle.EnableInClassList("botoes-coluna--sem", _controle == null);
            _dica.text = Textos.De(_chaveDaDica);
            foreach (var campo in _campos) MostrarNome(campo);
        }

        /// <summary>Uma vez por quadro: recebe o botão escolhido e percebe o controle ligado ou desligado.</summary>
        public void Atualizar()
        {
            if (_controle != Gamepad.current)
            {
                if (Gamepad.current == null && _esperando?.Aparelho == Aparelho.Controle) CancelarEspera();
                Traduzir();
            }
            // O aperto que confirmou o campo ainda vale neste quadro: ele não é a escolha.
            if (_esperando == null || Time.frameCount <= _desde) return;

            var botao = BotoesDeAcao.Escolhido(_esperando.Aparelho);
            if (botao != null)
            {
                BotoesDeAcao.Definir(_esperando.Acao, _esperando.Aparelho, botao);
                Terminar();
                _aoMudar();
            }
            else if (ApertouFixo(_esperando.Aparelho)) Avisar("botoes.fixo");
        }

        /// <returns>False se nenhum campo esperava um botão.</returns>
        public bool CancelarEspera()
        {
            if (_esperando == null) return false;
            Terminar();
            return true;
        }

        private VisualElement CriarLinha(AcaoRapida acao)
        {
            var id = acao.ToString().ToLowerInvariant();
            var linha = new VisualElement { name = "linha-" + id };
            linha.AddToClassList("acao");

            var simbolo = new VisualElement { pickingMode = PickingMode.Ignore };
            simbolo.AddToClassList("acao-simbolo");
            simbolo.style.backgroundImage = Boneco.Imagem("Acoes/" + id);
            linha.Add(simbolo);

            var nome = new Label("#acao." + id) { pickingMode = PickingMode.Ignore };
            nome.AddToClassList("acao-nome");
            linha.Add(nome);

            linha.Add(CriarCampo(acao, Aparelho.Teclado, id));
            linha.Add(CriarCampo(acao, Aparelho.Controle, id));
            return linha;
        }

        private Button CriarCampo(AcaoRapida acao, Aparelho aparelho, string id)
        {
            var sufixo = aparelho.ToString().ToLowerInvariant();
            var campo = new Campo
            {
                Acao = acao,
                Aparelho = aparelho,
                Botao = new Button { name = $"botao-{id}-{sufixo}" },
                Nome = new Label { pickingMode = PickingMode.Ignore }
            };
            campo.Botao.AddToClassList("campo");
            campo.Nome.AddToClassList("tecla");
            campo.Nome.AddToClassList("tecla--" + sufixo);
            campo.Botao.Add(campo.Nome);
            campo.Botao.clicked += () => Esperar(campo);

            var i = _campos.Count;
            _campos.Add(campo);
            Navegacao.Guiar(campo.Botao, direcao => direcao switch
            {
                NavigationMoveEvent.Direction.Up => i >= 2 ? _campos[i - 2].Botao : null,
                NavigationMoveEvent.Direction.Down => i + 2 < _campos.Count ? _campos[i + 2].Botao : i % 2 == 0 ? _restaurar : _voltar,
                NavigationMoveEvent.Direction.Left => i % 2 == 1 ? _campos[i - 1].Botao : null,
                NavigationMoveEvent.Direction.Right => i % 2 == 0 ? _campos[i + 1].Botao : null,
                _ => null
            });
            return campo.Botao;
        }

        private void Esperar(Campo campo)
        {
            if (campo.Aparelho == Aparelho.Controle && Gamepad.current == null)
            {
                Avisar("botoes.sem-controle");
                return;
            }
            _esperando = campo;
            _desde = Time.frameCount;
            Avisar("botoes.dica");
            MostrarNome(campo);
            _aoMudar();
        }

        private void Terminar()
        {
            _esperando = null;
            _fim = Time.frameCount;
            Avisar("botoes.dica");
            Traduzir(); // todos: num conflito, duas ações mudam
        }

        private void Restaurar()
        {
            BotoesDeAcao.Restaurar();
            Avisar("botoes.dica");
            Traduzir();
            _aoMudar();
        }

        private void MostrarNome(Campo campo)
        {
            var espera = campo == _esperando;
            var semControle = campo.Aparelho == Aparelho.Controle && _controle == null;
            var nome = espera ? Textos.De("botoes.esperando") : semControle ? "–" : BotoesDeAcao.Nome(campo.Acao, campo.Aparelho);
            campo.Nome.text = nome;
            campo.Nome.EnableInClassList("tecla--longa", !espera && nome.Length > NomeCurto);
            campo.Botao.EnableInClassList("campo--espera", espera);
            campo.Botao.EnableInClassList("campo--sem", semControle);
        }

        private void Avisar(string chave)
        {
            _chaveDaDica = chave;
            _dica.text = Textos.De(chave);
            _dica.EnableInClassList("botoes-dica--alerta", chave != "botoes.dica");
        }

        // O quadro seguinte também conta: a interface pode receber o aperto só depois da escolha.
        private void Barrar(EventBase e)
        {
            if (!Esperando && Time.frameCount > _fim + 1) return;
            e.StopImmediatePropagation();
            ((VisualElement)e.currentTarget).focusController.IgnoreEvent(e);
        }

        // Voltar fica de fora: ele cancela a espera.
        private static bool ApertouFixo(Aparelho aparelho)
        {
            if (aparelho == Aparelho.Controle)
            {
                var controle = Gamepad.current;
                return controle != null && (controle.buttonSouth.wasPressedThisFrame
                    || controle.startButton.wasPressedThisFrame || controle.selectButton.wasPressedThisFrame
                    || controle.dpad.up.wasPressedThisFrame || controle.dpad.down.wasPressedThisFrame
                    || controle.dpad.left.wasPressedThisFrame || controle.dpad.right.wasPressedThisFrame);
            }
            var teclado = Keyboard.current;
            if (teclado == null || teclado.escapeKey.wasPressedThisFrame) return false;
            foreach (var tecla in teclado.allKeys)
                if (tecla != null && tecla.wasPressedThisFrame) return true;
            return false;
        }
    }
}
