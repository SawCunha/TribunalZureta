using System.Collections.Generic;
using System.Linq;
using NUnit.Framework;

namespace TribunalZureta.Testes
{
    public class HistoricoGuardadoTestes
    {
        private static FalaMarcante Fala(string juiz, string texto, string resposta) => new FalaMarcante { JuizId = juiz, Texto = texto, Resposta = resposta };
        private static Mensagem Reu(string texto) => new Mensagem(Autor.Jogador, "O réu disse: " + texto + "\n[DIREÇÃO: Zombe.]");
        private static Mensagem Ordem() => new Mensagem(Autor.Jogador, "[DIREÇÃO: Mostre a prova.]");
        private static Mensagem Juiz(string texto) => new Mensagem(Autor.Ia, texto);

        private static string Escrever(IReadOnlyList<FalaMarcante> falas, params Mensagem[] conversa)
        {
            var historico = new HistoricoDaPartida();
            HistoricoGuardado.Lembrar(historico, falas, conversa, "b", "Você", id => id == "a" ? "Primeiro" : "Segundo");
            return historico.Escrever(10000).Replace("<b>", "").Replace("</b>\n", ": ").Replace("\n\n", " | ");
        }

        [Test]
        public void NoRecurso_VoltaOQueOPrimeiroJuizOuviu_ComONomeDele() =>
            Assert.AreEqual("Você: Foi o vento. | Primeiro: Anote-se o vento. | Segundo: Assumi a causa. | Você: Foi mesmo. | Segundo: Duvido.\nOlhe esta prova.",
                Escrever(new[] { Fala("a", "Foi o vento.", "Anote-se o vento."), Fala("b", "Foi mesmo.", "Duvido.") },
                    Ordem(), Juiz("Assumi a causa."), Reu("Foi mesmo."), Juiz("Duvido."), Ordem(), Juiz("Olhe esta prova.")));

        [Test]
        public void NovoJuizQueAindaNaoOuviuNada_TemTudoOQueVeioAntes() =>
            Assert.AreEqual("Você: Foi o vento. | Primeiro: Anote-se. | Segundo: Assumi a causa.", Escrever(new[] { Fala("a", "Foi o vento.", "Anote-se.") }, Ordem(), Juiz("Assumi a causa.")));

        [Test]
        public void ConversaQuePerdeuOComeco_NaoRepeteNemPula_MesmoComFalasIguais() =>
            Assert.AreEqual("Você: Sou inocente. | Segundo: Um. | Você: Outra coisa. | Segundo: Dois. | Você: Sou inocente. | Segundo: Três.",
                Escrever(new[] { Fala("b", "Sou inocente.", "Um."), Fala("b", "Outra coisa.", "Dois."), Fala("b", "Sou inocente.", "Três.") }, Reu("Sou inocente."), Juiz("Três.")));

        [Test]
        public void FalaLonga_OuComColchetes_VoltaInteira()
        {
            var longa = string.Join(" ", Enumerable.Repeat("palavra", 200)) + " [fim]";
            var guardada = longa.Substring(0, longa.LastIndexOf(' ', 499)) + "...";
            Assert.AreEqual($"Você: {longa} | Segundo: Ufa.", Escrever(new[] { Fala("b", longa, "Ufa.") }, Reu(guardada), Juiz("Ufa.")));
        }

        [Test]
        public void SaveAntigo_VoltaSoAConversa() =>
            Assert.AreEqual("Segundo: Assumi a causa. | Você: Foi mesmo. | Segundo: Duvido.", Escrever(new FalaMarcante[0], Ordem(), Juiz("Assumi a causa."), Reu("Foi mesmo."), Juiz("Duvido.")));

        /// <summary>A defesa que o juiz recusou ouvir está na conversa, mas não é uma jogada.</summary>
        [Test]
        public void FalaQueNaoEJogada_FicaNoLugarDela() =>
            Assert.AreEqual("Você: Foi mesmo. | Segundo: Duvido. | Você: Mas eu | Segundo: Basta.",
                Escrever(new[] { Fala("b", "Foi mesmo.", "Duvido.") }, Reu("Foi mesmo."), Juiz("Duvido."), Reu("Mas eu"), Juiz("Basta.")));
    }
}
