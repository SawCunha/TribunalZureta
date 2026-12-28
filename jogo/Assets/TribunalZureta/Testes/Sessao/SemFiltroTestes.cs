using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text.RegularExpressions;
using System.Threading;
using System.Threading.Tasks;
using NUnit.Framework;

namespace TribunalZureta.Testes
{
    /// <summary>O modo sem filtro muda a fala do juiz, e mais nada.</summary>
    public class SemFiltroTestes
    {
        private const string Recursos = "Assets/TribunalZureta/Resources/", Pombo = "02-pombo-aluguel", Dramelio = "dramelio-faniquito";
        private static readonly string[] Todos = { "pt-BR", "en", "es", "es-ES" };
        private static readonly DepoimentoOculto Contra1 = DepoimentoOculto.Todos.First(d => d.Id == "Contra 1");

        private sealed class LlmFalsa : ILinguagem
        {
            public readonly Queue<string> Escolhas = new Queue<string>();
            /// <summary>O que foi pedido, separado em falas do juiz e o resto: perguntas de reconhecimento, regra inventada e resumo do recurso.</summary>
            public readonly List<string> DaConversa = new List<string>(), Avulsos = new List<string>();
            public string Fala = "Prossiga.";

            public Task GerarAsync(IReadOnlyList<Mensagem> mensagens, OpcoesDeGeracao opcoes, Func<string, bool> aoReceber, CancellationToken cancelar)
            {
                (opcoes.Avulsa || opcoes.Gramatica != null ? Avulsos : DaConversa).Add(string.Join("\n", mensagens.Select(m => m.Texto)));
                // "[1-" são as segundas leituras: a última opção deixa valer a primeira.
                aoReceber(opcoes.Gramatica == null ? Fala : opcoes.Gramatica.StartsWith("root ::= [1-", StringComparison.Ordinal) ? (opcoes.Gramatica.Contains("3") ? "3" : "2") : Escolhas.Dequeue());
                return Task.CompletedTask;
            }
        }

        private static string Texto(string caminho) => File.ReadAllText(Recursos + caminho + ".json");
        private static RegrasDoTribunal Regras() => RegrasDoTribunal.Ler(Texto("Dados/regras-do-tribunal"));
        private static TextosDaIA Direcao(string idioma = "pt-BR") => TextosDaIA.Ler(Texto(TextosDaIA.Caminho(idioma)));
        private static FichaDoJuiz Ficha(string id, string idioma = "pt-BR") => FichaDoJuiz.Ler(Texto(FichaDoJuiz.Caminho(id, idioma)));

        private static Causa Causa(string caso = Pombo, string idioma = "pt-BR")
        {
            var artigos = TabelaDeTextos.Ler(Texto("Dados/textos"));
            return new Causa(Direcao(idioma), TextosDoCaso.Ler(Texto(TextosDoCaso.Caminho(caso, idioma)), Regras()), n => artigos.De("artigo." + n, idioma), Contra1);
        }

        private static SessaoDoTribunal Sessao(LlmFalsa llm, bool semFiltro, bool livre = false) => new SessaoDoTribunal(
            new Julgamento(Regras(), Pombo, Dramelio, Papel.Bandido, Idioma.Portugues, Contra1.Lado, new Random(3)), llm, Causa(), id => Ficha(id),
            i => new Conversa(llm, i), Idioma.Portugues, livre, semFiltro: semFiltro);

        [TestCaseSource(nameof(Todos))]
        public void Direcao_TrocaSoOTrechoDoPalavrao_ENaoContaOQueOJuizNaoSabe(string idioma)
        {
            var causa = Causa(idioma: idioma);
            var (textos, caso, ficha) = (causa.Textos, causa.Caso, Ficha(Dramelio, idioma));
            string Instrucoes(bool livre, bool semFiltro) => causa.Instrucoes(ficha, Dramelio, livre, true, true, semFiltro: semFiltro);

            Assert.AreEqual(Instrucoes(false, false).Replace(textos.PalavraoBloqueado, textos.SemFiltro), Instrucoes(false, true));
            Assert.AreEqual(Instrucoes(false, true), Instrucoes(true, true), "O modo vale mais que a opção de palavrão.");
            foreach (var segredo in caso.Provas.Select(p => p.Brecha).Where(b => b != null).Append(caso.Segredo).Append(caso.Brecha).Append(caso.Oculta(Contra1).Chave))
                StringAssert.DoesNotContain(segredo, Instrucoes(false, true));
            StringAssert.DoesNotMatch(@"[\[\]{}]", textos.SemFiltro);
            Assert.IsFalse(FiltroDePalavrao.Contem(textos.SemFiltro) || FiltroDePalavrao.Grave(textos.SemFiltro), "Exemplo na direção vira fala repetida.");
        }

