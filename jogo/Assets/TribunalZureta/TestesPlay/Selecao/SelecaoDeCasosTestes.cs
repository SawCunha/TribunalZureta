using System.Collections;
using System.Collections.Generic;
using System.Linq;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;
using UnityEngine.UIElements;

namespace TribunalZureta.Testes
{
    public class SelecaoDeCasosTestes
    {
        /// <summary>Fica acordando para sempre: aqui só interessa chegar ao tribunal, sem abrir os modelos.</summary>
        private sealed class MotorQueNaoLiga : IMotorDaPartida
        {
            public void Calar() { }
            public System.Threading.Tasks.Task LigarAsync(Idioma idioma, bool comOuvido, System.Threading.CancellationToken cancelar) => System.Threading.Tasks.Task.Delay(-1, cancelar);
            public System.Threading.Tasks.Task PedirOuvidoAsync(bool ligado, System.Threading.CancellationToken cancelar) => System.Threading.Tasks.Task.CompletedTask;
            public ILinguagem Llm => null;
            public Locutor Locutor => null;
            public IReconhecimentoDeVoz Ouvido => null;
            public float Nivel => 0f;
        }

        private string _pasta, _idiomaDoJogador;
        private IReadOnlyList<Caso> _casos;
        private TelaDeCena _cena;

        [UnitySetUp]
        public IEnumerator Preparar()
        {
            _pasta = System.IO.Path.Combine(Application.temporaryCachePath, "testes-selecao-" + System.Guid.NewGuid());
            System.IO.Directory.CreateDirectory(_pasta);
            ServicoPerfil.Pasta = _pasta;
            _idiomaDoJogador = PlayerPrefs.HasKey("idioma") ? Opcoes.Idioma : null;
            Opcoes.Idioma = "pt-BR";
            Partida.CasoId = Partida.OponenteId = null;
            Partida.JaViuAbertura = true;
            _casos = ServicoPerfil.LerCatalogo().Casos;
            ServicoPerfil.Abrir(1);
            JulgamentoEmCena.CriarMotor = _ => new MotorQueNaoLiga();
            JulgamentoEmCena.Leitura = 0f;
            yield break;
        }

        [TearDown]
        public void Limpar()
        {
            if (_idiomaDoJogador == null) PlayerPrefs.DeleteKey("idioma");
            else Opcoes.Idioma = _idiomaDoJogador;
            ServicoPerfil.Apagar(1, out _);
            ServicoPerfil.Pasta = null;
            Partida.CasoId = Partida.OponenteId = null;
            Partida.Depoimento = null;
            JulgamentoEmCena.CriarMotor = null;
            JulgamentoEmCena.Leitura = 1f;
            System.IO.Directory.Delete(_pasta, true);
        }

        private static void Julgar(int caso, Veredito veredito)
        {
            var catalogo = ServicoPerfil.LerCatalogo();
            ServicoPerfil.Atual.RegistrarJulgamento(new ResultadoJulgamento
            {
                Papel = Papel.Bandido, Veredito = veredito, CasoId = catalogo.Casos[caso - 1].Id,
                OponenteId = catalogo.Casos[caso - 1].Juiz
            });
        }

        private IEnumerator Abrir()
        {
            yield return SceneManager.LoadSceneAsync(Partida.CenaSelecao);
            yield return Esperar<SelecaoDeCasos>();
            yield return new WaitForSecondsRealtime(3f); // a entrada
        }

        private IEnumerator Esperar<T>() where T : TelaDeCena
        {
            for (var limite = Time.realtimeSinceStartup + 10f; Time.realtimeSinceStartup < limite; )
            {
                _cena = Object.FindAnyObjectByType<T>();
                if (_cena != null && _cena.Tela != null) yield break;
                yield return null;
            }
            Assert.Fail($"A cena de {typeof(T).Name} não abriu.");
        }

