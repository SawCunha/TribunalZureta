using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using NUnit.Framework;

namespace TribunalZureta.Testes
{
    public class TextosDosCasosTestes
    {
        private const string Recursos = "Assets/TribunalZureta/Resources/";

        private static string Texto(string caminho) => File.ReadAllText(Recursos + caminho + ".json");
        private static RegrasDoTribunal Regras() => RegrasDoTribunal.Ler(Texto("Dados/regras-do-tribunal"));
        private static IEnumerable<string> Casos() => Catalogo.Ler(Texto("Dados/conteudo"), Texto("Dados/conquistas")).Casos.Select(c => c.Id);
        private static IEnumerable<object[]> CasosEmCadaIdioma() => Textos.Idiomas.SelectMany(idioma => Casos().Select(id => new object[] { id, idioma }));
        private static TextosDoCaso Ler(string id, string idioma) => TextosDoCaso.Ler(Texto(TextosDoCaso.Caminho(id, idioma)), Regras());

        [TestCaseSource(nameof(CasosEmCadaIdioma))]
        public void Caso_EstaCompleto_ECombinaComAsRegras(string id, string idioma)
        {
            var regras = Regras();
            var caso = Ler(id, idioma);
            Assert.AreEqual(regras.TemPenaSuprema(id), caso.PenaSuprema);
            foreach (var evento in regras.Roteiro.Sortear(new Random(1), true))
            {
                if (evento.Tipo == TipoDeEvento.Prova) Assert.IsNotEmpty(caso.ProvaDe(evento).Nome);
                if (evento.Tipo == TipoDeEvento.Assunto) Assert.IsNotEmpty(caso.PerguntaDe(evento));
            }
            Assert.AreEqual(3, caso.Ocultas.Select(o => o.Entrada).Distinct().Count(), "Cada testemunha oculta tem a sua entrada.");
            Assert.AreEqual(9, DepoimentoOculto.Todos.Select(d => caso.Oculta(d).Texto[1]).Distinct().Count());
        }

        [TestCaseSource(nameof(CasosEmCadaIdioma))]
        public void OQueEhFalado_NaoTemPalavraoNemMarcacao(string id, string idioma)
        {
            var caso = Ler(id, idioma);
            var falas = caso.Narracao.Concat(caso.Depoimento).Concat(caso.Ocultas.Select(o => o.Entrada))
                .Concat(DepoimentoOculto.Todos.SelectMany(d => caso.Oculta(d).Texto));
            foreach (var fala in falas)
            {
                Assert.IsFalse(FiltroDePalavrao.Contem(fala), fala);
                Assert.AreEqual(-1, fala.IndexOfAny(new[] { '*', '#', '>', '|', '[', '`' }), fala);
            }
        }

        [Test]
        public void CasoIncompleto_EhRecusado()
        {
            var json = Texto(TextosDoCaso.Caminho("02-pombo-aluguel", "pt-BR"));
            Assert.Throws<FormatException>(() => TextosDoCaso.Ler(json.Replace("\"falsa\": true", "\"falsa\": false"), Regras()));
            Assert.Throws<FormatException>(() => TextosDoCaso.Ler(json.Replace("dramelio-faniquito", "outro"), Regras()));
        }
    }
}
