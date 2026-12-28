using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.TestTools;
using UnityEngine.UIElements;

namespace TribunalZureta.Testes
{
    // Pular a fala do juiz, a lembrança dele e a conversa inteira depois do recurso. Fica à parte só pelo tamanho, como ConfortoTestes.cs.
    public partial class JulgamentoEmCenaTestes
    {
        /// <summary>Com <see cref="Presa"/>, só a primeira frase chega a ser ouvida, e a fala não acaba até alguém calar a voz.</summary>
        private sealed class VozPresa : ISinteseDeVoz, ISaidaDeAudio
        {
            private readonly List<Action> _espera = new List<Action>();
            public volatile bool Presa;
            private bool _tocouUma;
            public int Limpezas;
            public int TaxaDeAmostragem => 1000;

            public async Task SintetizarAsync(string texto, Voz voz, Func<float[], int, Task> aoReceber, CancellationToken cancelar)
            {
                await Task.Yield();
                var som = Enumerable.Repeat(0.5f, 300).ToArray();
                await aoReceber(som, som.Length);
            }

            public Task EscreverAsync(float[] amostras, int inicio, int quantidade, CancellationToken cancelar) => Task.CompletedTask;

            public void Marcar(Action acao)
            {
                lock (_espera)
                    if (Presa && _tocouUma)
                    {
                        _espera.Add(acao);
                        return;
                    }
                    else _tocouUma = Presa;
                acao();
            }

            public int NaFila { get { lock (_espera) return _espera.Count; } }
            public async Task EsperarFimAsync(CancellationToken cancelar) { while (Presa && NaFila > 0) await Task.Delay(5, cancelar); }

            public void Limpar()
            {
                lock (_espera) _espera.Clear();
                Limpezas++;
            }
        }

        // O estilo escrito vale na hora; o calculado, só no quadro seguinte.
        private bool DaParaPular => Peca("pular").style.display == DisplayStyle.Flex;

        private void Clicar(VisualElement alvo)
        {
            var lugar = alvo.worldBound.center;
            using (var desce = PointerDownEvent.GetPooled(new Event { type = EventType.MouseDown, button = 0, mousePosition = lugar })) _cena.Tela.panel.visualTree.SendEvent(desce);
            using (var sobe = PointerUpEvent.GetPooled(new Event { type = EventType.MouseUp, button = 0, mousePosition = lugar })) _cena.Tela.panel.visualTree.SendEvent(sobe);
        }

        /// <summary>O juiz pode falar mais de uma vez antes de devolver a palavra.</summary>
        private IEnumerator PularAteAVez(bool comMouse = false)
        {
            for (var limite = Time.realtimeSinceStartup + 8f; !MinhaVez;)
            {
                Assert.Less(Time.realtimeSinceStartup, limite, "Pular não passou a fala.");
                if (DaParaPular && comMouse) Clicar(Peca("pular"));
                else if (DaParaPular) yield return Confirmar(Peca("pular"));
                yield return null;
            }
        }

        /// <summary>Uma fala que ficaria uns 20 segundos na tela.</summary>
        private IEnumerator OuvirOJuizDevagar(string fala = "Sou inocente.")
        {
            yield return Ate(() => MinhaVez, "chegar a vez do réu");
            JulgamentoEmCena.Leitura = 10f;
            yield return Falar(fala);
            yield return Ate(() => DaParaPular && Texto("legenda-quem") == Texto("painel-nome"), "o juiz falar");
        }

        [UnityTest, Timeout(60000)]
        public IEnumerator PularJuiz_Lendo_UmToquePassa_EUmAMaisNaoViraResposta([Values] bool comMouse)
        {
            yield return Abrir();
            yield return OuvirOJuizDevagar();
            yield return null;
            Assert.AreSame(Peca("pular"), Foco, "Sem mouse, não daria para pular.");
            yield return PularAteAVez(comMouse);
            Assert.IsFalse(DaParaPular, "Na vez do réu, não há o que pular.");
            Assert.AreSame(Peca("acao-escrever"), Foco);

            yield return Confirmar(Peca("acao-escrever"));
            Assert.IsFalse(Visivel("escrever"), "O toque a mais abriu a resposta.");
            yield return new WaitForSecondsRealtime(0.6f);
            yield return Confirmar(Peca("acao-escrever"));
            Assert.IsTrue(Visivel("escrever"));
        }

        [UnityTest, Timeout(60000)]
        public IEnumerator PularJuiz_ComVoz_OPrimeiroToqueCalaEMostraTudo_OSegundoPassa()
        {
            const string Um = "O pombo assinou o contrato.", Dois = "Eu vi a pena dele na mesa.";
            var voz = new VozPresa();
            _motor.Locutor = new Locutor(voz, voz);
            _motor.TemVoz = true;
            _motor.Frase = Um + " " + Dois;
            yield return Abrir();
            yield return Ate(() => MinhaVez, "chegar a vez do réu");
            voz.Presa = true;
            yield return OuvirOJuizDevagar();
            yield return Ate(() => voz.NaFila == 1, "a segunda frase esperar a voz");
            Assert.AreEqual(Um, Texto("legenda-texto"));

            yield return Confirmar(Peca("pular"));
            yield return Ate(() => Texto("legenda-texto") == Um + " " + Dois, "o texto inteiro aparecer", 2f);
            Assert.Greater(voz.Limpezas, 0, "A voz continuou.");
            yield return new WaitForSecondsRealtime(0.5f);
            Assert.IsFalse(MinhaVez, "O primeiro toque já passou a fala.");
            Assert.IsTrue(DaParaPular);

            voz.Presa = false; // o que vier depois fala normalmente
            yield return PularAteAVez();
            yield return Apertar(Key.H);
            StringAssert.Contains($"Sou inocente.\n\n<b>{Texto("painel-nome")}</b>\n{Um} {Dois}", Texto("papel-texto"));
        }