        private VisualElement Foto(int caso) => _cena.Tela.Q(_casos[caso - 1].Id);
        private Button Botao(string nome) => _cena.Tela.Q<Button>(nome);
        private Focusable Foco => _cena.Tela.focusController.focusedElement;
        private string Texto(string nome) => _cena.Tela.Q<Label>(nome).text;

        private IEnumerator Mover(NavigationMoveEvent.Direction direcao)
        {
            using (var e = NavigationMoveEvent.GetPooled(direcao))
            {
                e.target = (VisualElement)Foco;
                ((VisualElement)Foco).SendEvent(e);
            }
            yield return null;
        }

        private IEnumerator Confirmar()
        {
            using (var e = NavigationSubmitEvent.GetPooled())
            {
                e.target = (VisualElement)Foco;
                ((VisualElement)Foco).SendEvent(e);
            }
            yield return null;
        }

        [UnityTest]
        public IEnumerator SaveNovo_SoOPrimeiroCasoAbre()
        {
            yield return Abrir();
            Assert.AreSame(Foto(1), Foco);
            Assert.AreEqual("Caso 1", Texto("numero"));
            Assert.AreEqual("A Nuvem na Vaga", Texto("nome"));
            Assert.AreEqual("Ainda não julgado", Texto("situacao"));
            Assert.IsTrue(Botao("jogar").enabledSelf);
            Assert.AreEqual(19, _cena.Tela.Query(className: "foto--lacrada").ToList().Count);

            yield return Mover(NavigationMoveEvent.Direction.Right);
            Assert.AreSame(Foto(2), Foco);
            Assert.AreEqual("Caso lacrado", Texto("nome"));
            Assert.AreEqual("Vença o caso 1 para abrir este.", Texto("situacao"));
            Assert.IsFalse(Botao("jogar").enabledSelf);
            yield return Confirmar();
            Assert.AreSame(Foto(2), Foco, "Um caso lacrado não leva a lugar nenhum.");
            Assert.IsFalse(_cena.Saindo);
        }

        [UnityTest]
        public IEnumerator CasosJogados_TemCarimbo_EOProximoAbre()
        {
            Julgar(1, Veredito.Absolvido);
            Julgar(2, Veredito.Condenado);
            yield return Abrir();
            Assert.AreSame(Foto(2), Foco, "Perder não abre o caso seguinte: o mais novo continua sendo o 2.");
            Assert.IsNotNull(Foto(1).Q(className: "carimbo--absolvido"));
            Assert.IsNotNull(Foto(2).Q(className: "carimbo--condenado"));
            Assert.IsNull(Foto(3).Q(className: "foto-carimbo"));
            Assert.IsTrue(Foto(3).ClassListContains("foto--lacrada"));
            Assert.AreEqual("Julgamentos: 1  ·  Absolvições: 0", Texto("situacao"));
            Assert.IsTrue(Botao("jogar").enabledSelf, "Caso terminado pode ser revisitado.");
        }

        [UnityTest]
        public IEnumerator Pombo_MandaCartaNoRetrato_ESoNoCasoDele()
        {
            Julgar(1, Veredito.Absolvido);
            foreach (var idioma in Textos.Idiomas)
            {
                Opcoes.Idioma = idioma;
                Partida.CasoId = _casos[1].Id;
                yield return Abrir();
                var recado = _cena.Tela.Q<Label>(className: "carta-da-testemunha");
                Assert.AreEqual(Textos.De("carta.02-pombo-aluguel"), recado.text);
                var tamanho = recado.MeasureTextSize(recado.text, recado.contentRect.width, VisualElement.MeasureMode.Exactly, 0f, VisualElement.MeasureMode.Undefined);
                Assert.LessOrEqual(tamanho.y, recado.contentRect.height, idioma);
            }
            yield return Mover(NavigationMoveEvent.Direction.Left);
            Assert.AreSame(Foto(1), Foco);
            Assert.IsNull(_cena.Tela.Q(className: "carta-da-testemunha"));
        }

