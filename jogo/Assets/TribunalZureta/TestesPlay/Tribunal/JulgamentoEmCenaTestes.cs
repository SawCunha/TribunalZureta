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
            public string Jogada = "J", Reacao = "C", Frase = "Prossiga, réu.", Regra = "O réu deve rimar com guarda-chuva.", Conferida = "C", Instrucoes;
            public int FalhasAoLigar;
            public bool FalhaAoReconhecer;
            public readonly List<string> Pedidos = new List<string>();

            public Task LigarAsync(Idioma idioma, CancellationToken cancelar) =>
                FalhasAoLigar-- > 0 ? Task.FromException(new FalhaDeMotorException("sem placa")) : Demora?.Task ?? Task.CompletedTask;

            public TaskCompletionSource<bool> Demora;

            public ILinguagem Llm => this;
            public Locutor Locutor => null;
            public IReconhecimentoDeVoz Ouvido => null;
            public float Nivel => 0f;
            public void Calar() { }

            public Task GerarAsync(IReadOnlyList<Mensagem> mensagens, OpcoesDeGeracao opcoes, Func<string, bool> aoReceber, CancellationToken cancelar)
            {
                Pedidos.Add(string.Join("\n", mensagens.Select(m => m.Texto)));
                if (opcoes.Gramatica != null && FalhaAoReconhecer) return Task.FromException(new FalhaDeMotorException("caiu"));
                if (opcoes.Gramatica == null && !opcoes.Avulsa) Instrucoes = mensagens[0].Texto;
                // A pergunta sobre a regra inventada tem as mesmas letras da reação.
                var sobreRegra = opcoes.Gramatica != null && mensagens[mensagens.Count - 1].Texto.StartsWith("Regra: ", StringComparison.Ordinal);
                aoReceber(opcoes.Gramatica == null ? (opcoes.Avulsa ? Regra : Frase) : sobreRegra ? Conferida : opcoes.Gramatica.Contains("[A-C]") ? Reacao : Jogada);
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
            yield return Continuar(j => j.Fase == Fase.Interrogatorio && Tem(j, x => x.Fala > 21));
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
            yield return Continuar(j => j.Fase == Fase.Interrogatorio && Tem(j, x => x.Fala > 14));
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
            yield return Continuar(j => j.Fase == Fase.Interrogatorio && Tem(j, x => x.Fala > 14));
            var vistas = new List<(string Quem, string Texto, string Narrador)>();
            var pulou = false;
            yield return OuvirODepoimento(vistas, () =>
            {
                if (Texto("legenda-quem") != "Depoimento: o cone")
                {
                    Assert.IsFalse(Visivel("pular"), "Só o depoimento pode ser pulado.");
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
            Assert.AreEqual("Sair do julgamento?", Texto("papel-titulo"));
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

        [UnityTest, Timeout(120000)]
        public IEnumerator DefesaAntesDasPerguntas_ApareceNaTela_ESeguePorTudo()
        {
            yield return Continuar(j => j.Fase == Fase.DefesaFinal && Tem(j, x => x.Pena != null));
            Assert.IsTrue(Visivel("painel-fase"));
            StringAssert.Contains("Ordem trocada", Texto("painel-fase"));
            Assert.IsFalse(Visivel("painel-fala"), "Na defesa final não há contagem de falas.");
            yield return Falar("Sou inocente");
            yield return Ate(() => MinhaVez, "começarem as perguntas");
            Assert.AreEqual("Fala 1 de 34", Texto("painel-fala"));

            yield return SairEVoltar();
            yield return Confirmar(Peca("escolha-0"));
            yield return Ate(() => MinhaVez, "continuar nas perguntas");
            Assert.AreEqual("Fala 1 de 34", Texto("painel-fala"));
            Assert.IsTrue(Visivel("painel-fase"));
            for (var n = 1; n <= 34; n++) yield return Falar("Sou inocente");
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
                Assert.Less(n, 31, "As perguntas não foram cortadas.");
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
            for (var n = 0; n < 34; n++) yield return Falar("Sou inocente");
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
                Assert.Less(n, 34, "O juiz não inventou nada.");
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
    }
}
