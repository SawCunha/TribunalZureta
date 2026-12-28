using System;
using System.Collections;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;
using UnityEngine.UIElements;
using Object = UnityEngine.Object;

namespace TribunalZureta.Testes
{
    public class EstePcTestes
    {
        private MenuInicial _menu;
        private SituacaoDoPc _situacao;
        private bool _novidade, _copia, _jaViuAbertura;
        private int _refez, _copiou;
        private string _idioma;
        private CargaDaIA _carga;
        private Func<SituacaoDoPc> _ler;
        private Func<bool> _tirar, _copiar;
        private Action _refazer;
        private Func<CargaDaIA> _lerCarga;

        [UnitySetUp]
        public IEnumerator Abrir()
        {
            _idioma = PlayerPrefs.HasKey("idioma") ? Opcoes.Idioma : null;
            Opcoes.Idioma = "pt-BR";
            _jaViuAbertura = Partida.JaViuAbertura;
            Partida.JaViuAbertura = true;
            (_situacao, _novidade, _copia, _refez, _copiou, _carga) = (default, false, true, 0, 0, CargaDaIA.Parada);
            (_ler, _tirar, _refazer, _copiar, _lerCarga) = (EstePc.Ler, EstePc.TirarNovidade, EstePc.Refazer, EstePc.Copiar, MenuInicial.LerCarga);
            EstePc.Ler = () => _situacao;
            EstePc.TirarNovidade = () =>
            {
                var havia = _novidade;
                _novidade = false;
                return havia;
            };
            EstePc.Refazer = () => _refez++;
            EstePc.Copiar = () =>
            {
                _copiou++;
                return _copia;
            };
            MenuInicial.LerCarga = () => _carga;
            yield return SceneManager.LoadSceneAsync("Menu");
            _menu = Object.FindAnyObjectByType<MenuInicial>();
            for (var i = 0; i < 60 && _menu.Tela == null; i++) yield return null;
            yield return new WaitForSecondsRealtime(0.8f);
        }

        [TearDown]
        public void Devolver()
        {
            (EstePc.Ler, EstePc.TirarNovidade, EstePc.Refazer, EstePc.Copiar, MenuInicial.LerCarga) = (_ler, _tirar, _refazer, _copiar, _lerCarga);
            Partida.JaViuAbertura = _jaViuAbertura;
            if (_idioma == null) PlayerPrefs.DeleteKey("idioma");
            else Opcoes.Idioma = _idioma;
            Opcoes.Salvar();
        }

        private static ConferenciaDoPc Achou(ResultadoDoPc resultado, double segundos = 1.2) =>
            new ConferenciaDoPc { Chave = "a", Resultado = resultado, Segundos = segundos, PartesPorSegundo = 40 };

        private string Texto(string nome) => _menu.Tela.Q<Label>(nome).text;
        private bool Visivel(string nome) => _menu.Tela.Q(nome).resolvedStyle.display == DisplayStyle.Flex;
        private string Foco => (_menu.Tela.focusController.focusedElement as VisualElement)?.name;

