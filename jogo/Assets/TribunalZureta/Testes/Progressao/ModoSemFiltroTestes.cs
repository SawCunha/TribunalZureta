using System;
using System.IO;
using System.Linq;
using NUnit.Framework;

namespace TribunalZureta.Testes
{
    /// <summary>Quando o modo sem filtro abre, quem fica sabendo e o que vai para o save.</summary>
    public class ModoSemFiltroTestes
    {
        private const string Dados = "Assets/TribunalZureta/Resources/Dados/";
        private static readonly Catalogo Conteudo = Catalogo.Ler(File.ReadAllText(Dados + "conteudo.json"), File.ReadAllText(Dados + "conquistas.json"));

        private string _pasta;
        private RepositorioPerfil _repo;

        [SetUp]
        public void Preparar()
        {
            _pasta = Path.Combine(Path.GetTempPath(), "tribunal-zureta-sem-filtro-" + Guid.NewGuid().ToString("N"));
            _repo = new RepositorioPerfil(_pasta);
        }

        [TearDown]
        public void Limpar()
        {
            if (Directory.Exists(_pasta)) Directory.Delete(_pasta, true);
        }

        private Perfil Abrir() => Perfil.Abrir(_repo, Conteudo, 1);

        /// <summary>Um save com os primeiros casos vencidos e os primeiros perdidos.</summary>
        private Perfil Com(int vencidos, int perdidos)
        {
            var dados = new DadosPerfil();
            for (var i = 0; i < Conteudo.Casos.Count; i++)
            {
                var (venceu, perdeu) = (i < vencidos, i < perdidos);
                if (!venceu && !perdeu) continue;
                dados.Bandido.Casos[Conteudo.Casos[i].Id] = new Placar { Julgamentos = (venceu ? 1 : 0) + (perdeu ? 1 : 0), Absolvicoes = venceu ? 1 : 0, Vencido = venceu };
            }
            Assert.IsTrue(_repo.Salvar(1, dados, out var erro), erro);
            return Abrir();
        }

        private static ResultadoJulgamento NoUltimoCaso(Veredito veredito)
        {
            var caso = Conteudo.Casos.Last();
            return new ResultadoJulgamento { Papel = Papel.Bandido, CasoId = caso.Id, OponenteId = caso.Juiz, Veredito = veredito };
        }

        [TestCase(0, 0, false)]
        [TestCase(20, 19, false)]
        [TestCase(19, 20, false)]
        [TestCase(20, 20, true)]
        public void SoAbre_ComOsVinteVencidosEOsVintePerdidos(int vencidos, int perdidos, bool aberto)
        {
            var p = Com(vencidos, perdidos);
            Assert.AreEqual((vencidos, perdidos, 20, aberto), (p.ModoSemFiltro.Vencidos, p.ModoSemFiltro.Perdidos, p.ModoSemFiltro.Total, p.ModoSemFiltro.Aberto));
            Assert.AreEqual((vencidos == 20, perdidos == 20), (p.Conquistou("bandido-absolvido-em-tudo"), p.Conquistou("bandido-condenado-em-tudo")), "As contas têm de ser as das conquistas.");
            Assert.IsFalse(p.SemFiltro, "Começa desligado.");
            p.LigarSemFiltro(true);
            Assert.AreEqual(aberto, p.SemFiltro);
            Assert.AreEqual(aberto, p.TirarAvisoSemFiltro());
        }

        [Test]
        public void AbsolvicaoPorOutroJuiz_NaoVenceOCaso_ENaoAbre()
        {
            var dados = new DadosPerfil();
            foreach (var caso in Conteudo.Casos) dados.Bandido.Casos[caso.Id] = new Placar { Julgamentos = 2, Absolvicoes = 1, Vencido = caso != Conteudo.Casos[0] };
            Assert.IsTrue(_repo.Salvar(1, dados, out _));
            var modo = Abrir().ModoSemFiltro;
            Assert.AreEqual((19, 20, false), (modo.Vencidos, modo.Perdidos, modo.Aberto));
        }

        [TestCase(19, 20, Veredito.Absolvido)]
        [TestCase(20, 19, Veredito.Condenado)]
        [TestCase(20, 19, Veredito.PenaSuprema)]
        public void OJulgamentoQueFalta_AbreEAvisa_UmaVezSo(int vencidos, int perdidos, Veredito veredito)
        {
            var p = Com(vencidos, perdidos);
            Assert.IsFalse(p.TirarAvisoSemFiltro());
            var resultado = NoUltimoCaso(veredito);
            Assert.IsTrue(p.RegistrarJulgamento(resultado).AbriuSemFiltro);
            Assert.IsFalse(p.RegistrarJulgamento(resultado).AbriuSemFiltro, "O mesmo resultado, de novo.");
            Assert.IsFalse(p.RegistrarJulgamento(NoUltimoCaso(veredito)).AbriuSemFiltro);
            Assert.IsFalse(Abrir().TirarAvisoSemFiltro(), "Quem viu no resultado não vê de novo ao abrir o save.");
        }

        [Test]
        public void SaveQueJaMereciaOModo_FicaSabendoAoAbrir_UmaVezSo()
        {
            var p = Com(20, 20);
            Assert.IsTrue(p.TirarAvisoSemFiltro());
            Assert.IsFalse(p.TirarAvisoSemFiltro());
            Assert.IsTrue(p.Salvar(out var erro), erro);
            Assert.IsFalse(Abrir().TirarAvisoSemFiltro());
        }

        [Test]
        public void Ligado_FicaNoSave_EDesligaDeNovo()
        {
            var p = Com(20, 20);
            p.LigarSemFiltro(true);
            Assert.IsTrue(p.Salvar(out _));
            p = Abrir();
            Assert.IsTrue(p.SemFiltro);
            p.LigarSemFiltro(false);
            Assert.IsTrue(p.Salvar(out _));
            Assert.IsFalse(Abrir().SemFiltro);
        }

        [Test]
        public void SaveEditado_ComOModoLigadoAntesDaHora_NaoVale()
        {
            Assert.IsTrue(_repo.Salvar(1, new DadosPerfil { SemFiltro = true }, out _));
            Assert.IsFalse(Abrir().SemFiltro);
        }
    }
}
