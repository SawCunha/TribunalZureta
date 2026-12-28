using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using NUnit.Framework;

namespace TribunalZureta.Testes
{
    /// <summary>Uma conta para cada conquista, com a lista de verdade do jogo.</summary>
    public class ConquistasTestes
    {
        private const string Caso = "01-nuvem-vaga-idoso";

        private string _pasta;
        private RepositorioPerfil _repo;

        [SetUp]
        public void Preparar()
        {
            _pasta = Path.Combine(Path.GetTempPath(), "tribunal-zureta-conquistas-" + Guid.NewGuid().ToString("N"));
            _repo = new RepositorioPerfil(_pasta);
        }

        [TearDown]
        public void Limpar()
        {
            ServicoPerfil.Pasta = null;
            if (Directory.Exists(_pasta)) Directory.Delete(_pasta, true);
        }

        private static string Texto(string arquivo) => File.ReadAllText($"Assets/TribunalZureta/Resources/Dados/{arquivo}.json");

        /// <summary>A lista do jogo, com as do caso criado pela IA já valendo.</summary>
        private static Catalogo ComTudo() => Catalogo.Ler(Texto("conteudo"), Texto("conquistas").Replace(", \"aguarda\": true", ""));

        private Perfil Abrir(Catalogo catalogo = null) => Perfil.Abrir(_repo, catalogo ?? ServicoPerfil.LerCatalogo(), 1);

        private Perfil Com(Action<DadosPerfil> mudar, Catalogo catalogo = null)
        {
            var dados = new DadosPerfil();
            mudar(dados);
            Assert.IsTrue(_repo.Salvar(1, dados, out var erro), erro);
            return Abrir(catalogo);
        }

        private static ResultadoJulgamento Fim(Veredito veredito) =>
            new ResultadoJulgamento { Papel = Papel.Bandido, CasoId = Caso, OponenteId = ServicoPerfil.LerCatalogo().Casos.Single(c => c.Id == Caso).Juiz, Veredito = veredito };

        private static string[] Ids(IEnumerable<Conquista> conquistas) => conquistas.Select(c => c.Id).ToArray();

        private static TestCaseData Conta(string id, int meta, Action<DadosPerfil, int> somar) => new TestCaseData(id, meta, somar).SetName("Conquista_SaiNaMeta_ENaoAntes: " + id);

        private static IEnumerable<TestCaseData> Contas()
        {
            void Placares(Dictionary<string, Placar> onde, int n) { for (var i = 0; i < n; i++) onde["x" + i] = new Placar { Julgamentos = 1, Absolvicoes = 1 }; }
            void Artigos(DadosPerfil d, int n) => d.Artigos.UnionWith(Enumerable.Range(1, n));

            yield return Conta("bandido-cinquenta-julgamentos", 50, (d, n) => d.Bandido.Julgamentos = n);
            yield return Conta("bandido-dez-provas-falsas", 10, (d, n) => d.Bandido.ProvasFalsasDerrubadas = n);
            yield return Conta("bandido-dez-subornos-aceitos", 10, (d, n) => d.Bandido.SubornosAceitos = n);
            yield return Conta("bandido-vinte-artigos", 20, Artigos);
            yield return Conta("bandido-todos-os-artigos", 69, Artigos);
            yield return Conta("bandido-tres-juizes", 5, (d, n) => Placares(d.Bandido.Oponentes, n));
            yield return Conta("bandido-vinte-juizes", 20, (d, n) => Placares(d.Bandido.Oponentes, n));
            yield return Conta("bandido-condenado-tres-vezes", 3, (d, n) =>
            {
                d.Bandido.Casos["a"] = new Placar { Julgamentos = n + 4, Absolvicoes = 4 };
                d.Bandido.Casos["b"] = new Placar { Julgamentos = 2 }; // outro caso não soma
            });
            yield return Conta("bandido-absolvido-no-recurso", 1, (d, n) =>
            {
                Registro Linha(string recurso, Veredito v) => new Registro { CasoId = Caso, OponenteId = "a", JuizDoRecursoId = recurso, Veredito = v };
                d.Historico.Add(Linha(null, Veredito.Absolvido));
                d.Historico.Add(Linha("b", Veredito.Condenado));
                for (var i = 0; i < n; i++) d.Historico.Add(Linha("b", Veredito.Absolvido));
            });
            yield return Conta("bandido-contradicao", 1, (d, n) => d.Bandido.ContradicoesApontadas = n);
            yield return Conta("bandido-segredo", 1, (d, n) => d.Bandido.AbsolvicoesComSegredoContado = n);
            yield return Conta("bandido-sem-ofensa", 1, (d, n) => d.Bandido.VitoriasSemOfensa = n);
            yield return Conta("bandido-ultimo-aviso", 1, (d, n) => d.Bandido.AbsolvicoesNoUltimoAviso = n);
            yield return Conta("bandido-regra-inventada", 1, (d, n) => d.Bandido.AbsolvicoesComRegraInventada = n);
            yield return Conta("bandido-sessao-encerrada", 1, (d, n) => d.Bandido.SessoesEncerradas = n);
            yield return Conta("bandido-pane", 1, (d, n) => d.Bandido.Panes = n);
            yield return Conta("bandido-caso-da-ia", 1, (d, n) => d.Bandido.CasosInventadosTerminados = n);
            yield return Conta("bandido-dez-casos-da-ia", 10, (d, n) => d.Bandido.CasosInventadosTerminados = n);
            yield return Conta("bandido-absolvido-em-casos-da-ia", 5, (d, n) => d.Bandido.CasosInventadosAbsolvidos = n);
            yield return Conta("bandido-casos-da-ia-guardados", 5, (d, n) => d.Bandido.CasosInventadosGuardados = n);
        }

