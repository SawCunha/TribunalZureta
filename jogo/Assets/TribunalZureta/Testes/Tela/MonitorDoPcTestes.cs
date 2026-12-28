using System.Collections.Generic;
using System.Linq;
using NUnit.Framework;

namespace TribunalZureta.Testes
{
    public class MonitorDoPcTestes
    {
        private static Tamanho T(int largura, int altura) => new Tamanho(largura, altura);

        private static MonitorDoPc Monitor(int largura, int altura, params Tamanho[] aceitas) =>
            new MonitorDoPc(T(largura, altura), T(largura, altura - 80), aceitas);

        private static string Lista(IEnumerable<Tamanho> lista) => string.Join(" ", lista);

        [Test]
        public void TelaCheia_SemRepetidas_SemAsPequenas_DaMaiorParaAMenor()
        {
            // Cada resolução vem uma vez por Hz, da menor para a maior.
            var monitor = Monitor(1920, 1080, T(640, 480), T(1024, 768), T(1280, 720), T(1280, 720), T(1600, 900), T(1920, 1080), T(1920, 1080), T(1920, 1080));
            Assert.AreEqual("1920x1080 1600x900 1280x720", Lista(monitor.Resolucoes(false)));
            Assert.AreEqual(T(1920, 1080), monitor.Recomendada(false));
        }

        [Test]
        public void TelaCheia_MaiorQueOMonitor_FicaDeFora() =>
            Assert.AreEqual("1920x1080 1280x720", Lista(Monitor(1920, 1080, T(3840, 2160), T(1280, 720)).Resolucoes(false)));

        [Test]
        public void ListaVaziaOuSoComADoMonitor_GanhaAsComuns()
        {
            var esperada = "1920x1080 1600x900 1366x768 1280x720";
            Assert.AreEqual(esperada, Lista(new MonitorDoPc(T(1920, 1080), default, null).Resolucoes(false)));
            Assert.AreEqual(esperada, Lista(Monitor(1920, 1080).Resolucoes(false)));
            Assert.AreEqual(esperada, Lista(Monitor(1920, 1080, T(1920, 1080), T(1920, 1080)).Resolucoes(false)));
        }

        [TestCase(1280, 720)]
        [TestCase(1366, 768)]
        [TestCase(1920, 1080)]
        [TestCase(1920, 1200)]
        [TestCase(2560, 1080)]
        [TestCase(2560, 1440)]
        [TestCase(3440, 1440)]
        [TestCase(3840, 2160)]
        [TestCase(1080, 1920)] // em pé
        [TestCase(1024, 768)] // menor que o mínimo
        public void QualquerMonitor_TemOpcao_NosDoisModos(int largura, int altura)
        {
            var monitor = Monitor(largura, altura);
            foreach (var emJanela in new[] { false, true })
            {
                var lista = monitor.Resolucoes(emJanela);
                Assert.IsNotEmpty(lista);
                CollectionAssert.AllItemsAreUnique(lista);
                CollectionAssert.Contains(lista, monitor.Recomendada(emJanela));
                Assert.IsTrue(lista.All(t => t.CabeEm(monitor.Tela)), Lista(lista));
            }
            Assert.AreEqual(T(largura, altura), monitor.Resolucoes(false)[0]);
        }

        [Test]
        public void EmJanela_SoAsQueCabem_ERecomendaAMaiorSemFaixa()
        {
            Assert.AreEqual("1600x900 1366x768 1280x720", Lista(Monitor(1920, 1080, T(1920, 1080), T(1600, 900)).Resolucoes(true)));
            Assert.AreEqual(T(1920, 1080), Monitor(1920, 1200).Recomendada(true));
            Assert.AreEqual(T(1920, 1080), Monitor(3440, 1440).Recomendada(true));
        }

        [Test]
        public void EmJanela_SeNemAMenorCabe_FicaAMenor() => Assert.AreEqual("1280x720", Lista(Monitor(1366, 768).Resolucoes(true)));

        [Test]
        public void EscolhaQueNaoServeMais_UsaADoMonitor()
        {
            var escolha = default(EscolhaDeTela).ComTamanho(T(2560, 1440));
            Assert.AreEqual(T(2560, 1440), Monitor(3840, 2160, T(2560, 1440), T(3840, 2160)).Efetivo(escolha));
            Assert.AreEqual(T(1920, 1080), Monitor(1920, 1080).Efetivo(escolha));
            Assert.AreEqual(T(3840, 2160), Monitor(3840, 2160).Efetivo(default));
        }

        [Test]
        public void Escolha_VaiEVoltaDoTexto_ELembraOsDoisModos()
        {
            var escolha = default(EscolhaDeTela).ComTamanho(T(1600, 900)).ComModo(true).ComTamanho(T(1280, 720));
            var lida = EscolhaDeTela.Ler(escolha.Escrever());
            Assert.AreEqual(escolha, lida);
            Assert.AreEqual(T(1280, 720), lida.Tamanho);
            Assert.AreEqual(T(1600, 900), lida.ComModo(false).Tamanho);
        }

        [TestCase(null)]
        [TestCase("")]
        [TestCase("janela")]
        [TestCase("janela;1x;2x2")]
        [TestCase("outro;0x0;0x0")]
        [TestCase("cheia;-5x9;0x0")]
        [TestCase("cheia;99999999999x9;0x0")]
        public void TextoEstragado_ViraOPadrao(string texto) => Assert.AreEqual(default(EscolhaDeTela), EscolhaDeTela.Ler(texto));
    }
}
