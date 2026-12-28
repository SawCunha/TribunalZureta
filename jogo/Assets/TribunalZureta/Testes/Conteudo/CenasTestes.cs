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
        public void QuemFaltou_TemCartaERecado()
        {
            Assert.IsNotNull(Resources.Load<VectorImage>("Casos/02-pombo-aluguel/carta"), "O pombo não vem ao julgamento.");
            var textos = TabelaDeTextos.Ler(Resources.Load<TextAsset>("Dados/textos").text);
            foreach (var caso in ServicoPerfil.LerCatalogo().Casos)
                Assert.AreEqual(Resources.Load<VectorImage>($"Casos/{caso.Id}/carta") != null, textos.Tem("carta." + caso.Id, "pt-BR"), caso.Id);
        }

        [Test]
        public void TodoCaso_TemAberturasEDesfechosProprios()
        {
            var cenas = CenaDoCaso.LerTodas(Resources.Load<TextAsset>("Dados/cenas").text);
            var regras = RegrasDoTribunal.Ler(Resources.Load<TextAsset>("Dados/regras-do-tribunal").text);
            var nomes = new[] { CenaDoCaso.Vitoria, CenaDoCaso.Minima, CenaDoCaso.Maxima, CenaDoCaso.VitoriaNoRecurso, CenaDoCaso.DerrotaNoRecurso };
            foreach (var (id, cena) in cenas.Select(c => (c.Key, c.Value)))
            {
                foreach (var peca in new[] { Peca.Testemunha, Peca.Objeto }) Assert.AreEqual(1, cena.Abertura.Count(q => q.Peca == peca), $"{id}: {peca}");
                Assert.AreEqual(Peca.Juiz, cena.Recurso.Last().Peca, id);
                foreach (var quadro in cena.Abertura.Concat(cena.Recurso).Where(q => q.Peca == null)) Assert.Greater(quadro.Zoom, 1f, id);
                CollectionAssert.AreEquivalent(nomes, cena.Desfechos.Keys, id);
                foreach (var (nome, camadas) in cena.Desfechos.Select(d => (d.Key, d.Value)))
                {
                    Assert.IsNotEmpty(camadas);
                    for (var i = 0; i < camadas.Count; i++)
                        if (camadas[i].Peca == null) Assert.IsNotNull(Resources.Load<VectorImage>($"Casos/{id}/desfecho-{nome}-{i + 1}"), $"{id}: {nome} {i + 1}");
                }
                foreach (var idioma in Textos.Idiomas)
                {
                    var textos = TextosDoCaso.Ler(Resources.Load<TextAsset>(TextosDoCaso.Caminho(id, idioma)).text, regras);
                    CollectionAssert.AreEquivalent(nomes.Append("recurso"), textos.Desfechos.Keys, $"{id}: {idioma}");
                    CollectionAssert.AllItemsAreUnique(textos.Desfechos.Values);
                    Assert.IsNotEmpty(textos.AberturaDoRecurso);
                }
            }
        }

        [TestCase(Pena.Absolvido, false, "vitoria")]
        [TestCase(Pena.Absolvido, true, "vitoria-recurso")]
        [TestCase(Pena.Minima, false, "minima")]
        [TestCase(Pena.Maxima, false, "maxima")]
        [TestCase(Pena.Minima, true, "derrota-recurso")]
        [TestCase(Pena.Maxima, true, "derrota-recurso")]
        [TestCase(Pena.Suprema, true, "suprema")]
        public void Desfecho_SegueAPenaEAInstancia(Pena pena, bool noRecurso, string esperado) => Assert.AreEqual(esperado, CenaDoCaso.DesfechoDe(pena, noRecurso));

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
        public void TodaExpressao_TemAsBocas_EQuemNaoTemRostoDePecaPisca()
        {
            var dePeca = new[] { "automacio-parafuncio", "cronuncio-ponteirudo", "dubitonio-talvezes", "sortencio-dadivio" };
            var atores = Ator.LerTodos(Resources.Load<TextAsset>("Dados/atores").text);
            foreach (var quem in ServicoPerfil.LerCatalogo().Personagens)
            {
                foreach (var expressao in new[] { "calmo", atores[quem.Id].Agrada, atores[quem.Id].Irrita, "sentenca" })
                    foreach (var camada in new[] { "", "-fala", "-boca-meia", "-boca-aberta" })
                        Assert.IsNotNull(Resources.Load<VectorImage>($"Personagens/{quem.Id}/{expressao}{camada}"), $"{quem.Id}/{expressao}{camada}");
                Assert.AreEqual(!dePeca.Contains(quem.Id), Resources.Load<VectorImage>($"Personagens/{quem.Id}/calmo-piscando") != null, quem.Id);
                Assert.IsNotNull(Resources.Load<VectorImage>($"Personagens/{quem.Id}/calmo-pensando"), quem.Id);
            }
            foreach (var camada in new[] { "", "-fala", "-boca-meia", "-boca-aberta" })
                foreach (var expressao in new[] { "calmo", "lendo" })
                    Assert.IsNotNull(Resources.Load<VectorImage>($"Personagens/narrador/{expressao}{camada}"), expressao + camada);
        }

        [Test]
        public void EfeitosDaSala_TemDesenho()
        {
            foreach (var nome in new[] { "sombra", "luz", "balao", "poeira", "papel", "estrela", "suor", "folha" })
                Assert.IsNotNull(Resources.Load<VectorImage>("Comum/Efeitos/" + nome), nome);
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
