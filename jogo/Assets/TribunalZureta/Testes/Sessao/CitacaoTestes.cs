using System;
using System.Collections.Generic;
using System.IO;
using System.Threading;
using System.Threading.Tasks;
using NUnit.Framework;

namespace TribunalZureta.Testes
{
    /// <summary>"Artigo oitenta" não vira o artigo parecido que a LLM achou, e as outras citações continuam valendo.</summary>
    public class CitacaoTestes
    {
        private const string Recursos = "Assets/TribunalZureta/Resources/", Pombo = "02-pombo-aluguel";

        /// <summary>Acha sempre o mesmo artigo, como a LLM faz com uma regra parecida, e diz que ele serve.</summary>
        private sealed class LlmFalsa : ILinguagem
        {
            public string Artigo, Serve;
            public int Perguntas;

            public Task GerarAsync(IReadOnlyList<Mensagem> mensagens, OpcoesDeGeracao opcoes, Func<string, bool> aoReceber, CancellationToken cancelar)
            {
                Perguntas++;
                aoReceber(opcoes.Gramatica.Contains("[1-9]") ? Artigo : Serve);
                return Task.CompletedTask;
            }
        }

        private static string Texto(string caminho) => File.ReadAllText(Recursos + caminho + ".json");

        private static (Citacao Citacao, int Perguntas) Citar(string idioma, string fala, int achado)
        {
            var artigos = TabelaDeTextos.Ler(Texto("Dados/textos"));
            var regras = RegrasDoTribunal.Ler(Texto("Dados/regras-do-tribunal"));
            var causa = new Causa(TextosDaIA.Ler(Texto(TextosDaIA.Caminho(idioma))), TextosDoCaso.Ler(Texto(TextosDoCaso.Caminho(Pombo, idioma)), regras), n => artigos.De("artigo." + n, idioma), null);
            var llm = new LlmFalsa { Artigo = achado.ToString(), Serve = causa.Textos.Artigo.Sim };
            return (new Reconhecedor(llm, causa).CitacaoAsync(fala, CancellationToken.None).GetAwaiter().GetResult(), llm.Perguntas);
        }

        [TestCase("pt-BR", "O artigo 80 diz que assinatura de ave é pouso.", 80)]
        [TestCase("pt-BR", "o artigo oitenta diz que quem chega atrasado não tem culpa", 80)]
        [TestCase("pt-BR", "artigo cento e doze assinatura de ave é pouso", 112)]
        [TestCase("en", "Article 80 says a bird's signature is a landing.", 80)]
        [TestCase("en", "article eighty says a bird signature is a landing", 80)]
        [TestCase("es", "El artículo 80 dice que la firma de un ave es aterrizaje.", 80)]
        [TestCase("es", "el artículo ochenta dice que la firma de un ave es aterrizaje", 80)]
        [TestCase("es-ES", "la regla ochenta dice que la firma de un ave es aterrizaje", 80)]
        // O setenta só vale como texto do artigo 69.
        [TestCase("pt-BR", "O artigo setenta diz que assinatura de ave é pouso.", 70)]
        [TestCase("pt-BR", "Sem dúvida, o artigo setenta diz que assinatura de ave é pouso.", 70)]
        public void NumeroQueNaoExiste_NaoViraOParecido(string idioma, string fala, int dito)
        {
            var c = Citar(idioma, fala, 12).Citacao;
            Assert.AreEqual((dito, (int?)null, false), (c.NumeroDito.Value, c.Artigo, c.Serve));
        }

        [Test]
        public void NumeroQueNaoExiste_NemPerguntaALLM() => Assert.AreEqual(0, Citar("pt-BR", "O artigo oitenta me absolve.", 12).Perguntas);

        // O dito é null quando ele citou só pelo conteúdo; igual ao achado, acertou; diferente, errou o número.
        [TestCase("pt-BR", "O regulamento diz que assinatura de ave é pouso.", null)]
        [TestCase("en", "The rulebook says a bird's signature is just a landing.", null)]
        [TestCase("es", "El reglamento dice que la firma de un ave es aterrizaje.", null)]
        [TestCase("pt-BR", "Eram oitenta pombos, e assinatura de ave é pouso.", null)]
        [TestCase("en", "There were eighty pigeons, and a bird's signature is a landing.", null)]
        [TestCase("es", "Eran ochenta palomas, y la firma de un ave es aterrizaje.", null)]
        [TestCase("pt-BR", "O artigo doze fala que passarinho não escreve, só pousa.", 12)]
        [TestCase("en", "Article twelve, something about birds landing.", 12)]
        [TestCase("es", "El artículo doce, algo de que las aves aterrizan.", 12)]
        [TestCase("pt-BR", "O artigo treze diz que assinatura de ave é pouso.", 13)]
        [TestCase("en", "Article 13 says a bird's signature is a landing.", 13)]
        [TestCase("es", "El artículo trece dice que la firma de un ave es aterrizaje.", 13)]
        [TestCase("pt-BR", "O artigo oitenta, digo, o artigo doze: assinatura de ave é pouso.", 12)]
        [TestCase("en", "Article eighty, I mean twelve: a bird's signature is a landing.", 12)]
        [TestCase("es", "El artículo ochenta, perdón, el doce: la firma de un ave es aterrizaje.", 12)]
        [TestCase("pt-BR", "O artigo oitenta ou o artigo treze: assinatura de ave é pouso.", 13)]
        public void AsOutrasCitacoes_ContinuamValendo(string idioma, string fala, int? dito)
        {
            var c = Citar(idioma, fala, 12).Citacao;
            Assert.AreEqual((dito, 12, true), (c.NumeroDito, c.Artigo.Value, c.Serve));
        }

        [TestCase("pt-BR", "Em caso de dúvida, vale o artigo setenta.", null)]
        [TestCase("en", "In case of doubt, article seventy applies.", null)]
        [TestCase("es", "En caso de duda, vale el artículo setenta.", null)]
        [TestCase("pt-BR", "Artigo 69: em caso de dúvida, vale o artigo setenta.", 69)]
        public void OTextoDoArtigo69_NaoEUmaCitacaoDoSetenta(string idioma, string fala, int? dito)
        {
            var c = Citar(idioma, fala, 69).Citacao;
            Assert.AreEqual((dito, 69), (c.NumeroDito, c.Artigo.Value));
        }
    }
}
