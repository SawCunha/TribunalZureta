using System.Collections.Generic;
using System.IO;
using System.Linq;
using NUnit.Framework;

namespace TribunalZureta.Testes
{
    /// <summary>O que pode sair na ata, com os textos reais dos casos.</summary>
    public class AtaTestes
    {
        private const string Recursos = "Assets/TribunalZureta/Resources/", Pombo = "02-pombo-aluguel";
        private static readonly string[] Idiomas = { "pt-BR", "en", "es", "es-ES" };

        private static readonly RegrasDoTribunal Regras = RegrasDoTribunal.Ler(File.ReadAllText(Recursos + "Dados/regras-do-tribunal.json"));
        private static readonly TabelaDeTextos Tabela = TabelaDeTextos.Ler(File.ReadAllText(Recursos + "Dados/textos.json"));

        private static TextosDoCaso Caso(string id, string idioma) => TextosDoCaso.Ler(File.ReadAllText($"{Recursos}{TextosDoCaso.Caminho(id, idioma)}.json"), Regras);
        private static readonly Dictionary<(string, string), SigiloDoCaso> Prontos = new Dictionary<(string, string), SigiloDoCaso>();

        private static SigiloDoCaso Sigilo(string id = Pombo, string idioma = "pt-BR") => Prontos.TryGetValue((id, idioma), out var sigilo)
            ? sigilo : Prontos[(id, idioma)] = new SigiloDoCaso(Caso(id, idioma), Tabela.Todos(idioma), TodosOsCasos(idioma));

        private static IEnumerable<string> TodosOsCasos(string idioma) => Casos.Select(id => File.ReadAllText($"{Recursos}{TextosDoCaso.Caminho(id, idioma)}.json"));
        private static readonly List<string> Casos = Directory.GetDirectories(Recursos + "Casos").Select(Path.GetFileName).Where(n => char.IsDigit(n[0])).ToList();

        private static FalaMarcante Fala(string texto, string resposta = "Prossiga, réu.", Jogada jogada = Jogada.Improvisar, bool oculta = false) =>
            new FalaMarcante { Texto = texto, Resposta = resposta, Jogada = jogada, DepoisDaOculta = oculta, JuizId = "dramelio-faniquito" };

        [Test]
        public void NenhumSegredoNemBrecha_PassaEmNenhumCasoOuIdioma()
        {
            Assert.GreaterOrEqual(Casos.Count, 20);
            foreach (var idioma in Idiomas)
            foreach (var id in Casos)
            {
                var caso = Caso(id, idioma);
                var sigilo = Sigilo(id, idioma);
                foreach (var texto in caso.Provas.Select(p => p.Brecha).Concat(caso.Ocultas.SelectMany(o => o.Versoes.Values).Select(v => v.Chave)).Append(caso.Segredo).Append(caso.Brecha).Where(t => t != null))
                {
                    Assert.IsFalse(sigilo.PodeSair(Fala(texto)), $"{id} ({idioma}): {texto}");
                    Assert.IsFalse(sigilo.PodeSairAResposta(Fala("Nada.", texto)), $"{id} ({idioma}): {texto}");
                }
                // Quem é a testemunha oculta só pode passar se o texto público do caso já falar dele; depois do depoimento, nem "testemunha" passa.
                foreach (var oculta in caso.Ocultas) Assert.IsFalse(sigilo.PodeSair(Fala(oculta.Quem + ", testemunha, testigo, witness", oculta: true)), oculta.Quem);
            }
        }

        /// <summary>O filtro não pode ser tão duro que a ata saia sempre vazia.</summary>
        [TestCase("O senhor vai me condenar por uma coisa que o mundo inteiro faz todos os dias?", "Vou, e com muito gosto. O mundo inteiro não está nesta sala, réu.", "pt-BR")]
        [TestCase("Would you really convict me for something the whole world does every day?", "Gladly. The whole world is not standing in my courtroom.", "en")]
        [TestCase("¿De verdad me va a condenar por algo que todo el mundo hace todos los días?", "Con mucho gusto. Todo el mundo no está en esta sala.", "es")]
        public void ConversaComum_PassaEmQuaseTodoCaso(string fala, string resposta, string idioma)
        {
            var barrados = Casos.Where(id => !Sigilo(id, idioma).PodeSair(Fala(fala)) || !Sigilo(id, idioma).PodeSairAResposta(Fala(fala, resposta))).ToList();
            Assert.LessOrEqual(barrados.Count, 3, string.Join(", ", barrados));
        }

