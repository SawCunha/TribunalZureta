using System.Collections;
using System.Linq;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.LowLevel;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;
using UnityEngine.TestTools.Constraints;
using UnityEngine.UIElements;
using Is = UnityEngine.TestTools.Constraints.Is;

namespace TribunalZureta.Testes
{
    public class BarraDeAcoesTestes
    {
        private BotoesFalsos _botoes;
        private string[] _doJogador;
        private string _pasta, _idiomaDoJogador;
        private TribunalEmCena _cena;
        private int _consultas;

        private static string[] Todos() =>
            BotoesDeAcao.Acoes.SelectMany(a => new[] { BotoesDeAcao.De(a, Aparelho.Teclado), BotoesDeAcao.De(a, Aparelho.Controle) }).ToArray();

        [SetUp]
        public void Preparar()
        {
            _pasta = System.IO.Path.Combine(Application.temporaryCachePath, "testes-acoes-" + System.Guid.NewGuid());
            System.IO.Directory.CreateDirectory(_pasta);
            ServicoPerfil.Pasta = _pasta;
            _idiomaDoJogador = PlayerPrefs.HasKey("idioma") ? Opcoes.Idioma : null;
            Opcoes.Idioma = "pt-BR";
            Partida.CasoId = Partida.OponenteId = null;
            ServicoPerfil.Abrir(1);
            _botoes = new BotoesFalsos();
            _doJogador = Todos();
            BotoesDeAcao.Restaurar();
            _consultas = 0;
        }

        [TearDown]
        public void Limpar()
        {
            var padrao = Todos();
            BotoesDeAcao.Restaurar();
            for (var i = 0; i < _doJogador.Length; i++)
                if (_doJogador[i] != padrao[i]) BotoesDeAcao.Definir(BotoesDeAcao.Acoes[i / 2], (Aparelho)(i % 2), _doJogador[i]);
            _botoes.Dispose();
            if (_idiomaDoJogador == null) PlayerPrefs.DeleteKey("idioma");
            else Opcoes.Idioma = _idiomaDoJogador;
            ServicoPerfil.Apagar(1, out _);
            ServicoPerfil.Pasta = null;
            Partida.CasoId = Partida.OponenteId = null;
            System.IO.Directory.Delete(_pasta, true);
        }

        private IEnumerator Abrir()
        {
            yield return SceneManager.LoadSceneAsync(Partida.CenaTribunal);
            for (var limite = Time.realtimeSinceStartup + 10f; Time.realtimeSinceStartup < limite; )
            {
                _cena = Object.FindAnyObjectByType<TribunalEmCena>();
                if (_cena != null && _cena.Tela != null) break;
                yield return null;
            }
            Assert.IsNotNull(_cena, "A cena do tribunal não abriu.");
            _cena.ConsultouOsArtigos += () => _consultas++;
            yield return new WaitForSecondsRealtime(0.8f); // a cortina
        }

        private VisualElement Ficha(AcaoRapida acao) => _cena.Tela.Q("acao-" + acao.ToString().ToLowerInvariant());
        private VisualElement Voltar => _cena.Tela.Q("voltar");
        private Focusable Foco => _cena.Tela.focusController.focusedElement;
        private string RotuloDosArtigos => _cena.Tela.Q<Label>("botao-artigos").text;
        private bool LivroAberto => Visivel("livro-fundo");
        private bool Visivel(string nome) => _cena.Tela.Q(nome).resolvedStyle.display == DisplayStyle.Flex;

        private IEnumerator Apertar(Key tecla)
        {
            InputSystem.QueueStateEvent(_botoes.Teclado, new KeyboardState(tecla));
            yield return null;
            InputSystem.QueueStateEvent(_botoes.Teclado, new KeyboardState());
            yield return null;
            yield return null;
        }

        private IEnumerator Apertar(GamepadButton botao)
        {
            InputSystem.QueueStateEvent(_botoes.Controle, new GamepadState(botao));
            yield return null;
            InputSystem.QueueStateEvent(_botoes.Controle, new GamepadState());
            yield return null;
            yield return null;
        }

        // Setas, confirmar e cancelar só chegam à interface com a janela em foco: aqui vão direto, como em SelecaoDeCasosTestes.
        private IEnumerator Enviar(EventBase evento, VisualElement alvo = null)
        {
            using (evento)
            {
                evento.target = alvo ?? (VisualElement)Foco;
                ((VisualElement)evento.target).SendEvent(evento);
            }
            yield return null;
        }

        private IEnumerator Mover(NavigationMoveEvent.Direction direcao) => Enviar(NavigationMoveEvent.GetPooled(direcao));
        private IEnumerator Confirmar() => Enviar(NavigationSubmitEvent.GetPooled());
        private IEnumerator Cancelar() => Enviar(NavigationCancelEvent.GetPooled());

