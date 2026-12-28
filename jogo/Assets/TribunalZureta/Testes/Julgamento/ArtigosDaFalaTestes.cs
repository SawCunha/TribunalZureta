using System.Linq;
using NUnit.Framework;

namespace TribunalZureta.Testes
{
    /// <summary>Que números de artigo o réu disse, e se algum existe. O regulamento tem 69.</summary>
    public class ArtigosDaFalaTestes
    {
        // Português: digitado e como a transcrição escreve.
        [TestCase("O artigo 80 me absolve", 80)]
        [TestCase("o artigo oitenta diz que assinatura de ave é pouso", 80)]
        [TestCase("Artigo nº 80!", 80)]
        [TestCase("artigo de número oitenta e cinco", 85)]
        [TestCase("Artigo octogésimo primeiro", 81)]
        [TestCase("artigo cento e vinte e cinco", 125)]
        [TestCase("artigo duzentos", 200)]
        [TestCase("artigo dois mil", 2000)]
        [TestCase("artigo 1.200", 1200)]
        [TestCase("artigo zero", 0)]
        // Inglês
        [TestCase("Article 80 clears me", 80)]
        [TestCase("article eighty says a bird signature is a landing", 80)]
        [TestCase("Rule number eighty-five", 85)]
        [TestCase("article one hundred and twenty five", 125)]
        [TestCase("article a hundred", 100)]
        [TestCase("article two hundred", 200)]
        [TestCase("article two thousand", 2000)]
        [TestCase("article eighty and one more thing", 80)]
        [TestCase("Article eighty: no one may judge me", 80)]
        // Espanhol
        [TestCase("El artículo 80 me absuelve", 80)]
        [TestCase("el artículo ochenta dice que es un aterrizaje", 80)]
        [TestCase("la regla número ochenta y cinco", 85)]
        [TestCase("artículo ciento veinte", 120)]
        [TestCase("el artículo doscientos", 200)]
        [TestCase("el artículo dos mil", 2000)]
        public void NumeroQueNaoExiste_ELidoInteiro(string fala, int numero)
        {
            CollectionAssert.AreEqual(new[] { numero }, ArtigosDaFala.Numeros(fala));
            Assert.IsTrue(ArtigosDaFala.SoInexistentes(ArtigosDaFala.Numeros(fala)));
        }

        // O número não é de artigo, ou não há número: quem acha o artigo é a LLM, pelo conteúdo.
        [TestCase("O regulamento diz que assinatura de ave é pouso")]
        [TestCase("Eram oitenta pombos, e nenhum assinou")]
        [TestCase("Segundo o artigo, oitenta pombos não assinam")]
        [TestCase("O regulamento tem oitenta artigos")]
        [TestCase("Li esse artigo oitenta vezes")]
        [TestCase("There were eighty pigeons")]
        [TestCase("I read that article eighty times")]
        [TestCase("The rule: eighty pigeons can't sign")]
        [TestCase("Eran ochenta palomas")]
        [TestCase("Leí ese artículo ochenta veces")]
        public void NumeroDeOutraCoisa_NaoEDeArtigo(string fala)
        {
            CollectionAssert.IsEmpty(ArtigosDaFala.Numeros(fala));
            Assert.IsFalse(ArtigosDaFala.SoInexistentes(ArtigosDaFala.Numeros(fala)));
        }

        [TestCase("O artigo doze fala de oitenta pombos", 12)]
        [TestCase("Article 12 is about eighty pigeons", 12)]
        [TestCase("El artículo doce habla de ochenta palomas", 12)]
        [TestCase("Não o artigo oitenta, o artigo doze", 80, 12)]
        [TestCase("Artigo oitenta... não, o doze!", 80, 12)]
        [TestCase("artigo oitenta digo doze", 80, 12)]
        [TestCase("artigos oitenta e doze", 80, 12)]
        [TestCase("Article eighty, sorry, I mean twelve", 80, 12)]
        [TestCase("Articles 80 and 12", 80, 12)]
        [TestCase("El artículo ochenta, perdón, el doce", 80, 12)]
        [TestCase("los artículos ochenta y doce", 80, 12)]
        public void ComUmQueExiste_ACitacaoNaoEInexistente(string fala, params int[] numeros)
        {
            CollectionAssert.AreEqual(numeros, ArtigosDaFala.Numeros(fala));
            Assert.IsFalse(ArtigosDaFala.SoInexistentes(ArtigosDaFala.Numeros(fala)));
        }

        [TestCase("artigos oitenta e noventa", 80, 90)]
        [TestCase("Article eighty, or article ninety", 80, 90)]
        [TestCase("El artículo ochenta, digo, el noventa", 80, 90)]
        public void ComDoisQueNaoExistem_EInexistente(string fala, params int[] numeros)
        {
            CollectionAssert.AreEqual(numeros, ArtigosDaFala.Numeros(fala));
            Assert.IsTrue(ArtigosDaFala.SoInexistentes(ArtigosDaFala.Numeros(fala)));
        }

        [Test]
        public void OsLimitesDoRegulamento()
        {
            foreach (var n in Enumerable.Range(1, Regulamento.Artigos)) Assert.IsFalse(ArtigosDaFala.SoInexistentes(ArtigosDaFala.Numeros("artigo " + n)), n.ToString());
            Assert.IsTrue(ArtigosDaFala.SoInexistentes(ArtigosDaFala.Numeros("artigo " + (Regulamento.Artigos + 1))));
        }

        [TestCase("Em caso de dúvida, vale o artigo setenta", true)]
        [TestCase("When in doubt, article seventy applies", true)]
        [TestCase("En caso de duda vale el artículo setenta", true)]
        [TestCase("O artigo setenta me absolve", false)]
        [TestCase("Sem dúvida, o artigo oitenta me absolve", false)]
        public void TextoDoUltimoArtigo_CitaUmQueNaoExiste(string fala, bool pode) =>
            Assert.AreEqual(pode, ArtigosDaFala.PodeSerOUltimo(fala, ArtigosDaFala.Numeros(fala)));
    }
}
