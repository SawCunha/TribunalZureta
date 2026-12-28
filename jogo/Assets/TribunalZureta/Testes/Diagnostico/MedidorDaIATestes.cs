using System;
using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;
using NUnit.Framework;

namespace TribunalZureta.Testes
{
    public class MedidorDaIATestes
    {
        /// <summary>Responde num relógio de mentira: cada resposta tem a sua espera e a sua velocidade.</summary>
        private sealed class Llm : ILinguagem
        {
            public double Agora;
            public (double Espera, double PorParte)[] Respostas;
            public int Partes = 40;
            public bool Muda, Cai;
            public Action AoResponder;
            public readonly List<string> Perguntas = new List<string>();
            public readonly List<OpcoesDeGeracao> Opcoes = new List<OpcoesDeGeracao>();

            public async Task GerarAsync(IReadOnlyList<Mensagem> mensagens, OpcoesDeGeracao opcoes, Func<string, bool> aoReceber, CancellationToken cancelar)
            {
                Perguntas.Add(mensagens[0].Texto);
                Opcoes.Add(opcoes);
                AoResponder?.Invoke();
                cancelar.ThrowIfCancellationRequested();
                if (Cai) throw new FalhaDeMotorException("LLM caiu durante o pedido.");
                if (Muda) await Task.Delay(Timeout.Infinite, cancelar);
                var (espera, porParte) = Respostas[Math.Min(Perguntas.Count, Respostas.Length) - 1];
                Agora += espera;
                for (var i = 0; i < Partes; i++)
                {
                    if (i > 0) Agora += porParte;
                    if (!aoReceber("1 ")) return;
                }
            }
        }

        private static LimitesDoPc Limites(double corte = 10) => new LimitesDoPc
        {
            Pergunta = "Conte.", PartesPorResposta = 40, Rodadas = 3, SegundosBom = 0.02, SegundosLento = 0.03, SegundosDeCorte = corte
        };

        private static Task<MedidaDaIA> Medir(Llm llm, double corte = 10, CancellationToken cancelar = default) =>
            MedidorDaIA.MedirAsync(llm, Limites(corte), () => llm.Agora, cancelar);

        [Test]
        public async Task PrimeiraRespostaFria_NaoContaNaMedida()
        {
            var llm = new Llm { Respostas = new[] { (6.0, 0.1), (0.1, 0.02), (0.1, 0.02), (0.1, 0.02) } };
            var medida = await Medir(llm);
            Assert.AreEqual(0.1 + 39 * 0.02, medida.Segundos, 0.001);
            Assert.AreEqual(50, medida.PartesPorSegundo, 0.01);
            Assert.AreEqual(4, llm.Perguntas.Count);
            CollectionAssert.AllItemsAreUnique(llm.Perguntas, "A LLM aproveitaria a leitura da pergunta anterior.");
            Assert.IsTrue(llm.Opcoes.TrueForAll(o => o.Avulsa && o.MaxTokens == 40), "A medida não pode apagar a memória da conversa.");
        }

        [Test]
        public async Task UmaRespostaLentaNoMeio_NaoMudaOResultado()
        {
            var llm = new Llm { Respostas = new[] { (0.1, 0.02), (0.1, 0.02), (4.0, 0.05), (0.1, 0.02) } };
            Assert.AreEqual(0.88, (await Medir(llm)).Segundos, 0.001);
        }

        [Test]
        public async Task ModeloQueRespondeMenos_NaoPareceMaisRapido()
        {
            var llm = new Llm { Partes = 10, Respostas = new[] { (0.1, 0.02) } };
            Assert.AreEqual(0.88, (await Medir(llm)).Segundos, 0.001);
        }

        [Test]
        public async Task PcMuitoLento_ParaNoCorte_ENaoRepete()
        {
            var llm = new Llm { Respostas = new[] { (1.0, 2.0) } };
            var medida = await Medir(llm);
            Assert.AreEqual(10, medida.Segundos);
            Assert.AreEqual(0.5, medida.PartesPorSegundo, 0.01);
            Assert.AreEqual(2, llm.Perguntas.Count, "Depois de passar do corte, repetir só faria o PC sofrer.");
        }

        [Test]
        public async Task SemRespostaNenhuma_TambemParaNoCorte()
        {
            var medida = await Medir(new Llm { Muda = true }, corte: 0.05);
            Assert.AreEqual(0.05, medida.Segundos);
            Assert.AreEqual(0, medida.PartesPorSegundo);
        }

        [Test]
        public async Task Cancelar_NaoViraResultado()
        {
            using var cancelar = new CancellationTokenSource();
            var llm = new Llm { Respostas = new[] { (0.1, 0.02) } };
            llm.AoResponder = () => { if (llm.Perguntas.Count == 2) cancelar.Cancel(); };
            var cancelou = false;
            try { await Medir(llm, cancelar: cancelar.Token); }
            catch (OperationCanceledException) { cancelou = true; }
            Assert.IsTrue(cancelou);
            Assert.AreEqual(2, llm.Perguntas.Count);
        }

        [TestCase(true, 40)]
        [TestCase(false, 3)]
        public async Task ServidorQueCai_OuRespostaCurtaDemais_NaoViraResultado(bool cai, int partes)
        {
            var falhou = false;
            try { await Medir(new Llm { Cai = cai, Partes = partes, Respostas = new[] { (0.1, 0.02) } }); }
            catch (FalhaDeMotorException) { falhou = true; }
            Assert.IsTrue(falhou);
        }
    }
}
