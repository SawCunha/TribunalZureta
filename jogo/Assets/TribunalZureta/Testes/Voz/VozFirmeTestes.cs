using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using NUnit.Framework;

namespace TribunalZureta.Testes
{
    public class VozFirmeTestes
    {
        private const int Taxa = 44100;

        private static float[] Tom(float hz, float forca) => Enumerable.Range(0, Taxa).Select(i => (float)(forca * (Math.Sin(2 * Math.PI * hz * i / Taxa) + 0.4 * Math.Sin(4 * Math.PI * hz * i / Taxa)))).ToArray();

        /// <summary>Cada semente sai numa altura.</summary>
        private sealed class Sintese : ISinteseDeVoz
        {
            public readonly List<int> Sementes = new List<int>();
            public Dictionary<int, float[]> Tomadas;
            public int TaxaDeAmostragem => Taxa;

            public Task SintetizarAsync(string texto, Voz voz, Func<float[], int, Task> aoReceber, CancellationToken cancelar)
            {
                Sementes.Add(voz.Semente);
                return aoReceber(Tomadas[voz.Semente].ToArray(), Taxa);
            }
        }

        private sealed class Saida : ISaidaDeAudio
        {
            public readonly List<float> Som = new List<float>();
            public Task EscreverAsync(float[] amostras, int inicio, int quantidade, CancellationToken cancelar) { Som.AddRange(amostras.Skip(inicio).Take(quantidade)); return Task.CompletedTask; }
            public void Marcar(Action acao) => acao();
            public Task EsperarFimAsync(CancellationToken cancelar) => Task.CompletedTask;
            public void Limpar() { }
        }

        [TestCase(110f)]
        [TestCase(228f)]
        [TestCase(330f)]
        public void Altura_ConfereComOSom(float hz) => Assert.Less(MedidorDeVoz.Semitons(MedidorDeVoz.Altura(Tom(hz, 0.3f), Taxa, Taxa), hz), 0.3f);

        [Test]
        public void Silencio_NaoTemAlturaNemVolume()
        {
            Assert.AreEqual(0f, MedidorDeVoz.Altura(new float[Taxa], Taxa, Taxa));
            Assert.AreEqual(0f, MedidorDeVoz.Volume(new float[Taxa], Taxa));
        }

        [Test]
        public void AlturaFixa_RefazAFraseQueFugiu_EIgualaOVolume()
        {
            foreach (var forca in new[] { 0.05f, 0.5f })
            {
                var sintese = new Sintese { Tomadas = new Dictionary<int, float[]> { [7] = Tom(290f, forca), [8] = Tom(230f, forca), [9] = Tom(228f, forca) } };
                var saida = new Saida();
                new Locutor(sintese, saida).NarrarAsync("Uma frase qualquer.", new Voz("x", Idioma.Portugues, alturaFixa: 228f), null, CancellationToken.None).GetAwaiter().GetResult();
                Assert.AreEqual(new[] { 7, 8 }, sintese.Sementes, "Parou na primeira tomada boa.");
                var som = saida.Som.ToArray();
                Assert.Less(MedidorDeVoz.Semitons(MedidorDeVoz.Altura(som, som.Length, Taxa), 228f), 0.5f);
                Assert.AreEqual(0.12f, MedidorDeVoz.Volume(som, som.Length), 0.02f);
            }
        }

        [Test]
        public void AoVivo_NaoRefazAFrase()
        {
            var sintese = new Sintese { Tomadas = new Dictionary<int, float[]> { [7] = Tom(290f, 0.1f) } };
            new Locutor(sintese, new Saida()).NarrarAsync("Uma frase qualquer.", new Voz("x", Idioma.Portugues, alturaFixa: 228f, aoVivo: true), null, CancellationToken.None).GetAwaiter().GetResult();
            Assert.AreEqual(1, sintese.Sementes.Count);
        }

        [Test]
        public void SemAlturaFixa_GeraUmaVezSo()
        {
            var sintese = new Sintese { Tomadas = new Dictionary<int, float[]> { [7] = Tom(290f, 0.1f) } };
            new Locutor(sintese, new Saida()).NarrarAsync("Uma frase qualquer.", new Voz("x", Idioma.Portugues), null, CancellationToken.None).GetAwaiter().GetResult();
            Assert.AreEqual(1, sintese.Sementes.Count);
        }

        /// <summary>Fala a palavra, faz a pausa do travessão e segue com o enchimento, em pedaços, até alguém cancelar.</summary>
        private sealed class SinteseComEnchimento : ISinteseDeVoz
        {
            public readonly List<string> Textos = new List<string>();
            public int Entregues;
            public int TaxaDeAmostragem => Taxa;

            public async Task SintetizarAsync(string texto, Voz voz, Func<float[], int, Task> aoReceber, CancellationToken cancelar)
            {
                Textos.Add(texto);
                var fala = new[] { Tom(228f, 0.1f).Take(Taxa / 2).ToArray(), new float[Taxa / 2], Tom(228f, 0.1f), Tom(228f, 0.1f) }.SelectMany(p => p).ToArray();
                const int bloco = 4410;
                for (var i = 0; i < fala.Length; i += bloco)
                {
                    cancelar.ThrowIfCancellationRequested();
                    var pedaco = fala.Skip(i).Take(bloco).ToArray();
                    Entregues += pedaco.Length;
                    await aoReceber(pedaco, pedaco.Length);
                }
            }
        }

        [Test]
        public void FraseCurta_GanhaEnchimento_QueNaoSeOuve([Values(true, false)] bool aoVivo, [Values("Prossiga.", "Muito bem.")] string frase)
        {
            var sintese = new SinteseComEnchimento();
            var saida = new Saida();
            var ditas = new List<string>();
            new Locutor(sintese, saida).NarrarAsync(frase, new Voz("x", Idioma.Portugues, alturaFixa: 228f, aoVivo: aoVivo), ditas.Add, CancellationToken.None).GetAwaiter().GetResult();
            Assert.That(sintese.Textos.Single(), Does.StartWith(frase + " — "));
            Assert.AreEqual(new[] { frase }, ditas, "A legenda não mostra o enchimento.");
            Assert.AreEqual(0.5f, saida.Som.Count / (float)Taxa, 0.1f);
            Assert.Less(sintese.Entregues, Taxa, "Parou de gerar na pausa.");
        }

        [Test]
        public void FraseCurta_CanceladaPeloJogador_AvisaQuemChamou()
        {
            using var parar = new CancellationTokenSource();
            var locutor = new Locutor(new SinteseComEnchimento(), new Saida());
            Assert.Throws<OperationCanceledException>(() => locutor.NarrarAsync("Prossiga.", new Voz("x", Idioma.Portugues), _ => parar.Cancel(), parar.Token).GetAwaiter().GetResult());
        }

        [Test]
        public void FraseCurta_NaoERefeita_MesmoForaDaAltura()
        {
            var sintese = new SinteseComEnchimento();
            new Locutor(sintese, new Saida()).NarrarAsync("Basta!", new Voz("x", Idioma.Portugues, alturaFixa: 120f), null, CancellationToken.None).GetAwaiter().GetResult();
            Assert.AreEqual(1, sintese.Textos.Count);
        }

        [Test]
        public void FraseMaior_VaiSemEnchimento()
        {
            var sintese = new SinteseComEnchimento();
            new Locutor(sintese, new Saida()).NarrarAsync("Sente-se já, réu.", new Voz("x", Idioma.Portugues), null, CancellationToken.None).GetAwaiter().GetResult();
            Assert.AreEqual("Sente-se já, réu.", sintese.Textos.Single());
        }
    }
}
