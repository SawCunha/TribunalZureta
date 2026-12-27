using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.LowLevel;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;
using UnityEngine.UIElements;

namespace TribunalZureta.Testes
{
    public class JulgamentoEmCenaTestes
    {
        /// <summary>IA de mentira: responde na hora, sem voz nem ouvido.</summary>
        private sealed class MotorFalso : IMotorDaPartida, ILinguagem
        {
            public string Jogada = "J", Reacao = "C", Frase = "Prossiga, réu.";
            public int FalhasAoLigar;
            public bool FalhaAoReconhecer;

            public Task LigarAsync(Idioma idioma, CancellationToken cancelar) =>
                FalhasAoLigar-- > 0 ? Task.FromException(new FalhaDeMotorException("sem placa")) : Task.CompletedTask;

            public ILinguagem Llm => this;
            public Locutor Locutor => null;
            public IReconhecimentoDeVoz Ouvido => null;
            public float Nivel => 0f;

            public Task GerarAsync(IReadOnlyList<Mensagem> mensagens, OpcoesDeGeracao opcoes, Func<string, bool> aoReceber, CancellationToken cancelar)
            {
                if (opcoes.Gramatica != null && FalhaAoReconhecer) return Task.FromException(new FalhaDeMotorException("caiu"));
                aoReceber(opcoes.Gramatica == null ? Frase : opcoes.Gramatica.Contains("[A-C]") ? Reacao : Jogada);
                return Task.CompletedTask;
            }
        }

        private string _pasta, _idiomaDoJogador;
        private BotoesFalsos _botoes;
        private MotorFalso _motor;
        private TribunalEmCena _cena;
        private Caso _caso;

        [SetUp]
        public void Preparar()
        {
            _pasta = System.IO.Path.Combine(Application.temporaryCachePath, "testes-julgamento-" + Guid.NewGuid());
            System.IO.Directory.CreateDirectory(_pasta);
            ServicoPerfil.Pasta = _pasta;
            _idiomaDoJogador = PlayerPrefs.HasKey("idioma") ? Opcoes.Idioma : null;
            Opcoes.Idioma = "pt-BR";
            ServicoPerfil.Abrir(1);
            _caso = ServicoPerfil.LerCatalogo().Casos[0];
            Partida.CasoId = _caso.Id;
            Partida.OponenteId = _caso.Juiz;
            Partida.Depoimento = DepoimentoOculto.Todos.First(d => d.Lado == LadoDaTestemunha.Favor);
            _botoes = new BotoesFalsos();
            _motor = new MotorFalso();
            JulgamentoEmCena.CriarMotor = _ => _motor;
            JulgamentoEmCena.Leitura = 0f;
        }

        [TearDown]
        public void Limpar()
        {
            JulgamentoEmCena.CriarMotor = null;
            JulgamentoEmCena.Leitura = 1f;
            _botoes.Dispose();
            if (_idiomaDoJogador == null) PlayerPrefs.DeleteKey("idioma");
            else Opcoes.Idioma = _idiomaDoJogador;
            ServicoPerfil.Apagar(1, out _);
            ServicoPerfil.Pasta = null;
            Partida.CasoId = Partida.OponenteId = null;
            Partida.Depoimento = null;
            System.IO.Directory.Delete(_pasta, true);
        }

        private IEnumerator Abrir()
        {
            // O teste anterior pode ter acabado com a cortina fechando: a troca de cena dele cairia no meio deste.
            yield return Ate(() => UnityEngine.Object.FindObjectsByType<TelaDeCena>().All(c => !c.Saindo), "a cena anterior sair");
            yield return SceneManager.LoadSceneAsync(Partida.CenaTribunal);
            yield return Ate(() => (_cena = UnityEngine.Object.FindAnyObjectByType<TribunalEmCena>()) != null && _cena.Tela != null, "a cena abrir");
        }

        private static IEnumerator Ate(Func<bool> pronto, string oQue, float segundos = 10f)
        {
            for (var limite = Time.realtimeSinceStartup + segundos; !pronto(); )
            {
                Assert.Less(Time.realtimeSinceStartup, limite, "Demorou para " + oQue + ".");
                yield return null;
            }
        }

