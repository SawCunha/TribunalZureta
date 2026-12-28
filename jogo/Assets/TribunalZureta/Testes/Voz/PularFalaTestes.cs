using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using NUnit.Framework;

namespace TribunalZureta.Testes
{
    /// <summary>Calar a voz no meio de uma resposta: o texto aparece todo, a LLM segue e o histórico fica inteiro.</summary>
    public class PularFalaTestes
    {
        private const string Um = "O pombo assinou o contrato.", Dois = "Eu vi a pena dele na mesa.", Tres = "Explique isso ao tribunal agora.";

        /// <summary>Solta as duas primeiras frases e só termina quando o teste deixa.</summary>
        private sealed class LlmPresa : ILinguagem
        {
            public readonly TaskCompletionSource<bool> Resto = new TaskCompletionSource<bool>();
            public string Fim = Tres;
            public bool Cancelada;

            public async Task GerarAsync(IReadOnlyList<Mensagem> mensagens, OpcoesDeGeracao opcoes, Func<string, bool> aoReceber, CancellationToken cancelar)
            {
                using (cancelar.Register(() => { Cancelada = true; Resto.TrySetCanceled(); }))
                {
                    aoReceber(Um + " " + Dois + " ");
                    await Resto.Task;
                    aoReceber(Fim + " ");
                }
            }
        }

        private sealed class VozPresa : ISinteseDeVoz
        {
            public readonly List<string> Pedidas = new List<string>();
            /// <summary>Esta frase nunca acaba de ser gerada.</summary>
            public string Trava;
            public int TaxaDeAmostragem => 1000;

            public async Task SintetizarAsync(string texto, Voz voz, Func<float[], int, Task> aoReceber, CancellationToken cancelar)
            {
                lock (Pedidas) Pedidas.Add(texto);
                await Task.Yield();
                if (texto == Trava) await Task.Delay(Timeout.Infinite, cancelar);
                var som = Enumerable.Repeat(0.5f, 300).ToArray();
                await aoReceber(som, som.Length);
            }

            public int Quantas { get { lock (Pedidas) return Pedidas.Count; } }
        }

        /// <summary>Nada chega a ser ouvido: as frases esperam na fila até alguém limpá-la.</summary>
        private sealed class SaidaPresa : ISaidaDeAudio
        {
            private readonly List<Action> _marcas = new List<Action>();
            public int Limpezas;

            public Task EscreverAsync(float[] amostras, int inicio, int quantidade, CancellationToken cancelar)
            {
                cancelar.ThrowIfCancellationRequested();
                return Task.CompletedTask;
            }

            public void Marcar(Action acao) { lock (_marcas) _marcas.Add(acao); }
            public int NaFila { get { lock (_marcas) return _marcas.Count; } }
            public async Task EsperarFimAsync(CancellationToken cancelar) { while (NaFila > 0) await Task.Delay(5, cancelar); }

            public void Limpar()
            {
                lock (_marcas) _marcas.Clear();
                Interlocked.Increment(ref Limpezas);
            }
        }

        private static Interprete Juiz() => new Interprete { Nome = "Fulano", Papel = Papel.Juiz, Instrucoes = "sistema", Voz = new Voz("x.npy", Idioma.Portugues), MaxFrases = 3 };

        private static async Task Ate(Func<bool> pronto)
        {
            for (var n = 0; !pronto(); n++)
            {
                Assert.Less(n, 1000, "Demorou demais.");
                await Task.Delay(5);
            }
        }

        private static string[] Copia(List<string> lista) { lock (lista) return lista.ToArray(); }

