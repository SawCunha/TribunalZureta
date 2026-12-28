using NUnit.Framework;

namespace TribunalZureta.Testes
{
    public class RitmoDoMonitorTestes
    {
        [TestCase(24, 1, 1, 24)]
        [TestCase(50, 1, 1, 50)]
        [TestCase(59.94, 2, 1, 30)]
        [TestCase(60, 2, 1, 30)]
        [TestCase(75, 2, 1, 37.5)]
        [TestCase(100, 3, 1, 33.3)]
        [TestCase(119.88, 4, 1, 30)]
        [TestCase(120, 4, 1, 30)]
        [TestCase(144, 4, 1, 36)]
        [TestCase(165, 4, 1, 41.3)]
        [TestCase(180, 4, 1, 45)]
        [TestCase(240, 4, 2, 30)]
        [TestCase(360, 4, 3, 30)]
        public void CadaMonitor_TemOSeuRitmo(double hz, int sincronias, int intervalo, double quadros)
        {
            var ritmo = RitmoDoMonitor.Calcular(hz, 30);
            Assert.IsTrue(ritmo.Ligado);
            Assert.AreEqual(sincronias, ritmo.Sincronias);
            Assert.AreEqual(intervalo, ritmo.Intervalo);
            Assert.AreEqual(quadros, ritmo.Quadros, 0.1);
        }

        [TestCase(0)]
        [TestCase(-60)]
        [TestCase(1)]
        [TestCase(100000)]
        [TestCase(double.NaN)]
        [TestCase(double.PositiveInfinity)]
        public void SemTaxaQueSirva_FicaSemVSync(double hz)
        {
            var ritmo = RitmoDoMonitor.Calcular(hz, 30);
            Assert.IsFalse(ritmo.Ligado);
            Assert.AreEqual(0, ritmo.Sincronias);
            Assert.AreEqual(1, ritmo.Intervalo);
        }

        [Test]
        public void NenhumMonitorComum_FicaAbaixoDaMeta_NemPassaDoLimiteDaUnity()
        {
            for (var hz = 57; hz <= 1000; hz++)
            {
                var ritmo = RitmoDoMonitor.Calcular(hz, 30);
                Assert.GreaterOrEqual(ritmo.Quadros, 28.5, $"{hz} Hz");
                Assert.LessOrEqual(ritmo.Quadros, 57, $"{hz} Hz");
                Assert.LessOrEqual(ritmo.Sincronias, 4, $"{hz} Hz");
            }
        }

        // Quantos segundos até o vigia avisar, com o jogo a tantos quadros da Unity por segundo.
        private static double Correr(VigiaDoVSync vigia, double quadros, double limite)
        {
            var ritmo = RitmoDoMonitor.Calcular(60, 30);
            for (var tempo = 0.0; tempo < limite; tempo += 1 / quadros)
                if (vigia.Correu(1 / quadros, ritmo)) return tempo;
            return limite;
        }

        [Test]
        public void Vigia_AvisaQuandoOVSyncNaoSegura() => Assert.Less(Correr(new VigiaDoVSync(), 500, 10), 4);

        [Test]
        public void Vigia_AceitaORitmoCerto_ETravadas()
        {
            var vigia = new VigiaDoVSync();
            Assert.AreEqual(10, Correr(vigia, 30, 10));
            Assert.AreEqual(1.2, Correr(vigia, 500, 1.2), "Um instante rápido, como o da troca de tela, não conta.");
            Assert.AreEqual(10, Correr(vigia, 30, 10));
            Assert.AreEqual(10, Correr(vigia, 2, 10));
        }

        [Test]
        public void Vigia_SemVSync_NaoOpina()
        {
            var vigia = new VigiaDoVSync();
            for (var i = 0; i < 5000; i++) Assert.IsFalse(vigia.Correu(0.002, default));
        }
    }
}
