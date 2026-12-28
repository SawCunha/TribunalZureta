using System.Collections;
using System.Linq;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.TestTools;
using UnityEngine.UIElements;

namespace TribunalZureta.Testes
{
    // Pausa, conversa, falar de novo, legenda grande e música. Fica à parte só pelo tamanho, como GuiaNaTelaTestes.cs.
    public partial class JulgamentoEmCenaTestes
    {
        private TamanhoDaLegenda _legendaDoJogador;
        private RitmoDaLegenda _ritmoDoJogador;

        [SetUp]
        public void PrepararConforto()
        {
            (_legendaDoJogador, _ritmoDoJogador) = (Opcoes.Legenda, Opcoes.RitmoDaLegenda);
            (Opcoes.Legenda, Opcoes.RitmoDaLegenda) = (TamanhoDaLegenda.Normal, RitmoDaLegenda.Normal);
        }

        [TearDown]
        public void LimparConforto()
        {
            (Opcoes.Legenda, Opcoes.RitmoDaLegenda) = (_legendaDoJogador, _ritmoDoJogador);
            MenosMovimento.Ligado = false;
        }

        [UnityTest]
        public IEnumerator Pausa_ParaAVozEALeitura_EContinuaDeOndeEstava()
        {
            yield return Abrir();
            yield return Ate(() => MinhaVez, "chegar a vez do réu");
            JulgamentoEmCena.Leitura = 0.3f;
            yield return Falar("Sou inocente.");
            yield return Ate(() => Texto("legenda-texto") == _motor.Frase, "o juiz responder");
            yield return Cancelar();
            Assert.AreEqual(Textos.De("partida.pausa"), Texto("papel-titulo"));
            Assert.IsTrue(_motor.Pausado, "A voz continuou na pausa.");
            yield return new WaitForSecondsRealtime(1.5f);
            Assert.IsFalse(MinhaVez, "O julgamento andou na pausa.");
            Assert.AreEqual(_motor.Frase, Texto("legenda-texto"));

            yield return Cancelar();
            Assert.IsFalse(PlacaAberta);
            Assert.IsFalse(_motor.Pausado);
            yield return Ate(() => MinhaVez, "o julgamento seguir", 5f);
        }

        [UnityTest]
        public IEnumerator SairPelaPausa_NaoDeixaAVozParadaParaOProximo()
        {
            yield return Abrir();
            yield return Ate(() => MinhaVez, "chegar a vez do réu");
            yield return Cancelar();
            yield return Confirmar(Peca("escolha-1"));
            Assert.IsTrue(_cena.Saindo);
            Assert.IsTrue(_motor.Pausado, "Quem saiu ainda ouviria a voz com a cortina fechando.");
            yield return Ate(() => !_motor.Pausado, "a cena soltar a voz");
        }

        [UnityTest, Timeout(60000)]
        public IEnumerator Conversa_MostraOQueFoiDito_TambemDepoisDeSair_SemAsOrdensDoJogo()
        {
            _motor.Frase = "Eu já vi esse tio.";
            yield return Abrir();
            yield return Falar("Foi o meu tio, de bicicleta.");
            yield return Ate(() => MinhaVez, "o juiz responder");
            yield return Apertar(Key.H);
            Assert.AreEqual(Textos.De("partida.conversa"), Texto("papel-titulo"));
            Conferir();
            yield return Cancelar();
            Assert.IsFalse(PlacaAberta);

            yield return SairEVoltar();
            yield return Confirmar(Peca("escolha-0"));
            yield return Ate(() => MinhaVez, "continuar");
            yield return Confirmar(Peca("acao-conversa"));
            Conferir();

            void Conferir()
            {
                var texto = Texto("papel-texto");
                StringAssert.Contains("Foi o meu tio, de bicicleta.", texto);
                StringAssert.Contains(_motor.Frase, texto);
                StringAssert.DoesNotContain("DIREÇÃO", texto);
                StringAssert.DoesNotContain("O réu disse", texto);
            }
        }

        [UnityTest]
        public IEnumerator FalarDeNovo_RepeteSemGastarAFala_NoTecladoENoBotao([Values] bool peloBotao)
        {
            _motor.OuvidoPronto.Fala = "Sou indecente";
            yield return AbrirPorVoz();
            var fala = Texto("painel-fala");
            JulgamentoEmCena.Leitura = 1f;
            yield return Apertar(Key.V);
            yield return Ate(() => Visivel("pular") && Texto("aviso") == Textos.De("partida.anotado"), "oferecer para falar de novo");
            Assert.AreEqual("Sou indecente", Texto("legenda-texto"));
            Assert.AreSame(Peca("pular"), Foco);
            _motor.OuvidoPronto.Fala = "Sou inocente";
            if (peloBotao) yield return Confirmar(Peca("pular"));
            else yield return Apertar(Key.V);
            yield return Ate(() => _microfone.Gravacoes == 2, "gravar de novo", 2f);
            Assert.AreEqual(fala, Texto("painel-fala"), "Repetir gastou a fala.");
            yield return Ate(() => _motor.Pedidos.Any(p => p.Contains("Sou inocente")), "a fala corrigida valer");
            Assert.IsFalse(_motor.Pedidos.Any(p => p.Contains("Sou indecente")), "O juiz ouviu a fala errada.");
            Assert.AreEqual(Textos.De("partida.pular"), _cena.Tela.Q<Button>("pular").text, "A oferta continuou depois de a fala valer.");
        }

