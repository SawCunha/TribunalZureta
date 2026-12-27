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
            System.IO.Directory.Delete(_pasta, true);
        }

        private static void Julgar(int caso, Veredito veredito)
        {
            var catalogo = ServicoPerfil.LerCatalogo();
            ServicoPerfil.Atual.RegistrarJulgamento(new ResultadoJulgamento
            {
                Papel = Papel.Bandido, Veredito = veredito, CasoId = catalogo.Casos[caso - 1].Id,
                OponenteId = catalogo.Personagens.First(p => p.Papel == Papel.Juiz).Id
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
            Assert.AreEqual("Termine o caso 1 para abrir este.", Texto("situacao"));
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
            Assert.AreSame(Foto(3), Foco, "A seleção começa no caso mais novo.");
            Assert.IsNotNull(Foto(1).Q(className: "carimbo--absolvido"));
            Assert.IsNotNull(Foto(2).Q(className: "carimbo--condenado"));
            Assert.IsNull(Foto(3).Q(className: "foto-carimbo"));
            yield return Mover(NavigationMoveEvent.Direction.Left);
            Assert.AreEqual("Julgamentos: 1  ·  Absolvições: 0", Texto("situacao"));
            Assert.IsTrue(Botao("jogar").enabledSelf, "Caso terminado pode ser revisitado.");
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
            yield return Mover(NavigationMoveEvent.Direction.Left);
            yield return Confirmar();
            Assert.AreSame(Botao("jogar"), Foco);
            yield return Mover(NavigationMoveEvent.Direction.Up);
            yield return Mover(NavigationMoveEvent.Direction.Right);
            var juiz = ((VisualElement)Foco).name;
            Assert.AreEqual(ServicoPerfil.LerCatalogo().Personagens.Where(p => p.Papel == Papel.Juiz).ElementAt(1).Id, juiz);
            yield return Confirmar();
            Assert.AreSame(Botao("jogar"), Foco);
            yield return Confirmar();
            Assert.IsTrue(_cena.Saindo);
            yield return Esperar<TribunalEmCena>();
            Assert.AreEqual(_casos[0].Id, Partida.CasoId);
            Assert.AreEqual(juiz, Partida.OponenteId);
            yield return new WaitForSecondsRealtime(3f);
            Assert.AreSame(Botao("voltar"), Foco);

            yield return Confirmar();
            yield return Esperar<SelecaoDeCasos>();
            yield return null;
            Assert.AreSame(Foto(1), Foco, "Voltar do tribunal perdeu o caso.");
            Assert.IsTrue(_cena.Tela.Q(juiz).ClassListContains("oponente--escolhido"));
        }

        [UnityTest]
        public IEnumerator SemAbsolvicao_JuizVemTravado_EOJogoSorteia()
        {
            Julgar(1, Veredito.Condenado); // perder não destrava
            foreach (var idioma in new[] { "en", "es", "pt-BR" })
            {
                Opcoes.Idioma = idioma;
                yield return SceneManager.LoadSceneAsync(Partida.CenaSelecao);
                yield return Esperar<SelecaoDeCasos>();
                yield return null;
                Cabe(_cena.Tela.Q<Label>("oponente-nome"), idioma);
            }
            const string aviso = "Seja absolvido ao menos uma vez para poder escolher o juiz.";
            Assert.AreEqual(aviso, Texto("oponente-nome"));
            var juizes = _cena.Tela.Query(className: "oponente--travado").ToList();
            Assert.AreEqual(3, juizes.Count);

            juizes[1].Focus();
            yield return Confirmar();
            Assert.AreSame(juizes[1], Foco);
            Assert.AreEqual(aviso, Texto("oponente-nome"));
            Assert.IsNull(_cena.Tela.Q(className: "oponente--escolhido"));

            yield return Mover(NavigationMoveEvent.Direction.Down);
            Assert.AreSame(Botao("jogar"), Foco);
            yield return Confirmar();
            yield return Esperar<TribunalEmCena>();
            CollectionAssert.Contains(juizes.Select(j => j.name), Partida.OponenteId);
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
                var folha = _cena.Tela.Q("vida")[0];
                var antes = folha.resolvedStyle.translate;
                yield return new WaitForSecondsRealtime(0.1f);
                Assert.AreNotEqual(antes, folha.resolvedStyle.translate, $"{caso.Id}: o cenário está parado.");
            }
        }
    }
}
