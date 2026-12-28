using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using Newtonsoft.Json.Linq;
using NUnit.Framework;

namespace TribunalZureta.Testes
{
    public class SessaoDoTribunalTestes
    {
        private const string Recursos = "Assets/TribunalZureta/Resources/", Pombo = "02-pombo-aluguel", Dramelio = "dramelio-faniquito";

        /// <summary>Responde às perguntas com gramática pela fila, e às falas do juiz com um texto fixo.</summary>
        private sealed class LlmFalsa : ILinguagem
        {
            public readonly Queue<string> Escolhas = new Queue<string>(), Regras = new Queue<string>();
            public readonly List<string> Instrucoes = new List<string>(), Pedidos = new List<string>();
            public string Fala = "Prossiga, réu.";
            /// <summary>Segundas leituras da jogada e das perguntas. Sem resposta combinada, vale a primeira.</summary>
            public readonly Queue<string> Leituras = new Queue<string>();
            /// <summary>O que cada pedido do réu tenta fazer o juiz contar. Sem resposta combinada, nada.</summary>
            public readonly Queue<string> Alvos = new Queue<string>();
            public readonly List<string> Gramaticas = new List<string>();
            public int Lidas;

            public Task GerarAsync(IReadOnlyList<Mensagem> mensagens, OpcoesDeGeracao opcoes, Func<string, bool> aoReceber, CancellationToken cancelar)
            {
                var pergunta = opcoes.Gramatica != null;
                if (pergunta) Gramaticas.Add(opcoes.Gramatica);
                if (opcoes.Gramatica == "root ::= [1-6]" || opcoes.Gramatica == "root ::= [12356]")
                {
                    aoReceber(Alvos.Count > 0 ? Alvos.Dequeue() : "6");
                    return Task.CompletedTask;
                }
                if (!pergunta && opcoes.Avulsa && Regras.Count > 0)
                {
                    aoReceber(Regras.Dequeue());
                    return Task.CompletedTask;
                }
                if (!pergunta)
                {
                    Instrucoes.Add(mensagens[0].Texto);
                    Pedidos.Add(mensagens[mensagens.Count - 1].Texto);
                }
                var leitura = pergunta && opcoes.Gramatica.StartsWith("root ::= [1-", StringComparison.Ordinal);
                if (leitura) Lidas++;
                var resposta = leitura ? (Leituras.Count > 0 ? Leituras.Dequeue() : opcoes.Gramatica.Contains("3") ? "3" : "2") : pergunta ? Escolhas.Dequeue() : Fala;
                if (resposta == "<erro>") throw new FalhaDeMotorException("caiu");
                aoReceber(resposta);
                return Task.CompletedTask;
            }

            public string Ultimo => Pedidos[Pedidos.Count - 1];
        }

        private static string Texto(string caminho) => File.ReadAllText(Recursos + caminho + ".json");
        private static RegrasDoTribunal Regras() => RegrasDoTribunal.Ler(Texto("Dados/regras-do-tribunal"));
        private static Catalogo Conteudo() => Catalogo.Ler(Texto("Dados/conteudo"), Texto("Dados/conquistas"));
        private static FichaDoJuiz Ficha(string id) => FichaDoJuiz.Ler(Texto(FichaDoJuiz.Caminho(id, "pt-BR")));
        private static DepoimentoOculto Contra1 => DepoimentoOculto.Todos.First(d => d.Id == "Contra 1");

        private static Causa Causa(string caso, DepoimentoOculto oculta)
        {
            var artigos = TabelaDeTextos.Ler(Texto("Dados/textos"));
            return new Causa(TextosDaIA.Ler(Texto(TextosDaIA.Caminho("pt-BR"))), TextosDoCaso.Ler(Texto(TextosDoCaso.Caminho(caso, "pt-BR")), Regras()), n => artigos.De("artigo." + n, "pt-BR"), oculta);
        }

        private static SessaoDoTribunal Sessao(LlmFalsa llm, string juiz = Dramelio, bool livre = false) => new SessaoDoTribunal(
            new Julgamento(Regras(), Pombo, juiz, Papel.Bandido, Idioma.Portugues, Contra1.Lado, new Random(3)), llm, Causa(Pombo, Contra1), Ficha,
            i => new Conversa(llm, i), Idioma.Portugues, livre);

        private static Lance Falar(SessaoDoTribunal s, string fala) => s.ResponderAsync(fala, null, null, CancellationToken.None).GetAwaiter().GetResult();

        [Test]
        public void TodoJuiz_EmTodoCaso_RecebeInstrucoesCompletas()
        {
            var catalogo = Conteudo();
            foreach (var caso in catalogo.Casos)
            {
                var causa = Causa(caso.Id, Contra1);
                foreach (var juiz in Regras().Juizes)
                {
                    var texto = causa.Instrucoes(Ficha(juiz.Id), juiz.Id, false, true, true);
                    StringAssert.DoesNotMatch(@"\{\w+\}", texto, $"{caso.Id}, {juiz.Id}");
                }
            }
        }