        [UnityTest]
        public IEnumerator FalarDeNovo_EsperaAPausa_EDepoisSegueSozinho()
        {
            yield return AbrirPorVoz();
            JulgamentoEmCena.Leitura = 1f;
            yield return Apertar(Key.V);
            yield return Ate(() => Visivel("pular"), "oferecer para falar de novo");
            yield return Cancelar();
            Assert.IsTrue(PlacaAberta);
            yield return new WaitForSecondsRealtime(2.5f);
            Assert.IsFalse(_motor.Pedidos.Any(p => p.Contains("Sou inocente")), "O tempo correu na pausa.");
            yield return Cancelar();
            yield return Ate(() => _motor.Pedidos.Any(p => p.Contains("Sou inocente")), "a fala valer sozinha", 4f);
            Assert.AreEqual(1, _microfone.Gravacoes);
        }

        [UnityTest, Timeout(120000)]
        public IEnumerator LegendaEnorme_PassaTudoEmPaginas_SemCobrirPainelNemBarra()
        {
            Opcoes.Legenda = TamanhoDaLegenda.Enorme;
            _motor.Frase = "Este tribunal já ouviu falar de pombos, de tios, de bicicletas e de contratos assinados com a pena, mas nunca, em toda a sua longa e respeitável história, de tudo isso na mesma tarde de terça-feira, com chuva e sem lanche.";
            Assert.Greater(_motor.Frase.Length, 180);
            yield return Abrir();
            yield return Ate(() => MinhaVez, "chegar a vez do réu");
            JulgamentoEmCena.Leitura = 0.2f;
            yield return Falar("Sou inocente.");
            var (visto, ultima) = ("", "");
            yield return Ate(() =>
            {
                var texto = Texto("legenda-texto");
                if (QuemLe("partida.voce") || texto == ultima || !Visivel("legenda")) return MinhaVez;
                visto += (visto.Length > 0 ? " " : "") + (ultima = texto);
                return MinhaVez;
            }, "o juiz responder");
            StringAssert.Contains(_motor.Frase, visto, "Alguma parte da fala não apareceu.");

            yield return null;
            yield return null;
            var legenda = Peca("legenda").worldBound;
            Assert.IsFalse(legenda.Overlaps(Peca("painel").worldBound));
            Assert.IsFalse(legenda.Overlaps(Peca("acoes").worldBound));
            var rotulo = _cena.Tela.Q<Label>("legenda-texto");
            Assert.AreEqual(52f, rotulo.resolvedStyle.fontSize, 0.1f);
            var altura = rotulo.MeasureTextSize(rotulo.text, rotulo.contentRect.width, VisualElement.MeasureMode.Exactly, 0f, VisualElement.MeasureMode.Undefined).y;
            Assert.LessOrEqual(altura, rotulo.contentRect.height + 1f);
        }

        [UnityTest]
        public IEnumerator PausaEFalarDeNovo_CabemNosQuatroIdiomas()
        {
            yield return Abrir();
            yield return Ate(() => MinhaVez, "chegar a vez do réu");
            foreach (var idioma in Textos.Idiomas)
            {
                Opcoes.Idioma = idioma;
                yield return Cancelar();
                Peca("pular").style.display = DisplayStyle.Flex;
                Peca("pular").AddToClassList("pular-leitura--guia");
                ((Button)Peca("pular")).text = Textos.De("partida.falar-de-novo");
                ((Label)Peca("aviso")).text = Textos.De("partida.anotado");
                yield return null;
                yield return null;
                Assert.LessOrEqual(Peca("papel-texto").layout.height, Peca("papel-rolo").layout.height + 1f, idioma);
                var botao = (Button)Peca("pular");
                Assert.LessOrEqual(botao.MeasureTextSize(botao.text, 0, VisualElement.MeasureMode.Undefined, 0, VisualElement.MeasureMode.Undefined).x, botao.contentRect.width + 1f, idioma);
                var aviso = (Label)Peca("aviso");
                Assert.LessOrEqual(aviso.MeasureTextSize(aviso.text, aviso.contentRect.width, VisualElement.MeasureMode.Exactly, 0, VisualElement.MeasureMode.Undefined).y, aviso.contentRect.height + 1f, idioma);
                yield return Cancelar();
            }
        }

        [UnityTest]
        public IEnumerator Musica_CalmaETensaPassamSemCorte_EAbaixamParaAVoz()
        {
            yield return Abrir();
            yield return Ate(() => MinhaVez, "chegar a vez do réu");
            var trilha = _cena.GetComponents<AudioSource>().Where(f => f.clip != null && f.clip.name.StartsWith("musica-julgamento")).ToArray();
            Assert.AreEqual(2, trilha.Length, "Falta ligar as músicas na cena do tribunal.");
            Assert.AreEqual(trilha[0].clip.length, trilha[1].clip.length, 0.001f, "Com tamanhos diferentes, as duas saem do compasso.");
            Assert.AreEqual(0f, trilha.Single(f => f.clip.name.EndsWith("tensa")).volume, 0.001f, "A paciência está cheia.");
        }

        [UnityTest]
        public IEnumerator MenosMovimento_PoeTodosNoLugar_SemCameraNemPecinhas()
        {
            MenosMovimento.Ligado = true;
            yield return Abrir();
            yield return Ate(() => MinhaVez, "chegar a vez do réu");
            yield return new WaitForSecondsRealtime(0.3f);
            Assert.AreEqual(Visibility.Hidden, Peca("vida").resolvedStyle.visibility);
            for (var i = 0; i < 10; i++)
            {
                Assert.AreEqual(1f, Peca("sala").style.scale.value.value.x, 0.001f, "A câmera andou.");
                Assert.AreEqual(0f, Peca("testemunha")[0].style.rotate.value.angle.value, 0.001f);
                Assert.AreEqual(1f, Peca("cortina-esq").style.scale.value.value.x, 0.001f);
                yield return null;
            }
        }
    }
}
