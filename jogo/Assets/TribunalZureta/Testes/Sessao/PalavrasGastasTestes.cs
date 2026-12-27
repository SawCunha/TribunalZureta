using System;
using System.Linq;
using NUnit.Framework;

namespace TribunalZureta.Testes
{
    public class PalavrasGastasTestes
    {
        private static readonly PalavrasGastas Gastas = new PalavrasGastas(new[] { "O pombo cobra aluguel na praça.", "Está sempre certo." });

        [Test]
        public void SoAsRepetidas_ForaDoAssunto_EComAcento()
        {
            var falas = new[] { "Meu balde pinga, pombo.", "Está sempre no balde, e a música parou.", "Que música! Outro balde, pombo?" };
            Assert.AreEqual(new[] { "balde", "música" }, Gastas.Achar(falas, null).ToArray());
        }

        [Test]
        public void PalavraDoReu_PodeVoltar()
        {
            var falas = new[] { "Traga o balde.", "Cadê o balde?" };
            Assert.IsEmpty(Gastas.Achar(falas, "Balde? Que balde?"));
        }

        [Test]
        public void RepeticaoAntiga_EhEsquecida()
        {
            var falas = new[] { "Traga o balde.", "Cadê o balde?" }.Concat(Enumerable.Range(0, 10).Select(n => "Certo " + (char)('a' + n) + ".")).ToList();
            Assert.IsEmpty(Gastas.Achar(falas, null));
            Assert.IsEmpty(Gastas.Achar(Array.Empty<string>(), "Oi."));
        }
    }
}