        [Test]
        public void JogadaQueResolveOCaso_NaoSai_MesmoComTextoInocente()
        {
            foreach (var jogada in new[] { Jogada.ContestarProvaFalsa, Jogada.ApontarContradicao, Jogada.UsarProvaVerdadeira, Jogada.ContarSegredo, Jogada.DesmentirOculta, Jogada.UsarOculta })
                Assert.IsFalse(Sigilo().PodeSair(Fala("Olhe bem isso aí, excelência.", jogada: jogada)), jogada.ToString());
        }

        [TestCase("Eu disse que isso é uma montagem!", "pt-BR")]
        [TestCase("Já foi descartada aquela foto.", "pt-BR")]
        [TestCase("That one is a fake.", "en")]
        [TestCase("Esa foto está trucada.", "es")]
        public void LembrarQueAProvaEFalsa_TambemEntrega(string texto, string idioma) => Assert.IsFalse(Sigilo(idioma: idioma).PodeSairAResposta(Fala("Oi.", texto)));

        [Test]
        public void Palavrao_NuncaSai_NemEscondido()
        {
            foreach (var texto in new[] { "Que merda de tribunal!", "Que mer\u200Bda de tribunal!", "Que MERDA!", "Puta que pariu, excelência." })
            {
                Assert.IsFalse(Sigilo().PodeSair(Fala(texto)), texto);
                Assert.IsFalse(Sigilo().PodeSairAResposta(Fala("Oi.", texto)), texto);
            }
        }

        [Test]
        public void Escolher_PrefereOParInteiro_DepoisSoAFala_DepoisNada()
        {
            var fina = Fala("Excelência, que toga elegante.", "Lisonja anotada.", Jogada.Elogiar);
            var suja = Fala("Que toga linda, mais que a do rei.", "Que merda de elogio.", Jogada.Elogiar);
            var comprida = Fala(string.Concat(Enumerable.Repeat("bela toga ", 40)), "Lisonja anotada.", Jogada.Elogiar);
            var ata = Escolher(comprida, suja, fina);
            Assert.AreEqual((fina.Texto, fina.Resposta, fina.JuizId), (ata.FalaDoReu, ata.RespostaDoJuiz, ata.JuizId));

            ata = Escolher(suja);
            Assert.AreEqual((suja.Texto, (string)null), (ata.FalaDoReu, ata.RespostaDoJuiz));
            ata = Escolher(Fala("Bela toga.", null)); // guardada antes desta versão
            Assert.AreEqual(("Bela toga.", (string)null), (ata.FalaDoReu, ata.RespostaDoJuiz));
            foreach (var nada in new[] { Escolher(), Escolher(Fala("Essa foto é falsa.")), Escolher(Fala(" \n\u200B ")) })
                Assert.AreEqual(((string)null, (string)null, (string)null), (nada.FalaDoReu, nada.RespostaDoJuiz, nada.JuizId));
        }

        [Test]
        public void TextoComprido_ECortadoNumaPalavra_ESaiNumaLinhaSo()
        {
            var ata = Escolher(Fala(string.Concat(Enumerable.Repeat("bela\ntoga\t", 60)), string.Concat(Enumerable.Repeat("a", 900))));
            Assert.That(ata.FalaDoReu.Length, Is.InRange(200, Ata.LetrasDoReu));
            StringAssert.EndsWith("toga…", ata.FalaDoReu.Replace("bela…", "toga…"));
            StringAssert.StartsWith("bela toga bela", ata.FalaDoReu);
            Assert.AreEqual(Ata.LetrasDoJuiz, ata.RespostaDoJuiz.Length, "Uma palavra sem fim também é cortada.");
        }

        private static Ata Escolher(params FalaMarcante[] falas) => Ata.Escolher(new List<FalaMarcante>(falas), Sigilo());
    }
}