        private VisualElement Peca(string nome) => _cena.Tela.Q(nome);
        private string Texto(string nome) => _cena.Tela.Q<Label>(nome).text;
        private bool Visivel(string nome) => Peca(nome).resolvedStyle.display == DisplayStyle.Flex;
        private bool MinhaVez => Peca("acao-escrever").enabledSelf;
        private bool PlacaAberta => Peca("papel").ClassListContains("aviso--aberto");
        private Focusable Foco => _cena.Tela.focusController.focusedElement;

        private static IEnumerator Confirmar(VisualElement alvo)
        {
            using (var evento = NavigationSubmitEvent.GetPooled())
            {
                evento.target = alvo;
                alvo.SendEvent(evento);
            }
            yield return null;
        }

        private IEnumerator Cancelar()
        {
            using (var evento = NavigationCancelEvent.GetPooled())
            {
                evento.target = Foco as VisualElement ?? _cena.Tela;
                ((VisualElement)evento.target).SendEvent(evento);
            }
            yield return null;
        }

        private IEnumerator Apertar(Key tecla)
        {
            InputSystem.QueueStateEvent(_botoes.Teclado, new KeyboardState(tecla));
            yield return null;
            InputSystem.QueueStateEvent(_botoes.Teclado, new KeyboardState());
            yield return null;
        }

        private IEnumerator Falar(string fala)
        {
            yield return Ate(() => MinhaVez, "chegar a vez do réu");
            yield return Confirmar(Peca("acao-escrever"));
            Assert.IsTrue(Visivel("escrever"));
            _cena.Tela.Q<TextField>("campo").value = fala;
            yield return Confirmar(Peca("enviar"));
            Assert.IsFalse(Visivel("escrever"));
        }

        private IEnumerator FalarAteAPlaca(Func<int, string> fala)
        {
            for (var n = 0; n < 60; n++)
            {
                yield return Ate(() => MinhaVez || PlacaAberta, "o julgamento andar");
                if (PlacaAberta) yield break;
                yield return Falar(fala(n));
                yield return null;
            }
            Assert.Fail("O julgamento não terminou.");
        }

        [UnityTest, Timeout(120000)]
        public IEnumerator QuemAgradaOJuiz_EAbsolvido_VenceOCaso_ELeAHistoria()
        {
            _motor.Jogada = "A"; // derruba a prova falsa e depois se repete
            yield return Abrir();
            yield return Falar("Essa prova é falsa.");
            yield return Ate(() => MinhaVez, "o juiz responder");
            Assert.IsTrue(Visivel("painel"));
            Assert.IsTrue(Peca("acao-segredo").enabledSelf);
            foreach (var letra in new[] { "B", "C", "D" })
            {
                _motor.Jogada = letra;
                yield return Falar("Argumento " + letra);
                yield return Ate(() => MinhaVez, "o juiz responder");
            }
            _motor.Jogada = "J";
            _motor.Reacao = "A";
            yield return FalarAteAPlaca(n => $"História número {n}, com um tio diferente.");

            Assert.AreEqual("Absolvido!", Texto("papel-titulo"));
            Assert.IsTrue(Visivel("desfecho"));
            StringAssert.Contains("de nuvem", Texto("legenda-texto"));
            StringAssert.Contains("Caso vencido.", Texto("papel-texto"));
            var perfil = ServicoPerfil.Abrir(1);
            Assert.IsTrue(perfil.CasoVencido(Papel.Bandido, _caso.Id), "O resultado não foi para o save.");
            yield return Confirmar(Peca("escolha-0"));
            Assert.IsTrue(Visivel("historia-fundo"));
            yield return Confirmar(Peca("historia-voltar"));
            Assert.IsTrue(_cena.Saindo);
        }

