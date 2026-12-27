using System;
using System.IO;
using NUnit.Framework;

namespace TribunalZureta.Testes
{
    public class ArquivosDeIATestes
    {
        private string _temporaria;
        private string _baseAnterior;

        [SetUp]
        public void Preparar()
        {
            _baseAnterior = Environment.GetEnvironmentVariable("TRIBUNAL_BASE");
            _temporaria = Path.Combine(Path.GetTempPath(), "tribunal-" + Guid.NewGuid().ToString("N"));
            Directory.CreateDirectory(_temporaria);
        }

        [TearDown]
        public void Limpar()
        {
            Environment.SetEnvironmentVariable("TRIBUNAL_BASE", _baseAnterior);
            Directory.Delete(_temporaria, true);
        }

        [Test]
        public void ComPacote_UsaAPastaAoLadoDoJogo_AntesDaVariavel()
        {
            var ia = Directory.CreateDirectory(Path.Combine(_temporaria, "ia")).FullName;
            Environment.SetEnvironmentVariable("TRIBUNAL_BASE", "/outro/lugar");
            var arquivos = new ArquivosDeIA(pastaDoJogo: _temporaria);
            Assert.IsTrue(arquivos.DoPacote);
            Assert.AreEqual(ia, arquivos.Pasta);
            StringAssert.StartsWith(ia, arquivos.ServidorLlm);
            StringAssert.StartsWith(ia, arquivos.VozDeTeste("Leonor"));
            // Mesmo faltando: num pacote incompleto, o erro aponta o arquivo certo.
            StringAssert.StartsWith(Path.Combine(ia, "voz", "servidor"), arquivos.ServidorVoz);
        }

        [Test]
        public void SemPacote_UsaAVariavel_EDepoisAPastaPadrao()
        {
            Environment.SetEnvironmentVariable("TRIBUNAL_BASE", _temporaria);
            var arquivos = new ArquivosDeIA(pastaDoJogo: _temporaria);
            Assert.IsFalse(arquivos.DoPacote);
            Assert.AreEqual(_temporaria, arquivos.Pasta);

            Environment.SetEnvironmentVariable("TRIBUNAL_BASE", null);
            var padrao = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "tribunal-zureta");
            Assert.AreEqual(padrao, new ArquivosDeIA(pastaDoJogo: _temporaria).Pasta);
            Assert.AreEqual(padrao, new ArquivosDeIA().Pasta);
        }

        [Test]
        public void PastaInformada_ValeMaisQueOPacote()
        {
            Directory.CreateDirectory(Path.Combine(_temporaria, "ia"));
            var arquivos = new ArquivosDeIA("/escolhida", _temporaria);
            Assert.AreEqual("/escolhida", arquivos.Pasta);
            Assert.IsFalse(arquivos.DoPacote);
        }

        [Test]
        public void VozInstalada_PrefereOServidorPortatil()
        {
            var arquivos = new ArquivosDeIA(_temporaria);
            StringAssert.Contains("fontes", arquivos.ServidorVoz);

            foreach (var sistema in new[] { "linux/zonos3-server", "windows/zonos3-server.exe" })
            {
                var programa = Path.Combine(_temporaria, "voz/servidor", sistema);
                Directory.CreateDirectory(Path.GetDirectoryName(programa));
                File.WriteAllText(programa, "");
            }
            StringAssert.Contains("servidor", arquivos.ServidorVoz);
            FileAssert.Exists(arquivos.ServidorVoz);
        }
    }
}
