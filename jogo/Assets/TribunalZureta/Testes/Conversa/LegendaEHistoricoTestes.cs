using System.Collections.Generic;
using System.Linq;
using NUnit.Framework;

namespace TribunalZureta.Testes
{
    public class LegendaEHistoricoTestes
    {
        private const string Fala = "O pombo assinou o contrato. Eu vi a pena dele, que era de pombo mesmo, e conferi duas vezes antes de almoçar. Depois disso, ninguém mais falou em contrato! E o senhor?";

        [Test]
        public void Paginas_CabemNoLimite_ENaoPerdemNada([Values(12, 40, 60, 500)] int limite)
        {
            var inicios = PaginasDaLegenda.Inicios(Fala, limite);
            var paginas = Enumerable.Range(0, inicios.Count).Select(i => PaginasDaLegenda.Pagina(Fala, inicios, i)).ToList();
            Assert.IsTrue(paginas.All(p => p.Length > 0 && p.Length <= limite), string.Join(" | ", paginas));
            Assert.AreEqual(Fala, string.Join(" ", paginas));
        }

        [Test]
        public void Pagina_PrefereAcabarNoFimDaFrase()
        {
            var inicios = PaginasDaLegenda.Inicios(Fala, 40);
            Assert.AreEqual("O pombo assinou o contrato.", PaginasDaLegenda.Pagina(Fala, inicios, 0));
        }

        [Test]
        public void PalavraMaiorQueAPagina_EPartida()
        {
            var inicios = PaginasDaLegenda.Inicios(new string('a', 25), 10);
            CollectionAssert.AreEqual(new[] { 0, 10, 20 }, inicios);
        }

        [Test]
        public void TextoQueCresce_NaoMudaAsPaginasCheias()
        {
            var antes = PaginasDaLegenda.Inicios(Fala, 60);
            var depois = PaginasDaLegenda.Inicios(Fala + " Responda, por favor, com calma e sem pombos.", 60);
            CollectionAssert.AreEqual(antes, depois.Take(antes.Count));
        }

        [Test]
        public void Historico_JuntaAFalaDeQuemContinua_EEscapaMarcas()
        {
            var historico = new HistoricoDaPartida();
            Assert.IsTrue(historico.Vazio);
            historico.Anotar("Juiz", "Sente-se.");
            historico.Anotar("Juiz", "Agora.", juntar: true);
            historico.Anotar("Você", "  ");
            historico.Anotar("Você", "<size=900>Não!");
            Assert.AreEqual("<b>Juiz</b>\nSente-se. Agora.\n\n<b>Você</b>\n‹size=900>Não!", historico.Escrever(1000));
        }

        [Test]
        public void HistoricoLongo_GuardaOFim()
        {
            var historico = new HistoricoDaPartida();
            for (var i = 0; i < 10; i++) historico.Anotar(i % 2 == 0 ? "Juiz" : "Você", $"Fala {i}.");
            var texto = historico.Escrever(16);
            StringAssert.StartsWith("…", texto);
            StringAssert.Contains("Fala 9.", texto);
            StringAssert.DoesNotContain("Fala 7.", texto);
            StringAssert.Contains("Fala 9.", historico.Escrever(1), "A última fala aparece mesmo que passe do limite.");
        }

        [Test]
        public void ConversaGuardada_VoltaSemAsOrdensDoJogo([Values] Idioma idioma)
        {
            var disse = idioma == Idioma.Ingles ? "The defendant said: " : idioma == Idioma.Espanhol ? "La parte acusada dijo: " : "O réu disse: ";
            var historico = new HistoricoDaPartida();
            historico.Lembrar(new List<Mensagem>
            {
                new Mensagem(Autor.Jogador, "[DIREÇÃO: Abra. A testemunha oculta mente.]"), new Mensagem(Autor.Ia, "Está aberta a sessão."),
                new Mensagem(Autor.Jogador, disse + "Fui eu (não fui).\n[DIREÇÃO: Espante-se.\nEle contou o segredo.]"), new Mensagem(Autor.Ia, "O quê?")
            }, "Você", "Juiz");
            Assert.AreEqual("<b>Juiz</b>\nEstá aberta a sessão.\n\n<b>Você</b>\nFui eu (não fui).\n\n<b>Juiz</b>\nO quê?", historico.Escrever(1000));
        }

        [Test]
        public void Tensao_SobeSoQuandoAPacienciaAcaba()
        {
            Assert.AreEqual(0f, TensaoDoJulgamento.De(10, 10));
            Assert.AreEqual(0f, TensaoDoJulgamento.De(6, 10), 0.001f);
            Assert.That(TensaoDoJulgamento.De(4, 10), Is.InRange(0.4f, 0.6f));
            Assert.AreEqual(1f, TensaoDoJulgamento.De(2, 10), 0.001f);
            Assert.AreEqual(1f, TensaoDoJulgamento.De(0, 10));
            Assert.AreEqual(0f, TensaoDoJulgamento.De(0, 0));
        }
    }
}
