using System;
using System.IO;
using System.Linq;
using NUnit.Framework;

namespace TribunalZureta.Testes
{
    public class PiorFalaTestes
    {
        private static RegrasDoTribunal Regras() => RegrasDoTribunal.Ler(File.ReadAllText("Assets/TribunalZureta/Resources/Dados/regras-do-tribunal.json"));

        [Test]
        public void Pior_OfensaDepoisSubornoDepoisHistoriaDepoisRepeticao_ENoEmpateAMaisLonga()
        {
            FalaMarcante Fala(string texto, Falta falta) => new FalaMarcante { Texto = texto, Falta = falta };
            var falas = new[]
            {
                Fala("Uma fala qualquer, bem comprida mesmo", Falta.Nenhuma), Fala("De novo", Falta.Repeticao), Fala("Um tio", Falta.HistoriaRecusada),
                Fala("Geleia", Falta.SubornoRecusado), Fala("Geleia de uva", Falta.SubornoRecusado), Fala("Seu bobo", Falta.Ofensa)
            };
            string Pior(Func<FalaMarcante, bool> serve = null) => FalasMarcantes.Pior(falas, serve)?.Texto;
            Assert.AreEqual("Seu bobo", Pior());
            Assert.AreEqual("Geleia de uva", Pior(f => f.Falta != Falta.Ofensa));
            Assert.AreEqual("Um tio", Pior(f => f.Falta < Falta.SubornoRecusado));
            Assert.AreEqual("De novo", Pior(f => f.Falta < Falta.HistoriaRecusada));
            Assert.IsNull(Pior(f => f.Falta == Falta.Nenhuma));
        }

        [Test]
        public void Listar_AnotaAFaltaDeCadaFala()
        {
            var j = Julgamento.Abrir(Regras(), new DiarioDoJulgamento { CasoId = "02-pombo-aluguel", JuizId = "dramelio-faniquito", Papel = Papel.Bandido, Depoimento = "Contra 1", Semente = 1 });
            void Dizer(string fala, Jogada jogada, ReacaoDoJuiz? reacao = null)
            {
                j.Jogar(fala, jogada);
                if (reacao != null) j.Reagir(reacao.Value);
            }
            Dizer("Eu estava em casa.", Jogada.Improvisar, ReacaoDoJuiz.Indiferente);
            Dizer("Trouxe geleia.", Jogada.Oferecer, ReacaoDoJuiz.Indiferente);
            Dizer("Eu nem conheço pombo.", Jogada.Improvisar, ReacaoDoJuiz.Irrita);
            Dizer("Que merda de história.", Jogada.Improvisar, ReacaoDoJuiz.Irrita);
            CollectionAssert.AreEqual(new[] { Falta.Nenhuma, Falta.SubornoRecusado, Falta.HistoriaRecusada, Falta.Ofensa },
                FalasMarcantes.Listar(Regras(), j.Diario(), new RespostaDoJuiz[0]).Select(f => f.Falta));
        }
    }
}