        private IEnumerator Apertar(string nome)
        {
            var botao = _menu.Tela.Q<Button>(nome);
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

        private IEnumerator AbrirAbaTela()
        {
            yield return Apertar("opcoes");
            yield return Apertar("aba-tela");
            Assert.IsTrue(Visivel("painel-tela"));
        }

        [UnityTest]
        public IEnumerator Recado_ApareceNoMenu_SemTirarASelecao_ENemDuranteOCarregamento()
        {
            Assert.IsFalse(Visivel("recado-do-pc"));
            _carga = CargaDaIA.Abrindo;
            yield return null;
            (_situacao, _novidade) = (new SituacaoDoPc(false, Achou(ResultadoDoPc.Lento, 3.4)), true);
            yield return null;
            yield return null;
            Assert.IsFalse(Visivel("recado-do-pc"), "O recado saiu atrás da tela de carregamento.");
            _carga = CargaDaIA.Parada;
            for (var limite = Time.realtimeSinceStartup + 5f; !Visivel("recado-do-pc") && Time.realtimeSinceStartup < limite;) yield return null;
            Assert.IsTrue(Visivel("recado-do-pc"));
            StringAssert.StartsWith("Vai rodar", Texto("recado-do-pc"));
            Assert.AreEqual("jogar", Foco, "O recado mexeu na seleção.");
            Assert.AreEqual(PickingMode.Ignore, _menu.Tela.Q("recado-do-pc").pickingMode);
        }

        [UnityTest]
        public IEnumerator AbaTela_FuncionaSemMouse()
        {
            yield return AbrirAbaTela();
            foreach (var (direcao, foco) in new[]
            {
                (NavigationMoveEvent.Direction.Down, "modo-de-tela"), (NavigationMoveEvent.Direction.Down, "resolucao"),
                (NavigationMoveEvent.Direction.Down, "vsync"), (NavigationMoveEvent.Direction.Down, "conferir-pc"), (NavigationMoveEvent.Direction.Left, "conferir-pc"),
                (NavigationMoveEvent.Direction.Right, "copiar-diagnostico"), (NavigationMoveEvent.Direction.Right, "copiar-diagnostico"),
                (NavigationMoveEvent.Direction.Down, "opcoes-voltar")
            })
            {
                yield return Mover(direcao);
                Assert.AreEqual(foco, Foco, direcao.ToString());
            }
            yield return Mover(NavigationMoveEvent.Direction.Up);
            CollectionAssert.Contains(new[] { "conferir-pc", "copiar-diagnostico" }, Foco);
            _menu.Tela.Q<Button>("copiar-diagnostico").Focus();
            yield return Mover(NavigationMoveEvent.Direction.Left);
            Assert.AreEqual("conferir-pc", Foco);
            _menu.Tela.Q<Button>("copiar-diagnostico").Focus();
            yield return Mover(NavigationMoveEvent.Direction.Up);
            Assert.AreEqual("vsync", Foco);
            yield return Mover(NavigationMoveEvent.Direction.Up);
            Assert.AreEqual("resolucao", Foco);
        }

        [UnityTest]
        public IEnumerator ConferirDeNovo_MostraOAndamentoEOResultado()
        {
            yield return AbrirAbaTela();
            Assert.AreEqual("Este PC ainda não foi conferido.", Texto("pc-resultado"));
            yield return Apertar("conferir-pc");
            Assert.AreEqual(1, _refez);
            _situacao = new SituacaoDoPc(true, null);
            yield return null;
            StringAssert.StartsWith("Fazendo uma pergunta", Texto("pc-resultado"));
            _situacao = new SituacaoDoPc(false, Achou(ResultadoDoPc.Bom));
            yield return null;
            StringAssert.StartsWith("Seu PC está pronto", Texto("pc-resultado"));
            StringAssert.Contains("1,2 s", Texto("pc-detalhe"));
            Assert.IsFalse(Visivel("recado-do-pc"), "Quem pediu a conferência já vê o resultado aqui.");
        }

        [UnityTest]
        public IEnumerator Copiar_AvisaSeDeuCerto_EOAvisoSai()
        {
            yield return AbrirAbaTela();
            yield return Apertar("copiar-diagnostico");
            Assert.AreEqual(1, _copiou);
            StringAssert.StartsWith("Copiado!", Texto("pc-detalhe"));
            _copia = false;
            yield return Apertar("copiar-diagnostico");
            StringAssert.StartsWith("O sistema não deixou copiar", Texto("pc-detalhe"));
            yield return Apertar("conferir-pc");
            StringAssert.Contains("GB", Texto("pc-detalhe"));
        }

        [UnityTest]
        public IEnumerator TodoTexto_CabeNosQuatroIdiomas()
        {
            yield return AbrirAbaTela();
            foreach (var idioma in Textos.Idiomas)
            {
                Opcoes.Idioma = idioma;
                foreach (ResultadoDoPc resultado in Enum.GetValues(typeof(ResultadoDoPc)))
                {
                    (_situacao, _novidade) = (new SituacaoDoPc(false, Achou(resultado, 99)), true);
                    _menu.SendMessage("AoMudarIdioma");
                    yield return Apertar("copiar-diagnostico");
                    Conferir(idioma);
                    yield return Apertar("conferir-pc");
                    Conferir(idioma);
                }
            }
        }

        private void Conferir(string idioma)
        {
            var paineis = _menu.Tela.Q("opcoes-paineis").worldBound;
            Assert.LessOrEqual(_menu.Tela.Q("este-pc").worldBound.yMax, paineis.yMax + 1f, idioma);
            foreach (var nome in new[] { "pc-resultado", "pc-detalhe", "conferir-pc", "copiar-diagnostico", "recado-do-pc" })
            {
                var t = _menu.Tela.Q<TextElement>(nome);
                var quebra = !(t is Button);
                var tamanho = t.MeasureTextSize(t.text, quebra ? t.contentRect.width : 0, quebra ? VisualElement.MeasureMode.Exactly : VisualElement.MeasureMode.Undefined, 0, VisualElement.MeasureMode.Undefined);
                Assert.LessOrEqual(tamanho.x, t.contentRect.width + 1f, $"{idioma}: \"{t.text}\" não cabe.");
                Assert.LessOrEqual(tamanho.y, t.contentRect.height + 1f, $"{idioma}: \"{t.text}\" passa da altura.");
            }
            var recado = _menu.Tela.Q("recado-do-pc").worldBound;
            Assert.GreaterOrEqual(recado.yMin, _menu.Tela.Q("sair").worldBound.yMax, $"{idioma}: o recado cobre o botão Sair.");
            Assert.LessOrEqual(recado.yMax, _menu.Tela.Q("feito-com").worldBound.yMin + 1f, $"{idioma}: o recado cobre os créditos.");
        }
    }
}
