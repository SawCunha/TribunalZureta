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
    public partial class JulgamentoEmCenaTestes
    {
        /// <summary>IA de mentira: responde na hora e sem voz. O ouvido, também de mentira, só existe se a partida o pedir.</summary>
        private sealed class MotorFalso : IMotorDaPartida, ILinguagem
        {
            public string Jogada = "J", Reacao = "C", Frase = "Prossiga, réu.", Regra = "O réu deve rimar com guarda-chuva.", Conferida = "C", Instrucoes;
            public int FalhasAoLigar;
            public bool FalhaAoReconhecer;
            public readonly List<string> Pedidos = new List<string>();

            public Task LigarAsync(Idioma idioma, bool comOuvido, CancellationToken cancelar)
            {
                if (FalhasAoLigar-- > 0) return Task.FromException(new FalhaDeMotorException("sem placa"));
                PedirOuvidoAsync(comOuvido, cancelar);
                return Demora?.Task ?? Task.CompletedTask;
            }

            public Task PedirOuvidoAsync(bool ligado, CancellationToken cancelar)
            {
                if (ligado && Ouvido == null) Ouvido = FalhasDoOuvido-- > 0 ? null : OuvidoPronto;
                else if (!ligado) Ouvido = null;
                return Task.CompletedTask;
            }

            public readonly OuvidoFalso OuvidoPronto = new OuvidoFalso();
            public int FalhasDoOuvido;

            public TaskCompletionSource<bool> Demora;

            /// <summary>Enquanto não termina, a fala do juiz não chega.</summary>
            public TaskCompletionSource<bool> Escrevendo;

            public ILinguagem Llm => this;
            public Locutor Locutor { get; set; }
            public bool TemVoz { get; set; }
            public bool VozFalhou { get; set; }
            public int FalhasDaVoz;
            public readonly List<bool> VozesPedidas = new List<bool>();

            /// <summary>A voz pedida só fica pronta quando o teste liga <see cref="TemVoz"/>.</summary>
            public Task PedirVozAsync(bool ligada, CancellationToken cancelar)
            {
                VozesPedidas.Add(ligada);
                VozFalhou = ligada && FalhasDaVoz-- > 0;
                if (!ligada) TemVoz = false;
                return Task.CompletedTask;
            }

            public IReconhecimentoDeVoz Ouvido { get; private set; }
            public float Nivel => 0f;
            public void Calar() { }
            public bool Pausado;
            public void Pausar(bool pausada) => Pausado = pausada;

            public async Task GerarAsync(IReadOnlyList<Mensagem> mensagens, OpcoesDeGeracao opcoes, Func<string, bool> aoReceber, CancellationToken cancelar)
            {
                Pedidos.Add(string.Join("\n", mensagens.Select(m => m.Texto)));
                if (opcoes.Gramatica != null && FalhaAoReconhecer) throw new FalhaDeMotorException("caiu");
                if (opcoes.Gramatica == null && Escrevendo != null) await Escrevendo.Task;
                if (opcoes.Gramatica == null && !opcoes.Avulsa) Instrucoes = mensagens[0].Texto;
                // A pergunta sobre a regra inventada tem as mesmas letras da reação.
                var sobreRegra = opcoes.Gramatica != null && mensagens[mensagens.Count - 1].Texto.StartsWith("Regra: ", StringComparison.Ordinal);
                aoReceber(opcoes.Gramatica == null ? (opcoes.Avulsa ? Regra : Frase) : sobreRegra ? Conferida : opcoes.Gramatica.Contains("[A-C]") ? Reacao : Jogada);
            }
        }

        /// <summary>Entende sempre <see cref="Fala"/>, sem ouvir nada.</summary>
        private sealed class OuvidoFalso : IReconhecimentoDeVoz
        {
            public string Fala = "Sou inocente";
            public bool Quebrado, Demora;
            public int Abertas;

            public IEscuta Escutar(Idioma idioma)
            {
                if (Quebrado) throw new InvalidOperationException("quebrou");
                Abertas++;
                return new Escuta(this);
            }

            private sealed class Escuta : IEscuta
            {
                private readonly OuvidoFalso _dono;
                public Escuta(OuvidoFalso dono) => _dono = dono;
                public string Parcial => _dono.Fala;
                public bool Falou => _dono.Fala.Length > 0;
                public bool FimDaFala => !_dono.Demora;
                public void Receber(float[] amostras) { }
                public Task<string> TerminarAsync(CancellationToken cancelar) => Task.FromResult(_dono.Fala);
                public void Dispose() => _dono.Abertas--;
            }
        }

        private sealed class MicrofoneFalso : IMicrofone
        {
            public bool Existe = true, Gravando;
            public int Gravacoes;
            public bool Perdido { get; set; }
            public bool TemAparelho => Existe;
            public IEscuta Escuta;

            public bool Comecar(IEscuta escuta, string aparelho = null)
            {
                Perdido = false;
                if (!Existe) return false;
                Gravacoes++;
                Escuta = escuta;
                return Gravando = true;
            }

            public void Parar() => Gravando = false;
        }

        private string _pasta, _idiomaDoJogador;
        private FormaDeResposta _respostaDoJogador;
        private bool _registroDoJogador;
        private BotoesFalsos _botoes;
        private MotorFalso _motor;
        private MicrofoneFalso _microfone;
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
            _respostaDoJogador = Opcoes.Resposta;
            Opcoes.Resposta = FormaDeResposta.Texto;
            _registroDoJogador = Opcoes.GuardarRegistro;
            Opcoes.GuardarRegistro = false;
            ServicoPerfil.Abrir(1).EncerrarGuia(); // os testes dele estão em GuiaNaTelaTestes.cs
            _caso = ServicoPerfil.LerCatalogo().Casos[0];
            Partida.CasoId = _caso.Id;
            Partida.OponenteId = _caso.Juiz;
            Partida.Depoimento = DepoimentoOculto.Todos.First(d => d.Lado == LadoDaTestemunha.Favor);
            _botoes = new BotoesFalsos();
            _motor = new MotorFalso();
            JulgamentoEmCena.CriarMotor = _ => _motor;
            _microfone = new MicrofoneFalso();
            JulgamentoEmCena.CriarMicrofone = _ => _microfone;
            JulgamentoEmCena.Leitura = 0f;
        }

        [TearDown]
        public void Limpar()
        {
            JulgamentoEmCena.CriarMotor = null;
            JulgamentoEmCena.CriarMicrofone = null;
            Opcoes.Resposta = _respostaDoJogador;
            Opcoes.GuardarRegistro = _registroDoJogador;
            Assert.IsTrue(GravadorDoRegistro.Fila.Wait(5000), "O registro não acabou de gravar.");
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

        private static RegrasDoTribunal Regras => RegrasDoTribunal.Ler(Resources.Load<TextAsset>("Dados/regras-do-tribunal").text);
        private static string NaFala(int fala) => $"Fala {fala} de {Regras.Balanco.Falas}";
        private static int DepoisDoDepoimento => Regras.Roteiro.Depoimento.Max();
        private static int DepoisDaOculta => Regras.Roteiro.TestemunhaOculta.Max();

        /// <summary>Guarda um julgamento na primeira vez do réu, com o sorteio escolhido, e o abre como quem continua.</summary>
        private IEnumerator Continuar(Func<Julgamento, bool> serve)
        {
            var regras = RegrasDoTribunal.Ler(Resources.Load<TextAsset>("Dados/regras-do-tribunal").text);
            for (var semente = 0; semente < 5000; semente++)
            {
                var diario = new DiarioDoJulgamento { CasoId = _caso.Id, JuizId = _caso.Juiz, Papel = Papel.Bandido, Depoimento = Partida.Depoimento.Id, Semente = semente, Desvios = true };
                if (!serve(Julgamento.Abrir(regras, diario))) continue;
                ServicoPerfil.Atual.GuardarAndamento(new PartidaSalva { Diario = Julgamento.Abrir(regras, diario).Diario(), Sessao = new EstadoDaSessao(), Idioma = "pt-BR" });
                yield return Abrir();
                yield return Ate(() => PlacaAberta, "perguntar se continua");
                yield return Confirmar(Peca("escolha-0"));
                yield return Ate(() => MinhaVez, "continuar");
                yield break;
            }
            Assert.Fail("Nenhum sorteio serviu.");
        }

        /// <summary>Joga como o teste vai jogar, só com conversa que o juiz ignora, até a primeira troca, regra ou sentença.</summary>
        private static bool Tem(Julgamento j, Func<Julgamento, bool> esperado, bool semRegra = true)
        {
            while (true)
            {
                if (esperado(j)) return true;
                if (j.Fase != Fase.Interrogatorio && j.Fase != Fase.DefesaFinal || semRegra && j.PodeInventarRegra) return false;
                j.Jogar("Sou inocente", Jogada.Improvisar);
                j.Reagir(ReacaoDoJuiz.Indiferente);
            }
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
            _motor.Jogada = "D"; // o segredo já vale na primeira fala
            yield return Abrir();
            yield return Falar("Essa prova é falsa.");
            yield return Ate(() => MinhaVez, "o juiz responder");
            Assert.IsTrue(Visivel("painel"));
            Assert.IsTrue(Peca("acao-segredo").enabledSelf);
            _motor.Reacao = "A";
            // As jogadas só valem depois que o assunto aparece. A contestação sai de vez em quando, até a prova falsa ter aparecido.
            yield return FalarAteAPlaca(n =>
            {
                _motor.Jogada = n == DepoisDoDepoimento ? "B" : n == DepoisDoDepoimento + 1 ? "C" : n == DepoisDaOculta ? "M" : n > DepoisDaOculta && n % 2 == 0 ? "A" : "J";
                return $"História número {n}, com um tio diferente.";
            });

            Assert.AreEqual("Absolvido!", Texto("papel-titulo"));
            Assert.IsTrue(Visivel("desfecho"));
            StringAssert.Contains("de nuvem", Texto("legenda-texto"));
            StringAssert.Contains("Caso vencido.", Texto("papel-texto"));

            var medalhas = Peca("medalhas-ganhas");
            Assert.That(medalhas.childCount, Is.InRange(2, 5));
            Assert.AreEqual("bandido-primeiro-julgamento", medalhas[0].name);
            var ultima = medalhas[medalhas.childCount - 1];
            Assert.AreEqual(Visibility.Hidden, ultima.resolvedStyle.visibility, "Caem uma de cada vez.");
            yield return Ate(() => ultima.resolvedStyle.visibility == Visibility.Visible, "a última medalha cair");
            yield return new WaitForSecondsRealtime(0.8f);
            Assert.AreEqual(0f, ultima.resolvedStyle.translate.y, 0.5f);
            var palco = Peca("palco").worldBound;
            Assert.IsTrue(ultima.worldBound.yMax <= Peca("papel-rolo").worldBound.yMin + 1f && Peca("escolha-0").worldBound.yMax <= palco.yMax && Peca("papel-titulo").worldBound.yMin >= palco.yMin, "A placa não coube.");
            yield return Cancelar();
            Assert.AreEqual("Julgamento em pausa", Texto("papel-titulo"));
            yield return null;
            Assert.IsFalse(Visivel("medalhas-ganhas"), "As medalhas são só do resultado.");
            yield return Confirmar(Peca("escolha-0"));
            yield return null;
            Assert.IsTrue(Visivel("medalhas-ganhas"));

            var perfil = ServicoPerfil.Abrir(1);
            Assert.IsTrue(perfil.CasoVencido(Papel.Bandido, _caso.Id), "O resultado não foi para o save.");
            yield return Confirmar(Peca("escolha-0"));
            Assert.IsTrue(Visivel("historia-fundo"));
            yield return Confirmar(Peca("historia-voltar"));
            Assert.IsTrue(_cena.Saindo);
        }

        [UnityTest, Timeout(120000)]
        public IEnumerator QuemJaPerdeuOCaso_OuveAPiada_EOLimiteMaisBaixoSobreviveASair()
        {
            DiarioDoJulgamento Guardado() => ServicoPerfil.Abrir(1).Andamento(_caso.Id).Diario;
            yield return Abrir();
            yield return Ate(() => MinhaVez, "chegar a vez do réu");
            Assert.AreEqual((double?)Regras.Limite(_caso.Id), Guardado().Absolve);
            Assert.IsNotNull(Guardado().ProvaFalsa, "Sem ela, dá para jogar antes da hora.");

            var perfil = ServicoPerfil.Abrir(1);
            perfil.EsquecerAndamento(_caso.Id);
            for (var n = 0; n < 2; n++)
                perfil.RegistrarJulgamento(new ResultadoJulgamento { CasoId = _caso.Id, OponenteId = _caso.Juiz, Papel = Papel.Bandido, Veredito = Veredito.Condenado });
            var amolecido = Regras.Limite(_caso.Id, 2);
            Assert.Less(amolecido, Regras.Limite(_caso.Id));
            Partida.Depoimento = DepoimentoOculto.Todos[0];
            yield return AbrirLendo(0.4f);
            yield return Ate(() => Texto("legenda-texto") == Textos.De("partida.conhecido"), "o narrador fazer a piada");
            JulgamentoEmCena.Leitura = 0f;
            yield return Confirmar(Peca("pular"));
            yield return Falar("Sou inocente.");
            yield return Ate(() => MinhaVez, "o juiz responder");
            Assert.AreEqual((double?)amolecido, Guardado().Absolve);

            yield return SairEVoltar();
            yield return Confirmar(Peca("escolha-0"));
            yield return Falar("Continuo inocente.");
            yield return Ate(() => MinhaVez, "o juiz responder");
            Assert.AreEqual((double?)amolecido, Guardado().Absolve);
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
            Assert.AreEqual("Julgamento em pausa", Texto("papel-titulo"));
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
        public IEnumerator Pombo_MandaCartaNoLugarDele_ERecadoCabe()
        {
            Partida.CasoId = "02-pombo-aluguel";
            Partida.Depoimento = null;
            foreach (var idioma in Textos.Idiomas)
            {
                Opcoes.Idioma = idioma;
                yield return Abrir();
                yield return null;
                var recado = _cena.Tela.Q("testemunha").Q<Label>(className: "carta-da-testemunha");
                Assert.AreEqual(Textos.De("carta.02-pombo-aluguel"), recado.text);
                var tamanho = recado.MeasureTextSize(recado.text, recado.contentRect.width, VisualElement.MeasureMode.Exactly, 0f, VisualElement.MeasureMode.Undefined);
                Assert.LessOrEqual(tamanho.y, recado.contentRect.height, idioma);
            }
        }

        [UnityTest]
        public IEnumerator Jornal_CobreATela_CabeEmTodoCaso_EDaLugarAAbertura()
        {
            JulgamentoEmCena.Leitura = 1f;
            _motor.Demora = new TaskCompletionSource<bool>();
            yield return Abrir();
            yield return Ate(() => Visivel("jornal") && Texto("jornal-titulo").Length > 0, "o jornal sair");
            Assert.AreEqual(Textos.De("partida.ligando"), Texto("jornal-espera"));
            Assert.IsFalse(Visivel("abertura"));
            Assert.IsTrue(Peca("comandos").enabledSelf, "Dá para desistir enquanto carrega.");
            yield return new WaitForSecondsRealtime(1f);
            var titulo = (Label)Peca("jornal-titulo");
            var linha = (Label)Peca("jornal-linha");
            var regras = RegrasDoTribunal.Ler(Resources.Load<TextAsset>("Dados/regras-do-tribunal").text);
            foreach (var idioma in Textos.Idiomas)
            foreach (var caso in ServicoPerfil.LerCatalogo().Casos)
                foreach (var noticia in TextosDoCaso.Ler(Resources.Load<TextAsset>(TextosDoCaso.Caminho(caso.Id, idioma)).text, regras).Jornal
                    // As maiores que a LLM pode escrever.
                    .Append(new Manchete { Titulo = string.Concat(Enumerable.Repeat("Pombo cobra ", 8)).Substring(0, 90), Linha = string.Concat(Enumerable.Repeat("Estátua deve ", 9)).Substring(0, 110) }))
                {
                    float Altura(Label l, string texto) => l.MeasureTextSize(texto, Peca("jornal-noticia").contentRect.width, VisualElement.MeasureMode.Exactly, 0f, VisualElement.MeasureMode.Undefined).y;
                    Assert.LessOrEqual(Altura(titulo, noticia.Titulo) + Altura(linha, noticia.Linha) + 18f, Peca("jornal-noticia").contentRect.height, noticia.Titulo);
                }
            _motor.Demora.SetResult(true);
            yield return Ate(() => Visivel("abertura"), "o jornal dar lugar à abertura", 12f);
            yield return Ate(() => !Visivel("jornal"), "o jornal sumir", 2f);
            JulgamentoEmCena.Leitura = 0f;
        }

        [UnityTest]
        public IEnumerator Abertura_MostraOCaso_EPulaSemMouse()
        {
            JulgamentoEmCena.Leitura = 1f;
            yield return Abrir();
            yield return Ate(() => Visivel("abertura"), "o jornal passar e a abertura começar", 20f);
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

        private bool NarradorNaSala => Visivel("narrador");

        /// <summary>Um desenho dele está à mostra: 0 é a boca fechada e 1, a aberta.</summary>
        private bool NarradorMostra(int quadro) => Peca("narrador")[0][quadro].resolvedStyle.visibility == Visibility.Visible;

        private bool QuemLe(string chave) => Visivel("legenda") && Texto("legenda-quem") == Textos.De(chave);

        /// <summary>Abre sem jornal, mas com as leituras durando o bastante para olhar a tela, e adianta a abertura.</summary>
        private IEnumerator AbrirLendo(float leitura)
        {
            _motor.Demora = new TaskCompletionSource<bool>();
            yield return Abrir();
            Assert.IsFalse(NarradorNaSala, "Ele só vem quando tem o que ler.");
            JulgamentoEmCena.Leitura = leitura;
            _motor.Demora.SetResult(true);
            yield return Ate(() => Visivel("abertura"), "a abertura começar");
            yield return Cancelar();
            yield return Ate(() => QuemLe("partida.narrador"), "a narração começar");
        }

        [UnityTest, Timeout(120000)]
        public IEnumerator Narrador_SobeParaLer_MexeABoca_ESaiQuandoOutroFala()
        {
            yield return AbrirLendo(0.4f);
            yield return Ate(() => NarradorNaSala, "o narrador aparecer");
            bool fechou = false, abriu = false;
            yield return Ate(() =>
            {
                fechou |= NarradorMostra(0);
                abriu |= NarradorMostra(1);
                return fechou && abriu;
            }, "ele mexer a boca");

            var narrou = true;
            yield return Ate(() =>
            {
                if (QuemLe("partida.narrador")) Assert.IsTrue(narrou && NarradorNaSala, "Ele desceu entre uma leitura e outra.");
                else narrou = false;
                return !narrou;
            }, "o juiz assumir", 60f);
            yield return Ate(() => !NarradorNaSala, "o narrador descer", 1f);
            yield return Ate(() =>
            {
                Assert.IsFalse(NarradorNaSala, "Ele voltou na fala do juiz.");
                return MinhaVez;
            }, "chegar a vez do réu", 60f);
            yield return null;
            Assert.IsFalse(NarradorNaSala);
        }

        [UnityTest, Timeout(120000)]
        public IEnumerator Narrador_LeODepoimento_ESaiAntesDaTestemunhaOculta()
        {
            yield return Continuar(j => j.Fase == Fase.Interrogatorio && Tem(j, x => x.Fala > DepoisDaOculta));
            var depoimento = string.Format(Textos.De("partida.depoimento.de"), CasoEm("pt-BR").Testemunha);
            bool leu = false, anunciou = false, ouviu = false;
            for (var n = 0; !ouviu; n++)
            {
                Assert.Less(n, 25, "A testemunha oculta não veio.");
                JulgamentoEmCena.Leitura = 0.15f;
                yield return Falar($"História número {n}, com um tio diferente.");
                yield return Ate(() => !MinhaVez, "a vez passar");
                var saiu = 0f;
                yield return Ate(() =>
                {
                    var lendo = Texto("legenda-quem") == depoimento;
                    if (lendo || QuemLe("partida.narrador"))
                    {
                        saiu = Time.realtimeSinceStartup;
                        if (!NarradorNaSala) return MinhaVez; // chega no quadro seguinte
                        if (lendo) leu = true;
                        else if (Peca("acao-depoimento").enabledSelf) anunciou = true;
                    }
                    else if (Time.realtimeSinceStartup > saiu + 0.6f)
                    {
                        Assert.IsFalse(NarradorNaSala, "Ele ficou na sala depois de ler.");
                        ouviu |= QuemLe("partida.oculta");
                    }
                    return MinhaVez;
                }, "o julgamento andar", 60f);
            }
            Assert.IsTrue(leu, "Ele não apareceu no depoimento.");
            Assert.IsTrue(anunciou, "Ele não apresentou a testemunha oculta.");
        }

        private TextosDoCaso CasoEm(string idioma) =>
            TextosDoCaso.Ler(Resources.Load<TextAsset>(TextosDoCaso.Caminho(_caso.Id, idioma)).text, RegrasDoTribunal.Ler(Resources.Load<TextAsset>("Dados/regras-do-tribunal").text));

        /// <summary>Joga até o juiz comentar o depoimento e anota cada legenda e a expressão do narrador nela.</summary>
        private IEnumerator OuvirODepoimento(List<(string Quem, string Texto, string Narrador)> legendas, Action aCadaQuadro = null)
        {
            JulgamentoEmCena.Leitura = 0.05f;
            for (var n = 0; !Peca("acao-depoimento").enabledSelf; n++)
            {
                Assert.Less(n, 25, "O depoimento não veio.");
                legendas.Clear();
                yield return Falar($"História número {n}, com um tio diferente.");
                yield return Ate(() => !MinhaVez, "a vez passar");
                yield return Ate(() =>
                {
                    aCadaQuadro?.Invoke();
                    var agora = (Texto("legenda-quem"), Texto("legenda-texto"), NarradorNaSala ? Peca("narrador")[0][0].resolvedStyle.backgroundImage.vectorImage.name : null);
                    if (legendas.Count == 0 || legendas[legendas.Count - 1] != agora) legendas.Add(agora);
                    return MinhaVez;
                }, "o julgamento andar", 60f);
            }
        }

        [UnityTest, Timeout(120000)]
        public IEnumerator Depoimento_TemAnuncioEFecho_NoIdiomaDoJulgamento([Values("pt-BR", "en")] string idiomaDoJogo)
        {
            Opcoes.Idioma = idiomaDoJogo; // o julgamento guardado está em português
            yield return Continuar(j => j.Fase == Fase.Interrogatorio && Tem(j, x => x.Fala > DepoisDoDepoimento));
            var vistas = new List<(string Quem, string Texto, string Narrador)>();
            yield return OuvirODepoimento(vistas);

            const string Narrador = "Microfônio Vozeirão", Anuncio = "Atenção: depoimento por escrito. Quem assina é o cone. Eu só empresto a voz.", Fim = "Fim do depoimento. Volto a ser eu.";
            // A mesma legenda aparece de novo quando só a expressão dele muda.
            var ordem = vistas.Select(v => (v.Quem, v.Texto)).Where((v, i) => i == 0 || v != (vistas[i - 1].Quem, vistas[i - 1].Texto)).ToList();
            var comeco = ordem.IndexOf((Narrador, Anuncio));
            Assert.GreaterOrEqual(comeco, 0, "Faltou o anúncio.");
            var esperado = new List<(string, string)> { (Narrador, Anuncio) };
            esperado.AddRange(CasoEm("pt-BR").Depoimento.Select(p => ("Depoimento: o cone", p)));
            esperado.Add((Narrador, Fim));
            esperado.Add((Texto("painel-nome"), _motor.Frase));
            CollectionAssert.AreEqual(esperado, ordem.Skip(comeco).Take(esperado.Count));

            CollectionAssert.Contains(vistas, (Narrador, Anuncio, "calmo"));
            foreach (var paragrafo in CasoEm("pt-BR").Depoimento) CollectionAssert.Contains(vistas, ("Depoimento: o cone", paragrafo, "lendo"));
            CollectionAssert.Contains(vistas, (Narrador, Fim, "calmo"));

            Assert.IsTrue(_motor.Pedidos.Any(p => p.Contains(CasoEm("pt-BR").Depoimento[0])), "A IA não recebeu o depoimento.");
            foreach (var pedido in _motor.Pedidos)
            {
                StringAssert.DoesNotContain("empresto a voz", pedido);
                StringAssert.DoesNotContain("Volto a ser eu", pedido);
            }
        }

        [UnityTest, Timeout(120000)]
        public IEnumerator PularODepoimento_PulaOFecho_MasNaoOAnuncio()
        {
            ServicoPerfil.Atual.RegistrarJulgamento(new ResultadoJulgamento { CasoId = _caso.Id, OponenteId = _caso.Juiz, Papel = Papel.Bandido, Veredito = Veredito.Condenado });
            yield return Continuar(j => j.Fase == Fase.Interrogatorio && Tem(j, x => x.Fala > DepoisDoDepoimento));
            var vistas = new List<(string Quem, string Texto, string Narrador)>();
            var pulou = false;
            yield return OuvirODepoimento(vistas, () =>
            {
                if (Texto("legenda-quem") != "Depoimento: o cone")
                {
                    // O estilo escrito vale na hora; o calculado, só no quadro seguinte.
                    if (QuemLe("partida.narrador")) Assert.IsTrue(Peca("pular").style.display == DisplayStyle.None, "Do narrador, só o depoimento pode ser pulado.");
                    return;
                }
                if (pulou || !Visivel("pular")) return;
                pulou = true;
                using (var evento = NavigationSubmitEvent.GetPooled())
                {
                    evento.target = Peca("pular");
                    Peca("pular").SendEvent(evento);
                }
            });
            Assert.IsTrue(pulou, "Não deu para pular.");
            Assert.IsTrue(vistas.Any(v => v.Texto.StartsWith("Atenção: depoimento", StringComparison.Ordinal)), "Faltou o anúncio.");
            Assert.AreEqual(1, vistas.Where(v => v.Quem == "Depoimento: o cone").Select(v => v.Texto).Distinct().Count(), "O depoimento seguiu depois de pulado.");
            Assert.IsFalse(vistas.Any(v => v.Texto == Textos.De("partida.depoimento.fim")), "O fecho saiu para quem pulou.");
            Assert.AreEqual((Texto("painel-nome"), _motor.Frase), (vistas[vistas.Count - 1].Quem, vistas[vistas.Count - 1].Texto));
        }

        [UnityTest]
        public IEnumerator AnuncioDoDepoimento_CabeNaLegenda_EmTodoCasoEIdioma()
        {
            yield return Abrir();
            yield return Ate(() => Visivel("legenda") && MinhaVez, "a legenda aparecer");
            var (quem, texto) = ((Label)Peca("legenda-quem"), (Label)Peca("legenda-texto"));
            foreach (var idioma in Textos.Idiomas)
            foreach (var caso in ServicoPerfil.LerCatalogo().Casos)
            {
                var testemunha = TextosDoCaso.Ler(Resources.Load<TextAsset>(TextosDoCaso.Caminho(caso.Id, idioma)).text, RegrasDoTribunal.Ler(Resources.Load<TextAsset>("Dados/regras-do-tribunal").text)).Testemunha;
                quem.text = string.Format(Textos.De("partida.depoimento.de", idioma), testemunha);
                texto.text = string.Format(Textos.De("partida.depoimento.anuncio", idioma), testemunha);
                yield return null;
                yield return null;
                Assert.Less(quem.worldBound.xMax, Peca("legenda").worldBound.xMax, $"{idioma}: {quem.text}");
                Assert.IsFalse(Peca("legenda").worldBound.Overlaps(Peca("painel").worldBound), $"{idioma}: {texto.text}");
            }
        }

        [UnityTest, Timeout(120000)]
        public IEnumerator Narrador_NaoFicaPreso_AoPularAbrirOLivroOuSair()
        {
            // Quem já jogou o caso pode pular a narração.
            ServicoPerfil.Atual.RegistrarJulgamento(new ResultadoJulgamento { CasoId = _caso.Id, OponenteId = _caso.Juiz, Papel = Papel.Bandido, Veredito = Veredito.Condenado });
            yield return AbrirLendo(1f);
            yield return Ate(() => NarradorNaSala, "o narrador aparecer");
            yield return Apertar(Key.R);
            Assert.IsTrue(Visivel("livro-fundo"));
            Assert.IsTrue(NarradorNaSala, "O livro não interrompe a narração.");
            yield return Cancelar();
            yield return Ate(() => !Visivel("livro-fundo"), "o livro fechar");
            yield return Cancelar();
            Assert.AreEqual("Julgamento em pausa", Texto("papel-titulo"));
            yield return Confirmar(Peca("escolha-0"));
            Assert.IsTrue(NarradorNaSala);

            JulgamentoEmCena.Leitura = 0f;
            yield return Confirmar(Peca("pular"));
            yield return Ate(() => !NarradorNaSala, "o narrador descer", 2f);
            yield return Ate(() => MinhaVez, "chegar a vez do réu");
            Assert.IsFalse(NarradorNaSala);

            yield return SairEVoltar();
            yield return Confirmar(Peca("escolha-0"));
            yield return Ate(() => MinhaVez, "continuar");
            Assert.IsFalse(NarradorNaSala, "Quem continua um julgamento não ouve a narração de novo.");

            // Sair no meio da narração, com a tela ainda viva atrás da cortina.
            ServicoPerfil.Atual.EsquecerAndamento(_caso.Id);
            Partida.Depoimento = DepoimentoOculto.Todos[0];
            yield return AbrirLendo(1f);
            yield return Ate(() => NarradorNaSala, "o narrador aparecer de novo");
            yield return Cancelar();
            yield return Confirmar(Peca("escolha-1"));
            Assert.IsTrue(_cena.Saindo);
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
            Assert.AreSame(Peca("acao-escrever"), Foco, "No modo texto, a vez começa em Escrever.");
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
            Assert.AreEqual("Julgamento em pausa", Texto("papel-titulo"));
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
                StringAssert.Contains(FichaDoJuiz.Ler(Resources.Load<TextAsset>(FichaDoJuiz.Caminho(_caso.Juiz, idioma)).text).Ficha, _motor.Instrucoes, $"A IA não julga em {idioma}.");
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
            for (var n = 0; n <= DepoisDaOculta; n++) yield return Falar($"História número {n}, com um tio diferente.");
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

        [UnityTest, Timeout(120000)]
        public IEnumerator JulgamentoDeOutroRoteiro_AvisaNosQuatroIdiomas_EComecaDeNovo_SemMexerNaCarreira()
        {
            var perfil = ServicoPerfil.Atual;
            perfil.RegistrarJulgamento(new ResultadoJulgamento { CasoId = _caso.Id, OponenteId = _caso.Juiz, Papel = Papel.Bandido, Veredito = Veredito.Absolvido });
            perfil.Descobrir(12);
            string Carreira() => $"{perfil.TotalJulgamentos} {perfil.CasoVencido(Papel.Bandido, _caso.Id)} {perfil.Historico.Count} {perfil.ArtigosDescobertos} "
                + string.Join(",", ServicoPerfil.LerCatalogo().Conquistas.Where(c => perfil.Conquistou(c.Id)).Select(c => c.Id));
            var carreira = Carreira();
            StringAssert.Contains("bandido-primeira-absolvicao", carreira);

            foreach (var idioma in Textos.Idiomas)
            {
                Opcoes.Idioma = idioma;
                Partida.Depoimento = DepoimentoOculto.Todos[0];
                var j = Julgamento.Abrir(Regras, new DiarioDoJulgamento { CasoId = _caso.Id, JuizId = _caso.Juiz, Papel = Papel.Bandido, Depoimento = "Contra 1", Semente = 1 });
                for (var n = 0; n < 5; n++)
                {
                    j.Jogar("Sou inocente", Jogada.Improvisar);
                    j.Reagir(ReacaoDoJuiz.Indiferente);
                }
                var antigo = j.Diario();
                antigo.Mostrado = null; // como os saves de antes das 22 falas
                perfil.GuardarAndamento(new PartidaSalva { Diario = antigo, Sessao = new EstadoDaSessao(), Idioma = "pt-BR" });
                Assert.IsTrue(perfil.Salvar(out var erro), erro);

                perfil = ServicoPerfil.Abrir(1);
                LogAssert.Expect(LogType.Warning, new System.Text.RegularExpressions.Regex("descartado"));
                yield return Abrir();
                yield return Ate(() => PlacaAberta, "avisar que o julgamento não continua");
                yield return null;
                yield return null;
                Assert.AreEqual((Textos.De("partida.prescreveu", idioma), Textos.De("partida.prescreveu.texto", idioma)), (Texto("papel-titulo"), Texto("papel-texto")));
                Assert.AreEqual(1, Peca("papel-escolhas").childCount);
                Assert.AreSame(Peca("escolha-0"), Foco);
                Assert.LessOrEqual(Peca("escolha-0").layout.width, Peca("papel-escolhas").layout.width, idioma);
                foreach (var nome in new[] { "papel-titulo", "papel-texto" })
                {
                    var rotulo = _cena.Tela.Q<Label>(nome);
                    var altura = rotulo.MeasureTextSize(rotulo.text, rotulo.contentRect.width, VisualElement.MeasureMode.Exactly, 0f, VisualElement.MeasureMode.Undefined).y;
                    Assert.LessOrEqual(altura, rotulo.contentRect.height + 1f, $"{idioma}: {nome}");
                }

                // Quem sai sem responder vê o aviso de novo na próxima vez.
                yield return Cancelar();
                Assert.AreEqual(Textos.De("partida.sair"), Texto("papel-titulo"));
                Assert.AreEqual(antigo.Id, ServicoPerfil.Abrir(1).Andamento(_caso.Id).Diario.Id);
                yield return Confirmar(Peca("escolha-0"));
                yield return Confirmar(Peca("escolha-0"));
                yield return Ate(() => MinhaVez, "começar do zero");
                Assert.IsFalse(PlacaAberta);
                Assert.AreEqual(string.Format(Textos.De("partida.fala"), 1, Regras.Balanco.Falas), Texto("painel-fala"));

                perfil = ServicoPerfil.Abrir(1);
                Assert.AreNotEqual(antigo.Id, perfil.Andamento(_caso.Id).Diario.Id);
                Assert.AreEqual(carreira, Carreira());
            }
        }

        [UnityTest, Timeout(120000)]
        public IEnumerator DefesaAntesDasPerguntas_ApareceNaTela_ESeguePorTudo()
        {
            yield return Continuar(j => j.Fase == Fase.DefesaFinal && Tem(j, x => x.Pena != null));
            Assert.IsTrue(Visivel("painel-fase"));
            StringAssert.Contains("Ordem trocada", Texto("painel-fase"));
            Assert.IsFalse(Visivel("painel-fala"), "Na defesa final não há contagem de falas.");
            yield return Falar("Sou inocente");
            yield return Ate(() => MinhaVez, "começarem as perguntas");
            Assert.AreEqual(NaFala(1), Texto("painel-fala"));

            yield return SairEVoltar();
            yield return Confirmar(Peca("escolha-0"));
            yield return Ate(() => MinhaVez, "continuar nas perguntas");
            Assert.AreEqual(NaFala(1), Texto("painel-fala"));
            Assert.IsTrue(Visivel("painel-fase"));
            for (var n = 1; n <= Regras.Balanco.Falas; n++) yield return Falar("Sou inocente");
            yield return Ate(() => PlacaAberta, "sair a sentença sem outra defesa final");
            Assert.AreEqual("Aceitar ou recorrer?", Texto("papel-titulo"));
            yield return Confirmar(Peca("escolha-2"));
            yield return Ate(() => MinhaVez, "o novo juiz assumir");
            Assert.IsFalse(Visivel("painel-fase"), "No recurso, a troca do outro juiz não conta mais.");
        }

        [UnityTest, Timeout(120000)]
        public IEnumerator PerguntasCortadas_VaoParaADefesaFinal()
        {
            yield return Continuar(j => Tem(j, x => x.Troca == TrocaDeFase.CortarPerguntas));
            Assert.IsFalse(Visivel("painel-fase"));
            for (var n = 0; !Visivel("painel-fase"); n++)
            {
                Assert.Less(n, Regras.Balanco.Falas, "As perguntas não foram cortadas.");
                yield return Falar("Sou inocente");
                yield return Ate(() => MinhaVez, "o julgamento andar");
            }
            StringAssert.Contains("pulou o resto das perguntas", Texto("painel-fase"));
            Assert.IsFalse(Visivel("painel-fala"));
            yield return Falar("Sou inocente");
            yield return Ate(() => PlacaAberta, "sair a sentença");
        }

        [UnityTest, Timeout(120000)]
        public IEnumerator DefesaPulada_VaiDiretoParaASentenca()
        {
            yield return Continuar(j => Tem(j, x => x.Troca == TrocaDeFase.PularDefesa));
            for (var n = 0; n < Regras.Balanco.Falas; n++) yield return Falar("Sou inocente");
            yield return Ate(() => PlacaAberta, "sair a sentença");
            Assert.AreEqual("Aceitar ou recorrer?", Texto("papel-titulo"));
            StringAssert.Contains("dispensou a defesa final", Texto("painel-fase"));
        }

        [UnityTest, Timeout(120000)]
        public IEnumerator RegraInventada_FicaNoPainel_ESobreviveAoSave()
        {
            yield return Continuar(j => j.Fase == Fase.Interrogatorio && Tem(j, x => x.PodeInventarRegra, semRegra: false));
            Assert.IsFalse(Visivel("painel-inventadas"));
            for (var n = 0; !Visivel("painel-inventadas"); n++)
            {
                Assert.Less(n, Regras.Balanco.Falas, "O juiz não inventou nada.");
                yield return Falar("Sou inocente");
                yield return Ate(() => MinhaVez, "o julgamento andar");
            }
            StringAssert.Contains(_motor.Regra, Texto("painel-inventadas"));

            yield return SairEVoltar();
            yield return Confirmar(Peca("escolha-0"));
            yield return Ate(() => MinhaVez, "continuar");
            StringAssert.Contains(_motor.Regra, Texto("painel-inventadas"));

            _motor.Conferida = "B"; // quebra a regra
            var paciencia = Peca("paciencia").style.scale.value.value.x;
            yield return Falar("Foi o vento");
            yield return Ate(() => MinhaVez, "o juiz responder");
            yield return Falar("Foi o vento de novo");
            yield return Ate(() => MinhaVez, "o juiz responder de novo");
            Assert.AreEqual(paciencia, Peca("paciencia").style.scale.value.value.x, 0.001f, "A cobrança está desligada nas regras: a LLM ainda acusa quem não quebrou nada.");
        }

        // ---- Voz ou texto ----

        private bool MinhaVezDeFalar => Peca("acao-falar").enabledSelf;

        private IEnumerator AbrirPorVoz()
        {
            Opcoes.Resposta = FormaDeResposta.Voz;
            yield return Abrir();
            yield return Ate(() => MinhaVezDeFalar, "chegar a vez do réu");
        }

        /// <summary>Aperta Falar com a voz quebrada e espera a saída.</summary>
        private IEnumerator FalarSemConseguir(string motivo)
        {
            yield return Apertar(Key.V);
            yield return Ate(() => PlacaAberta, "oferecer o texto");
            Assert.AreEqual(Textos.De("partida.sem-voz"), Texto("papel-titulo"));
            Assert.AreEqual(Textos.De(motivo), Texto("papel-texto"));
            Assert.AreSame(Peca("escolha-0"), Foco, "Tentar de novo vem selecionado: a outra escolha não tem volta.");
            Assert.IsFalse(_microfone.Gravando);
            Assert.AreEqual(0, _motor.OuvidoPronto.Abertas, "A escuta ficou aberta.");
        }

        [UnityTest]
        public IEnumerator ModoTexto_SoEscreve_ENuncaLigaOMicrofone()
        {
            yield return Abrir();
            yield return Ate(() => MinhaVez, "chegar a vez do réu");
            Assert.IsNull(_motor.Ouvido, "O ouvido carregou para quem escreve.");
            Assert.IsFalse(Visivel("acao-falar"));
            Assert.IsFalse(MinhaVezDeFalar);
            Assert.AreEqual("É a sua vez. Escreva.", Texto("aviso"));
            yield return Apertar(Key.V);
            InputSystem.QueueStateEvent(_botoes.Controle, new GamepadState { rightTrigger = 1f });
            yield return null;
            InputSystem.QueueStateEvent(_botoes.Controle, new GamepadState());
            yield return null;
            yield return Confirmar(Peca("acao-falar"));
            Assert.AreEqual((0, false), (_microfone.Gravacoes, PlacaAberta));
            Assert.AreEqual("É a sua vez. Escreva.", Texto("aviso"));
            yield return Falar("Sou inocente.");
            yield return Ate(() => MinhaVez, "o juiz responder");
            Assert.AreEqual(NaFala(2), Texto("painel-fala"));
        }

        [UnityTest]
        public IEnumerator ModoVoz_SoFala_EMostraOQueOuve()
        {
            _motor.OuvidoPronto.Demora = true;
            yield return AbrirPorVoz();
            Assert.IsFalse(Visivel("acao-escrever"));
            Assert.AreSame(Peca("acao-falar"), Foco);
            Assert.AreEqual("É a sua vez. Fale.", Texto("aviso"));
            yield return Apertar(Key.T);
            InputSystem.QueueStateEvent(_botoes.Controle, new GamepadState(GamepadButton.North));
            yield return null;
            InputSystem.QueueStateEvent(_botoes.Controle, new GamepadState());
            yield return null;
            yield return Confirmar(Peca("acao-escrever"));
            Assert.IsFalse(Visivel("escrever"), "A tecla de escrever abriu o campo.");
            Assert.AreEqual(0, _microfone.Gravacoes, "O microfone ligou antes de o jogador falar.");

            yield return Apertar(Key.V);
            yield return Ate(() => QuemLe("partida.voce"), "mostrar o que ouve");
            Assert.IsTrue(_microfone.Gravando);
            Assert.AreEqual("Sou inocente", Texto("legenda-texto"));
            yield return Apertar(Key.V);
            yield return Ate(() => MinhaVezDeFalar && Texto("painel-fala") == NaFala(2), "o juiz responder");
            Assert.IsFalse(_microfone.Gravando);
            Assert.IsTrue(_motor.Pedidos.Any(p => p.Contains("Sou inocente")));
        }

        [UnityTest, Timeout(120000)]
        public IEnumerator ModoVoz_ValeNoRecurso()
        {
            _motor.Jogada = "G";
            yield return AbrirPorVoz();
            for (var recurso = 0; recurso < 2; recurso++)
            {
                for (var n = 0; !PlacaAberta; n++)
                {
                    Assert.Less(n, 60, "O julgamento não andou.");
                    Assert.IsFalse(Visivel("acao-escrever"));
                    _motor.OuvidoPronto.Fala = $"Que tribunal bagunçado, número {n}, de verdade mesmo";
                    yield return Apertar(Key.V);
                    yield return Ate(() => !MinhaVezDeFalar || PlacaAberta, "a vez passar");
                    yield return Ate(() => MinhaVezDeFalar || PlacaAberta, "o julgamento andar");
                }
                if (recurso == 1) break;
                Assert.AreEqual("Aceitar ou recorrer?", Texto("papel-titulo"));
                yield return Confirmar(Peca("escolha-2"));
                yield return Ate(() => MinhaVezDeFalar, "o novo juiz assumir");
                Assert.AreEqual("É a sua vez. Fale.", Texto("aviso"));
            }
            Assert.AreEqual(1, ServicoPerfil.Abrir(1).TotalJulgamentos);
        }

        [UnityTest]
        public IEnumerator QuemContinua_SegueNoMesmoModo_MesmoMudandoAOpcao([Values] FormaDeResposta modo)
        {
            var outro = modo == FormaDeResposta.Voz ? FormaDeResposta.Texto : FormaDeResposta.Voz;
            var (minha, outra) = modo == FormaDeResposta.Voz ? ("acao-falar", "acao-escrever") : ("acao-escrever", "acao-falar");
            Opcoes.Resposta = modo;
            yield return Abrir();
            yield return Ate(() => Peca(minha).enabledSelf, "chegar a vez do réu");
            Assert.AreEqual(modo, ServicoPerfil.Abrir(1).Andamento(_caso.Id).Resposta);

            Opcoes.Resposta = outro;
            _motor = new MotorFalso();
            yield return SairEVoltar();
            yield return Confirmar(Peca("escolha-0"));
            yield return Ate(() => Peca(minha).enabledSelf, "continuar");
            Assert.IsFalse(Visivel(outra));
            Assert.AreEqual(modo == FormaDeResposta.Voz, _motor.Ouvido != null);

            yield return SairEVoltar();
            yield return Confirmar(Peca("escolha-1"));
            yield return Ate(() => Peca(outra).enabledSelf, "começar de novo com a opção atual");
            Assert.IsFalse(Visivel(minha));
        }

        [UnityTest]
        public IEnumerator JulgamentoDeAntesDaEscolha_UsaAOpcaoAtual()
        {
            yield return Continuar(j => j.Fase == Fase.Interrogatorio); // guardado sem a forma de responder
            Assert.IsFalse(Visivel("acao-falar"));
            Assert.AreEqual(FormaDeResposta.Texto, ServicoPerfil.Abrir(1).Andamento(_caso.Id).Resposta);
        }

        [UnityTest, Timeout(120000)]
        public IEnumerator SemMicrofoneNoMeio_DaParaTentarDeNovo_OuTerminarPorTexto()
        {
            yield return AbrirPorVoz();
            var fala = Texto("painel-fala");
            _microfone.Existe = false;
            yield return FalarSemConseguir("partida.sem-microfone");
            yield return Cancelar();
            Assert.AreEqual("Julgamento em pausa", Texto("papel-titulo"));
            yield return Confirmar(Peca("escolha-0"));
            Assert.AreEqual(Textos.De("partida.sem-voz"), Texto("papel-titulo"));

            _microfone.Existe = true;
            yield return Confirmar(Peca("escolha-0"));
            yield return Ate(() => MinhaVezDeFalar, "devolver a vez");
            Assert.AreEqual(fala, Texto("painel-fala"), "A tentativa gastou a fala.");
            Assert.AreSame(Peca("acao-falar"), Foco);
            _motor.OuvidoPronto.Demora = true;
            yield return Apertar(Key.V);
            yield return Ate(() => _microfone.Gravando, "voltar a ouvir");

            _microfone.Perdido = true; // tirou da tomada enquanto falava
            yield return Ate(() => PlacaAberta, "oferecer o texto");
            Assert.AreEqual(Textos.De("partida.sem-microfone"), Texto("papel-texto"));
            Assert.IsFalse(_microfone.Gravando);
            yield return Confirmar(Peca("escolha-1"));
            yield return Ate(() => MinhaVez, "passar para o texto");
            Assert.AreEqual(fala, Texto("painel-fala"));
            Assert.IsFalse(Visivel("acao-falar"));
            Assert.AreSame(Peca("acao-escrever"), Foco);
            Assert.IsNull(_motor.Ouvido, "O ouvido ficou na memória sem uso.");
            Assert.AreEqual(FormaDeResposta.Voz, Opcoes.Resposta, "A saída vale só para esta partida.");
            yield return Falar("Sou inocente.");
            yield return Ate(() => MinhaVez, "o juiz responder");

            yield return SairEVoltar();
            yield return Confirmar(Peca("escolha-0"));
            yield return Ate(() => MinhaVez, "continuar por texto");
            yield return FalarAteAPlaca(n => $"História número {n}, com um tio diferente.");
            Assert.AreEqual("Aceitar ou recorrer?", Texto("papel-titulo"));
            Assert.AreEqual(1, _microfone.Gravacoes);
        }

        [UnityTest]
        public IEnumerator OuvidoQueFalha_ReligaAoTentarDeNovo()
        {
            _motor.FalhasDoOuvido = 1;
            yield return AbrirPorVoz();
            yield return FalarSemConseguir("partida.sem-ouvido");
            yield return Confirmar(Peca("escolha-0"));
            yield return Ate(() => MinhaVezDeFalar, "devolver a vez");
            Assert.IsNotNull(_motor.Ouvido);

            _motor.OuvidoPronto.Quebrado = true; // carregou, mas quebra ao ouvir
            LogAssert.Expect(LogType.Warning, new System.Text.RegularExpressions.Regex("ouvido da IA falhou"));
            yield return FalarSemConseguir("partida.sem-ouvido");
            _motor.OuvidoPronto.Quebrado = false;
            yield return Confirmar(Peca("escolha-0"));
            yield return Ate(() => MinhaVezDeFalar, "devolver a vez de novo");
            yield return Apertar(Key.V);
            yield return Ate(() => Texto("painel-fala") == NaFala(2), "ouvir");
        }

        [UnityTest]
        public IEnumerator MicrofoneNoMudo_OfereceOTextoNaSegundaVez()
        {
            _motor.OuvidoPronto.Fala = "";
            yield return AbrirPorVoz();
            yield return Apertar(Key.V);
            yield return Ate(() => Texto("aviso") == Textos.De("partida.nao-ouvi"), "avisar que não ouviu");
            Assert.IsFalse(PlacaAberta);
            yield return FalarSemConseguir("partida.mudo");
            Assert.AreEqual(NaFala(1), Texto("painel-fala"));
        }

        [UnityTest, Timeout(120000)]
        public IEnumerator PlacaDaVoz_LevaAoTeste_SemGastarAFalaNemContarSilencio()
        {
            yield return AbrirPorVoz();
            string fala = Texto("painel-fala"), juiz = Texto("legenda-texto");
            var pedidos = _motor.Pedidos.Count;
            _microfone.Existe = false;
            yield return FalarSemConseguir("partida.sem-microfone");
            yield return Confirmar(Peca("escolha-2"));
            yield return Ate(() => Visivel("tela-teste"), "abrir o teste");
            Assert.IsFalse(PlacaAberta);
            Assert.AreSame(Peca("teste-gravar"), Foco);
            yield return Confirmar(Peca("teste-gravar"));
            Assert.AreEqual(Textos.De("teste.sem-microfone"), Texto("teste-recado"));

            // Fechar sem conseguir volta à placa, com a saída por texto.
            yield return Cancelar();
            yield return Ate(() => PlacaAberta, "voltar à placa");
            Assert.IsFalse(Visivel("tela-teste"));
            Assert.AreEqual(Textos.De("partida.sem-voz"), Texto("papel-titulo"));

            _microfone.Existe = true;
            yield return Confirmar(Peca("escolha-2"));
            yield return Ate(() => Visivel("tela-teste"), "abrir o teste de novo");
            _motor.OuvidoPronto.Demora = true;
            yield return Confirmar(Peca("teste-gravar"));
            Assert.IsTrue(_microfone.Gravando);
            _microfone.Escuta.Receber(Enumerable.Range(0, 16000).Select(i => 0.3f * Mathf.Sin(i * 0.07f)).ToArray());
            yield return Ate(() => Texto("teste-recado") == "Sou inocente", "transcrever ao vivo");
            yield return Confirmar(Peca("teste-gravar"));
            yield return Ate(() => Texto("teste-recado") == "Entendi: “Sou inocente”", "entender");
            Assert.IsFalse(_microfone.Gravando);

            // Agora funciona: Voltar devolve a vez, sem perguntar de novo.
            yield return Confirmar(Peca("teste-voltar"));
            yield return Ate(() => MinhaVezDeFalar, "devolver a vez");
            Assert.IsFalse(PlacaAberta);
            Assert.AreSame(Peca("acao-falar"), Foco);
            Assert.AreEqual((fala, juiz, pedidos), (Texto("painel-fala"), Texto("legenda-texto"), _motor.Pedidos.Count));
            Assert.AreEqual(0, _motor.OuvidoPronto.Abertas);
            yield return Apertar(Key.V);
            yield return Ate(() => _microfone.Gravando, "ouvir");
            yield return Apertar(Key.V);
            yield return Ate(() => MinhaVezDeFalar && Texto("painel-fala") == NaFala(2), "o juiz responder");
        }

        [UnityTest]
        public IEnumerator SairComOTesteGravando_SoltaOMicrofone()
        {
            _motor.OuvidoPronto.Demora = true;
            yield return AbrirPorVoz();
            _microfone.Existe = false;
            yield return FalarSemConseguir("partida.sem-microfone");
            _microfone.Existe = true;
            yield return Confirmar(Peca("escolha-2"));
            yield return Ate(() => Visivel("tela-teste"), "abrir o teste");
            yield return Confirmar(Peca("teste-gravar"));
            Assert.IsTrue(_microfone.Gravando);
            yield return SceneManager.LoadSceneAsync(Partida.CenaSelecao);
            yield return null;
            Assert.IsFalse(_microfone.Gravando);
            Assert.AreEqual(0, _motor.OuvidoPronto.Abertas);
        }

        [UnityTest]
        public IEnumerator Falar_MostraVoceNaHora_ESemOuvirNadaDevolveAPergunta()
        {
            _motor.OuvidoPronto.Fala = "";
            _motor.OuvidoPronto.Demora = true;
            yield return AbrirPorVoz();
            string quem = Texto("legenda-quem"), juiz = Texto("legenda-texto");
            Assert.AreNotEqual("Você", quem);
            yield return Apertar(Key.V);
            Assert.IsTrue(_microfone.Gravando);
            Assert.AreEqual(("Você", "…"), (Texto("legenda-quem"), Texto("legenda-texto")));
            yield return Apertar(Key.V);
            yield return Ate(() => Texto("aviso") == Textos.De("partida.nao-ouvi"), "avisar que não ouviu");
            yield return null;
            Assert.AreEqual((quem, juiz), (Texto("legenda-quem"), Texto("legenda-texto")));
        }

        [UnityTest]
        public IEnumerator PlacaDaVoz_CabeNosQuatroIdiomas()
        {
            _microfone.Existe = false;
            foreach (var idioma in Textos.Idiomas)
            {
                Opcoes.Idioma = idioma;
                Partida.Depoimento = DepoimentoOculto.Todos[0];
                ServicoPerfil.Atual.EsquecerAndamento(_caso.Id);
                yield return AbrirPorVoz();
                yield return FalarSemConseguir("partida.sem-microfone");
                yield return null;
                yield return null;
                Assert.LessOrEqual(Peca("papel-escolhas").Children().Sum(b => b.layout.width + 20f), Peca("papel-escolhas").layout.width, idioma);
                foreach (var chave in new[] { "partida.sem-microfone", "partida.sem-ouvido", "partida.mudo" })
                {
                    ((Label)Peca("papel-texto")).text = Textos.De(chave);
                    yield return null;
                    yield return null;
                    Assert.LessOrEqual(Peca("papel-texto").layout.height, Peca("papel-rolo").layout.height + 1f, $"{idioma}: {chave} precisa rolar.");
                }
            }
        }

        [UnityTest]
        public IEnumerator PainelCheio_NaoEncostaNaLegenda()
        {
            _motor.Regra = "O réu deve cumprimentar cada cadeira da sala pelo nome completo dela antes de responder a qualquer pergunta do juiz.";
            yield return Abrir();
            yield return Ate(() => MinhaVez, "chegar a vez do réu");
            foreach (var idioma in Textos.Idiomas)
            {
                foreach (var nome in new[] { "painel-fase", "painel-inventadas" }) Peca(nome).style.display = DisplayStyle.Flex;
                _cena.Tela.Q<Label>("painel-fase").text = Textos.De("partida.fase.DefesaPrimeiro", idioma);
                _cena.Tela.Q<Label>("painel-inventadas").text = $"<b>{Textos.De("partida.inventadas", idioma)}</b>\n1. {_motor.Regra}\n2. {_motor.Regra}";
                yield return null;
                yield return null;
                Assert.Less(Peca("painel").worldBound.yMax, Peca("acoes").worldBound.yMin, idioma);
                Assert.IsFalse(Peca("painel").worldBound.Overlaps(Peca("legenda").worldBound), idioma);
            }
        }

        // ---- Registro da partida ----

        private RegistroDaPartida Registro(out string texto)
        {
            Assert.IsTrue(GravadorDoRegistro.Fila.Wait(5000), "O registro não acabou de gravar.");
            var arquivo = System.IO.Directory.GetFiles(RegistrosDaPartida.Pasta).Single();
            return RegistroDaPartida.Ler(texto = System.IO.File.ReadAllText(arquivo));
        }

        [UnityTest, Timeout(120000)]
        public IEnumerator Registro_ContaAPartidaInteira_ESegueNoOutroDia()
        {
            Opcoes.GuardarRegistro = true;
            _motor.Jogada = "A";
            yield return Abrir();
            yield return Falar("Essa prova é falsa.");
            yield return Ate(() => MinhaVez, "o juiz responder");
            var parou = Registro(out _);
            Assert.IsFalse(parou.Terminada);
            Assert.AreEqual((Fase.Interrogatorio, 2, 1), (parou.Fase, parou.NaFase, parou.Falas));

            yield return SairEVoltar();
            yield return Confirmar(Peca("escolha-0"));
            _motor.Jogada = "G";
            yield return FalarAteAPlaca(n => "Que tribunal bagunçado, número " + n);
            Assert.AreEqual("Aceitar ou recorrer?", Texto("papel-titulo"));
            Assert.AreEqual(Fase.Sentenca, Registro(out _).Fase);
            yield return Confirmar(Peca("escolha-2"));
            yield return Ate(() => MinhaVez, "o novo juiz assumir");
            _motor.Jogada = "J";
            yield return FalarAteAPlaca(n => $"Eu estava com a minha avó número {n} o tempo todo, de verdade mesmo.");

            var r = Registro(out var texto);
            Assert.IsTrue(r.Terminada && r.EncerrouPorPaciencia);
            Assert.AreEqual(2, r.Sessoes.Count);
            Assert.AreEqual(LadoDaTestemunha.Favor, r.LadoDaOculta);
            var falas = r.Linhas.Where(l => l.Tipo == TipoDeLinha.Fala).ToList();
            Assert.AreEqual("Essa prova é falsa.", falas[0].Texto);
            Assert.AreEqual(FormaDeResposta.Texto, falas[0].Por, "O que veio de antes de sair se perdeu.");
            foreach (var fala in falas)
            {
                Assert.IsNotNull(fala.Segundos);
                Assert.AreEqual("Prossiga, réu.", fala.Juiz?.Texto, "Fala " + fala.Fala);
            }
            Assert.AreEqual(3, r.FalasNoRecurso);
            Assert.IsNotNull(r.Linhas.Single(l => l.Tipo == TipoDeLinha.DefesaRecusada).Texto);
            Assert.IsTrue(r.Linhas.Any(l => l.Tipo == TipoDeLinha.Juiz && l.Juiz.Texto == "Prossiga, réu."));
            StringAssert.DoesNotContain(_pasta, texto);
            StringAssert.DoesNotContain(Environment.UserName, texto);
        }

        [UnityTest]
        public IEnumerator Registro_Desligado_NaoCriaNada()
        {
            yield return Abrir();
            yield return Falar("Sou inocente.");
            yield return Ate(() => MinhaVez, "o juiz responder");
            Assert.IsFalse(System.IO.Directory.Exists(RegistrosDaPartida.Pasta));
        }

        [UnityTest]
        public IEnumerator Registro_QueNaoGrava_NaoParaAPartida()
        {
            Opcoes.GuardarRegistro = true;
            System.IO.File.WriteAllText(RegistrosDaPartida.Pasta, "no lugar da pasta há um arquivo");
            for (var n = 0; n < 2; n++) LogAssert.Expect(LogType.Warning, new System.Text.RegularExpressions.Regex("registro da partida não foi gravado"));
            yield return Abrir();
            yield return Falar("Sou inocente.");
            yield return Ate(() => MinhaVez, "o juiz responder");
            Assert.IsTrue(GravadorDoRegistro.Fila.Wait(5000));
            Assert.IsNotNull(ServicoPerfil.Abrir(1).Andamento(_caso.Id), "O save também deixou de ser gravado.");
        }

        [UnityTest]
        public IEnumerator Registro_ContaAIaQueFalhou_ENaoAFalaQueNaoValeu()
        {
            Opcoes.GuardarRegistro = true;
            yield return Abrir();
            _motor.FalhaAoReconhecer = true;
            yield return Falar("Sou inocente.");
            yield return Ate(() => MinhaVez, "a vez voltar");
            _motor.FalhaAoReconhecer = false;
            yield return Falar("Repito: sou inocente.");
            yield return Ate(() => MinhaVez, "o juiz responder");
            var r = Registro(out var texto);
            Assert.AreEqual("Repito: sou inocente.", r.Linhas.Single(l => l.Tipo == TipoDeLinha.Fala).Texto);
            Assert.AreEqual(1, r.Linhas.Count(l => l.Juiz?.Falhou == true));
            StringAssert.Contains("A IA falhou", texto);
        }

        // ---- Resposta da sala à jogada ----

        private bool PlateiaDiz(OpiniaoDaPlateia opiniao) => Visivel("plateia") && Texto("plateia-plaqueta") == Textos.De("partida.plateia." + opiniao);

        private Julgamento Guardado() =>
            Julgamento.Abrir(RegrasDoTribunal.Ler(Resources.Load<TextAsset>("Dados/regras-do-tribunal").text), ServicoPerfil.Atual.Andamento(_caso.Id).Diario);

        [UnityTest, Timeout(60000)]
        public IEnumerator BoaJogada_BateOCarimbo_EAPlateiaMudaDeLado([Values] bool menosMovimento)
        {
            Partida.OponenteId = "incisorio-virgulus"; // segue as regras à risca: uma prova derrubada já divide a plateia
            MenosMovimento.Ligado = menosMovimento;
            try
            {
                yield return Abrir();
                yield return Ate(() => MinhaVez && PlateiaDiz(OpiniaoDaPlateia.Contra), "a plateia chegar");
                yield return new WaitForSecondsRealtime(0.6f);
                Assert.IsFalse(Visivel("carimbo"));
                _motor.Jogada = "A";
                yield return Falar("Essa prova é falsa.");
                yield return Ate(() => Visivel("carimbo"), "o carimbo bater", 2f);
                Assert.AreEqual(Textos.De("partida.carimbo.ProvaDerrubada"), Texto("carimbo"));
                if (menosMovimento)
                {
                    Assert.AreEqual(1f, Peca("carimbo").style.scale.value.value.x, 0.001f, "O carimbo cresceu na tela.");
                    Assert.AreEqual(0f, Peca("plateia").style.translate.value.y.value, 0.001f, "A plateia pulou.");
                    Assert.AreEqual(0f, Peca("sala").style.translate.value.y.value, 0.001f, "A sala tremeu.");
                }
                yield return Ate(() => Peca("plateia")[0][1].resolvedStyle.visibility == Visibility.Visible, "a plateia abrir a boca", 2f);
                yield return Ate(() => !Visivel("carimbo"), "o carimbo sumir", 5f);
                var esperada = Plateia.Opiniao(RegrasDoTribunal.Ler(Resources.Load<TextAsset>("Dados/regras-do-tribunal").text), Guardado().Diario()).Value;
                Assert.AreNotEqual(OpiniaoDaPlateia.Contra, esperada, "O teste precisa de uma jogada que mude a plateia.");
                Assert.IsTrue(PlateiaDiz(esperada));
                foreach (var medidor in new[] { "paciencia", "regras", "irritacao" }) Assert.IsFalse(Visivel(medidor + "-seta"), medidor);
            }
            finally
            {
                MenosMovimento.Ligado = false;
            }
        }

        [UnityTest, Timeout(60000)]
        public IEnumerator Falta_PiscaSoOMedidorQuePiorou()
        {
            _motor.Jogada = "G";
            yield return Abrir();
            yield return Falar("Que tribunal bagunçado.");
            yield return Ate(() => MinhaVez, "o juiz responder");
            Assert.IsFalse(Visivel("paciencia-seta"), "A primeira ofensa só rende aviso.");
            yield return Falar("Que tribunal feio.");
            yield return Ate(() => Visivel("paciencia-seta") && Visivel("irritacao-seta"), "os medidores piscarem", 2f);
            Assert.IsFalse(Visivel("regras-seta"));
            Assert.IsFalse(Visivel("carimbo"));
            yield return Ate(() => !Visivel("paciencia-seta") && !Visivel("irritacao-seta"), "as setas sumirem", 5f);
            yield return new WaitForSecondsRealtime(0.6f);
            Assert.IsFalse(Visivel("paciencia-seta"), "A seta voltou sozinha.");
        }

        /// <summary>A testemunha está a favor. Usá-la é boa jogada, atacá-la é erro, e a sala não pode contar qual foi.</summary>
        [UnityTest, Timeout(120000)]
        public IEnumerator TestemunhaOculta_SoOJuizReage([Values("L", "M")] string jogada)
        {
            yield return Continuar(j => j.Fase == Fase.Interrogatorio && Tem(j, x => x.OcultaDepos));
            for (var n = 0; !Guardado().OcultaDepos; n++)
            {
                Assert.Less(n, Guardado().TotalDeFalas, "A testemunha oculta não veio.");
                yield return Falar($"História número {n}, com um tio diferente.");
                yield return Ate(() => !MinhaVez, "a vez passar");
                yield return Ate(() => MinhaVez, "o julgamento andar", 30f);
            }
            var plaqueta = Texto("plateia-plaqueta");
            var (provas, paciencia) = (Guardado().Provas, Guardado().Paciencia);
            _motor.Jogada = jogada;
            yield return Falar("Sobre essa testemunha de voz esquisita…");
            for (var limite = Time.realtimeSinceStartup + 2.5f; Time.realtimeSinceStartup < limite; )
            {
                Assert.IsFalse(Visivel("carimbo"), "O carimbo contou.");
                Assert.IsFalse(Visivel("paciencia-seta") || Visivel("regras-seta") || Visivel("irritacao-seta"), "Os medidores contaram.");
                Assert.AreEqual(Visibility.Hidden, Peca("plateia")[0][1].resolvedStyle.visibility, "A plateia se espantou.");
                Assert.AreEqual(plaqueta, Texto("plateia-plaqueta"), "A plateia mudou de lado.");
                Assert.AreEqual(1f, Peca("testemunha").resolvedStyle.scale.value.y, 0.001f, "A testemunha contou.");
                yield return null;
            }
            yield return Ate(() => MinhaVez, "o juiz responder");
            if (jogada == "M") Assert.Greater(Guardado().Provas, provas);
            else Assert.Less(Guardado().Paciencia, paciencia);
        }

        [UnityTest]
        public IEnumerator PlaquetaECarimbo_CabemEmTodoIdioma()
        {
            yield return Abrir();
            yield return Ate(() => MinhaVez && Visivel("plateia"), "a plateia chegar");
            var plaqueta = _cena.Tela.Q<Label>("plateia-plaqueta");
            var carimbo = _cena.Tela.Q<Label>("carimbo");
            carimbo.style.display = DisplayStyle.Flex;
            yield return null;
            foreach (var idioma in Textos.Idiomas)
            {
                foreach (OpiniaoDaPlateia opiniao in Enum.GetValues(typeof(OpiniaoDaPlateia)))
                    Assert.LessOrEqual(plaqueta.MeasureTextSize(Textos.De("partida.plateia." + opiniao, idioma), plaqueta.contentRect.width, VisualElement.MeasureMode.Exactly, 0f, VisualElement.MeasureMode.Undefined).y,
                        plaqueta.contentRect.height, $"{opiniao} em {idioma}");
                foreach (Carimbo nome in Enum.GetValues(typeof(Carimbo)))
                    Assert.LessOrEqual(carimbo.MeasureTextSize(Textos.De("partida.carimbo." + nome, idioma), 0f, VisualElement.MeasureMode.Undefined, 0f, VisualElement.MeasureMode.Undefined).x,
                        carimbo.parent.contentRect.width - 110f, $"{nome} em {idioma}");
            }
        }
    }
}