        [Test]
        public async Task Pular_MostraOQueEstavaNaFila_ESegueALlmAteOFim()
        {
            var (llm, voz, saida, ditas) = (new LlmPresa(), new VozPresa(), new SaidaPresa(), new List<string>());
            var c = new Conversa(llm, Juiz(), new Locutor(voz, saida));
            var resposta = c.ResponderAsync("oi", null, null, f => { lock (ditas) ditas.Add(f); }, CancellationToken.None);
            await Ate(() => saida.NaFila == 2);
            Assert.IsEmpty(Copia(ditas), "Nada foi ouvido ainda.");

            c.Pular();
            c.Pular();
            await Ate(() => Copia(ditas).Length == 2);
            CollectionAssert.AreEqual(new[] { Um, Dois }, Copia(ditas));
            Assert.Greater(saida.Limpezas, 0, "A voz continuou.");
            Assert.IsFalse(resposta.IsCompleted, "Não esperou a LLM.");

            llm.Resto.SetResult(true);
            var r = await resposta;
            Assert.IsFalse(llm.Cancelada);
            Assert.AreEqual($"{Um} {Dois} {Tres}", r.Texto);
            Assert.IsNull(r.ErroDeVoz);
            Assert.AreEqual(2, voz.Quantas, "A frase escrita depois não precisa de voz.");
            await Ate(() => Copia(ditas).Length == 3);
            CollectionAssert.AreEqual(new[] { Um, Dois, Tres }, Copia(ditas));
            Assert.AreEqual(r.Texto, c.Historico.Last().Texto);
        }

        [Test]
        public async Task Pular_ComAVozAindaGerando_NaoEsperaPorEla()
        {
            var (llm, voz, saida, ditas) = (new LlmPresa(), new VozPresa { Trava = Um }, new SaidaPresa(), new List<string>());
            var c = new Conversa(llm, Juiz(), new Locutor(voz, saida));
            var resposta = c.ResponderAsync("oi", null, null, f => { lock (ditas) ditas.Add(f); }, CancellationToken.None);
            await Ate(() => voz.Quantas == 1);
            c.Pular();
            llm.Resto.SetResult(true);
            var r = await resposta;
            await Ate(() => Copia(ditas).Length == 3);
            CollectionAssert.AreEqual(new[] { Um, Dois, Tres }, Copia(ditas));
            Assert.IsNull(r.ErroDeVoz, "Calar de propósito não é defeito da voz.");
            Assert.AreEqual(1, voz.Quantas);
        }

        [Test]
        public async Task Pular_NaoDeixaPassarOQueOFiltroBarra()
        {
            var (llm, ditas) = (new LlmPresa { Fim = "Que merda de pombo." }, new List<string>());
            var saida = new SaidaPresa();
            var c = new Conversa(llm, Juiz(), new Locutor(new VozPresa(), saida));
            var resposta = c.ResponderAsync("oi", null, null, f => { lock (ditas) ditas.Add(f); }, CancellationToken.None);
            await Ate(() => saida.NaFila == 2);
            c.Pular();
            llm.Resto.SetResult(true);
            Assert.AreEqual($"{Um} {Dois}", (await resposta).Texto);
        }

        [Test]
        public async Task Pular_ValeSoParaAFalaDeAgora_ESairAindaInterrompeTudo()
        {
            var saida = new SaidaPresa();
            var (llm, voz) = (new LlmPresa(), new VozPresa());
            var c = new Conversa(llm, Juiz(), new Locutor(voz, saida));
            c.Pular(); // ninguém está falando
            using (var sair = new CancellationTokenSource())
            {
                var resposta = c.ResponderAsync("oi", null, null, null, sair.Token);
                await Ate(() => saida.NaFila == 2);
                c.Pular();
                sair.Cancel();
                var saiu = false;
                try { await resposta; }
                catch (OperationCanceledException) { saiu = true; }
                Assert.IsTrue(saiu);
                Assert.IsTrue(llm.Cancelada);
                Assert.AreEqual($"{Um} {Dois}", c.Historico.Last().Texto, "O que já estava na tela conta como dito.");
            }
            c.Pular();
        }

        [Test]
        public async Task SemVoz_PularNaoMudaNada()
        {
            var llm = new LlmPresa();
            var c = new Conversa(llm, Juiz());
            var resposta = c.ResponderAsync("oi", null, null, null, CancellationToken.None);
            c.Pular();
            llm.Resto.SetResult(true);
            Assert.AreEqual($"{Um} {Dois} {Tres}", (await resposta).Texto);
        }
    }
}