        [UnityTest]
        public IEnumerator Direcional_SegueODesenhoDoMural()
        {
            yield return Abrir();
            foreach (var (direcao, caso) in new[]
            {
                (NavigationMoveEvent.Direction.Up, 1), (NavigationMoveEvent.Direction.Left, 1), (NavigationMoveEvent.Direction.Down, 10),
                (NavigationMoveEvent.Direction.Right, 9), (NavigationMoveEvent.Direction.Down, 12), (NavigationMoveEvent.Direction.Down, 19), (NavigationMoveEvent.Direction.Down, 19)
            })
            {
                yield return Mover(direcao);
                Assert.AreSame(Foto(caso), Foco, $"{direcao} devia ir ao caso {caso}.");
            }
            for (var i = 0; i < 4; i++) yield return Mover(NavigationMoveEvent.Direction.Right);
            Assert.AreSame(Botao("voltar"), Foco, "Com o caso lacrado, só dá para voltar.");
            yield return Mover(NavigationMoveEvent.Direction.Left);
            Assert.AreSame(Foto(16), Foco);
        }

        [UnityTest]
        public IEnumerator EscolheJuiz_VaiAoTribunal_EVoltaAoMesmoCaso()
        {
            Julgar(1, Veredito.Absolvido);
            yield return Abrir();
            yield return Confirmar();
            Assert.AreSame(Botao("jogar"), Foco);
            yield return Mover(NavigationMoveEvent.Direction.Up);
            yield return Mover(NavigationMoveEvent.Direction.Right);
            var juiz = ((VisualElement)Foco).name;
            Assert.AreEqual(_casos[0].Juiz, juiz, "Quem já absolveu vem depois do responsável.");
            yield return Confirmar();
            Assert.AreSame(Botao("jogar"), Foco);
            yield return Confirmar();
            Assert.IsTrue(_cena.Saindo);
            yield return Esperar<TribunalEmCena>();
            Assert.AreEqual(_casos[1].Id, Partida.CasoId);
            Assert.AreEqual(juiz, Partida.OponenteId);
            yield return new WaitForSecondsRealtime(3f);
            yield return Mover(NavigationMoveEvent.Direction.Right);
            Assert.AreSame(Botao("voltar"), Foco);

            yield return Confirmar();
            Assert.AreEqual("Sair do julgamento?", Texto("papel-titulo"));
            Botao("escolha-1").Focus();
            yield return Confirmar();
            yield return Esperar<SelecaoDeCasos>();
            yield return null;
            Assert.AreSame(Foto(2), Foco, "Voltar do tribunal perdeu o caso.");
            Assert.IsTrue(_cena.Tela.Q(juiz).ClassListContains("oponente--escolhido"));
        }

        [UnityTest]
        public IEnumerator SemAbsolvicao_SoOJuizDoCaso()
        {
            Julgar(1, Veredito.Condenado); // perder não libera ninguém
            yield return Abrir();
            CollectionAssert.AreEqual(new[] { _casos[0].Juiz }, JuizesNaTela());
            Assert.AreEqual(DisplayStyle.None, Botao("ler-historia").resolvedStyle.display);
            yield return Confirmar();
            yield return Confirmar();
            yield return Esperar<TribunalEmCena>();
            Assert.AreEqual(_casos[0].Juiz, Partida.OponenteId);
        }

        private IEnumerable<string> JuizesNaTela() =>
            _cena.Tela.Query(className: "oponente").Where(j => j.resolvedStyle.display == DisplayStyle.Flex).ToList().OrderBy(j => j.resolvedStyle.left).Select(j => j.name);