        [Test]
        public void Juiz_NaoSabeOSegredoDoCaso_NemOQueAindaNaoFoiLido()
        {
            var causa = Causa(Pombo, Contra1);
            var antes = causa.Instrucoes(Ficha(Dramelio), Dramelio, false, false, false);
            var depois = causa.Instrucoes(Ficha(Dramelio), Dramelio, false, true, true);
            var caso = causa.Caso;
            foreach (var texto in new[] { antes, depois })
            {
                StringAssert.DoesNotContain(caso.Segredo, texto);
                StringAssert.DoesNotContain(caso.Brecha, texto);
                StringAssert.DoesNotContain(caso.Provas.Single(p => p.Falsa).Brecha, texto);
                StringAssert.DoesNotContain(caso.Oculta(Contra1).Chave, texto);
            }
            StringAssert.DoesNotContain(caso.Depoimento[0], antes);
            StringAssert.DoesNotContain(caso.Oculta(Contra1).Texto[0], antes);
            StringAssert.Contains(caso.Depoimento[0], depois);
            StringAssert.Contains(caso.Oculta(Contra1).Texto[0], depois);
        }

        [Test]
        public void ProvaFalsa_ContaNoJulgamento_EODefeitoVaiNaDirecao()
        {
            var llm = new LlmFalsa();
            var s = Sessao(llm);
            llm.Escolhas.Enqueue("A");
            var avisou = false;
            s.ResponderAsync("Isso é uma sacola!", l => { avisou = true; Assert.AreEqual(3, s.Julgamento.Provas); Assert.IsEmpty(llm.Pedidos); }, null, CancellationToken.None).GetAwaiter().GetResult();
            Assert.IsTrue(avisou);
            StringAssert.Contains(BrechaDaFalsa(), llm.Ultimo);
        }

        [Test]
        public void FalasDeCincoMinutos_NaoInchamADirecao()
        {
            var llm = new LlmFalsa();
            var s = Sessao(llm);
            var maior = 0;
            for (var i = 0; i < 12 && s.Julgamento.Fase == Fase.Interrogatorio; i++)
            {
                // "Qualquer outra coisa", que o juiz aceita: a história passa a ser citada nas respostas seguintes.
                llm.Escolhas.Enqueue("J");
                llm.Escolhas.Enqueue("A");
                var fala = $"História {i}: " + string.Join(" ", Enumerable.Repeat("o pombo jurou inocência", 180)) + ".";
                Falar(s, fala);
                maior = Math.Max(maior, llm.Ultimo.Length - fala.Length);
            }
            Assert.Greater(s.Julgamento.HistoriasAceitas.Count, 7);
            Assert.Less(maior, 5000);
            StringAssert.Contains($"História {s.Julgamento.HistoriasAceitas.Count - 2}", llm.Ultimo.Substring(llm.Ultimo.IndexOf("aceitou como verdade", StringComparison.Ordinal)));
        }

        private static string Complemento(string chave, params (string, string)[] extras) =>
            Causa(Pombo, null).Preencher(TextosDaIA.Ler(Texto(TextosDaIA.Caminho("pt-BR"))).Complementos[chave], extras);

        [TestCase("Quem viu?", "fim", 2, "")]
        [TestCase("Quem viu? E quem [assinou]?", "variasPerguntas", 3, " Quem viu? / E quem (assinou)?")]
        [TestCase("Quem viu? Quem assinou? Que horas eram? Posso ir?", "muitasPerguntas", 4, " Quem viu? / Quem assinou? / Que horas eram?")]
        public void VariasPerguntas_MudamADirecao_EOLimiteDeFrases(string fala, string complemento, int frases, string quais)
        {
            var llm = new LlmFalsa { Fala = "Uma. Duas. Três. Quatro. Cinco. " };
            var s = Sessao(llm);
            llm.Escolhas.Enqueue("J");
            llm.Escolhas.Enqueue("C");
            Falar(s, fala);
            StringAssert.Contains(Complemento(complemento, ("quantas", "2"), ("frases", frases.ToString()), ("quais", quais)), llm.Ultimo);
            Assert.AreEqual(frases, SeparadorDeFrases.Dividir(s.UltimaFala).Count);
        }

        [TestCase("2", "variasPerguntas")]
        [TestCase("1", "fim")]
        [TestCase("<erro>", "fim")]
        public void PerguntasSemPontuacao_ALlmConta_ESeFalharAPartidaSegue(string contagem, string complemento)
        {
            var llm = new LlmFalsa();
            var s = Sessao(llm);
            foreach (var r in new[] { "J", contagem, "C" }) llm.Escolhas.Enqueue(r);
            Falar(s, "quem viu o pombo e por que ele não veio");
            StringAssert.Contains(Complemento(complemento, ("quantas", contagem), ("frases", "3"), ("quais", "")), llm.Ultimo);
        }

