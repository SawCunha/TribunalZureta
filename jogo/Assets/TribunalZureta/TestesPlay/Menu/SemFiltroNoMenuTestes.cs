using System.Collections;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;
using UnityEngine.UIElements;

namespace TribunalZureta.Testes
{
    /// <summary>"Tribunal sem filtro": a linha das Opções e o aviso de quem abre um save que já merecia o modo.</summary>
    public partial class MenuInicialTestes
    {
        private Seletor SemFiltro => _menu.Tela.Q<Seletor>("sem-filtro");
        private bool CadeadoVisivel => Visivel("sem-filtro-cadeado");

        /// <summary>Um save com os primeiros casos vencidos e perdidos, com as conquistas disso já vistas.</summary>
        private void GuardarCarreira(int vencidos, int perdidos, bool avisado)
        {
            var dados = new DadosPerfil { SemFiltroAvisado = avisado };
            var casos = ServicoPerfil.LerCatalogo().Casos;
            for (var i = 0; i < casos.Count; i++)
            {
                var (venceu, perdeu) = (i < vencidos, i < perdidos);
                if (venceu || perdeu) dados.Bandido.Casos[casos[i].Id] = new Placar { Julgamentos = (venceu ? 1 : 0) + (perdeu ? 1 : 0), Absolvicoes = venceu ? 1 : 0, Vencido = venceu };
            }
            Assert.IsTrue(new RepositorioPerfil(_pasta).Salvar(1, dados, out var erro), erro);
            ServicoPerfil.Abrir(1).TirarNovas();
        }

        private IEnumerator AbrirAbaJogo()
        {
            _menu.TerminarAbertura();
            yield return new WaitForSecondsRealtime(0.5f);
            yield return Apertar("opcoes");
            yield return Apertar("aba-jogo");
        }

        [UnityTest]
        public IEnumerator SemFiltro_Fechado_MostraCadeadoEContagens_EExplica([Values] bool comSave)
        {
            if (comSave) GuardarCarreira(20, 19, false);
            yield return AbrirAbaJogo();
            Assert.IsTrue(CadeadoVisivel);
            var esperado = comSave ? "Vencidos 20/20 · Perdidos 19/20" : "Vencidos 0/20 · Perdidos 0/20";
            Assert.AreEqual(esperado, SemFiltro.Valor);
            SemFiltro.Focus();
            Mover(SemFiltro, NavigationMoveEvent.Direction.Right);
            yield return null;
            Assert.AreEqual(esperado, SemFiltro.Valor, "Fechado, não há o que trocar.");
            Assert.AreSame(SemFiltro, Foco);

            Confirmar(SemFiltro);
            yield return null;
            yield return null;
            Assert.IsTrue(AvisoAberto);
            Assert.AreEqual("Tribunal sem filtro", _menu.Tela.Q<Label>("aviso-titulo").text);
            StringAssert.Contains(comSave ? "Vencidos: 20 de 20. Perdidos: 19 de 20." : "Vencidos: 0 de 20. Perdidos: 0 de 20.", _menu.Tela.Q<Label>("aviso-texto").text);
            yield return Apertar("voltar");
            Assert.AreSame(SemFiltro, Foco);
            Assert.IsFalse(ServicoPerfil.Abrir(1).SemFiltro);
            Assert.AreEqual(comSave ? EstadoCarga.Carregado : EstadoCarga.Novo, ServicoPerfil.Resumir(1).Estado, "Ler a explicação não pode criar um save.");
        }

        [UnityTest]
        public IEnumerator SemFiltro_Aberto_LigaEDesliga_NoSave()
        {
            GuardarCarreira(20, 20, true);
            yield return AbrirAbaJogo();
            Assert.IsFalse(CadeadoVisivel);
            Assert.AreEqual("Desligado", SemFiltro.Valor);
            foreach (var ligado in new[] { true, false, true })
            {
                Mover(SemFiltro, NavigationMoveEvent.Direction.Right);
                yield return null;
                Assert.AreEqual(ligado ? "Ligado" : "Desligado", SemFiltro.Valor);
                Assert.AreEqual(ligado, Perfil.Abrir(new RepositorioPerfil(_pasta), ServicoPerfil.LerCatalogo(), 1).SemFiltro, "Não foi para o arquivo.");
            }
            Assert.IsFalse(Opcoes.PalavraoLivre, "A opção de palavrão é outra.");
        }

