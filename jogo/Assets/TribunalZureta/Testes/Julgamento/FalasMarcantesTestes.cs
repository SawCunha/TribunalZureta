using System.IO;
using System.Linq;
using NUnit.Framework;

namespace TribunalZureta.Testes
{
    public class FalasMarcantesTestes
    {
        private static RegrasDoTribunal Regras() => RegrasDoTribunal.Ler(File.ReadAllText("Assets/TribunalZureta/Resources/Dados/regras-do-tribunal.json"));

        private static Julgamento Novo() => Julgamento.Abrir(Regras(), new DiarioDoJulgamento
            { CasoId = "02-pombo-aluguel", JuizId = "dramelio-faniquito", Papel = Papel.Bandido, Depoimento = "Contra 1", Semente = 1 });

        private static FalaMarcante Fala(string texto, Jogada jogada, bool ajudou = false) => new FalaMarcante { Texto = texto, Jogada = jogada, Ajudou = ajudou };

        [Test]
        public void Melhor_OlhaOQueAjudou_DepoisAJogada_DepoisOTamanho()
        {
            var falas = new[]
            {
                Fala("Uma história bem comprida", Jogada.Improvisar), Fala("Prova falsa", Jogada.ContestarProvaFalsa),
                Fala("Uma história", Jogada.Improvisar, true), Fala("Bela toga", Jogada.Elogiar, true), Fala("Que bela toga", Jogada.Elogiar, true)
            };
            Assert.AreEqual("Que bela toga", FalasMarcantes.Melhor(falas).Texto);
            Assert.AreEqual("Uma história", FalasMarcantes.Melhor(falas, f => f.Jogada != Jogada.Elogiar).Texto);
            Assert.AreEqual("Prova falsa", FalasMarcantes.Melhor(falas, f => !f.Ajudou).Texto);
            Assert.IsNull(FalasMarcantes.Melhor(falas, _ => false));
        }

        [Test]
        public void Listar_CasaCadaFalaComAResposta_MesmoComSilencioNoMeio()
        {
            var j = Novo();
            Assert.IsEmpty(FalasMarcantes.Listar(Regras(), j.Diario(), new RespostaDoJuiz[0]));
            var primeira = j.Acoes;
            j.Jogar("Uma história.", Jogada.Improvisar);
            j.Reagir(ReacaoDoJuiz.Indiferente);
            j.Silenciar();
            var segunda = j.Acoes;
            j.Jogar("A minha avó também é pombo.", Jogada.Improvisar);
            j.Reagir(ReacaoDoJuiz.Agrada);
            j.Jogar("Sem resposta.", Jogada.Improvisar);
            j.Reagir(ReacaoDoJuiz.Indiferente);

            var falas = FalasMarcantes.Listar(Regras(), j.Diario(), new[]
                { null, new RespostaDoJuiz { Acao = segunda, Texto = "Anote-se a avó." }, new RespostaDoJuiz { Acao = primeira, Texto = "Prossiga." }, new RespostaDoJuiz { Acao = 99, Texto = "Perdida" } });
            CollectionAssert.AreEqual(new[] { ("Uma história.", "Prossiga.", false), ("A minha avó também é pombo.", "Anote-se a avó.", true), ("Sem resposta.", null, false) },
                falas.Select(f => (f.Texto, f.Resposta, f.Ajudou)));
            Assert.IsTrue(falas.All(f => f.JuizId == "dramelio-faniquito" && !f.DepoisDaOculta));
            Assert.AreEqual("Anote-se a avó.", FalasMarcantes.Melhor(falas).Resposta);
        }
    }
}