        [UnityTest, Timeout(120000)]
        public IEnumerator QuemOfende_ECondenado_ERecorreAOutroJuiz()
        {
            _motor.Jogada = "G";
            yield return Abrir();
            yield return FalarAteAPlaca(n => "Que tribunal bagunçado, número " + n);
            Assert.AreEqual("Aceitar ou recorrer?", Texto("papel-titulo"));
            var primeiro = Texto("painel-nome");
            yield return Cancelar();
            Assert.AreEqual("Sair do julgamento?", Texto("papel-titulo"));
            yield return Confirmar(Peca("escolha-0"));
            Assert.AreEqual("Aceitar ou recorrer?", Texto("papel-titulo"), "Ficar volta à escolha.");

            yield return Confirmar(Peca("escolha-2"));
            yield return Ate(() => MinhaVez, "o novo juiz assumir");
            Assert.AreNotEqual(primeiro, Texto("painel-nome"));
            _motor.Jogada = "J";
            yield return FalarAteAPlaca(n => $"Eu estava com a minha avó número {n} o tempo todo, de verdade mesmo.");
            CollectionAssert.Contains(new[] { "Condenado", "Desculpas aceitas" }, Texto("papel-titulo"));
            Assert.IsTrue(Visivel("desfecho"));
            Assert.AreEqual(Texto("papel-titulo") == "Condenado", Texto("legenda-texto").Contains("Chove só nele"), "A derrota no recurso tem cena própria.");
            Assert.AreEqual(1, ServicoPerfil.Abrir(1).TotalJulgamentos);
        }

        [UnityTest]
        public IEnumerator Abertura_MostraOCaso_EPulaSemMouse()
        {
            JulgamentoEmCena.Leitura = 1f;
            yield return Abrir();
            yield return Ate(() => Visivel("abertura"), "a abertura começar");
            Assert.AreEqual(Textos.De($"caso.{_caso.Id}.nome"), Texto("cartaz-nome"));
            StringAssert.Contains("nuvem", Texto("cartaz-linha"));
            Assert.AreSame(Peca("pular"), Foco);
            Assert.IsFalse(Peca("comandos").enabledSelf);
            Assert.Greater(Peca("sala").resolvedStyle.scale.value.x, 1.5f, "A câmera começa de perto.");
            yield return Cancelar();
            Assert.IsFalse(PlacaAberta, "Esc só adianta a abertura.");
            yield return Ate(() => !Visivel("abertura"), "a abertura acabar", 4f);
            Assert.IsTrue(Peca("comandos").enabledSelf);
            Assert.AreEqual(1f, Peca("sala").resolvedStyle.scale.value.x, 0.001f);
            JulgamentoEmCena.Leitura = 0f;
        }

        [UnityTest]
        public IEnumerator AbrirOLivroNaVez_IrritaOJuiz_SemGastarAFala()
        {
            yield return Abrir();
            yield return Ate(() => MinhaVez, "chegar a vez do réu");
            var fala = Texto("painel-fala");
            yield return Apertar(Key.R);
            yield return Apertar(Key.R);
            yield return Apertar(Key.R);
            _motor.Frase = "Eu vi você lendo.";
            yield return Apertar(Key.R);
            yield return Ate(() => Texto("legenda-texto") == "Eu vi você lendo.", "o juiz reclamar");
            yield return Ate(() => MinhaVez, "voltar a vez");
            Assert.AreEqual(fala, Texto("painel-fala"));
        }

        [UnityTest]
        public IEnumerator Escrever_AbrePeloBotaoRapido_EEscGuardaOTexto()
        {
            yield return Abrir();
            yield return Ate(() => MinhaVez, "chegar a vez do réu");
            Assert.AreSame(Peca("acao-escrever"), Foco, "Sem ouvido, a vez começa em Escrever.");
            yield return Apertar(Key.T);
            var campo = _cena.Tela.Q<TextField>("campo");
            yield return Ate(() => campo.focusController.focusedElement is VisualElement e && (e == campo || campo.Contains(e)), "o campo receber a seleção");
            Assert.AreEqual("", campo.value, "A letra do botão rápido entrou no texto.");
            campo.value = "Pela metade";
            yield return Apertar(Key.R);
            Assert.IsFalse(Visivel("livro-fundo"), "Escrevendo, letra não é botão rápido.");
            yield return Cancelar();
            Assert.IsFalse(Visivel("escrever"));
            Assert.IsFalse(_cena.Saindo);
            yield return Apertar(Key.T);
            Assert.AreEqual("Pela metade", campo.value);
            Assert.IsTrue(MinhaVez);
        }