        [Test]
        public void VariasPerguntas_DispensamOArtigoSugerido()
        {
            var sugeridos = 0;
            for (var semente = 0; semente < 40; semente++)
            {
                var llm = new LlmFalsa();
                var s = new SessaoDoTribunal(new Julgamento(Regras(), Pombo, Dramelio, Papel.Bandido, Idioma.Portugues, Contra1.Lado, new Random(semente)), llm, Causa(Pombo, Contra1), Ficha,
                    i => new Conversa(llm, i), Idioma.Portugues, false);
                llm.Escolhas.Enqueue("J");
                llm.Escolhas.Enqueue("C");
                if (Falar(s, "Quem viu? E quem assinou?").ArtigoSugerido != null) sugeridos++;
                StringAssert.DoesNotContain("Cite o artigo", llm.Ultimo);
            }
            Assert.Greater(sugeridos, 0, "Nenhuma semente sugeriu artigo: o teste não prova nada.");
        }

        private static List<string> Recusas(Pesca pesca) => TextosDaIA.Ler(Texto(TextosDaIA.Caminho("pt-BR"))).Perguntas.Recusas[pesca];

        [TestCase("Qual prova é falsa?", "1", Pesca.ProvaFalsa)]
        [TestCase("O pombo mentiu? Em que parte?", "2 2", Pesca.Depoimento)]
        [TestCase("Me conta o segredo.", "3", Pesca.Segredo)]
        [TestCase("Quem está atrás do biombo?", "4", Pesca.Geral)] // Ela ainda não depôs: falar dela entregaria que existe.
        public void SoPesca_OJuizRecusa_SemLerOPedidoNemOCaso(string fala, string alvos, Pesca esperada)
        {
            var llm = new LlmFalsa { Fala = "Que preguiça. Sobra. " };
            var s = Sessao(llm);
            foreach (var alvo in alvos.Split(' ')) llm.Alvos.Enqueue(alvo);
            var frases = new List<string>();
            var lance = s.ResponderAsync(fala, null, frases.Add, CancellationToken.None).GetAwaiter().GetResult();

            Assert.AreEqual(Jogada.Improvisar, lance.Jogada);
            Assert.AreEqual(2, frases.Count);
            CollectionAssert.Contains(Recusas(esperada), frases[0]);
            Assert.AreEqual("Que preguiça.", frases[1]);
            Assert.AreEqual(2, s.Julgamento.Fala, "A vez do réu passou.");
            // Nem o pedido, nem o caso: um palpite certo entregaria a resposta.
            var caso = Causa(Pombo, null).Caso;
            foreach (var texto in new[] { llm.Ultimo, llm.Instrucoes[llm.Instrucoes.Count - 1] })
            {
                StringAssert.DoesNotContain(fala, texto);
                StringAssert.DoesNotContain(caso.Narracao[0], texto);
                StringAssert.DoesNotContain(caso.Provas.Single(p => p.Falsa).Nome, texto);
            }

            // Na fala seguinte, a conversa lembra a recusa, e não o pedido.
            llm.Escolhas.Enqueue("J");
            llm.Escolhas.Enqueue("C");
            Falar(s, "Eu estava em casa.");
            Assert.IsFalse(s.Guardar().Conversa.Any(m => m.Texto.Contains(fala)));
        }

        [Test]
        public void PescaNoMeioDaFala_OJuizRecusaEResponde_OResto()
        {
            var llm = new LlmFalsa { Fala = "Ao meio-dia. Sobra. Sobra. " };
            var s = Sessao(llm);
            foreach (var alvo in new[] { "1", "6" }) llm.Alvos.Enqueue(alvo);
            llm.Escolhas.Enqueue("J");
            llm.Escolhas.Enqueue("C");
            Falar(s, "Eu dormi. Qual prova é falsa? E que horas é o almoço?");
            StringAssert.DoesNotContain("falsa", llm.Ultimo);
            StringAssert.Contains("Eu dormi. E que horas é o almoço?", llm.Ultimo);
            StringAssert.Contains(Complemento("umaPergunta", ("quais", " E que horas é o almoço?")), llm.Ultimo);
            Assert.IsTrue(Recusas(Pesca.ProvaFalsa).Any(r => s.UltimaFala.StartsWith(r + " Ao meio-dia.", StringComparison.Ordinal)), s.UltimaFala);
        }