        [UnityTest]
        public IEnumerator OutroJuiz_AvisaQueNaoVenceOCaso_EAEscolhaFica()
        {
            Julgar(1, Veredito.Absolvido);
            foreach (var idioma in new[] { "en", "es", "pt-BR" })
            {
                Opcoes.Idioma = idioma;
                yield return Abrir();
                CollectionAssert.AreEqual(new[] { _casos[1].Juiz, _casos[0].Juiz }, JuizesNaTela());
                _cena.Tela.Q(_casos[0].Juiz).Focus();
                yield return Confirmar();
                Cabe(_cena.Tela.Q<Label>("situacao"), idioma);
            }
            Assert.AreEqual("Este juiz não vence o caso.", Texto("situacao"));
            Foto(2).Focus();
            yield return null;
            Assert.IsTrue(_cena.Tela.Q(_casos[0].Juiz).ClassListContains("oponente--escolhido"), "Voltar à foto desfez a escolha.");
            Foto(1).Focus();
            yield return null;
            CollectionAssert.AreEqual(new[] { _casos[0].Juiz }, JuizesNaTela());
            Assert.AreEqual("Julgamentos: 1  ·  Absolvições: 1", Texto("situacao"));
        }

        [UnityTest]
        public IEnumerator VinteJuizes_AFaixaDeslizaAteOUltimo_ETodaHistoriaCabe()
        {
            for (var i = 1; i <= 20; i++) Julgar(i, Veredito.Absolvido);
            foreach (var idioma in Textos.Idiomas)
            {
                Opcoes.Idioma = idioma;
                yield return Abrir();
                Foto(20).Focus();
                yield return null;
                var juizes = JuizesNaTela().ToList();
                Assert.AreEqual(20, juizes.Count);
                Assert.AreEqual(_casos[19].Juiz, juizes[0]);
                foreach (var juiz in juizes)
                {
                    _cena.Tela.Q(juiz).Focus();
                    yield return Confirmar();
                    Cabe(_cena.Tela.Q<Label>("oponente-nome"), idioma);
                    Botao("ler-historia").Focus();
                    yield return Confirmar();
                    yield return null;
                    var texto = _cena.Tela.Q("historia-texto");
                    Assert.AreEqual(5, texto.childCount, juiz);
                    Cabe(_cena.Tela.Q<Label>("historia-titulo"), idioma);
                    Cabe(_cena.Tela.Q<Label>("historia-nome"), idioma);
                    Assert.LessOrEqual(texto.Children().Sum(l => l.layout.height + l.resolvedStyle.marginBottom), texto.layout.height + 1f, $"{idioma}: história de {juiz}");
                    yield return Confirmar();
                    Assert.AreSame(Botao("ler-historia"), Foco);
                }
                yield return new WaitForSecondsRealtime(0.8f);
                var ultimo = _cena.Tela.Q(juizes[19]).worldBound;
                var faixa = _cena.Tela.Q("oponentes").worldBound;
                Assert.LessOrEqual(ultimo.xMax, faixa.xMax + 1f, "O último juiz ficou fora da faixa.");
                Assert.GreaterOrEqual(ultimo.xMin, faixa.xMin);
            }
        }

        [UnityTest]
        public IEnumerator Historia_CancelarFechaSoOQuadro()
        {
            Julgar(1, Veredito.Absolvido);
            yield return Abrir();
            Foto(1).Focus();
            yield return Confirmar();
            yield return Mover(NavigationMoveEvent.Direction.Up);
            Assert.AreSame(Botao("ler-historia"), Foco);
            yield return Confirmar();
            yield return new WaitForSecondsRealtime(3.5f);
            Assert.AreSame(Botao("historia-voltar"), Foco);
            Assert.AreEqual("A Gota das Três da Manhã", Texto("historia-titulo"));
            Assert.IsTrue(_cena.Tela.Q("historia-texto").Children().All(l => l.resolvedStyle.opacity > 0.99f));
            Assert.IsFalse(Botao("jogar").enabledInHierarchy, "O que está atrás do quadro ficou ativo.");
            using (var e = NavigationCancelEvent.GetPooled())
            {
                e.target = (VisualElement)Foco;
                ((VisualElement)Foco).SendEvent(e);
            }
            yield return null;
            Assert.AreSame(Botao("ler-historia"), Foco);
            Assert.IsFalse(_cena.Saindo, "Cancelar fechou o quadro e também a cena.");
        }

