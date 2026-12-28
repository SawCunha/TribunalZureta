using System.Collections;
using System.Linq;
using System.Reflection;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.LowLevel;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;
using UnityEngine.UIElements;

namespace TribunalZureta.Testes
{
    /// <summary>Quase tudo é feito com apertos no teclado e no controle de mentira, que passam pela interface como os de verdade.</summary>
    public class TelaDeBotoesTestes
    {
        private MenuInicial _menu;
        private BotoesFalsos _botoes;
        private string[] _doJogador;
        private string _idiomaDoJogador;
        private bool _jaViuAbertura;
        private object _comandosDoJogador;

        // Sem janela em foco, a interface ignora teclado e controle. Só um campo interno da Unity muda isso.
        private static readonly PropertyInfo ComandosDaInterface = typeof(VisualElement).Assembly
            .GetType("UnityEngine.UIElements.UIElementsRuntimeUtility")
            ?.GetProperty("eventSystemUpdateMode", BindingFlags.Static | BindingFlags.Public | BindingFlags.NonPublic);

        private static string[] Todos() =>
            BotoesDeAcao.Acoes.SelectMany(a => new[] { BotoesDeAcao.De(a, Aparelho.Teclado), BotoesDeAcao.De(a, Aparelho.Controle) }).ToArray();

        [UnitySetUp]
        public IEnumerator Abrir()
        {
            Assert.IsNotNull(ComandosDaInterface, "A Unity mudou por dentro: os testes precisam de outro jeito de receber comandos sem foco.");
            _comandosDoJogador = ComandosDaInterface.GetValue(null);
            ComandosDaInterface.SetValue(null, System.Enum.Parse(ComandosDaInterface.PropertyType, "Always"));
            _botoes = new BotoesFalsos();
            _doJogador = Todos();
            BotoesDeAcao.Restaurar();
            _idiomaDoJogador = PlayerPrefs.HasKey("idioma") ? Opcoes.Idioma : null;
            Opcoes.Idioma = "pt-BR";
            _jaViuAbertura = Partida.JaViuAbertura;
            Partida.JaViuAbertura = true;
            yield return SceneManager.LoadSceneAsync("Menu");
            _menu = Object.FindAnyObjectByType<MenuInicial>();
            for (var i = 0; i < 60 && _menu.Tela == null; i++) yield return null;
            Assert.IsNotNull(_menu.Tela, "A tela não foi criada.");
            yield return new WaitForSecondsRealtime(0.8f);

            yield return Teclar(Key.DownArrow);
            yield return Teclar(Key.DownArrow);
            yield return Teclar(Key.Enter);
            Assert.IsTrue(Aberta("tela-opcoes"));
            yield return Teclar(Key.UpArrow);
            yield return Teclar(Key.RightArrow);
            Assert.AreEqual("aba-jogo", Foco);
            for (var i = 0; i < 6; i++) yield return Teclar(Key.DownArrow);
            Assert.AreEqual("botoes-da-partida", Foco);
            yield return Teclar(Key.Enter);
            Assert.IsTrue(Aberta("tela-botoes"));
            Assert.AreEqual("botao-falar-teclado", Foco);
        }

        [TearDown]
        public void Limpar()
        {
            var padrao = Todos();
            BotoesDeAcao.Restaurar();
            for (var i = 0; i < _doJogador.Length; i++)
                if (_doJogador[i] != padrao[i]) BotoesDeAcao.Definir(BotoesDeAcao.Acoes[i / 2], (Aparelho)(i % 2), _doJogador[i]);
            if (_idiomaDoJogador == null) PlayerPrefs.DeleteKey("idioma");
            else Opcoes.Idioma = _idiomaDoJogador;
            Opcoes.Salvar();
            Partida.JaViuAbertura = _jaViuAbertura;
            ComandosDaInterface.SetValue(null, _comandosDoJogador);
            _botoes.Dispose();
        }

        private string Foco => (_menu.Tela.focusController.focusedElement as VisualElement)?.name;
        private bool Aberta(string placa) => _menu.Tela.Q(placa).resolvedStyle.display == DisplayStyle.Flex;
        private bool Esperando => _menu.Tela.Q(className: "campo--espera") != null;
        private string Dica => _menu.Tela.Q<Label>("botoes-dica").text;
        private string Nome(string campo) => _menu.Tela.Q("botao-" + campo).Q<Label>().text;

        private IEnumerator Teclar(Key tecla)
        {
            InputSystem.QueueStateEvent(_botoes.Teclado, new KeyboardState(tecla));
            yield return null;
            yield return null;
            InputSystem.QueueStateEvent(_botoes.Teclado, new KeyboardState());
            yield return null;
            yield return null;
        }

        private IEnumerator Apertar(GamepadButton botao)
        {
            InputSystem.QueueStateEvent(_botoes.Controle, new GamepadState(botao));
            yield return null;
            yield return null;
            InputSystem.QueueStateEvent(_botoes.Controle, new GamepadState());
            yield return null;
            yield return null;
        }