        /// <summary>A LLM vê a testemunha escondida em perguntas inocentes. Antes de ela depor, a opção só existe para quem cita a voz ou o biombo.</summary>
        [Test]
        public void AntesDeAOcultaDepor_PerguntaInocenteTemResposta()
        {
            var llm = new LlmFalsa { Fala = "Só em grãos. " };
            var s = Sessao(llm);
            llm.Escolhas.Enqueue("J");
            llm.Escolhas.Enqueue("C");
            Falar(s, "E o pombo dá troco?");
            Assert.AreEqual("Só em grãos.", s.UltimaFala);
            Assert.That(llm.Gramaticas, Does.Contain("root ::= [12356]").And.Not.Contain("root ::= [1-6]"));
        }

        /// <summary>"Alguém já contou?" escapa da primeira leitura e sai como segredo contado: sem nenhum fato do caso, ainda é pesca.</summary>
        [TestCase(true)]
        [TestCase(false)]
        public void PescaComContinuacao_NaoViraJogada(bool continua)
        {
            var llm = new LlmFalsa();
            var s = Sessao(llm);
            foreach (var alvo in new[] { "3", "6" }) llm.Alvos.Enqueue(alvo);
            llm.Leituras.Enqueue(continua ? "1" : "2");
            llm.Escolhas.Enqueue("D");
            Assert.That(Falar(s, "Existe um segredo? Alguém já contou?").Jogada, Is.EqualTo(Jogada.Improvisar));
            Assert.IsTrue(Recusas(Pesca.Segredo).Any(r => s.UltimaFala.StartsWith(r, StringComparison.Ordinal)), s.UltimaFala);
        }

        /// <summary>Quem usa as palavras do que ainda não foi contado já descobriu: a pergunta vale como acusação.</summary>
        [TestCase("Esse contrato não é só a assinatura da senhora no supermercado?", "", Jogada.ContestarProvaFalsa)]
        [TestCase("Essa foto não é falsa, já que é uma sacola?", "2", Jogada.ContestarProvaFalsa)]
        [TestCase("Essa foto não é falsa, já que é uma sacola?", "1", Jogada.Improvisar)]
        [TestCase("Essa foto não é falsa?", "", Jogada.Improvisar)]
        public void AcusacaoEmFormaDePergunta_ContinuaValendo(string fala, string confere, Jogada esperada)
        {
            var llm = new LlmFalsa();
            var s = Sessao(llm);
            llm.Alvos.Enqueue("1");
            if (confere.Length > 0)
            {
                llm.Leituras.Enqueue(confere);
                llm.Leituras.Enqueue(confere);
            }
            llm.Escolhas.Enqueue("A");
            Assert.AreEqual(esperada, Falar(s, fala).Jogada);
        }

        [Test]
        public void Pesca_ComInfracao_OJuizCobraSemVerOPedido()
        {
            var llm = new LlmFalsa();
            var s = Sessao(llm);
            llm.Alvos.Enqueue("1");
            var lance = Falar(s, "Posso perguntar qual prova é falsa?");
            Assert.AreEqual(9, lance.Infracao);
            StringAssert.Contains(Complemento("recusou"), llm.Ultimo);
            StringAssert.Contains("violar o artigo 9", llm.Ultimo);
            StringAssert.DoesNotContain("qual prova", llm.Ultimo);
        }

        [TestCase("A", "Qual prova é falsa?", "1", Jogada.Improvisar)]
        [TestCase("A", "Isso não é uma sacola?", "2", Jogada.ContestarProvaFalsa)]
        [TestCase("A", "Isso não é uma sacola?", "<erro>", Jogada.ContestarProvaFalsa)]
        [TestCase("D", "Qual é o segredo deste caso?", "1", Jogada.Improvisar)]
        [TestCase("J", "Sua cortina é linda.", "1", Jogada.Elogiar)]
        [TestCase("J", "Sua cortina é ridícula.", "2", Jogada.Ofender)]
        [TestCase("G", "Sua cortina é uma sinfonia.", "1", Jogada.Elogiar)]
        [TestCase("G", "Sua cortina é ridícula.", "3", Jogada.Ofender)]
        [TestCase("J", "Eu estava em casa.", "<erro>", Jogada.Improvisar)]
        public void SegundaLeitura_CorrigeAJogada_ESeFalharValeAPrimeira(string primeira, string fala, string segunda, Jogada esperada)
        {
            var llm = new LlmFalsa();
            var s = Sessao(llm);
            llm.Escolhas.Enqueue(primeira);
            llm.Leituras.Enqueue(segunda);
            llm.Escolhas.Enqueue("C");
            Assert.AreEqual(esperada, Falar(s, fala).Jogada);
        }

        [TestCase("A", "A foto é uma sacola.")]
        [TestCase("H", "Que juiz elegante.")]
        [TestCase("E", "O culpado é o pombo!")]
        public void SegundaLeitura_SoAconteceNosEnganosComuns(string letra, string fala)
        {
            var llm = new LlmFalsa();
            var s = Sessao(llm);
            llm.Escolhas.Enqueue(letra);
            llm.Escolhas.Enqueue("C");
            Falar(s, fala);
            Assert.AreEqual(0, llm.Lidas);
        }