        [UnityTest]
        public IEnumerator Livro_MostraSoOsArtigosDescobertos()
        {
            ServicoPerfil.Atual.Descobrir(18);
            yield return Abrir();
            for (var i = 0; i < 5; i++) yield return Mover(NavigationMoveEvent.Direction.Right);
            Assert.AreSame(Botao("voltar"), Foco); // o caso 5 está lacrado: sem juízes, cima leva ao livro
            yield return Mover(NavigationMoveEvent.Direction.Up);
            Assert.AreSame(Botao("abrir-regulamento"), Foco);
            yield return Confirmar();
            yield return new WaitForSecondsRealtime(1.2f);
            Assert.AreEqual("artigo-1", ((VisualElement)Foco).name);
            Assert.AreEqual("Descobertos: 1 de 69", Texto("livro-total"));
            StringAssert.StartsWith("Artigo ainda não descoberto", Texto("artigo-texto"));
            Assert.IsFalse(Botao("jogar").enabledInHierarchy, "O que está atrás do livro ficou ativo.");

            yield return Mover(NavigationMoveEvent.Direction.Up);
            yield return Mover(NavigationMoveEvent.Direction.Right);
            Assert.AreEqual("Etiqueta", Texto("capitulo-nome"));
            yield return Confirmar();
            Assert.AreEqual("Artigo 18", Texto("artigo-numero"));
            Assert.AreEqual("Ninguém fala antes de cumprimentar o martelo.", Texto("artigo-texto"));

            using (var e = NavigationCancelEvent.GetPooled())
            {
                e.target = (VisualElement)Foco;
                ((VisualElement)Foco).SendEvent(e);
            }
            yield return null;
            Assert.AreSame(Botao("abrir-regulamento"), Foco);
            Assert.IsFalse(_cena.Saindo, "Cancelar fechou o livro e também a cena.");
        }

        [UnityTest]
        public IEnumerator LivroVazio_EnsinaComoObterArtigos()
        {
            foreach (var (idioma, titulo) in new[] { ("en", "How to get articles"), ("es", "Cómo obtener artículos"), ("pt-BR", "Como obter artigos") })
            {
                Opcoes.Idioma = idioma;
                yield return SceneManager.LoadSceneAsync(Partida.CenaSelecao);
                yield return Esperar<SelecaoDeCasos>();
                Botao("abrir-regulamento").Focus();
                yield return Confirmar();
                yield return null;
                Assert.AreEqual(titulo, Texto("artigo-numero"));
                Cabe(_cena.Tela.Q<Label>("artigo-numero"), idioma);
                var texto = _cena.Tela.Q("artigo-texto");
                Assert.LessOrEqual(texto.layout.height, texto.parent.layout.height, idioma);
                _cena.Tela.Q("artigo-3").Focus();
                yield return null;
                Assert.AreEqual(titulo, Texto("artigo-numero"));
            }
        }

        [UnityTest]
        public IEnumerator Artigos_CabemNaPagina_NosTresIdiomas()
        {
            for (var artigo = 1; artigo <= Regulamento.Artigos; artigo++) ServicoPerfil.Atual.Descobrir(artigo);
            foreach (var idioma in new[] { "pt-BR", "en", "es" })
            {
                Opcoes.Idioma = idioma;
                yield return SceneManager.LoadSceneAsync(Partida.CenaSelecao);
                yield return Esperar<SelecaoDeCasos>();
                Botao("abrir-regulamento").Focus();
                yield return Confirmar();
                foreach (var capitulo in Regulamento.Capitulos)
                {
                    _cena.Tela.Q("capitulo-" + capitulo.Id).Focus();
                    yield return null;
                    Cabe(_cena.Tela.Q<Label>("capitulo-nome"), idioma);
                    Assert.AreEqual(_cena.Tela.Q("artigo-" + capitulo.Primeiro).layout.y, _cena.Tela.Q("artigo-" + (capitulo.Primeiro + 4)).layout.y, 1f, "São 5 números por linha.");
                    Assert.Less(_cena.Tela.Q("artigo-" + capitulo.Ultimo).worldBound.yMax, _cena.Tela.Q("livro-total").worldBound.yMin + 1f);
                    for (var artigo = capitulo.Primeiro; artigo <= capitulo.Ultimo; artigo++)
                    {
                        _cena.Tela.Q("artigo-" + artigo).Focus();
                        yield return null;
                        Assert.AreEqual(Textos.De("artigo." + artigo), Texto("artigo-texto"));
                        Assert.LessOrEqual(_cena.Tela.Q("artigo-texto").layout.height, _cena.Tela.Q("artigo-texto").parent.layout.height, $"{idioma}: artigo {artigo}");
                    }
                }
            }
        }