        [TestCaseSource(nameof(Contas))]
        public void Conquista_SaiNaMeta_ENaoAntes(string id, int meta, Action<DadosPerfil, int> somar)
        {
            var antes = Com(d => somar(d, meta - 1), ComTudo());
            Assert.IsFalse(antes.Conquistou(id));
            Assert.AreEqual(meta - 1, antes.Andamento(antes.Conquistas.Single(c => c.Id == id)));
            Assert.IsTrue(Com(d => somar(d, meta), ComTudo()).Conquistou(id));
        }

        [Test]
        public void Lista_TemAs25DaCarreira_EGuardaAs4DaIAParaQuandoOModoExistir()
        {
            var catalogo = ServicoPerfil.LerCatalogo();
            Assert.AreEqual(29, catalogo.Conquistas.Count);
            CollectionAssert.AreEquivalent(new[] { "bandido-condenado-tres-vezes", "bandido-sessao-encerrada", "bandido-pane" }, Ids(catalogo.Conquistas.Where(c => c.Secreta)));
            Assert.AreEqual(Regulamento.Artigos, catalogo.Conquistas.Single(c => c.Id == "bandido-todos-os-artigos").Meta);
            Assert.AreEqual(catalogo.Casos.Count, catalogo.Conquistas.Single(c => c.Id == "bandido-vinte-juizes").Meta);

            var p = Com(d => d.Bandido.CasosInventadosTerminados = 50);
            Assert.AreEqual(25, p.Conquistas.Count);
            Assert.IsTrue(p.Conquistas.All(c => c.Grupo == GrupoDeConquistas.Carreira));
            Assert.IsFalse(p.Conquistou("bandido-caso-da-ia"));
            Assert.AreEqual(4, ComTudo().Conquistas.Count(c => c.Grupo == GrupoDeConquistas.CasoDaIA));
        }

        [Test]
        public void SaveDeAntes_MantemAsQueTinha_EGanhaNaHoraAsQueJaMerecia()
        {
            Directory.CreateDirectory(_pasta);
            File.Copy("Assets/TribunalZureta/Testes/Fixtures/perfil_v7.json", _repo.Caminho(1));
            var p = Abrir();
            foreach (var id in new[] { "bandido-primeiro-julgamento", "bandido-suborno-recusado", "bandido-primeira-absolvicao", "bandido-prova-falsa", "bandido-suborno-aceito" })
                Assert.IsTrue(p.Conquistou(id), id);
            Assert.AreEqual("2026-12-27T20:34:00Z", p.GanhaEm("bandido-primeiro-julgamento").Value.ToString("yyyy-MM-dd'T'HH:mm:ss'Z'"));
            CollectionAssert.AreEqual(new[] { "bandido-absolvido-no-recurso" }, Ids(p.ConquistasAoAbrir));

            CollectionAssert.AreEqual(Ids(p.ConquistasAoAbrir), Ids(p.TirarNovas()));
            Assert.IsEmpty(p.TirarNovas(), "O aviso saiu duas vezes.");
            Assert.IsEmpty(Abrir().ConquistasAoAbrir);
        }

        [Test]
        public void UnanimidadeSuspeita_QuemGanhouComTresJuizes_NaoPerde()
        {
            void Tres(DadosPerfil d) { for (var i = 0; i < 3; i++) d.Bandido.Oponentes["x" + i] = new Placar { Julgamentos = 1, Absolvicoes = 1 }; }
            Assert.IsFalse(Com(Tres).Conquistou("bandido-tres-juizes"));

            var p = Com(d => { Tres(d); d.Conquistas["bandido-tres-juizes"] = "2026-12-27T20:00:00Z"; });
            Assert.IsTrue(p.Conquistou("bandido-tres-juizes"));
            Assert.AreEqual(5, p.Andamento(p.Conquistas.Single(c => c.Id == "bandido-tres-juizes")));
            CollectionAssert.DoesNotContain(Ids(p.ConquistasAoAbrir), "bandido-tres-juizes");
        }