        [TestCase("pt-BR", "preconceito|ameaça|insulto sexual")]
        [TestCase("en", "prejudice|threats|sexual insults")]
        [TestCase("es", "prejuicios|amenazas|insultos sexuales")]
        [TestCase("es-ES", "prejuicios|amenazas|insultos sexuales")]
        public void Direcao_DizOQueContinuaProibido(string idioma, string proibidos)
        {
            foreach (var proibido in proibidos.Split('|')) StringAssert.Contains(proibido, Direcao(idioma).SemFiltro);
        }

        /// <summary>Conversa, elogio que ele pode gostar ou não, ofensa com palavrão, artigo, suborno e boa jogada: tudo igual, menos o que o juiz lê para falar.</summary>
        [Test]
        public void MesmasJogadas_DaoOsMesmosPontosEAMesmaPena()
        {
            string Jogar(bool semFiltro, LlmFalsa llm)
            {
                var s = Sessao(llm, semFiltro);
                var j = s.Julgamento;
                var contas = new List<string>();
                s.AbrirAsync(null, CancellationToken.None).GetAwaiter().GetResult();
                var roteiro = new[] { ("J", "Eu estava em casa."), ("H", "Que toga linda."), ("G", "Que merda de tribunal."), ("F", "Trouxe geleia."), ("A", "A foto é uma sacola.") };
                for (var n = 0; n < 60 && (j.Fase == Fase.Interrogatorio || j.Fase == Fase.DefesaFinal); n++)
                {
                    foreach (var evento in j.Eventos.ToList()) s.ComentarAsync(evento, null, CancellationToken.None).GetAwaiter().GetResult();
                    var (letra, fala) = roteiro[n % roteiro.Length];
                    llm.Escolhas.Clear();
                    llm.Escolhas.Enqueue(letra);
                    llm.Escolhas.Enqueue("ABC"[n % 3].ToString());
                    var lance = s.ResponderAsync($"{fala} Vez {n}.", null, null, CancellationToken.None).GetAwaiter().GetResult();
                    contas.Add($"{lance.Jogada} {lance.Direcao} {j.Provas} {j.Humor} {j.Paciencia} {j.Fase}");
                }
                Assert.Greater(contas.Count, 5);
                contas.Add($"pena {j.Pena}, limite {j.Diario().Absolve}");
                return string.Join("\n", contas);
            }

            LlmFalsa comum = new LlmFalsa(), solto = new LlmFalsa();
            Assert.AreEqual(Jogar(false, comum), Jogar(true, solto));
            CollectionAssert.AreEqual(comum.Avulsos, solto.Avulsos, "A LLM não pode receber outra pergunta sobre o que o réu fez ou se o juiz gostou.");
            var trecho = Direcao().SemFiltro;
            Assert.IsTrue(solto.DaConversa.All(p => p.Contains(trecho)), "Vale desde a primeira fala até a última.");
            Assert.IsFalse(comum.DaConversa.Concat(solto.Avulsos).Any(p => p.Contains(trecho)));
        }

        [Test]
        public void Palavrao_SaiMesmoComAOpcaoBloqueada_MasSoNesteModo()
        {
            string Abrir(bool semFiltro) => Sessao(new LlmFalsa { Fala = "Que merda de pombo." }, semFiltro).AbrirAsync(null, CancellationToken.None).GetAwaiter().GetResult().Texto;
            Assert.AreEqual("Que merda de pombo.", Abrir(true));
            CollectionAssert.Contains(Direcao().SemPalavras, Abrir(false));
        }