        [UnityTest]
        public IEnumerator Textos_CabemNosTresIdiomas()
        {
            for (var i = 1; i < 20; i++) Julgar(i, Veredito.Absolvido);
            foreach (var idioma in new[] { "pt-BR", "en", "es" })
            {
                Opcoes.Idioma = idioma;
                yield return Abrir();
                for (var i = 1; i <= 20; i++)
                {
                    Foto(i).Focus();
                    yield return null;
                    foreach (var nome in new[] { "nome", "situacao", "numero" }) Cabe(_cena.Tela.Q<Label>(nome), idioma);
                }
                Cabe(Botao("jogar"), idioma);
                Cabe(Botao("voltar"), idioma);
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

        [UnityTest]
        public IEnumerator TodosOsTribunais_AbremComDesenhosEMovimento()
        {
            foreach (var caso in _casos)
            {
                Partida.CasoId = caso.Id;
                yield return SceneManager.LoadSceneAsync(Partida.CenaTribunal);
                yield return Esperar<TribunalEmCena>();
                yield return new WaitForSecondsRealtime(0.3f);
                foreach (var peca in new[] { "cenario", "tapete", "cadeira", "bancada", "martelo", "palanque", "mesa-provas", "bambolina", "balcao", "cortina-esq", "cortina-dir" })
                    Assert.IsNotNull(_cena.Tela.Q(peca).resolvedStyle.backgroundImage.vectorImage, $"{caso.Id}: {peca}");
                foreach (var peca in new[] { "bancada", "palanque", "mesa-provas" })
                    Assert.AreSame(Resources.Load<VectorImage>($"Casos/{caso.Id}/{peca}"), _cena.Tela.Q(peca).resolvedStyle.backgroundImage.vectorImage, $"{caso.Id}: {peca} comum");
                var folha = _cena.Tela.Q("vida")[0];
                var antes = folha.resolvedStyle.translate;
                yield return new WaitForSecondsRealtime(0.1f);
                Assert.AreNotEqual(antes, folha.resolvedStyle.translate, $"{caso.Id}: o cenário está parado.");
            }
        }

        [UnityTest]
        public IEnumerator CasoPelaMetade_OfereceContinuar_NosQuatroIdiomas()
        {
            ServicoPerfil.Atual.GuardarAndamento(new PartidaSalva
            {
                Diario = new DiarioDoJulgamento { CasoId = _casos[0].Id, JuizId = _casos[0].Juiz }, Sessao = new EstadoDaSessao(), Idioma = "pt-BR"
            });
            Assert.IsTrue(ServicoPerfil.Atual.Salvar(out var erro), erro);
            ServicoPerfil.Abrir(1);
            foreach (var idioma in Textos.Idiomas)
            {
                Opcoes.Idioma = idioma;
                yield return Abrir();
                var jogar = _cena.Tela.Q<Button>("jogar");
                Assert.AreEqual(Textos.De("casos.continuar"), jogar.text);
                foreach (var texto in new TextElement[] { jogar, _cena.Tela.Q<Label>("situacao") })
                    Assert.LessOrEqual(texto.MeasureTextSize(texto.text, 0, VisualElement.MeasureMode.Undefined, 0, VisualElement.MeasureMode.Undefined).x, texto.contentRect.width + 1f, $"{idioma}: {texto.text}");
            }
            Assert.AreEqual(Textos.De("casos.pela-metade"), _cena.Tela.Q<Label>("situacao").text);
        }
    }
}