        private static ResultadoJulgamento ComTodosOsFeitos(Veredito veredito)
        {
            var r = Fim(veredito);
            r.ContradicoesApontadas = r.Panes = 1;
            r.ContouSegredo = r.SemOfensa = r.PorUmFio = r.UsouRegraInventada = r.SessaoEncerrada = true;
            return r;
        }

        private static (int, int, int, int, int, int, int) Feitos(Perfil p)
        {
            var e = p.Estatisticas(Papel.Bandido);
            return (e.ContradicoesApontadas, e.Panes, e.SessoesEncerradas, e.AbsolvicoesComSegredoContado, e.AbsolvicoesNoUltimoAviso, e.AbsolvicoesComRegraInventada, e.VitoriasSemOfensa);
        }

        [Test]
        public void Feitos_OsQuePedemAbsolvicao_NaoContamNaDerrota()
        {
            var p = Abrir();
            p.RegistrarJulgamento(ComTodosOsFeitos(Veredito.Condenado));
            Assert.AreEqual((1, 1, 1, 0, 0, 0, 0), Feitos(p));
            p.RegistrarJulgamento(ComTodosOsFeitos(Veredito.Absolvido));
            Assert.AreEqual((2, 2, 2, 1, 1, 1, 1), Feitos(Abrir()));
        }

        [Test]
        public void Feitos_OMesmoJulgamentoDeNovo_NaoContaEmDobro()
        {
            var r = ComTodosOsFeitos(Veredito.Absolvido);
            var p = Abrir();
            Assert.IsNotEmpty(p.RegistrarJulgamento(r).NovasConquistas);
            Assert.IsEmpty(p.RegistrarJulgamento(r).NovasConquistas);
            Assert.IsEmpty(Abrir().RegistrarJulgamento(r).NovasConquistas);
            Assert.AreEqual((1, 1, 1, 1, 1, 1, 1), Feitos(Abrir()));
        }

        [Test]
        public void BocaDeAnjo_SoComOCasoVencido()
        {
            var catalogo = ServicoPerfil.LerCatalogo();
            var (um, dois) = (catalogo.Casos[0], catalogo.Casos[1]);
            var p = Abrir();
            p.RegistrarJulgamento(Fim(Veredito.Absolvido)); // com ofensa: abre o caso 2 e libera o juiz do 1
            Assert.IsFalse(p.Conquistou("bandido-sem-ofensa"));

            // Outro juiz absolve, mas não vence o caso.
            p.RegistrarJulgamento(new ResultadoJulgamento { CasoId = dois.Id, OponenteId = um.Juiz, SemOfensa = true, Veredito = Veredito.Absolvido });
            Assert.IsFalse(p.Conquistou("bandido-sem-ofensa"));

            // O recurso contra o responsável vence.
            var resumo = p.RegistrarJulgamento(new ResultadoJulgamento { CasoId = dois.Id, OponenteId = dois.Juiz, JuizDoRecursoId = um.Juiz, SemOfensa = true, Veredito = Veredito.Absolvido });
            CollectionAssert.IsSubsetOf(new[] { "bandido-sem-ofensa", "bandido-absolvido-no-recurso" }, Ids(resumo.NovasConquistas));
        }

        [Test]
        public void ArtigoQueCompletaAMeta_ValeNaHora_EApareceNoProximoResultado()
        {
            var p = Abrir();
            for (var n = 1; n <= 20; n++) Assert.IsTrue(p.Descobrir(n));
            Assert.IsTrue(p.Conquistou("bandido-vinte-artigos"), "A tela mostraria 20 de 20 sem a medalha.");
            Assert.IsTrue(p.Salvar(out _));
            Assert.IsTrue(Abrir().Conquistou("bandido-vinte-artigos"));

            CollectionAssert.AreEqual(new[] { "bandido-vinte-artigos", "bandido-primeiro-julgamento" }, Ids(p.RegistrarJulgamento(Fim(Veredito.Condenado)).NovasConquistas));
            Assert.IsEmpty(p.TirarNovas());
        }

        [Test]
        public void SaveReaberto_AindaAvisaDasQueNinguemViu()
        {
            ServicoPerfil.Pasta = _pasta;
            Assert.IsTrue(_repo.Salvar(1, new DadosPerfil { Bandido = { SubornosAceitos = 10 } }, out _));
            ServicoPerfil.Abrir(1); // por exemplo, para ver o Status
            CollectionAssert.AreEquivalent(new[] { "bandido-suborno-aceito", "bandido-dez-subornos-aceitos" }, Ids(ServicoPerfil.Abrir(1).TirarNovas()));
            Assert.IsEmpty(ServicoPerfil.Abrir(1).TirarNovas());
            ServicoPerfil.Apagar(1, out _);
        }
    }
}