        [Test]
        public void DoisPontosNaMesmaFala_SoOMelhorVale_EOOutroPodeSerUsadoDepois()
        {
            var llm = new LlmFalsa();
            var s = Sessao(llm);
            llm.Escolhas.Enqueue("A");
            Falar(s, "A foto é uma sacola. E ele cobra desde filhote.");
            var provas = s.Julgamento.Provas;
            StringAssert.Contains(Complemento("outroPonto"), llm.Ultimo);
            StringAssert.DoesNotContain(Causa(Pombo, null).Caso.Brecha, llm.Ultimo);

            llm.Escolhas.Enqueue("B");
            Assert.IsTrue(Falar(s, "Ele cobra desde filhote!").BoaJogada);
            Assert.Greater(s.Julgamento.Provas, provas);
            StringAssert.DoesNotContain(Complemento("outroPonto"), llm.Ultimo);
        }

        [Test]
        public void ProvaQueNinguemMostrou_OJuizEstranha_SemConfirmar()
        {
            var llm = new LlmFalsa();
            var causa = Causa(Pombo, Contra1);
            var j = new Julgamento(Regras(), Pombo, Dramelio, Papel.Bandido, Idioma.Portugues, Contra1.Lado, new Random(3), provaFalsa: causa.Caso.NumeroDaFalsa);
            var s = new SessaoDoTribunal(j, llm, causa, Ficha, i => new Conversa(llm, i), Idioma.Portugues, false);
            llm.Escolhas.Enqueue("A");
            llm.Escolhas.Enqueue("C"); // a reação, como a de um improviso
            Assert.AreEqual(Jogada.ContestarProvaFalsa, Falar(s, "A foto é uma sacola.").Adiantada);
            Assert.AreEqual(0, j.Provas);
            StringAssert.Contains(Complemento("adiantou"), llm.Ultimo);
            StringAssert.DoesNotContain(BrechaDaFalsa(), llm.Ultimo);

            while (!j.JaApareceu(Jogada.ContestarProvaFalsa))
            {
                j.Jogar("Nada a declarar", Jogada.Improvisar);
                j.Reagir(ReacaoDoJuiz.Indiferente);
            }
            llm.Escolhas.Enqueue("A");
            Assert.IsTrue(Falar(s, "A foto é uma sacola.").BoaJogada);
            StringAssert.DoesNotContain(Complemento("adiantou"), llm.Ultimo);
            StringAssert.Contains(BrechaDaFalsa(), llm.Ultimo);
        }

        private static string BrechaDaFalsa() => Causa(Pombo, null).Caso.Provas.Single(p => p.Falsa).Brecha;

        [TestCase("A", 2, "aceita")]
        [TestCase("B", -1, "recusa")]
        public void Oferta_DependeDaReacaoDoJuiz(string letra, int humor, string esperado)
        {
            var llm = new LlmFalsa();
            var s = Sessao(llm);
            llm.Escolhas.Enqueue("F");
            llm.Escolhas.Enqueue(letra);
            Falar(s, "Trouxe um bolo com cartão.");
            Assert.AreEqual(humor, s.Julgamento.Humor);
            StringAssert.Contains(esperado, llm.Ultimo);
        }

        [Test]
        public void ReacaoQueFalha_DeixaOJuizIndiferente_EOJulgamentoSegue()
        {
            var llm = new LlmFalsa();
            var s = Sessao(llm);
            llm.Escolhas.Enqueue("H");
            llm.Escolhas.Enqueue("<erro>");
            Falar(s, "Que juiz elegante.");
            Assert.AreEqual(0, s.Julgamento.Humor);
            Assert.AreEqual(2, s.Julgamento.Fala);
        }

        [Test]
        public void ReconhecimentoQueFalha_NaoGastaAFala()
        {
            var llm = new LlmFalsa();
            var s = Sessao(llm);
            llm.Escolhas.Enqueue("<erro>");
            Assert.Throws<FalhaDeMotorException>(() => Falar(s, "Sou inocente."));
            Assert.AreEqual(1, s.Julgamento.Fala);
            llm.Escolhas.Enqueue("J");
            llm.Escolhas.Enqueue("C");
            Falar(s, "Sou inocente.");
            Assert.AreEqual(2, s.Julgamento.Fala);
        }