        [UnityTest, Timeout(60000)]
        public IEnumerator PularJuiz_EnquantoElePensa_NaoTemBotao_ENaPausaNaoVale()
        {
            yield return Abrir();
            yield return Ate(() => MinhaVez, "chegar a vez do réu");
            JulgamentoEmCena.Leitura = 10f;
            _motor.Escrevendo = new TaskCompletionSource<bool>();
            yield return Falar("Sou inocente.");
            yield return new WaitForSecondsRealtime(0.3f);
            Assert.IsFalse(DaParaPular, "Não há o que pular ainda.");
            _motor.Escrevendo.SetResult(true);
            _motor.Escrevendo = null;
            yield return Ate(() => DaParaPular, "o juiz falar");

            yield return Cancelar();
            Assert.IsTrue(PlacaAberta);
            yield return Confirmar(Peca("pular"));
            yield return Cancelar();
            yield return new WaitForSecondsRealtime(0.3f);
            Assert.IsFalse(MinhaVez, "Pular valeu atrás da pausa.");
            Assert.IsTrue(DaParaPular);
            yield return PularAteAVez();
        }

        [UnityTest, Timeout(60000)]
        public IEnumerator PularJuiz_ComOLivroAberto_NaoTomaASelecao_EFecharNaoADeixaPerdida()
        {
            yield return Abrir();
            yield return Ate(() => MinhaVez, "chegar a vez do réu");
            JulgamentoEmCena.Leitura = 0.2f;
            _motor.Escrevendo = new TaskCompletionSource<bool>();
            yield return Falar("Sou inocente.");
            yield return Apertar(Key.R);
            Assert.IsTrue(_cena.LivroAberto);
            var noLivro = Foco;
            _motor.Escrevendo.SetResult(true);
            _motor.Escrevendo = null;
            yield return Ate(() => DaParaPular, "o juiz falar");
            Assert.AreSame(noLivro, Foco);
            yield return Ate(() => MinhaVez, "a vez voltar");
            Assert.AreSame(noLivro, Foco);
            yield return Apertar(Key.R);
            yield return null;
            Assert.AreEqual(DisplayStyle.Flex, ((VisualElement)Foco).resolvedStyle.display);
        }

        [UnityTest, Timeout(60000)]
        public IEnumerator PularJuiz_ComLegendaEmPaginas_ViraAPaginaAntesDePassar()
        {
            Opcoes.Legenda = TamanhoDaLegenda.Enorme;
            _motor.Frase = "Este tribunal já ouviu falar de pombos, de tios, de bicicletas e de contratos assinados com a pena, mas nunca, em toda a sua longa e respeitável história, de tudo isso na mesma tarde de terça-feira, com chuva e sem lanche.";
            yield return Abrir();
            yield return OuvirOJuizDevagar();
            var primeira = Texto("legenda-texto");
            StringAssert.StartsWith(primeira, _motor.Frase);
            Assert.Less(primeira.Length, _motor.Frase.Length);
            yield return Confirmar(Peca("pular"));
            yield return null;
            Assert.IsFalse(MinhaVez, "Passou sem mostrar o resto.");
            StringAssert.EndsWith(Texto("legenda-texto"), _motor.Frase);
            Assert.AreNotEqual(primeira, Texto("legenda-texto"));
            yield return PularAteAVez();
        }

        [UnityTest, Timeout(60000)]
        public IEnumerator JuizQueJaJulgouOReu_LembraDoUltimoCaso_NaAbertura()
        {
            var outro = ServicoPerfil.LerCatalogo().Casos[1];
            ServicoPerfil.Atual.RegistrarJulgamento(new ResultadoJulgamento { CasoId = outro.Id, OponenteId = _caso.Juiz, Papel = Papel.Bandido, Veredito = Veredito.Condenado, Pena = Pena.Minima });
            yield return Abrir();
            yield return Ate(() => MinhaVez, "chegar a vez do réu");
            var abertura = _motor.Pedidos.Single(p => p.Contains("Você já julgou este réu uma vez."));
            StringAssert.Contains(Textos.De($"caso.{outro.Id}.nome", "pt-BR"), abertura);
            StringAssert.Contains(TextosDoCaso.Ler(Resources.Load<TextAsset>(TextosDoCaso.Caminho(outro.Id, "pt-BR")).text, Regras).PenaMinima, abertura);
        }

        [UnityTest, Timeout(120000)]
        public IEnumerator Conversa_DepoisDoRecurso_GuardaOQueOPrimeiroJuizOuviu_TambemAoContinuar()
        {
            _motor.Jogada = "G";
            yield return Abrir();
            yield return FalarAteAPlaca(n => "Que tribunal bagunçado, número " + n);
            var primeiro = Texto("painel-nome");
            yield return Confirmar(Peca("escolha-1"));
            yield return Ate(() => MinhaVez, "o novo juiz assumir");
            var novo = Texto("painel-nome");
            yield return SairEVoltar();
            yield return Confirmar(Peca("escolha-0"));
            yield return Ate(() => MinhaVez, "voltar ao recurso");
            yield return Apertar(Key.H);
            var texto = Texto("papel-texto");
            StringAssert.Contains("Que tribunal bagunçado, número 0", texto);
            StringAssert.Contains($"<b>{primeiro}</b>", texto);
            Assert.Greater(texto.IndexOf($"<b>{novo}</b>", StringComparison.Ordinal), texto.IndexOf("Que tribunal bagunçado, número 0", StringComparison.Ordinal));
            StringAssert.DoesNotContain("DIREÇÃO", texto);
        }
    }
}
