using System;
using System.IO;
using System.Linq;
using NUnit.Framework;

namespace TribunalZureta.Testes
{
    public class MemoriaDoJuizTestes
    {
        private static Registro Linha(string caso, string juiz, Veredito veredito, Pena? pena = null, string recurso = null, Pena? antes = null, Papel papel = Papel.Bandido) =>
            new Registro { Papel = papel, CasoId = caso, OponenteId = juiz, JuizDoRecursoId = recurso, Veredito = veredito, Pena = pena, PenaAntesDoRecurso = antes };

        private static (int, string, Veredito, Pena?)? Lembrar(string juiz, params Registro[] historico)
        {
            var m = MemoriaDoJuiz.De(historico, Papel.Bandido, juiz);
            return m == null ? ((int, string, Veredito, Pena?)?)null : (m.Vezes, m.CasoId, m.Veredito, m.Pena);
        }

        [Test]
        public void SemHistorico_OuComOutroJuiz_NaoLembraNada()
        {
            Assert.IsNull(Lembrar("a"));
            Assert.IsNull(Lembrar("a", Linha("c1", "b", Veredito.Condenado, Pena.Minima), Linha("c1", "a", Veredito.Condenado, Pena.Minima, papel: Papel.Juiz)));
        }

        [Test]
        public void ContaAsVezes_EGuardaAUltima()
        {
            Assert.AreEqual((2, "c2", Veredito.Condenado, (Pena?)Pena.Maxima), Lembrar("a",
                Linha("c1", "a", Veredito.Absolvido, Pena.Absolvido), Linha("c3", "b", Veredito.Absolvido, Pena.Absolvido), Linha("c2", "a", Veredito.Condenado, Pena.Maxima)));
        }

        /// <summary>Cada um lembra a sentença que deu: o primeiro condenou, e o do recurso absolveu.</summary>
        [Test]
        public void NoRecurso_OsDoisJulgaram_CadaUmComASuaSentenca()
        {
            var linha = Linha("c1", "a", Veredito.Absolvido, Pena.Absolvido, recurso: "b", antes: Pena.Minima);
            Assert.AreEqual((1, "c1", Veredito.Condenado, (Pena?)Pena.Minima), Lembrar("a", linha));
            Assert.AreEqual((1, "c1", Veredito.Absolvido, (Pena?)Pena.Absolvido), Lembrar("b", linha));
        }

        [Test]
        public void SaveAntigo_LembraOVeredito_ESoNaoSabeQualFoiACondenacao()
        {
            Assert.AreEqual((1, "c1", Veredito.Condenado, (Pena?)null), Lembrar("a", Linha("c1", "a", Veredito.Condenado)));
            Assert.AreEqual((1, "c1", Veredito.Absolvido, (Pena?)Pena.Absolvido), Lembrar("a", Linha("c1", "a", Veredito.Absolvido)));
            Assert.AreEqual((1, "c1", Veredito.PenaSuprema, (Pena?)Pena.Suprema), Lembrar("a", Linha("c1", "a", Veredito.PenaSuprema)));
            Assert.AreEqual((1, "c1", Veredito.Condenado, (Pena?)null), Lembrar("a", Linha("c1", "a", Veredito.Absolvido, recurso: "b")));
        }

        [Test]
        public void APena_VaiParaOSave_EUmSaveSemElaAbreIgual()
        {
            var pasta = Path.Combine(Path.GetTempPath(), "tribunal-zureta-teste-" + Guid.NewGuid().ToString("N"));
            try
            {
                var repo = new RepositorioPerfil(pasta);
                var catalogo = ServicoPerfil.LerCatalogo();
                var caso = catalogo.Casos[0];
                var outro = catalogo.Casos[1].Juiz;
                var p = Perfil.Abrir(repo, catalogo, 1);
                p.RegistrarJulgamento(new ResultadoJulgamento { CasoId = caso.Id, OponenteId = caso.Juiz, Veredito = Veredito.Condenado, Pena = Pena.Minima, PenaAntesDoRecurso = Pena.Maxima, JuizDoRecursoId = outro });
                p = Perfil.Abrir(repo, catalogo, 1);
                Assert.AreEqual((Pena?)Pena.Maxima, MemoriaDoJuiz.De(p.Historico, Papel.Bandido, caso.Juiz).Pena);
                Assert.AreEqual((Pena?)Pena.Minima, MemoriaDoJuiz.De(p.Historico, Papel.Bandido, outro).Pena);

                File.WriteAllText(repo.Caminho(1), "{\"versao\":8,\"historico\":[{\"data\":\"ontem\",\"papel\":\"Bandido\",\"casoId\":\"c1\",\"oponenteId\":\"a\",\"veredito\":\"Condenado\"}]}");
                p = Perfil.Abrir(repo, catalogo, 1);
                Assert.AreEqual(EstadoCarga.Carregado, p.EstadoCarga);
                Assert.IsNull(p.Historico.Single().Pena);
                Assert.AreEqual(1, MemoriaDoJuiz.De(p.Historico, Papel.Bandido, "a").Vezes);
            }
            finally
            {
                if (Directory.Exists(pasta)) Directory.Delete(pasta, true);
            }
        }
    }
}