        [UnityTest]
        public IEnumerator Teclado_TrocaOBotao_ENoConflitoAsDuasLinhasMudam()
        {
            Assert.AreEqual("V", Nome("falar-teclado"));
            yield return Teclar(Key.Enter);
            Assert.IsTrue(Esperando, "O aperto que confirmou virou a escolha.");
            Assert.AreEqual("Aperte o novo botão", Nome("falar-teclado"));
            StringAssert.StartsWith("Setas", Dica, "O aperto que confirmou contou como botão fixo.");

            yield return Teclar(Key.K);
            Assert.IsFalse(Esperando);
            Assert.AreEqual("k", BotoesDeAcao.De(AcaoRapida.Falar, Aparelho.Teclado));
            Assert.AreEqual("K", Nome("falar-teclado"));
            Assert.AreEqual("botao-falar-teclado", Foco);

            yield return Teclar(Key.Enter);
            yield return Teclar(Key.P); // de Provas
            Assert.AreEqual("P", Nome("falar-teclado"));
            Assert.AreEqual("K", Nome("provas-teclado"), "A outra ação do conflito não se atualizou.");
        }

        [UnityTest]
        public IEnumerator Controle_FazTudoSozinho()
        {
            yield return Apertar(GamepadButton.DpadRight);
            Assert.AreEqual("botao-falar-controle", Foco);
            yield return Apertar(GamepadButton.DpadDown);
            Assert.AreEqual("botao-escrever-controle", Foco);
            yield return Apertar(GamepadButton.South);
            Assert.IsTrue(Esperando);
            StringAssert.StartsWith("Setas", Dica, "O aperto que confirmou contou como botão fixo.");

            yield return Apertar(GamepadButton.South);
            Assert.IsTrue(Esperando);
            StringAssert.StartsWith("Este botão já", Dica);
            yield return Apertar(GamepadButton.DpadDown);
            Assert.IsTrue(Esperando);
            Assert.AreEqual("botao-escrever-controle", Foco, "O direcional navegou durante a espera.");

            yield return Apertar(GamepadButton.LeftShoulder); // de Artigos
            Assert.IsFalse(Esperando);
            Assert.AreEqual("leftShoulder", BotoesDeAcao.De(AcaoRapida.Escrever, Aparelho.Controle));
            Assert.AreEqual("buttonNorth", BotoesDeAcao.De(AcaoRapida.Artigos, Aparelho.Controle));

            yield return Apertar(GamepadButton.South);
            Assert.IsTrue(Esperando);
            yield return Apertar(GamepadButton.East);
            Assert.IsFalse(Esperando);
            Assert.IsTrue(Aberta("tela-botoes"), "Cancelar a espera fechou a placa.");
            yield return Apertar(GamepadButton.East);
            Assert.IsFalse(Aberta("tela-botoes"));
            Assert.AreEqual("botoes-da-partida", Foco);
        }

        [UnityTest]
        public IEnumerator BotaoFixo_AvisaEContinuaEsperando_EscCancela()
        {
            yield return Teclar(Key.Enter);
            foreach (var tecla in new[] { Key.S, Key.DownArrow, Key.Tab, Key.Space, Key.Enter })
            {
                yield return Teclar(tecla);
                Assert.IsTrue(Esperando, tecla.ToString());
                Assert.AreEqual("Este botão já move, confirma ou volta. Escolha outro.", Dica);
                Assert.AreEqual("botao-falar-teclado", Foco, tecla.ToString());
            }
            yield return Teclar(Key.Escape);
            Assert.IsFalse(Esperando);
            Assert.IsTrue(Aberta("tela-botoes"), "Cancelar a espera fechou a placa.");
            Assert.AreEqual("V", Nome("falar-teclado"));
            Assert.AreEqual("botao-falar-teclado", Foco);
            StringAssert.StartsWith("Setas", Dica);

            yield return Teclar(Key.Escape);
            Assert.IsFalse(Aberta("tela-botoes"));
            Assert.IsTrue(Aberta("tela-opcoes"));
            Assert.AreEqual("botoes-da-partida", Foco);
        }

        [UnityTest]
        public IEnumerator Setas_PercorremAsDuasColunas_RestaurarEVoltar()
        {
            yield return Teclar(Key.Enter);
            yield return Teclar(Key.K);
            Assert.AreEqual("K", Nome("falar-teclado"));
            yield return Teclar(Key.UpArrow);
            Assert.AreEqual("botao-falar-teclado", Foco);
            foreach (var acao in new[] { "escrever", "artigos", "provas", "depoimento", "segredo", "conversa" })
            {
                yield return Teclar(Key.DownArrow);
                Assert.AreEqual($"botao-{acao}-teclado", Foco);
                yield return Teclar(Key.RightArrow);
                Assert.AreEqual($"botao-{acao}-controle", Foco);
                yield return Teclar(Key.LeftArrow);
            }
            yield return Teclar(Key.RightArrow);
            yield return Teclar(Key.DownArrow);
            Assert.AreEqual("botoes-voltar", Foco);
            yield return Teclar(Key.LeftArrow);
            Assert.AreEqual("botoes-restaurar", Foco);
            yield return Teclar(Key.Enter);
            Assert.AreEqual("V", Nome("falar-teclado"));
            Assert.AreEqual("v", BotoesDeAcao.De(AcaoRapida.Falar, Aparelho.Teclado));
            yield return Teclar(Key.UpArrow);
            Assert.AreEqual("botao-segredo-teclado", Foco);
            yield return Teclar(Key.DownArrow);
            yield return Teclar(Key.RightArrow);
            yield return Teclar(Key.Enter);
            Assert.IsFalse(Aberta("tela-botoes"));
            Assert.AreEqual("botoes-da-partida", Foco);
        }

