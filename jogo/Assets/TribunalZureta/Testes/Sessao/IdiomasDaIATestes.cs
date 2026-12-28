using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text.RegularExpressions;
using System.Threading;
using System.Threading.Tasks;
using Newtonsoft.Json.Linq;
using NUnit.Framework;

namespace TribunalZureta.Testes
{
    /// <summary>A IA julga em todos os idiomas do jogo, e não só em português.</summary>
    public class IdiomasDaIATestes
    {
        private const string Recursos = "Assets/TribunalZureta/Resources/", Pombo = "02-pombo-aluguel", Bravurdio = "bravurdio-marchante";
        private static readonly string[] Todos = Textos.Idiomas, Traducoes = Textos.Idiomas.Where(i => i != "pt-BR").ToArray();

        private sealed class LlmFalsa : ILinguagem
        {
            public readonly Queue<string> Escolhas = new Queue<string>();
            public string Pedido;

            public Task GerarAsync(IReadOnlyList<Mensagem> mensagens, OpcoesDeGeracao opcoes, Func<string, bool> aoReceber, CancellationToken cancelar)
            {
                if (opcoes.Gramatica == null) Pedido = mensagens[mensagens.Count - 1].Texto;
                // As segundas leituras respondem com número; "0" deixa valer a primeira.
                aoReceber(opcoes.Gramatica == null ? "Hm." : opcoes.Gramatica.StartsWith("root ::= [1-", StringComparison.Ordinal) ? "0" : Escolhas.Dequeue());
                return Task.CompletedTask;
            }
        }

        private static string Texto(string caminho) => File.ReadAllText(Recursos + caminho + ".json");
        private static RegrasDoTribunal Regras() => RegrasDoTribunal.Ler(Texto("Dados/regras-do-tribunal"));
        private static TextosDaIA Direcao(string idioma) => TextosDaIA.Ler(Texto(TextosDaIA.Caminho(idioma)));
        private static FichaDoJuiz Ficha(string id, string idioma) => FichaDoJuiz.Ler(Texto(FichaDoJuiz.Caminho(id, idioma)));

        private static Causa Causa(string caso, string idioma)
        {
            var artigos = TabelaDeTextos.Ler(Texto("Dados/textos"));
            return new Causa(Direcao(idioma), TextosDoCaso.Ler(Texto(TextosDoCaso.Caminho(caso, idioma)), Regras()), n => artigos.De("artigo." + n, idioma), DepoimentoOculto.Todos[0]);
        }

        /// <summary>Cada texto do arquivo e os {nomes} que ele usa.</summary>
        private static Dictionary<string, string> Lacunas(string idioma) =>
            JObject.Parse(Texto(TextosDaIA.Caminho(idioma))).Descendants().OfType<JValue>().Where(v => !v.Path.StartsWith("semPalavras", StringComparison.Ordinal))
                .ToDictionary(v => v.Path, v => string.Join(" ", Regex.Matches((string)v, @"\{\w+\}").Cast<Match>().Select(m => m.Value).Distinct().OrderBy(n => n)));

        [TestCaseSource(nameof(Traducoes))]
        public void Direcao_TemOsMesmosTextosELacunasDoPortugues(string idioma) => CollectionAssert.AreEquivalent(Lacunas("pt-BR"), Lacunas(idioma));

        [TestCase("pt-BR")]
        [TestCase("en")]
        public void Direcao_NaoTemTextoEmEspanhol(string idioma) => StringAssert.DoesNotContain("¿", Texto(TextosDaIA.Caminho(idioma)));

        [TestCaseSource(nameof(Todos))]
        public void TodoJuiz_TemFicha_ERecebeInstrucoesCompletasEmTodoCaso(string idioma)
        {
            var catalogo = Catalogo.Ler(Texto("Dados/conteudo"), Texto("Dados/conquistas"));
            var juizes = catalogo.Personagens.Where(p => p.Papel == Papel.Juiz).Select(p => p.Id).ToList();
            Assert.AreEqual(20, juizes.Count);
            var fichas = juizes.ToDictionary(id => id, id => Ficha(id, idioma));
            foreach (var id in juizes)
            {
                Assert.AreEqual(Ficha(id, "pt-BR").Nome, fichas[id].Nome);
                foreach (var bordao in new[] { fichas[id].Abertura, fichas[id].Sentenca }) Assert.IsTrue(FiltroDePalavrao.PodeSerDita(bordao, false), bordao);
            }
            foreach (var caso in catalogo.Casos)
            {
                var causa = Causa(caso.Id, idioma);
                foreach (var id in juizes) StringAssert.DoesNotMatch(@"\{\w+\}", causa.Instrucoes(fichas[id], id, false, true, true), $"{caso.Id}, {id}");
            }
        }

