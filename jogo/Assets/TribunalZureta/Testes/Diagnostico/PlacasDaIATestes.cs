using System;
using System.Diagnostics;
using System.IO;
using System.Threading;
using NUnit.Framework;

namespace TribunalZureta.Testes
{
    public class PlacasDaIATestes
    {
        // Copiado do llama-server com e sem driver de Vulkan.
        private const string ComPlaca = "Available devices:\n  Vulkan0: NVIDIA GeForce RTX 5060 (8151 MiB, 1336 MiB free)\n";
        private const string SemPlaca = "Available devices:\n  (none)\n";
        private const long Mb = 1024 * 1024;

        [Test]
        public void LeNomeEMemoria()
        {
            var placas = PlacasDaIA.Ler(ComPlaca);
            Assert.IsTrue(placas.Respondeu);
            Assert.IsFalse(placas.SemVulkan);
            Assert.AreEqual(1, placas.Placas.Count);
            Assert.AreEqual("NVIDIA GeForce RTX 5060", placas.Placas[0].Nome);
            Assert.AreEqual(8151, placas.Placas[0].TotalMb);
            Assert.AreEqual(1336, placas.Placas[0].LivreMb);
        }

        [Test]
        public void LeVariasPlacas_NomeComParenteses_EQuebraDoWindows()
        {
            var placas = PlacasDaIA.Ler("aviso do driver\r\nAvailable devices:\r\n  Vulkan0: AMD Radeon RX 6600 (RADV NAVI23) (8176 MiB, 7900 MiB free)\r\n  Vulkan1: Intel(R) UHD Graphics 770 (15800 MiB, 14000 MiB free)\r\n");
            Assert.AreEqual(2, placas.Placas.Count);
            Assert.AreEqual("AMD Radeon RX 6600 (RADV NAVI23)", placas.Placas[0].Nome);
            Assert.AreEqual(14000, placas.Placas[1].LivreMb);
        }

        [Test]
        public void SemPlaca_SoQuandoOProgramaDiz() => Assert.IsTrue(PlacasDaIA.Ler(SemPlaca).SemVulkan);

        [TestCase(null)]
        [TestCase("")]
        [TestCase("error: invalid argument: --list-devices")]
        [TestCase("Available devices:\n")]
        [TestCase("Available devices:\n  Vulkan0 = RTX 5060, 8 GB\n")]
        public void RespostaEstranha_NaoViraAviso(string saida)
        {
            var placas = PlacasDaIA.Ler(saida);
            Assert.IsFalse(placas.Respondeu);
            Assert.IsFalse(placas.SemVulkan);
            Assert.IsFalse(placas.OcupadaPara(5000 * Mb));
        }

        [TestCase(5000, true)]
        [TestCase(1336, false)]
        [TestCase(9000, false)] // não caberia nem com a placa livre: isso não muda de uma vez para outra
        [TestCase(0, false)]
        public void OcupadaPorOutroPrograma(long modeloMb, bool esperado) =>
            Assert.AreEqual(esperado, PlacasDaIA.Ler(ComPlaca).OcupadaPara(modeloMb * Mb));

        [Test]
        public void ProgramaQueFalta_NaoImpedeDeJogar()
        {
            var arquivos = new ArquivosDeIA(Path.Combine(Path.GetTempPath(), "tribunal-sem-ia"));
            Assert.IsFalse(PerguntaDasPlacas.PerguntarAsync(arquivos, CancellationToken.None).GetAwaiter().GetResult().Respondeu);
        }

        [Test]
        public void ProgramaTravado_ESolto_EOCancelamentoValeNaHora()
        {
            if (Environment.OSVersion.Platform != PlatformID.Unix) Assert.Ignore("O programa de mentira é um script de shell.");
            var pasta = Path.Combine(Path.GetTempPath(), "tribunal-placas-" + Guid.NewGuid().ToString("N"));
            var arquivos = new ArquivosDeIA(pasta);
            try
            {
                Directory.CreateDirectory(Path.GetDirectoryName(arquivos.ServidorLlm));
                File.WriteAllText(arquivos.ServidorLlm, "#!/bin/sh\nexec sleep 30\n");
                using (var permissao = Process.Start("chmod", $"+x \"{arquivos.ServidorLlm}\"")) permissao.WaitForExit();

                var relogio = Stopwatch.StartNew();
                Assert.IsFalse(PerguntaDasPlacas.PerguntarAsync(arquivos, CancellationToken.None).GetAwaiter().GetResult().Respondeu);
                Assert.That(relogio.Elapsed.TotalSeconds, Is.InRange(2.5, 6), "O limite de espera não valeu.");

                relogio.Restart();
                using (var cancelar = new CancellationTokenSource(200))
                    Assert.IsFalse(PerguntaDasPlacas.PerguntarAsync(arquivos, cancelar.Token).GetAwaiter().GetResult().Respondeu);
                Assert.Less(relogio.Elapsed.TotalSeconds, 2);
            }
            finally
            {
                if (Directory.Exists(pasta)) Directory.Delete(pasta, true);
            }
        }
    }
}