        [UnityTest]
        public IEnumerator SemControle_AvisaENaoEspera()
        {
            yield return Teclar(Key.RightArrow);
            yield return Teclar(Key.Enter);
            Assert.IsTrue(Esperando);
            var ligados = Gamepad.all.ToArray(); // o de mentira e os de quem está no computador
            foreach (var controle in ligados) InputSystem.RemoveDevice(controle);
            try
            {
                yield return null;
                yield return null;
                Assert.IsFalse(Esperando, "Desligar o controle deixou a tela esperando.");
                Assert.AreEqual("Nenhum controle ligado", _menu.Tela.Q<Label>("botoes-coluna-controle").text);
                yield return Teclar(Key.Enter);
                Assert.IsFalse(Esperando);
                Assert.AreEqual("Nenhum controle ligado", Dica);
            }
            finally
            {
                foreach (var controle in ligados) InputSystem.AddDevice(controle);
            }
            _botoes.Controle.MakeCurrent();
            yield return null;
            yield return null;
            Assert.AreEqual("Controle", _menu.Tela.Q<Label>("botoes-coluna-controle").text);
        }

        private void Mouse(EventType tipo, Vector2 lugar)
        {
            var evento = new Event { type = tipo, button = 0, mousePosition = lugar };
            using EventBase e = tipo == EventType.MouseDown ? PointerDownEvent.GetPooled(evento)
                : tipo == EventType.MouseUp ? PointerUpEvent.GetPooled(evento)
                : (EventBase)PointerMoveEvent.GetPooled(evento);
            _menu.Tela.panel.visualTree.SendEvent(e);
        }

        [UnityTest]
        public IEnumerator Mouse_EscolheECancela_EParadoNaoRoubaASelecao()
        {
            var provas = _menu.Tela.Q("botao-provas-teclado").worldBound.center;
            yield return Teclar(Key.Enter);
            Mouse(EventType.MouseMove, provas);
            yield return null;
            Assert.AreEqual("botao-falar-teclado", Foco, "O mouse mudou a seleção durante a espera.");
            Mouse(EventType.MouseDown, provas);
            Mouse(EventType.MouseUp, provas);
            yield return null;
            Assert.IsFalse(Esperando, "Clicar devia só cancelar a espera.");

            Mouse(EventType.MouseDown, provas);
            Mouse(EventType.MouseUp, provas);
            yield return null;
            Assert.AreEqual("botao-provas-teclado", Foco);
            Assert.IsTrue(Esperando);
            yield return Teclar(Key.K);
            Assert.AreEqual("K", Nome("provas-teclado"));

            // Sem tirar o mouse do lugar, sai e entra de novo pelo teclado.
            yield return Teclar(Key.Escape);
            Assert.AreEqual("botoes-da-partida", Foco);
            yield return Teclar(Key.Enter);
            Assert.AreEqual("botao-falar-teclado", Foco);
            Mouse(EventType.MouseMove, new Vector2(2, 2));
        }

        [UnityTest]
        public IEnumerator Textos_CabemNosTresIdiomas()
        {
            var palco = _menu.Tela.Q("palco").worldBound;
            foreach (var idioma in Textos.Idiomas)
            {
                Opcoes.Idioma = idioma;
                _menu.SendMessage("Traduzir");
                yield return null;
                yield return null;
                foreach (var tela in new[] { "tela-botoes", "tela-opcoes" })
                {
                    var placa = _menu.Tela.Q(tela)[0].worldBound;
                    Assert.IsTrue(placa.yMin >= palco.yMin && placa.yMax <= palco.yMax, $"{idioma}, {tela}: {placa}");
                }
                _menu.Tela.Q("tela-botoes").Query<TextElement>().ForEach(t =>
                {
                    if (string.IsNullOrEmpty(t.text)) return;
                    Assert.IsFalse(t.text.StartsWith("#") || t.text.StartsWith("acao.") || t.text.StartsWith("botoes."), t.text);
                    var largura = t.MeasureTextSize(t.text, 0, VisualElement.MeasureMode.Undefined, 0, VisualElement.MeasureMode.Undefined).x;
                    Assert.LessOrEqual(largura, t.contentRect.width + 1f, $"{idioma}: \"{t.text}\" não cabe.");
                });
            }
        }
    }
}
