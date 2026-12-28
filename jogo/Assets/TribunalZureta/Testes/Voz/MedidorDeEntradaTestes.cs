using System;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using NUnit.Framework;

namespace TribunalZureta.Testes
{
    public class MedidorDeEntradaTestes
    {
        private const int Taxa = EscutaDeTeste.Taxa;

        /// <summary>Um tom com pausas, como as de quem fala.</summary>
        private static float[] Som(float forca, float segundos = 2f) => Enumerable.Range(0, (int)(segundos * Taxa))
            .Select(i => i / 4000 % 3 == 2 ? 0f : Math.Max(-1f, Math.Min(1f, forca * (float)Math.Sin(2 * Math.PI * 180 * i / Taxa)))).ToArray();

        private static MedidorDeEntrada Medir(float[] som, int bloco = 700)
        {
            var medidor = new MedidorDeEntrada();
            for (var i = 0; i < som.Length; i += bloco)
            {
                var pedaco = som.Skip(i).Take(bloco).ToArray();
                medidor.Receber(pedaco, pedaco.Length);
            }
            return medidor;
        }

        [TestCase(0f, VolumeDeEntrada.Nulo)]
        [TestCase(0.002f, VolumeDeEntrada.Nulo)]
        [TestCase(0.015f, VolumeDeEntrada.Baixo)]
        [TestCase(0.2f, VolumeDeEntrada.Bom)]
        [TestCase(0.9f, VolumeDeEntrada.Bom)]
        [TestCase(3f, VolumeDeEntrada.Estourando)]
        public void Volume_PelaForcaDoSom(float forca, VolumeDeEntrada esperado)
        {
            // O tamanho dos pedaços muda de aparelho para aparelho e não pode mudar o resultado.
            foreach (var bloco in new[] { 100, 480, 5000 }) Assert.AreEqual(esperado, Medir(Som(forca), bloco).Volume, $"pedaços de {bloco}");
        }

        [Test]
        public void SemNenhumSom_ENulo()
        {
            var medidor = new MedidorDeEntrada();
            Assert.AreEqual((VolumeDeEntrada.Nulo, 0f, 0f), (medidor.Volume, medidor.Barra, medidor.Pico));
        }

        [Test]
        public void UmaBatidaNaMesa_NaoPassaPorVoz()
        {
            var som = new float[2 * Taxa];
            for (var i = 0; i < 100; i++) som[Taxa + i] = i % 2 == 0 ? 1f : -1f;
            Assert.AreEqual(VolumeDeEntrada.Nulo, Medir(som).Volume);
            Assert.AreEqual(1f, Medir(som).Pico);
        }

        [Test]
        public void Barra_SobeComAVoz_ECaiNoSilencio()
        {
            var medidor = new MedidorDeEntrada();
            float Com(float forca)
            {
                var som = Enumerable.Range(0, 960).Select(i => forca * (float)Math.Sin(2 * Math.PI * 200 * i / Taxa)).ToArray();
                medidor.Receber(som, som.Length);
                return medidor.Barra;
            }
            float baixa = Com(0.02f), normal = Com(0.2f), alta = Com(1f);
            Assert.That(0f < baixa && baixa < normal && normal < alta && alta <= 1f, $"{baixa} {normal} {alta}");
            Assert.Greater(normal, 0.5f, "A fala normal mal move a barra.");
            Assert.AreEqual(0f, Com(0f));
        }

        private sealed class OuvidoFalso : IEscuta
        {
            public int Recebidas;
            public bool Fechado;
            public string Parcial => "oi";
            public bool Falou => true;
            public bool FimDaFala => true;
            public void Receber(float[] amostras) => Recebidas += amostras.Length;
            public Task<string> TerminarAsync(CancellationToken cancelar) => Task.FromResult("oi, juiz");
            public void Dispose() => Fechado = true;
        }

        [Test]
        public async Task Escuta_RepassaMedeEGuarda_SoOsPrimeirosSegundos()
        {
            var ouvido = new OuvidoFalso();
            var escuta = new EscutaDeTeste(ouvido, 1f);
            var som = Som(0.2f, 0.6f);
            escuta.Receber(som);
            Assert.IsFalse(escuta.Cheia);
            Assert.AreEqual("oi", escuta.Parcial);
            CollectionAssert.AreEqual(som, escuta.Copiar());
            escuta.Receber(som);
            escuta.Receber(som);
            Assert.IsTrue(escuta.Cheia);
            Assert.AreEqual(Taxa, escuta.Copiar().Length);
            Assert.AreEqual(2 * som.Length, ouvido.Recebidas, "Depois de cheia, nada mais segue.");
            Assert.AreEqual(VolumeDeEntrada.Bom, escuta.Medidor.Volume);
            Assert.AreEqual("oi, juiz", await escuta.TerminarAsync(CancellationToken.None));
            escuta.Dispose();
            Assert.IsTrue(ouvido.Fechado);
            Assert.IsEmpty(escuta.Copiar(), "A gravação sobrou na memória.");
        }

        [Test]
        public async Task Escuta_SemIA_AindaMedeEGuarda()
        {
            using var escuta = new EscutaDeTeste(null, 1f);
            escuta.Receber(Som(0.2f, 0.5f));
            Assert.AreEqual(VolumeDeEntrada.Bom, escuta.Medidor.Volume);
            Assert.AreEqual(Taxa / 2, escuta.Gravadas);
            Assert.AreEqual(("", false, false), (escuta.Parcial, escuta.Falou, escuta.FimDaFala));
            Assert.AreEqual("", await escuta.TerminarAsync(CancellationToken.None));
        }
    }
}