        [UnityTest]
        public IEnumerator LivroAberto_ParaOCenario_EEleContinuaDeOndeEstava()
        {
            yield return Abrir();
            Vector3[] Lugares() => _cena.Tela.Q("vida").Children().Select(p => p.resolvedStyle.translate).ToArray();
            int Mudaram(Vector3[] antes, float distancia) => Lugares().Zip(antes, (a, b) => Vector3.Distance(a, b)).Count(d => d > distancia);

            var solto = Lugares();
            yield return new WaitForSecondsRealtime(0.5f);
            Assert.Greater(Mudaram(solto, 1f), 0, "Sem o livro, o cenário deveria se mexer.");
            yield return Apertar(Key.R);
            Assert.IsTrue(LivroAberto);
            yield return null;
            var parado = Lugares();
            yield return new WaitForSecondsRealtime(3f);
            Assert.AreEqual(0, Mudaram(parado, 0.01f), "O cenário continuou atrás do livro.");
            yield return Apertar(Key.R);
            Assert.IsFalse(LivroAberto);
            // Em 3 s, cada uma andaria mais de 200 px. Uma pode ter dado a volta bem agora.
            Assert.LessOrEqual(Mudaram(parado, 100f), 1, "O cenário pulou quando o livro fechou.");
            yield return new WaitForSecondsRealtime(0.5f);
            Assert.Greater(Mudaram(parado, 1f), 0, "O cenário não voltou.");
        }

        [UnityTest]
        public IEnumerator BotaoRapido_AbreEFechaOLivro_NoTecladoENoControle()
        {
            yield return Abrir();
            Assert.AreSame(Ficha(AcaoRapida.Artigos), Foco, "A entrada seleciona a primeira ação que funciona.");
            Assert.IsFalse(LivroAberto);

            yield return Apertar(Key.R);
            Assert.IsTrue(LivroAberto);
            Assert.IsTrue(Visivel("infracao"));
            Assert.AreEqual("artigo-1", ((VisualElement)Foco).name);
            Assert.IsFalse(Voltar.enabledInHierarchy, "O que está atrás do livro ficou ativo.");
            yield return Apertar(Key.R);
            Assert.IsFalse(LivroAberto);
            Assert.IsFalse(Visivel("infracao"));
            Assert.AreSame(Ficha(AcaoRapida.Artigos), Foco);

            Voltar.Focus();
            yield return Apertar(GamepadButton.LeftShoulder);
            Assert.IsTrue(LivroAberto);
            yield return Apertar(GamepadButton.LeftShoulder);
            Assert.IsFalse(LivroAberto);
            Assert.AreSame(Voltar, Foco, "A seleção volta para onde estava.");
            Assert.AreEqual(2, _consultas, "Cada consulta é uma infração.");
        }

        [UnityTest]
        public IEnumerator SetasConfirmarEEsc_UsamTudoSemMouse()
        {
            yield return Abrir();
            yield return Mover(NavigationMoveEvent.Direction.Right);
            Assert.AreSame(Voltar, Foco);
            yield return Mover(NavigationMoveEvent.Direction.Left);
            Assert.AreSame(Ficha(AcaoRapida.Artigos), Foco);
            foreach (var parada in new[] { NavigationMoveEvent.Direction.Left, NavigationMoveEvent.Direction.Up, NavigationMoveEvent.Direction.Down })
            {
                yield return Mover(parada);
                Assert.AreSame(Ficha(AcaoRapida.Artigos), Foco, parada.ToString());
            }

            yield return Confirmar();
            Assert.IsTrue(LivroAberto, "Confirmar na ficha faz o mesmo que o botão rápido.");
            yield return Cancelar();
            Assert.IsFalse(LivroAberto);
            Assert.IsFalse(_cena.Saindo, "Esc fechou o livro e também a cena.");
            Assert.AreSame(Ficha(AcaoRapida.Artigos), Foco);

            Assert.AreEqual(1, _consultas);
            yield return Cancelar();
            Assert.IsTrue(_cena.Saindo, "Com o livro fechado, Esc sai da cena.");
        }

        [UnityTest]
        public IEnumerator AbrirOLivro_DescobreOArtigo55_ESalva()
        {
            yield return Abrir();
            Assert.IsFalse(ServicoPerfil.Atual.Descobriu(55));
            yield return Apertar(Key.R);
            Assert.AreEqual("Descobertos: 1 de 69", _cena.Tela.Q<Label>("livro-total").text);
            Assert.IsTrue(ServicoPerfil.Abrir(1).Descobriu(55), "O artigo não foi para o save.");
        }

