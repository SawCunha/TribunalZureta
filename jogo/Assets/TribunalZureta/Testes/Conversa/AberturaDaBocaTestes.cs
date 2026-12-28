using System.Linq;
using NUnit.Framework;

namespace TribunalZureta.Testes
{
    public class AberturaDaBocaTestes
    {
        private const float Quadro = 1f / 60f;

        [TestCase(0f, TamanhoDaBoca.Fechada)]
        [TestCase(0.01f, TamanhoDaBoca.Fechada)]
        [TestCase(0.08f, TamanhoDaBoca.Meia)]
        [TestCase(0.19f, TamanhoDaBoca.Aberta)]
        public void Tamanho_SegueOVolume(float nivel, TamanhoDaBoca esperado)
        {
            var boca = new AberturaDaBoca();
            boca.Ouvir(0.2f, Quadro); // o ponto alto da fala
            for (var i = 0; i < 6; i++) boca.Ouvir(nivel, Quadro);
            Assert.AreEqual(esperado, boca.Tamanho);
        }

        [Test]
        public void VozBaixa_TambemAbreABocaToda()
        {
            var boca = new AberturaDaBoca();
            for (var i = 0; i < 300; i++) boca.Ouvir(0.06f, Quadro);
            Assert.AreEqual(TamanhoDaBoca.Aberta, boca.Tamanho);
        }

        [Test]
        public void VolumeQueOscila_NaoTremeABoca()
        {
            var boca = new AberturaDaBoca();
            var (trocas, antes) = (0, boca.Tamanho);
            for (var i = 0; i < 60; i++)
            {
                if (boca.Ouvir(i % 2 == 0 ? 0.2f : 0f, Quadro) != antes) trocas++;
                antes = boca.Tamanho;
            }
            Assert.LessOrEqual(trocas, 14, "Menos de 0,07 s em cada tamanho.");
        }

        [Test]
        public void Calar_FechaNaHora()
        {
            var boca = new AberturaDaBoca();
            Assert.AreEqual(TamanhoDaBoca.Aberta, boca.Ouvir(0.2f, Quadro));
            Assert.AreEqual(TamanhoDaBoca.Fechada, boca.Calar());
            Assert.AreEqual(TamanhoDaBoca.Aberta, boca.Ouvir(0.2f, Quadro), "Quem volta a falar não espera.");
        }

        [Test]
        public void SemVoz_PassaPelosTresTamanhos()
        {
            var visto = Enumerable.Range(0, 60).Select(i => AberturaDaBoca.NoTempo(i * Quadro)).ToList();
            CollectionAssert.IsSubsetOf(new[] { TamanhoDaBoca.Fechada, TamanhoDaBoca.Meia, TamanhoDaBoca.Aberta }, visto);
            for (var i = 1; i < visto.Count; i++) Assert.LessOrEqual(System.Math.Abs(visto[i] - visto[i - 1]), 1, "Pulou o meio.");
        }
    }
}