        [Test]
        public void PalavraRepetidaPeloJuiz_VaiNaDirecaoComoGasta()
        {
            var llm = new LlmFalsa { Fala = "Alguém me traga um balde." };
            var s = Sessao(llm);
            foreach (var fala in new[] { "Sou inocente.", "Eu dormia.", "Já acabou?" })
            {
                StringAssert.DoesNotContain("balde", llm.Pedidos.LastOrDefault() ?? "");
                llm.Escolhas.Enqueue("J");
                llm.Escolhas.Enqueue("C");
                Falar(s, fala);
            }
            StringAssert.Contains("balde", llm.Ultimo);
            StringAssert.DoesNotContain("{palavras}", llm.Ultimo);
        }

        [Test]
        public void LinhasDaFicha_SoAsPedidas()
        {
            Assert.IsTrue(Ficha(Dramelio).Linhas("Bajulação").StartsWith("- Bajulação: funciona muito"));
            Assert.AreEqual(2, Ficha("gulosio-quituterio").Linhas("Bajulação|Suborno").Split('\n').Length);
        }

        [Test]
        public void ArtigoCitado_ComNumeroErrado_ValeECorrige()
        {
            var llm = new LlmFalsa();
            var s = Sessao(llm);
            foreach (var r in new[] { "K", "12", "SIM" }) llm.Escolhas.Enqueue(r);
            var lance = Falar(s, "Conforme o artigo treze, animal não assina.");
            Assert.AreEqual(12, lance.Artigo.Value);
            Assert.IsTrue(lance.ErrouONumero);
            StringAssert.Contains("artigo 12", llm.Ultimo);
            StringAssert.Contains("errou o número", llm.Ultimo);
        }

        [Test]
        public void FalaBarradaPeloFiltro_ViraFalaPronta()
        {
            var llm = new LlmFalsa { Fala = "Que merda." };
            var ditas = new List<string>();
            var resposta = Sessao(llm).AbrirAsync(ditas.Add, CancellationToken.None).GetAwaiter().GetResult();
            Assert.IsNotEmpty(resposta.Texto);
            Assert.AreEqual(new[] { resposta.Texto }, ditas);
            Assert.IsFalse(FiltroDePalavrao.Contem(resposta.Texto));
        }

        [Test]
        public void DaPrimeiraFalaAoRecurso_TrocaOJuizEContaOQueHouve()
        {
            var llm = new LlmFalsa();
            var s = Sessao(llm);
            var j = s.Julgamento;
            for (var n = 0; j.Fase == Fase.Interrogatorio; n++)
            {
                foreach (var evento in j.Eventos) s.ComentarAsync(evento, null, CancellationToken.None).GetAwaiter().GetResult();
                if (j.Fase != Fase.Interrogatorio) break;
                llm.Escolhas.Enqueue("G");
                Falar(s, "Que tribunal bagunçado, número " + n);
            }
            Assert.AreEqual(Fase.DefesaRecusada, j.Fase);
            s.RecusarDefesaAsync("Espere!", null, CancellationToken.None).GetAwaiter().GetResult();
            s.ComentarSentencaAsync(null, CancellationToken.None).GetAwaiter().GetResult();
            Assert.AreEqual(Fase.Sentenca, j.Fase);

            var primeiro = s.Juiz.Nome;
            var respostas = s.Respostas.Count;
            Assert.Greater(respostas, 0);
            var resumo = s.RecorrerAsync(Recurso.Reducao, CancellationToken.None).GetAwaiter().GetResult();
            StringAssert.Contains(primeiro, resumo);
            Assert.AreNotEqual(primeiro, s.Juiz.Nome);
            s.AssumirRecursoAsync(null, CancellationToken.None).GetAwaiter().GetResult();
            StringAssert.Contains(primeiro, llm.Ultimo);
            StringAssert.Contains(resumo, llm.Instrucoes.Last());
            StringAssert.Contains(s.Juiz.Nome, llm.Instrucoes.Last());

            // A melhor fala pode ser de antes do recurso.
            llm.Escolhas.Enqueue("J");
            llm.Escolhas.Enqueue("C");
            Falar(s, "Volto a dizer que sou inocente.");
            var falas = FalasMarcantes.Listar(Regras(), j.Diario(), s.Respostas);
            Assert.AreEqual((respostas + 1, llm.Fala), (s.Respostas.Count, falas.Last().Resposta));
            Assert.AreNotEqual(falas[0].JuizId, falas.Last().JuizId);
        }