        [UnityTest]
        public IEnumerator Papeis_AbremSemMouse_EEscPerguntaAntesDeSair()
        {
            yield return Abrir();
            yield return Ate(() => MinhaVez, "chegar a vez do réu");
            yield return Apertar(Key.G);
            Assert.AreEqual("Só você sabe", Texto("papel-titulo"));
            Assert.AreSame(Peca("escolha-0"), Foco);
            yield return Cancelar();
            Assert.IsFalse(PlacaAberta);
            yield return Cancelar();
            Assert.AreEqual("Sair do julgamento?", Texto("papel-titulo"));
            Assert.IsFalse(_cena.Saindo);
            yield return Confirmar(Peca("escolha-1"));
            Assert.IsTrue(_cena.Saindo);
            Assert.AreEqual(0, ServicoPerfil.Abrir(1).TotalJulgamentos);
        }

        [UnityTest]
        public IEnumerator IaQueNaoLiga_AvisaETentaDeNovo()
        {
            _motor.FalhasAoLigar = 1;
            yield return Abrir();
            yield return Ate(() => PlacaAberta, "avisar");
            Assert.AreEqual("O tribunal não acordou", Texto("papel-titulo"));
            yield return Confirmar(Peca("escolha-0"));
            yield return Ate(() => MinhaVez, "começar na segunda tentativa");
        }

        [UnityTest]
        public IEnumerator IaQueFalhaNoMeio_DevolveAVez()
        {
            yield return Abrir();
            yield return Ate(() => MinhaVez, "chegar a vez do réu");
            _motor.FalhaAoReconhecer = true;
            var fala = Texto("painel-fala");
            yield return Falar("Sou inocente.");
            yield return Ate(() => MinhaVez, "devolver a vez");
            Assert.AreEqual(fala, Texto("painel-fala"));
        }

        [UnityTest]
        public IEnumerator Textos_CabemNosQuatroIdiomas()
        {
            foreach (var idioma in Textos.Idiomas)
            {
                Opcoes.Idioma = idioma;
                Partida.Depoimento = DepoimentoOculto.Todos[0];
                ServicoPerfil.Atual.EsquecerAndamento(_caso.Id);
                yield return Abrir();
                yield return Ate(() => MinhaVez, "chegar a vez do réu");
                yield return Cancelar();
                yield return null;
                yield return null;
                Assert.LessOrEqual(Peca("papel-escolhas").Children().Sum(b => b.layout.width), Peca("papel-escolhas").layout.width, idioma);
                foreach (var rotulo in Peca("painel").Query<Label>(className: "painel-rotulo").ToList())
                    Assert.LessOrEqual(rotulo.MeasureTextSize(rotulo.text, 0, VisualElement.MeasureMode.Undefined, 0, VisualElement.MeasureMode.Undefined).x, rotulo.contentRect.width + 1f, $"{idioma}: {rotulo.text}");
            }
        }

        private IEnumerator SairEVoltar(string esperado = "Continuar o julgamento?")
        {
            yield return SceneManager.LoadSceneAsync(Partida.CenaSelecao);
            ServicoPerfil.Abrir(1); // do disco, como quem fechou o jogo
            Partida.Depoimento = DepoimentoOculto.Todos.First(d => d.Lado == LadoDaTestemunha.Contra); // outro sorteio, que não pode valer
            yield return Abrir();
            yield return Ate(() => PlacaAberta, "perguntar se continua");
            Assert.AreEqual(esperado, Texto("papel-titulo"));
        }

