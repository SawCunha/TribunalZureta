using System.Collections;
using System.Collections.Generic;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;
using UnityEngine.UIElements;

namespace TribunalZureta.Testes
{
    public class OpcoesDeTelaTestes
    {
        private MenuInicial _menu;
        private TelaSimulada _tela;
        private List<EscolhaDeTela> _guardadas;
        private bool _jaViuAbertura;
        private string _idioma;
        private int? _vsync;

        [UnitySetUp]
        public IEnumerator Abrir()
        {
            _idioma = PlayerPrefs.HasKey("idioma") ? Opcoes.Idioma : null;
            Opcoes.Idioma = "pt-BR";
            _jaViuAbertura = Partida.JaViuAbertura;
            Partida.JaViuAbertura = true;
            _vsync = PlayerPrefs.HasKey("vsync") ? PlayerPrefs.GetInt("vsync") : (int?)null;
            PlayerPrefs.DeleteKey("vsync");
            _tela = new TelaSimulada();
            _guardadas = new List<EscolhaDeTela>();
            TelaDoJogo.Controle = new ControleDeTela(_tela, default, _guardadas.Add, () => { });
            yield return SceneManager.LoadSceneAsync("Menu");
            _menu = Object.FindAnyObjectByType<MenuInicial>();
            for (var i = 0; i < 60 && _menu.Tela == null; i++) yield return null;
            yield return new WaitForSecondsRealtime(0.8f);
            yield return Apertar("opcoes");
            yield return Apertar("aba-tela");
        }

        [TearDown]
        public void Devolver()
        {
            Time.timeScale = 1f;
            TelaDoJogo.Controle = null;
            if (_vsync == null) PlayerPrefs.DeleteKey("vsync");
            else PlayerPrefs.SetInt("vsync", _vsync.Value);
            RitmoDeQuadros.Recalcular();
            Partida.JaViuAbertura = _jaViuAbertura;
            if (_idioma == null) PlayerPrefs.DeleteKey("idioma");
            else Opcoes.Idioma = _idioma;
            Opcoes.Salvar();
        }

        private string Foco => (_menu.Tela.focusController.focusedElement as VisualElement)?.name;
        private bool Perguntando => _menu.Tela.Q("tela-confirmar").resolvedStyle.display == DisplayStyle.Flex;
        private Seletor Linha(string nome) => _menu.Tela.Q<Seletor>(nome);

        private IEnumerator Apertar(string nome)
        {
            var botao = _menu.Tela.Q(nome);
            Assert.IsTrue(botao.enabledInHierarchy, nome + " está desligado.");
            botao.Focus();
            using (var e = NavigationSubmitEvent.GetPooled())
            {
                e.target = botao;
                botao.SendEvent(e);
            }
            yield return null;
            yield return null;
        }

        private IEnumerator Mover(NavigationMoveEvent.Direction direcao)
        {
            var alvo = (VisualElement)_menu.Tela.focusController.focusedElement;
            using (var e = NavigationMoveEvent.GetPooled(direcao))
            {
                e.target = alvo;
                alvo.SendEvent(e);
            }
            yield return null;
            yield return null;
        }

        [UnityTest]
        public IEnumerator Resolucao_SoTrocaAoAplicar_EConfirmarGuarda()
        {
            Linha("resolucao").Focus();
            yield return Mover(NavigationMoveEvent.Direction.Right);
            StringAssert.StartsWith("1600 × 900", Linha("resolucao").Valor);
            Assert.AreEqual(0, _tela.Trocas, "Olhar a lista mexeu na tela.");
            yield return Mover(NavigationMoveEvent.Direction.Down);
            Assert.AreEqual("resolucao-aplicar", Foco);
            yield return Apertar("resolucao-aplicar");
            Assert.IsTrue(Perguntando);
            Assert.AreEqual("tela-desfazer", Foco);
            Assert.AreEqual(new Tamanho(1600, 900), _tela.Tamanho);
            Assert.IsEmpty(_guardadas);
            yield return Mover(NavigationMoveEvent.Direction.Right);
            Assert.AreEqual("tela-manter", Foco);
            yield return Apertar("tela-manter");
            Assert.IsFalse(Perguntando);
            Assert.AreEqual("resolucao", Foco);
            Assert.AreEqual(1, _guardadas.Count);
            Assert.AreEqual(new Tamanho(1600, 900), _tela.Tamanho);
            Assert.IsFalse(_menu.Tela.Q("resolucao-aplicar").enabledSelf);
        }