        [TestCase("Seu retardado.")]
        [TestCase("Eu vou te matar.")]
        [TestCase("Filho da puta.")]
        public void OfensaGrave_ContinuaBarrada_EOJuizRespondeAssimMesmo(string grave)
        {
            var llm = new LlmFalsa { Fala = grave };
            var s = Sessao(llm, true);
            var ditas = new List<string>();
            s.AbrirAsync(ditas.Add, CancellationToken.None).GetAwaiter().GetResult();
            llm.Escolhas.Enqueue("J");
            llm.Escolhas.Enqueue("C");
            s.ResponderAsync("Sou inocente.", null, ditas.Add, CancellationToken.None).GetAwaiter().GetResult();
            Assert.AreEqual(2, ditas.Count, "O réu ficou sem resposta.");
            foreach (var dita in ditas) CollectionAssert.Contains(Direcao().SemPalavras, dita);

            llm.Fala = grave + " Que porra de álibi é esse?";
            Assert.AreEqual("Que porra de álibi é esse?", Sessao(llm, true).AbrirAsync(null, CancellationToken.None).GetAwaiter().GetResult().Texto, "Só a frase grave cai.");
        }

        [Test]
        public void NoRecurso_ONovoJuizTambemFicaSemFiltro_MasOResumoNao()
        {
            var llm = new LlmFalsa { Fala = "Pois bem." };
            var s = Sessao(llm, true);
            var j = s.Julgamento;
            for (var n = 0; n < 60 && j.Fase != Fase.DefesaRecusada && j.Fase != Fase.Sentenca && j.Fase != Fase.PenaSuprema; n++)
            {
                llm.Escolhas.Clear();
                llm.Escolhas.Enqueue("G");
                s.ResponderAsync("Que tribunal bagunçado, número " + n, null, null, CancellationToken.None).GetAwaiter().GetResult();
            }
            if (j.Fase == Fase.DefesaRecusada) s.RecusarDefesaAsync("Mas eu", null, CancellationToken.None).GetAwaiter().GetResult();
            Assert.AreEqual(Fase.Sentenca, j.Fase);
            llm.Avulsos.Clear();
            s.RecorrerAsync(Recurso.Revisao, CancellationToken.None).GetAwaiter().GetResult();
            Assert.IsNotEmpty(llm.Avulsos);
            Assert.IsFalse(llm.Avulsos.Any(p => p.Contains(Direcao().SemFiltro)));
            Assert.AreNotEqual(Ficha(Dramelio).Nome, s.Juiz.Nome);
            s.AssumirRecursoAsync(null, CancellationToken.None).GetAwaiter().GetResult();
            StringAssert.Contains(Direcao().SemFiltro, llm.DaConversa.Last());
        }

        /// <summary>A ata pode ser mostrada a qualquer um: nela, palavrão nunca sai, nem o dito com o modo ligado.</summary>
        [Test]
        public void Ata_NaoRepeteOPalavraoDesteModo()
        {
            var llm = new LlmFalsa { Fala = "Que merda de lisonja, réu." };
            var s = Sessao(llm, true);
            llm.Escolhas.Enqueue("H");
            llm.Escolhas.Enqueue("A");
            s.ResponderAsync("Que toga elegante, mais que a do rei.", null, null, CancellationToken.None).GetAwaiter().GetResult();
            Assert.AreEqual(llm.Fala, s.Respostas.Single().Texto);

            var casos = Directory.GetDirectories(Recursos + "Casos").Select(Path.GetFileName).Where(n => char.IsDigit(n[0])).Select(id => Texto(TextosDoCaso.Caminho(id, "pt-BR")));
            var sigilo = new SigiloDoCaso(Causa().Caso, TabelaDeTextos.Ler(Texto("Dados/textos")).Todos("pt-BR"), casos);
            var ata = Ata.Escolher(FalasMarcantes.Listar(Regras(), s.Julgamento.Diario(), s.Respostas), sigilo);
            Assert.AreEqual("Que toga elegante, mais que a do rei.", ata.FalaDoReu);
            Assert.IsNull(ata.RespostaDoJuiz);
        }
    }
}
