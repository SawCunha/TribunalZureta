using System;
using System.IO;
using NUnit.Framework;
using UnityEngine;

namespace TribunalZureta.Testes
{
    public class LimitesDoPcTestes
    {
        internal static LimitesDoPc Limites() => LimitesDoPc.Ler(Resources.Load<TextAsset>("Dados/conferir-pc").text);

        [Test]
        public void Classifica_InclusiveNosLimites()
        {
            var limites = new LimitesDoPc { SegundosBom = 2, SegundosLento = 5 };
            Assert.AreEqual(ResultadoDoPc.Bom, limites.Classificar(0.4));
            Assert.AreEqual(ResultadoDoPc.Bom, limites.Classificar(2));
            Assert.AreEqual(ResultadoDoPc.Lento, limites.Classificar(2.01));
            Assert.AreEqual(ResultadoDoPc.Lento, limites.Classificar(5));
            Assert.AreEqual(ResultadoDoPc.NaoCabe, limites.Classificar(5.01));
        }

        // As duas velocidades medidas em docs/tecnico/motor.md: LLM inteira na placa e com parte na CPU. 0,2 s até a primeira parte.
        [TestCase(70, ResultadoDoPc.Bom)]
        [TestCase(8, ResultadoDoPc.NaoCabe)]
        public void OsLimitesDoJogo_SeparamOQueJaFoiMedido(double partesPorSegundo, ResultadoDoPc esperado)
        {
            var limites = Limites();
            Assert.AreEqual(esperado, limites.Classificar(0.2 + (limites.PartesPorResposta - 1) / partesPorSegundo));
        }

        [Test]
        public void LimitesForaDeOrdem_SaoRecusados()
        {
            var recusou = false;
            try { LimitesDoPc.Ler("{\"pergunta\":\"a\",\"partesPorResposta\":40,\"rodadas\":3,\"segundosBom\":5,\"segundosLento\":2,\"segundosDeCorte\":10}"); }
            catch (FormatException) { recusou = true; }
            Assert.IsTrue(recusou);
        }

        [Test]
        public void MedeDeNovo_SoSeAPlacaOuOModeloMudar()
        {
            var chave = ConferenciaDoPc.CriarChave("RTX 5060", "qwen.gguf");
            var guardada = ConferenciaDoPc.Ler(new ConferenciaDoPc { Chave = chave, Resultado = ResultadoDoPc.Lento, Segundos = 3.4, PartesPorSegundo = 12 }.Escrever());
            Assert.AreEqual(ResultadoDoPc.Lento, guardada.Resultado);
            Assert.IsFalse(ConferenciaDoPc.Falta(guardada, chave));
            Assert.IsTrue(ConferenciaDoPc.Falta(guardada, ConferenciaDoPc.CriarChave("RX 6600", "qwen.gguf")));
            Assert.IsTrue(ConferenciaDoPc.Falta(guardada, ConferenciaDoPc.CriarChave("RTX 5060", "maritaca.gguf")));
        }

        [TestCase("")]
        [TestCase(null)]
        [TestCase("{estragado")]
        [TestCase("{\"resultado\":\"Inexistente\"}")]
        public void GuardadaIlegivel_MedeDeNovo(string texto) => Assert.IsTrue(ConferenciaDoPc.Falta(ConferenciaDoPc.Ler(texto), "a"));

        [Test]
        public void TodoAvisoDoJogo_ENomeadoNoDiagnostico()
        {
            // Falhar aqui não é vazamento: o texto só sai como cortado. É para o suporte saber o que houve.
            foreach (var arquivo in Directory.GetFiles("Assets/TribunalZureta/Jogo", "*.cs", SearchOption.AllDirectories))
                foreach (System.Text.RegularExpressions.Match aviso in System.Text.RegularExpressions.Regex.Matches(File.ReadAllText(arquivo), "Debug\\.Log(?:Warning|Error)\\(\\$?\"([^\"{]+)"))
                    StringAssert.DoesNotStartWith(ErroSemConversa.Cortado, ErroSemConversa.Resumir(aviso.Groups[1].Value, "", false), $"{aviso.Groups[1].Value} em {arquivo}: acrescente em ErroSemConversa.Avisos.");
        }
    }
}
