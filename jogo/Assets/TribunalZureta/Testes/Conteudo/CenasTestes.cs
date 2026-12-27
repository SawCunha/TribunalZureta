using System.Linq;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.UIElements;

namespace TribunalZureta.Testes
{
    public class CenasTestes
    {
        [Test]
        public void TodoCaso_TemNomeMovimentosEDesenhos()
        {
            var casos = ServicoPerfil.LerCatalogo().Casos;
            var cenas = CenaDoCaso.LerTodas(Resources.Load<TextAsset>("Dados/cenas").text);
            Assert.AreEqual(20, casos.Count);
            CollectionAssert.AreEqual(Enumerable.Range(1, 20).Select(i => i.ToString("00")), casos.Select(c => c.Id.Substring(0, 2)), "Os casos abrem na ordem dos números.");
            foreach (var caso in casos)
            {
                Assert.IsTrue(cenas.ContainsKey(caso.Id), caso.Id);
                Assert.AreNotEqual($"caso.{caso.Id}.nome", Textos.De($"caso.{caso.Id}.nome"));
                foreach (var peca in new[] { "cenario", "testemunha", "objeto", "capa", "vida" })
                    Assert.IsNotNull(Resources.Load<VectorImage>($"Casos/{caso.Id}/{peca}"), $"{caso.Id}/{peca}");
            }
        }

        [Test]
        public void Regulamento_CapitulosSeguidos_ETodoArtigoTemTexto()
        {
            var esperado = 1;
            foreach (var capitulo in Regulamento.Capitulos)
            {
                Assert.AreEqual(esperado, capitulo.Primeiro);
                Assert.AreNotEqual("regulamento." + capitulo.Id, Textos.De("regulamento." + capitulo.Id));
                for (; esperado <= capitulo.Ultimo; esperado++) Assert.AreNotEqual("artigo." + esperado, Textos.De("artigo." + esperado));
            }
            Assert.AreEqual(Regulamento.Artigos + 1, esperado);
        }

        [Test]
        public void TodoPersonagem_TemRostoDeBocaAbertaEFechada()
        {
            foreach (var quem in ServicoPerfil.LerCatalogo().Personagens)
                foreach (var quadro in new[] { "calmo", "calmo-fala", "sentenca", "sentenca-fala" })
                    Assert.IsNotNull(Resources.Load<VectorImage>($"Personagens/{quem.Id}/{quadro}"), $"{quem.Id}-{quadro}");
        }

        [Test]
        public void TodoJuiz_TemHistoriaEmCadaIdioma()
        {
            foreach (var idioma in Textos.Idiomas)
            {
                var titulos = ServicoPerfil.LerCatalogo().Personagens.Select(j => Historia.Ler(Resources.Load<TextAsset>(Historia.Caminho(j.Id)).text, idioma))
                    .Select(h => { Assert.AreEqual(5, h.Texto.Count, h.Titulo); return h.Titulo; }).ToList();
                CollectionAssert.AllItemsAreUnique(titulos, idioma);
            }
        }

        [Test]
        public void Historia_SemARegiao_UsaALingua()
        {
            const string json = "{\"es\":{\"titulo\":\"Geral\",\"texto\":[\"a\"]},\"es-ES\":{\"titulo\":\"Espanha\",\"texto\":[\"a\"]}}";
            Assert.AreEqual("Espanha", Historia.Ler(json, "es-ES").Titulo);
            Assert.AreEqual("Geral", Historia.Ler(json, "es-MX").Titulo);
            Assert.Throws<System.FormatException>(() => Historia.Ler(json, "en"));
        }
    }
}
