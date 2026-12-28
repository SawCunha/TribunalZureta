using System.Collections;
using System.Linq;
using System.Threading.Tasks;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;
using UnityEngine.UIElements;

namespace TribunalZureta.Testes
{
    // Rosto do juiz, luz, martelo, testemunha e papéis do desfecho. A opção MenosMovimento volta ao normal em LimparConforto.
    public partial class JulgamentoEmCenaTestes
    {
        private const int Normal = 0, SemBoca = 1, Pensando = 3, BocaMeia = 4, BocaAberta = 5; // ordem das camadas em Boneco

        private bool JuizMostra(int camada) => Peca("juiz")[0][camada].resolvedStyle.visibility == Visibility.Visible;
        private float EscalaY(string nome) => Peca(nome).resolvedStyle.scale.value.y;

        [UnityTest]
        public IEnumerator Juiz_OlhaParaCimaEMostraOBalao_SoEnquantoALlmEscreve([Values] bool menosMovimento)
        {
            MenosMovimento.Ligado = menosMovimento;
            yield return Abrir();
            yield return Ate(() => MinhaVez, "chegar a vez do réu");
            Assert.IsFalse(Visivel("balao"));
            _motor.Escrevendo = new TaskCompletionSource<bool>();
            yield return Falar("Sou inocente.");
            yield return Ate(() => Visivel("balao") && JuizMostra(Pensando), "o juiz pensar", 2f);
            Assert.IsTrue(JuizMostra(Normal), "Quem pensa fica de boca fechada.");
            Assert.IsFalse(Peca("balao").worldBound.Overlaps(Peca("painel").worldBound));
            Assert.IsFalse(Peca("balao").worldBound.Overlaps(Peca("aviso").worldBound));

            yield return Cancelar(); // pausa
            Assert.IsTrue(PlacaAberta);
            yield return null;
            var pontos = Pontos();
            yield return new WaitForSecondsRealtime(0.5f);
            CollectionAssert.AreEqual(pontos, Pontos(), "Os pontinhos andaram na pausa.");
            yield return Cancelar();

            JulgamentoEmCena.Leitura = 0.5f;
            _motor.Escrevendo.SetResult(true);
            yield return Ate(() => !Visivel("balao"), "o juiz falar", 2f);
            var (meia, aberta) = (false, false);
            yield return Ate(() =>
            {
                Assert.IsFalse(JuizMostra(Pensando));
                Assert.IsFalse(JuizMostra(BocaMeia) && JuizMostra(BocaAberta));
                Assert.AreEqual(JuizMostra(BocaMeia) || JuizMostra(BocaAberta), JuizMostra(SemBoca));
                meia |= JuizMostra(BocaMeia);
                aberta |= JuizMostra(BocaAberta);
                return meia && aberta;
            }, "a boca passar pelos tamanhos", 2f);

            float[] Pontos() => Peca("balao").Children().Select(p => p.style.scale.value.value.x).ToArray();
        }

        [UnityTest, Timeout(120000)]
        public IEnumerator ContradicaoDaTestemunha_AFazEncolherESuar([Values] bool menosMovimento)
        {
            MenosMovimento.Ligado = menosMovimento;
            yield return Abrir();
            for (var n = 0; n < DepoisDoDepoimento; n++) yield return Falar($"História número {n}, com um tio diferente.");
            yield return Ate(() => MinhaVez, "o depoimento passar", 30f);
            Assert.AreEqual(1f, EscalaY("testemunha"), 0.001f);
            _motor.Jogada = "B";
            yield return Falar("A testemunha disse duas coisas que não combinam.");
            yield return Ate(() => EscalaY("testemunha") < 0.9f, "a testemunha encolher", 2f);
            Assert.AreEqual(Textos.De("partida.carimbo.ContradicaoExposta"), Texto("carimbo"));
            Assert.AreEqual(3, Peca("testemunha").Children().Skip(1).Count(g => g.resolvedStyle.visibility == Visibility.Visible));
            yield return Ate(() => Mathf.Approximately(EscalaY("testemunha"), 1f), "ela voltar ao tamanho", 4f);
            yield return null;
            Assert.IsFalse(Peca("testemunha").Children().Skip(1).Any(g => g.resolvedStyle.visibility == Visibility.Visible));
        }

        [UnityTest, Timeout(60000)]
        public IEnumerator ProvaDerrubada_LevantaPoeira_SemMexerNaTestemunha([Values] bool menosMovimento)
        {
            MenosMovimento.Ligado = menosMovimento;
            yield return Abrir();
            yield return Ate(() => MinhaVez, "chegar a vez do réu");
            yield return Ate(() => !Impacto().Any(), "a poeira da abertura baixar", 5f);
            _motor.Jogada = "A";
            yield return Falar("Essa prova é falsa.");
            yield return Ate(() => Impacto().Any(), "o martelo bater", 2f);
            Assert.AreEqual(7, Impacto().Length, "Poeira e estrelinhas, sem papel: a martelada é a média.");
            Assert.AreEqual(1f, EscalaY("testemunha"), 0.001f);
            var antes = Impacto().Select(p => p.style.translate.value.x.value).ToArray();
            yield return null;
            yield return null;
            if (menosMovimento) CollectionAssert.AreEqual(antes, Impacto().Select(p => p.style.translate.value.x.value).ToArray(), "A poeira andou.");
            yield return Ate(() => !Impacto().Any(), "a poeira baixar", 2f);

            VisualElement[] Impacto() => Peca("impacto").Children().Where(p => p.resolvedStyle.visibility == Visibility.Visible).ToArray();
        }

