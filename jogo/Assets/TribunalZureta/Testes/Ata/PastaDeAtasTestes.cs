using System;
using System.IO;
using System.Linq;
using NUnit.Framework;

namespace TribunalZureta.Testes
{
    public class PastaDeAtasTestes
    {
        private static readonly DateTime Agora = new DateTime(2026, 12, 28, 14, 30, 59);
        private string _raiz, _pasta;

        [SetUp]
        public void Preparar()
        {
            _raiz = Path.Combine(Path.GetTempPath(), "atas-" + Guid.NewGuid());
            Directory.CreateDirectory(_raiz);
            _pasta = Path.Combine(_raiz, "atas");
        }

        [TearDown]
        public void Limpar() => Directory.Delete(_raiz, true);

        [Test]
        public void NoMesmoMinuto_CadaAtaTemOSeuArquivo_ENenhumaETrocada()
        {
            var pasta = new PastaDeAtas(_pasta);
            var nomes = Enumerable.Range(1, 3).Select(i => Path.GetFileName(pasta.Guardar(new[] { (byte)i }, Agora, "02-pombo-aluguel"))).ToList();
            CollectionAssert.AreEqual(new[] { "ata_2026-12-28_14-30_02-pombo-aluguel.png", "ata_2026-12-28_14-30_02-pombo-aluguel_2.png", "ata_2026-12-28_14-30_02-pombo-aluguel_3.png" }, nomes);
            for (var i = 0; i < 3; i++) CollectionAssert.AreEqual(new[] { (byte)(i + 1) }, File.ReadAllBytes(Path.Combine(_pasta, nomes[i])));
            Assert.AreEqual(3, Directory.GetFiles(_pasta).Length, "Sobrou um arquivo temporário.");
        }

        [Test]
        public void IdEstranho_NaoViraCaminho()
        {
            var caminho = new PastaDeAtas(_pasta).Guardar(new byte[] { 1 }, Agora, "../../fora");
            Assert.AreEqual(Path.Combine(_pasta, "ata_2026-12-28_14-30.png"), caminho);
        }

        [Test]
        public void PastaQueNaoAbre_AvisaQuemChamou_ENaoEstragaNada()
        {
            File.WriteAllText(_pasta, "um arquivo no lugar da pasta");
            Assert.Catch<IOException>(() => new PastaDeAtas(_pasta).Guardar(new byte[] { 1 }, Agora, "caso"));
            Assert.AreEqual("um arquivo no lugar da pasta", File.ReadAllText(_pasta));
            Assert.Throws<ArgumentException>(() => new PastaDeAtas(_pasta).Guardar(new byte[0], Agora, "caso"));
        }
    }
}