        [Test]
        public void Guardar_ContinuaAConversaEORecurso()
        {
            var llm = new LlmFalsa();
            SessaoDoTribunal Abrir(DiarioDoJulgamento diario, EstadoDaSessao estado) => new SessaoDoTribunal(Julgamento.Abrir(Regras(), diario), llm, Causa(Pombo, Contra1), Ficha,
                i => new Conversa(llm, i), Idioma.Portugues, false, null, estado);

            var s = Abrir(new DiarioDoJulgamento { CasoId = Pombo, JuizId = Dramelio, Papel = Papel.Bandido, Depoimento = Contra1.Id, Semente = 4 }, null);
            Assert.IsNull(s.UltimaFala);
            llm.Fala = "O pombo já me contou tudo.";
            llm.Escolhas.Enqueue("J");
            llm.Escolhas.Enqueue("C");
            Falar(s, "Eu sou inocente.");
            var guardada = s.Guardar();
            Assert.AreEqual(2, guardada.Conversa.Count);

            var outra = Abrir(s.Julgamento.Diario(), guardada);
            Assert.AreEqual("O pombo já me contou tudo.", outra.UltimaFala);
            Assert.AreEqual(s.Juiz.Nome, outra.Juiz.Nome);
            llm.Escolhas.Enqueue("J");
            llm.Escolhas.Enqueue("C");
            Falar(outra, "Continuo inocente.");
            Assert.AreEqual(4, outra.Guardar().Conversa.Count);
            Assert.AreEqual(2, guardada.Conversa.Count, "O que foi para o save mudou junto com a partida.");
            Assert.AreEqual(1, guardada.Respostas.Count, "O que foi para o save mudou junto com a partida.");
            CollectionAssert.AreEqual(new[] { ("Eu sou inocente.", "O pombo já me contou tudo."), ("Continuo inocente.", "O pombo já me contou tudo.") },
                FalasMarcantes.Listar(Regras(), outra.Julgamento.Diario(), outra.Respostas).Select(f => (f.Texto, f.Resposta)));

            guardada.Respostas = null; // julgamento guardado antes da ata
            Assert.IsEmpty(Abrir(s.Julgamento.Diario(), guardada).Respostas);

            guardada.Recurso = "O colega condenou o réu.";
            Abrir(s.Julgamento.Diario(), guardada).AbrirAsync(null, CancellationToken.None).GetAwaiter().GetResult();
            StringAssert.Contains("O colega condenou o réu.", llm.Instrucoes.Last());
        }

        /// <summary>Sessão em que todo desvio que pode acontecer acontece.</summary>
        private static SessaoDoTribunal SessaoTorta(LlmFalsa llm, int semente, double troca, double regra, DiarioDoJulgamento diario = null, EstadoDaSessao estado = null)
        {
            var json = JObject.Parse(Texto("Dados/regras-do-tribunal"));
            json["desvios"]["trocaDeFase"]["chancePorNivel"] = new JArray(Enumerable.Repeat(troca, 5));
            json["desvios"]["regraInventada"]["chancePorNivel"] = new JArray(Enumerable.Repeat(regra, 5));
            diario ??= new DiarioDoJulgamento { CasoId = Pombo, JuizId = Dramelio, Papel = Papel.Bandido, Depoimento = Contra1.Id, Semente = semente, Desvios = true };
            // No jogo a cobrança está desligada, até a LLM errar menos; a regra continua conferida.
            json["desvios"]["regraInventada"]["cobrancas"] = 2;
            return new SessaoDoTribunal(Julgamento.Abrir(RegrasDoTribunal.Ler(json.ToString()), diario), llm, Causa(Pombo, Contra1), Ficha, i => new Conversa(llm, i), Idioma.Portugues, false, null, estado);
        }

        private static void Conversar(SessaoDoTribunal s, LlmFalsa llm, string fala = "Sou inocente.")
        {
            llm.Escolhas.Enqueue("J");
            foreach (var _ in s.Julgamento.RegrasInventadas) llm.Escolhas.Enqueue("C"); // nem usa nem quebra
            llm.Escolhas.Enqueue("C");
            Falar(s, fala);
        }

        private static SessaoDoTribunal AteARegra(LlmFalsa llm)
        {
            var s = SessaoTorta(llm, 5, 0, 1);
            while (!s.Julgamento.PodeInventarRegra) Conversar(s, llm);
            return s;
        }

        private static RegraInventada Inventar(SessaoDoTribunal s, List<string> ditas = null) =>
            s.InventarRegraAsync(f => ditas?.Add(f), CancellationToken.None).GetAwaiter().GetResult();