        [UnityTest]
        public IEnumerator SemFiltro_CabeNaLinhaENaPlaca_NosQuatroIdiomas([Values] bool aberto)
        {
            GuardarCarreira(20, aberto ? 20 : 19, true);
            yield return AbrirAbaJogo();
            var texto = _menu.Tela.Q<Label>("aviso-texto");
            var palco = _menu.Tela.Q("palco").worldBound;
            foreach (var _ in Textos.Idiomas)
            {
                Mover(_menu.Tela.Q<Seletor>("idioma"), NavigationMoveEvent.Direction.Right);
                yield return null;
                yield return null;
                var linha = SemFiltro.worldBound;
                SemFiltro.Query<Label>().ForEach(t =>
                {
                    if (t.resolvedStyle.display == DisplayStyle.None) return;
                    var largura = t.MeasureTextSize(t.text, 0, VisualElement.MeasureMode.Undefined, 0, VisualElement.MeasureMode.Undefined).x;
                    Assert.LessOrEqual(largura, t.contentRect.width + 1f, $"{Opcoes.Idioma}: \"{t.text}\" não cabe.");
                    Assert.LessOrEqual(t.worldBound.xMax, linha.xMax, $"{Opcoes.Idioma}: \"{t.text}\" saiu da linha.");
                });
                var placa = _menu.Tela.Q("tela-opcoes")[0].worldBound;
                Assert.IsTrue(placa.yMin >= palco.yMin && placa.yMax <= palco.yMax, "As Opções passaram da tela.");
                Assert.LessOrEqual(Botao("rever-guia").worldBound.yMax, _menu.Tela.Q("opcoes-paineis").worldBound.yMax + 1f, "A última linha saiu do painel.");
                if (aberto) continue;

                SemFiltro.Focus();
                Confirmar(SemFiltro);
                yield return null;
                yield return null;
                var altura = texto.MeasureTextSize(texto.text, texto.contentRect.width, VisualElement.MeasureMode.Exactly, 0f, VisualElement.MeasureMode.Undefined).y;
                Assert.LessOrEqual(altura, texto.contentRect.height + 1f, Opcoes.Idioma);
                var aviso = _menu.Tela.Q("aviso")[0].worldBound;
                Assert.IsTrue(aviso.yMin >= palco.yMin && aviso.yMax <= palco.yMax, Opcoes.Idioma + ": a explicação passou da tela.");
                yield return Apertar("voltar");
            }
        }

        [UnityTest]
        public IEnumerator SaveQueJaMereciaOModo_AvisaUmaVez_EOJogoSegue([Values] bool comConquistasNovas)
        {
            GuardarCarreira(20, 20, false);
            if (comConquistasNovas)
            {
                // Como o save de antes de as conquistas existirem.
                var repositorio = new RepositorioPerfil(_pasta);
                var dados = repositorio.Carregar(1).Dados;
                dados.Conquistas.Clear();
                Assert.IsTrue(repositorio.Salvar(1, dados, out var erro), erro);
                ServicoPerfil.Abrir(1);
            }
            _menu.TerminarAbertura();
            yield return new WaitForSecondsRealtime(0.5f);
            yield return Apertar("jogar");
            yield return Apertar("perfil-1");
            Assert.IsTrue(AvisoAberto);
            Assert.AreEqual(comConquistasNovas ? "Conquistas novas" : "Tribunal sem filtro", _menu.Tela.Q<Label>("aviso-titulo").text);
            StringAssert.EndsWith(string.Format(Textos.De("semfiltro.liberado"), 20), _menu.Tela.Q<Label>("aviso-texto").text);
            Assert.AreEqual("Continuar", Botao("voltar").text);
            yield return Apertar("voltar");
            yield return IrAoMuralEVoltar();
            yield return Apertar("perfil-1");
            Assert.IsFalse(AvisoAberto, "O aviso saiu de novo.");
            yield return IrAoMuralEVoltar();
        }
    }
}