        [UnityTest, Timeout(120000)]
        public IEnumerator QuemSai_ContinuaDeOndeParou_OuComecaDeNovo()
        {
            _motor.Frase = "Eu já vi esse tio.";
            yield return Abrir();
            // Até depois da testemunha oculta, que fala entre a 14 e a 20.
            for (var n = 0; n < 21; n++) yield return Falar($"História número {n}, com um tio diferente.");
            yield return Ate(() => MinhaVez, "chegar a vez do réu");
            var (fala, juiz) = (Texto("painel-fala"), Texto("painel-nome"));
            yield return Confirmar(Peca("acao-depoimento"));
            var depoimentos = Texto("papel-texto");
            yield return Cancelar();
            yield return Cancelar();
            StringAssert.Contains("fica guardado", Texto("papel-texto"));

            yield return SairEVoltar();
            StringAssert.Contains(juiz, Texto("papel-texto"));
            yield return Confirmar(Peca("escolha-0"));
            yield return Ate(() => MinhaVez, "continuar");
            Assert.AreEqual((fala, juiz, "Eu já vi esse tio."), (Texto("painel-fala"), Texto("painel-nome"), Texto("legenda-texto")));
            Assert.IsTrue(Peca("acao-provas").enabledSelf);
            yield return Confirmar(Peca("acao-depoimento"));
            Assert.AreEqual(depoimentos, Texto("papel-texto"));
            yield return Cancelar();
            yield return Falar("Continuo inocente.");
            yield return Ate(() => MinhaVez, "o juiz responder");
            Assert.AreNotEqual(fala, Texto("painel-fala"));

            yield return SairEVoltar();
            yield return Confirmar(Peca("escolha-1"));
            yield return Ate(() => MinhaVez, "começar de novo");
            Assert.AreNotEqual(fala, Texto("painel-fala"));
            Assert.IsFalse(Peca("acao-depoimento").enabledSelf);
            Assert.AreEqual(0, ServicoPerfil.Abrir(1).TotalJulgamentos);
        }

        [UnityTest, Timeout(120000)]
        public IEnumerator QuemSaiNaSentencaENoRecurso_VoltaParaLa()
        {
            _motor.Jogada = "G";
            yield return Abrir();
            yield return FalarAteAPlaca(n => "Que tribunal bagunçado, número " + n);
            yield return SairEVoltar();
            yield return Confirmar(Peca("escolha-0"));
            yield return Ate(() => PlacaAberta, "voltar à sentença");
            Assert.AreEqual("Aceitar ou recorrer?", Texto("papel-titulo"));

            yield return Confirmar(Peca("escolha-1"));
            yield return Ate(() => MinhaVez, "o novo juiz assumir");
            var novo = Texto("painel-nome");
            yield return SairEVoltar();
            StringAssert.Contains(novo, Texto("papel-texto"));
            yield return Confirmar(Peca("escolha-0"));
            yield return Ate(() => MinhaVez, "voltar ao recurso");
            Assert.AreEqual(novo, Texto("painel-nome"));
            _motor.Jogada = "J";
            yield return FalarAteAPlaca(n => $"Eu estava com a minha avó número {n} o tempo todo, de verdade mesmo.");
            var perfil = ServicoPerfil.Abrir(1);
            Assert.AreEqual(1, perfil.TotalJulgamentos);
            Assert.IsNull(perfil.Andamento(_caso.Id), "O julgamento terminado continuou pela metade.");
        }

        [UnityTest]
        public IEnumerator JulgamentoGuardado_QueNaoCombinaComAsRegras_ComecaDeNovo()
        {
            yield return Abrir();
            yield return Ate(() => MinhaVez, "chegar a vez do réu");
            yield return SceneManager.LoadSceneAsync(Partida.CenaSelecao);
            var perfil = ServicoPerfil.Abrir(1);
            perfil.Andamento(_caso.Id).Diario.Fala = 20;
            Partida.Depoimento = DepoimentoOculto.Todos[0];
            LogAssert.Expect(LogType.Warning, new System.Text.RegularExpressions.Regex("descartado"));
            yield return Abrir();
            yield return Ate(() => MinhaVez, "começar do zero");
            Assert.IsFalse(PlacaAberta);
        }
    }
}