        [UnityTest]
        public IEnumerator AcaoSemDono_NaoFazNada_NemRecebeFoco()
        {
            yield return Abrir();
            foreach (var acao in BotoesDeAcao.Acoes.Where(a => a != AcaoRapida.Artigos))
            {
                Assert.IsFalse(Ficha(acao).canGrabFocus, acao.ToString());
                yield return Enviar(NavigationSubmitEvent.GetPooled(), Ficha(acao));
            }
            foreach (var tecla in new[] { Key.V, Key.T, Key.P, Key.C, Key.G, Key.H }) yield return Apertar(tecla);
            Assert.IsFalse(LivroAberto);

            var falou = 0;
            _cena.Acoes.Ligar(AcaoRapida.Falar, () => falou++);
            yield return Apertar(Key.V);
            Assert.AreEqual(1, falou);
            yield return Mover(NavigationMoveEvent.Direction.Left);
            Assert.AreSame(Ficha(AcaoRapida.Falar), Foco, "As setas pulam as apagadas.");
            yield return Apertar(Key.R);
            yield return Apertar(Key.V);
            Assert.AreEqual(1, falou, "Com o livro aberto, só ele responde.");
            yield return Apertar(Key.R);
            Assert.AreSame(Ficha(AcaoRapida.Falar), Foco);
            _cena.Acoes.Ligar(AcaoRapida.Falar, null);
            Assert.AreSame(Ficha(AcaoRapida.Artigos), Foco, "Apagar a ficha selecionada passa a seleção adiante.");
        }

        [UnityTest]
        public IEnumerator Rotulo_AcompanhaOBotaoEOAparelho()
        {
            yield return Abrir();
            yield return Apertar(Key.LeftShift);
            Assert.AreEqual("R", RotuloDosArtigos);
            BotoesDeAcao.Definir(AcaoRapida.Artigos, Aparelho.Teclado, "p");
            yield return null;
            Assert.AreEqual("P", RotuloDosArtigos);
            Assert.AreEqual("R", _cena.Tela.Q<Label>("botao-provas").text);

            yield return Apertar(GamepadButton.LeftStick);
            Assert.AreEqual(BotoesDeAcao.Nome(AcaoRapida.Artigos, Aparelho.Controle), RotuloDosArtigos);
            Assert.AreNotEqual("P", RotuloDosArtigos);
            Assert.IsTrue(_cena.Tela.Q("botao-artigos").ClassListContains("ficha-botao--controle"));
            yield return Apertar(Key.R);
            Assert.IsFalse(LivroAberto, "O botão antigo ainda abre o livro.");
            Assert.AreEqual("P", RotuloDosArtigos);
            yield return Apertar(Key.P);
            Assert.IsTrue(LivroAberto);
        }

        [UnityTest]
        public IEnumerator Digitando_LetraNaoViraAcao()
        {
            yield return Abrir();
            var campo = new TextField();
            _cena.Tela.Q("comandos").Add(campo);
            yield return null;
            campo.Focus();
            yield return Apertar(Key.R);
            Assert.IsFalse(LivroAberto);
            Ficha(AcaoRapida.Artigos).Focus();
            yield return Apertar(Key.R);
            Assert.IsTrue(LivroAberto);
        }

        [UnityTest]
        public IEnumerator CenaSaindo_NadaDispara()
        {
            yield return Abrir();
            yield return Cancelar();
            Assert.IsTrue(_cena.Saindo);
            yield return Apertar(Key.R);
            yield return Apertar(GamepadButton.LeftShoulder);
            Assert.IsFalse(LivroAberto);
            Assert.AreEqual(0, _consultas);
            Assert.IsFalse(ServicoPerfil.Atual.Descobriu(55));
        }

        [UnityTest]
        public IEnumerator Atualizar_NaoAlocaACadaQuadro()
        {
            yield return Abrir();
            var acoes = _cena.Acoes;
            acoes.Atualizar();
            Assert.That(() => acoes.Atualizar(), Is.Not.AllocatingGCMemory());
        }

        [UnityTest]
        public IEnumerator Textos_CabemNosTresIdiomas_SemSobreposicao()
        {
            foreach (var idioma in new[] { "pt-BR", "en", "es" })
            {
                Opcoes.Idioma = idioma;
                yield return Abrir();
                var fichas = BotoesDeAcao.Acoes.Select(Ficha).ToList();
                for (var i = 1; i < fichas.Count; i++) Assert.LessOrEqual(fichas[i - 1].layout.xMax, fichas[i].layout.x, $"{idioma}: {fichas[i].name}");
                Assert.LessOrEqual(fichas[0].parent.layout.xMax, Voltar.layout.x);
                foreach (var ficha in fichas) Assert.LessOrEqual(ficha.Q(className: "ficha-nome").layout.width, ficha.layout.width, $"{idioma}: {ficha.name}");
                yield return Apertar(Key.R);
                foreach (var nome in new[] { "aviso", "infracao" }) Cabe(_cena.Tela.Q<Label>(nome), idioma);
            }
        }

        private static void Cabe(TextElement texto, string idioma)
        {
            var area = texto.contentRect;
            var quebra = texto.resolvedStyle.whiteSpace == WhiteSpace.Normal;
            var tamanho = texto.MeasureTextSize(texto.text, quebra ? area.width : 0, quebra ? VisualElement.MeasureMode.Exactly : VisualElement.MeasureMode.Undefined, 0, VisualElement.MeasureMode.Undefined);
            Assert.LessOrEqual(tamanho.x, area.width + 1f, $"{idioma}: {texto.text}");
            Assert.LessOrEqual(tamanho.y, area.height + 1f, $"{idioma}: {texto.text}");
        }
    }
}