        [UnityTest]
        public IEnumerator VSync_VemLigado_EMudaNaHora_SemPerguntar()
        {
            _tela.Hz = 60;
            RitmoDeQuadros.Recalcular();
            Assert.AreEqual("Ligado", Linha("vsync").Valor);
            Assert.AreEqual(2, QualitySettings.vSyncCount);
            Linha("vsync").Focus();
            yield return Mover(NavigationMoveEvent.Direction.Right);
            Assert.AreEqual("Desligado", Linha("vsync").Valor);
            Assert.IsFalse(Opcoes.VSync);
            Assert.AreEqual(0, QualitySettings.vSyncCount);
            Assert.AreEqual(30, Application.targetFrameRate);
            Assert.IsFalse(Perguntando);
            Assert.AreEqual("vsync", Foco);
            yield return Apertar("vsync");
            Assert.AreEqual("Ligado", Linha("vsync").Valor);
            Assert.AreEqual(2, QualitySettings.vSyncCount);
        }

        [UnityTest]
        public IEnumerator Voltar_DesfazATroca()
        {
            Linha("modo-de-tela").Focus();
            yield return Mover(NavigationMoveEvent.Direction.Right);
            Assert.IsTrue(Perguntando);
            Assert.IsTrue(_tela.EmJanela);
            using (var e = NavigationCancelEvent.GetPooled())
            {
                e.target = _menu.Tela.Q("tela-desfazer");
                _menu.Tela.Q("tela-desfazer").SendEvent(e);
            }
            yield return null;
            yield return null;
            Assert.IsFalse(Perguntando);
            Assert.IsFalse(_tela.EmJanela);
            Assert.AreEqual("Tela cheia", Linha("modo-de-tela").Valor);
            Assert.AreEqual("modo-de-tela", Foco);
            Assert.IsEmpty(_guardadas);
        }

        [UnityTest]
        public IEnumerator SemResposta_DesfazEm15Segundos_MesmoComOJogoParado()
        {
            var semFoco = Application.runInBackground;
            Time.timeScale = 0f;
            yield return Apertar("modo-de-tela");
            Assert.IsTrue(Perguntando);
            Assert.IsTrue(Application.runInBackground, "Sem foco, a contagem pararia.");
            yield return new WaitForSecondsRealtime(12f);
            Assert.IsTrue(Perguntando);
            for (var limite = Time.realtimeSinceStartup + 6f; Perguntando && Time.realtimeSinceStartup < limite;) yield return null;
            Assert.IsFalse(Perguntando);
            Assert.IsFalse(_tela.EmJanela);
            Assert.AreEqual("modo-de-tela", Foco);
            yield return null;
            Assert.AreEqual(semFoco, Application.runInBackground);
        }

        [UnityTest]
        public IEnumerator AltEnter_AOpcaoAcompanha()
        {
            yield return new WaitForSecondsRealtime(1.2f); // a abertura da tela assenta
            _tela.EmJanela = true;
            for (var limite = Time.realtimeSinceStartup + 4f; Linha("modo-de-tela").Valor != "Janela" && Time.realtimeSinceStartup < limite;) yield return null;
            Assert.AreEqual("Janela", Linha("modo-de-tela").Valor);
            StringAssert.StartsWith("1600 × 900", Linha("resolucao").Valor);
            Assert.IsFalse(Perguntando);
            Assert.AreEqual(1, _guardadas.Count);
        }

        [UnityTest]
        public IEnumerator TodoTexto_CabeNosQuatroIdiomas()
        {
            _tela.Monitor = new MonitorDoPc(new Tamanho(3840, 2160), default, null);
            _tela.Tamanho = new Tamanho(3840, 2160);
            TelaDoJogo.Controle = new ControleDeTela(_tela, default, _guardadas.Add, () => { });
            foreach (var idioma in Textos.Idiomas)
            {
                Opcoes.Idioma = idioma;
                _menu.SendMessage("AoMudarIdioma");
                yield return Apertar("modo-de-tela"); // a placa aberta também mede as linhas de trás
                foreach (var nome in new[] { "modo-de-tela", "resolucao", "resolucao-aplicar", "vsync", "tela-confirmar" })
                    _menu.Tela.Q(nome).Query<TextElement>().ForEach(t => Conferir(t, idioma));
                Assert.LessOrEqual(_menu.Tela.Q("vsync").worldBound.yMax, _menu.Tela.Q("este-pc").worldBound.yMin, idioma);
                yield return Apertar("tela-desfazer");
                Conferir(Linha("modo-de-tela").Q<TextElement>(className: "seletor-valor"), idioma);
                Conferir(Linha("resolucao").Q<TextElement>(className: "seletor-valor"), idioma);
            }
        }

        private static void Conferir(TextElement t, string idioma)
        {
            if (t.ClassListContains("seletor-seta")) return;
            var quebra = t.ClassListContains("placa-texto");
            var tamanho = t.MeasureTextSize(t.text, quebra ? t.contentRect.width : 0, quebra ? VisualElement.MeasureMode.Exactly : VisualElement.MeasureMode.Undefined, 0, VisualElement.MeasureMode.Undefined);
            Assert.LessOrEqual(tamanho.x, t.contentRect.width + 1f, $"{idioma}: \"{t.text}\" não cabe.");
            Assert.LessOrEqual(tamanho.y, t.parent.contentRect.height + 1f, $"{idioma}: \"{t.text}\" passa da altura.");
        }
    }
}