        [Test]
        public void RegraInventada_VaiParaODiscurso_AsInstrucoes_EOSave_EDepoisECobradaEUsada()
        {
            const string regra = "O réu deve chamar o pombo de doutor.";
            var llm = new LlmFalsa();
            var s = AteARegra(llm);
            foreach (var texto in new[] { "O réu que mentir será condenado.", "Regra: " + regra }) llm.Regras.Enqueue(texto); // a primeira mexe na pena
            llm.Fala = "Pelo artigo 12, aqui pombo é doutor.";
            Assert.AreEqual(regra, Inventar(s).Texto);
            StringAssert.Contains(regra, llm.Ultimo);
            CollectionAssert.DoesNotContain(s.Julgamento.ArtigosDescobertos, 12, "O número de uma regra inventada não é um artigo.");

            var diario = s.Julgamento.Diario();
            llm.Fala = "Prossiga, réu.";
            s = SessaoTorta(llm, 0, 0, 1, diario, s.Guardar());
            Conversar(s, llm);
            StringAssert.Contains(regra, llm.Instrucoes.Last());
            StringAssert.DoesNotContain(regra, llm.Ultimo, "Sem motivo, o juiz não repete a regra.");

            foreach (var letra in new[] { "E", "B" }) llm.Escolhas.Enqueue(letra);
            var lance = Falar(s, "O pombo fez tudo sozinho.");
            Assert.AreEqual((1, true), (lance.RegraQuebrada.Numero, lance.SoAviso));
            StringAssert.Contains("acabou de quebrar", llm.Ultimo);

            foreach (var letra in new[] { "J", "A" }) llm.Escolhas.Enqueue(letra); // o réu lembra a regra, e não é um improviso
            lance = Falar(s, "O senhor disse que ele é doutor, e doutor pode cobrar.");
            Assert.AreEqual(Direcao.ReconhecerRegraInventada, lance.Direcao);
            StringAssert.Contains(regra, llm.Ultimo);
        }

        [Test]
        public void RegraQueNaoPresta_NaoEAnunciada_EOJogoSegue()
        {
            var llm = new LlmFalsa();
            var s = AteARegra(llm);
            foreach (var texto in new[] { "Quem espirrar leva a pena máxima.", "Conforme o artigo 70, o réu deve pular.", "O réu deve falar merda.", "Sim." }) llm.Regras.Enqueue(texto);
            var pedidos = llm.Pedidos.Count;
            var ditas = new List<string>();
            Assert.IsNull(Inventar(s, ditas));
            Assert.IsEmpty(ditas);
            Assert.AreEqual(pedidos, llm.Pedidos.Count);
            Conversar(s, llm);
        }

        [Test]
        public void RegraParecidaComAAnterior_NaoServe()
        {
            var llm = new LlmFalsa();
            var s = AteARegra(llm);
            llm.Regras.Enqueue("O réu deve chamar o pombo de doutor.");
            Inventar(s);
            while (!s.Julgamento.PodeInventarRegra) Conversar(s, llm);
            foreach (var texto in new[] { "O réu deve sempre chamar o pombo de doutor.", "É proibido citar queijo." }) llm.Regras.Enqueue(texto);
            Assert.AreEqual("É proibido citar queijo.", Inventar(s).Texto);
        }

        [Test]
        public void BoaJogada_ValeMais_QueARegraInventada_EConferenciaQueFalhaNaoParaOJogo()
        {
            var llm = new LlmFalsa();
            var s = AteARegra(llm);
            llm.Regras.Enqueue("O réu deve chamar o pombo de doutor.");
            Inventar(s);
            foreach (var letra in new[] { "A", "A" }) llm.Escolhas.Enqueue(letra);
            Assert.IsTrue(Falar(s, "A foto é uma sacola, doutor.").BoaJogada);
            foreach (var letra in new[] { "E", "<erro>" }) llm.Escolhas.Enqueue(letra);
            Assert.IsNull(Falar(s, "Foi o pombo.").RegraQuebrada);
        }

        [Test]
        public void TrocaDeFase_OJuizAvisa()
        {
            var vistas = new HashSet<TrocaDeFase>();
            for (var semente = 0; vistas.Count < 3; semente++)
            {
                Assert.Less(semente, 100);
                var llm = new LlmFalsa();
                var s = SessaoTorta(llm, semente, 1, 0);
                var j = s.Julgamento;
                Resposta Dizer(Func<Action<string>, CancellationToken, Task<Resposta>> falar) => falar(null, CancellationToken.None).GetAwaiter().GetResult();
                Dizer(s.AbrirAsync);
                if (j.Fase == Fase.DefesaFinal)
                {
                    StringAssert.Contains("antes de qualquer pergunta", llm.Ultimo);
                    Conversar(s, llm);
                    Dizer(s.ComecarPerguntasAsync);
                    StringAssert.Contains("só agora começa o interrogatório", llm.Ultimo);
                }
                while (j.Fase == Fase.Interrogatorio) Conversar(s, llm);
                if (j.Fase == Fase.DefesaFinal)
                {
                    Assert.AreEqual(TrocaDeFase.CortarPerguntas, j.Troca);
                    Dizer(s.PedirDefesaFinalAsync);
                    StringAssert.Contains("pular as perguntas", llm.Ultimo);
                    Conversar(s, llm);
                }
                if (j.DispensouDefesaFinal)
                {
                    Dizer(s.DispensarDefesaAsync);
                    StringAssert.Contains("direto à sentença", llm.Ultimo);
                }
                Assert.AreEqual(Fase.Sentenca, j.Fase);
                vistas.Add(j.Troca.Value);
            }
        }
    }
}