        // O modelo de inglês e espanhol copia as falas de exemplo e os bordões.
        [TestCase("en", "Chest out")]
        [TestCase("es", "Pecho afuera")]
        [TestCase("es-ES", "Barbilla arriba")]
        public void FichaTraduzida_NaoLevaFalaProntaParaAIa(string idioma, string exemplo)
        {
            StringAssert.DoesNotContain(exemplo, Ficha(Bravurdio, idioma).Ficha);
            foreach (var juiz in Regras().Juizes)
            {
                var ficha = Ficha(juiz.Id, idioma);
                StringAssert.DoesNotContain(ficha.Abertura, ficha.Ficha);
                StringAssert.DoesNotContain(ficha.Sentenca, ficha.Ficha);
            }
        }

        [Test]
        public void Juizas_SaoJuezasEmEspanhol()
        {
            foreach (var juiz in Regras().Juizes)
                foreach (var idioma in new[] { "es", "es-ES" })
                    Assert.AreEqual(Ficha(juiz.Id, "pt-BR").Cargo == "juíza" ? "jueza" : "juez", Ficha(juiz.Id, idioma).Cargo, juiz.Id);
        }

        [TestCaseSource(nameof(Todos))]
        public void FalasDeReserva_PassamNoFiltro_EONarradorNaoInventaConfissao(string idioma)
        {
            var textos = Direcao(idioma);
            foreach (var fala in textos.SemPalavras.Concat(textos.Perguntas.Recusas.Values.SelectMany(r => r))) Assert.IsTrue(FiltroDePalavrao.PodeSerDita(fala, false), fala);
            Assert.AreNotEqual(textos.Artigo.Sim, textos.Artigo.Nao);
            var confissao = idioma == "en" ? "The defendant confessed." : idioma == "pt-BR" ? "O réu confessou." : "La parte acusada confesó.";
            Assert.IsTrue(Regex.IsMatch(confissao, textos.Resumo.Proibido, RegexOptions.IgnoreCase));
            Assert.IsFalse(Regex.IsMatch(textos.Resumo.Reserva, textos.Resumo.Proibido, RegexOptions.IgnoreCase));
        }

        [TestCase("en", "Under article thirteen, a bird can't sign.", "[DIRECTION: ")]
        [TestCase("es", "Según el artículo trece, un ave no firma.", "[DIRECCIÓN: ")]
        [TestCase("es-ES", "Según el artículo trece, un ave no firma.", "[DIRECCIÓN: ")]
        public void ArtigoCitado_ValeNoIdiomaDaPartida(string idioma, string fala, string direcao)
        {
            var llm = new LlmFalsa();
            var causa = Causa(Pombo, idioma);
            var julgamento = new Julgamento(Regras(), Pombo, Bravurdio, Papel.Bandido, Idiomas.DoCodigo(idioma), LadoDaTestemunha.Contra, new Random(3));
            var s = new SessaoDoTribunal(julgamento, llm, causa, id => Ficha(id, idioma), i => new Conversa(llm, i), Idiomas.DoCodigo(idioma), false);
            foreach (var r in new[] { "K", "12", causa.Textos.Artigo.Sim }) llm.Escolhas.Enqueue(r);
            var lance = s.ResponderAsync(fala, null, null, CancellationToken.None).GetAwaiter().GetResult();
            Assert.AreEqual((12, true), (lance.Artigo.Value, lance.ErrouONumero));
            StringAssert.Contains(direcao, llm.Pedido);
            StringAssert.Contains(causa.Artigo(12), llm.Pedido);
        }
    }
}