        [UnityTest, Timeout(120000)]
        public IEnumerator Condenado_JuizFicaNaLuz_EDepoisCaemFolhasCarimbadas([Values] bool menosMovimento)
        {
            MenosMovimento.Ligado = menosMovimento;
            _motor.Jogada = "G";
            yield return Abrir();
            yield return Ate(() => MinhaVez, "chegar a vez do réu");
            Assert.AreEqual(Visibility.Hidden, Peca("luz").resolvedStyle.visibility);
            yield return FalarAteAPlaca(n => "Que tribunal bagunçado, número " + n);
            Assert.AreEqual("Aceitar ou recorrer?", Texto("papel-titulo"));
            yield return Ate(() => Peca("luz").resolvedStyle.opacity > 0.49f, "a sala escurecer", 2f);
            yield return Confirmar(Peca("escolha-0"));
            yield return Ate(() => Visivel("desfecho-papeis"), "o desfecho abrir", 20f);
            yield return Ate(() => Caindo().Any(), "as folhas caírem", 5f);
            Assert.IsFalse(Caindo().Any(p => p.ClassListContains("confete")), "Confete para quem perdeu.");
            Assert.LessOrEqual(Peca("desfecho-papeis").childCount, 41, "As peças são reaproveitadas.");
            if (menosMovimento)
            {
                var antes = Caindo().Select(p => p.style.translate.value.y.value).ToArray();
                yield return new WaitForSecondsRealtime(0.3f);
                CollectionAssert.AreEqual(antes, Caindo().Select(p => p.style.translate.value.y.value).ToArray(), "As folhas andaram.");
            }

            VisualElement[] Caindo() => Peca("desfecho-papeis").Children().Where(p => p.resolvedStyle.visibility == Visibility.Visible).ToArray();
        }

        [UnityTest]
        public IEnumerator Abertura_FundoAndaMenosQueASala_EVoltaAoLugar()
        {
            _motor.Demora = new TaskCompletionSource<bool>();
            yield return Abrir();
            JulgamentoEmCena.Leitura = 0.5f;
            _motor.Demora.SetResult(true);
            yield return Ate(() => Visivel("abertura") && Mathf.Abs(Fundo()) > 1f, "o fundo acompanhar a câmera", 20f);
            var sala = Peca("sala");
            Assert.AreEqual(-sala.style.translate.value.x.value / sala.style.scale.value.value.x * 0.15f, Fundo(), 0.5f);
            JulgamentoEmCena.Leitura = 0f;
            yield return Cancelar();
            yield return Ate(() => !Visivel("abertura"), "a abertura acabar");
            yield return null;
            Assert.AreEqual(0f, Fundo(), 0.001f);

            float Fundo() => Peca("cenario").style.translate.value.x.value;
        }

        [UnityTest]
        public IEnumerator Carimbo_CabeEntreOPainelEALegendaCheia([Values] TamanhoDaLegenda tamanho)
        {
            Opcoes.Legenda = tamanho;
            yield return Abrir();
            yield return Ate(() => MinhaVez, "chegar a vez do réu");
            var letras = new[] { 500, 240, 180 }[(int)tamanho];
            Peca("legenda").style.display = Peca("carimbo").style.display = DisplayStyle.Flex;
            _cena.Tela.Q<Label>("legenda-quem").text = "Meritíssimo";
            _cena.Tela.Q<Label>("legenda-texto").text = string.Concat(Enumerable.Repeat("Este tribunal já ouviu falar de pombos e tios. ", 12)).Substring(0, letras);
            Peca("carimbo").style.scale = new Scale(Vector2.one);
            foreach (var idioma in Textos.Idiomas)
                foreach (Carimbo nome in System.Enum.GetValues(typeof(Carimbo)))
                {
                    _cena.Tela.Q<Label>("carimbo").text = Textos.De("partida.carimbo." + nome, idioma);
                    yield return null;
                    yield return null;
                    var carimbo = Peca("carimbo").worldBound; // já com o giro
                    Assert.IsFalse(carimbo.Overlaps(Peca("painel").worldBound), $"{nome} em {idioma}: invade o painel.");
                    Assert.IsFalse(carimbo.Overlaps(Peca("legenda").worldBound), $"{nome} em {idioma}: a legenda cobre.");
                }
        }
    }
}
