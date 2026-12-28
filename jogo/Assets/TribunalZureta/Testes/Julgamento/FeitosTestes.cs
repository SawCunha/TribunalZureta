using System;
using System.IO;
using System.Linq;
using NUnit.Framework;

namespace TribunalZureta.Testes
{
    /// <summary>O que o julgamento conta às conquistas, sem fixar em que fala cada coisa acontece.</summary>
    public class FeitosTestes
    {
        private const string Pombo = "02-pombo-aluguel", Meias = "05-meias-diferentes"; // o segundo não tem Pena Suprema
        private const string Incisorio = "incisorio-virgulus", Dramelio = "dramelio-faniquito";
        private const string Neutra = "Nada a declarar";

        private static RegrasDoTribunal Regras() => RegrasDoTribunal.Ler(File.ReadAllText("Assets/TribunalZureta/Resources/Dados/regras-do-tribunal.json"));

        private static Julgamento Novo(string juiz = Incisorio, string caso = Pombo) =>
            Julgamento.Abrir(Regras(), new DiarioDoJulgamento { CasoId = caso, JuizId = juiz, Papel = Papel.Bandido, Depoimento = "Contra 1", Semente = 1 });

        private static void Passar(Julgamento j)
        {
            j.Jogar(Neutra, Jogada.Improvisar);
            j.Reagir(ReacaoDoJuiz.Indiferente);
        }

        /// <summary>Espera as provas e os depoimentos aparecerem e faz todas as boas jogadas.</summary>
        private static void Convencer(Julgamento j)
        {
            for (var i = 0; !(j.OcultaDepos && j.EventosAteAqui.Any(e => e.Tipo == TipoDeEvento.Depoimento)); i++)
            {
                Assert.Less(i, 100, "Alguém não depôs.");
                Passar(j);
            }
            foreach (var jogada in new[] { Jogada.ApontarContradicao, Jogada.DesmentirOculta, Jogada.ContarSegredo, Jogada.UsarProvaVerdadeira, Jogada.UsarProvaVerdadeira })
                j.Jogar(Neutra, jogada);
        }

        /// <summary>Vai até o fim sem mudar mais nada, aceitando a pena.</summary>
        private static ResultadoJulgamento Terminar(Julgamento j)
        {
            for (var i = 0; j.Fase != Fase.Encerrado; i++)
            {
                Assert.Less(i, 100, "O julgamento não terminou.");
                if (j.Fase == Fase.DefesaRecusada) j.RecusarDefesa();
                else if (j.Fase == Fase.Sentenca) j.AceitarPena();
                else if (j.Fase == Fase.PenaSuprema) j.PedirDesculpa(Neutra);
                else Passar(j);
            }
            return j.Resultado();
        }

        /// <summary>O silêncio gasta a paciência sem mexer no humor nem gastar a fala.</summary>
        private static void Calar(Julgamento j, Func<Julgamento, bool> ate)
        {
            for (var i = 0; !ate(j); i++)
            {
                Assert.Less(i, 100, "A paciência não acabou.");
                j.Silenciar();
            }
        }

        [Test]
        public void ContradicaoESegredo_VaoParaOResultado()
        {
            var j = Novo();
            Convencer(j);
            j.Jogar(Neutra, Jogada.ApontarContradicao); // repetida não vale
            var r = Terminar(j);
            Assert.AreEqual((Veredito.Absolvido, 1, true, true), (r.Veredito, r.ContradicoesApontadas, r.ContouSegredo, r.SemOfensa));
            Assert.AreEqual((false, false, false, 0), (r.PorUmFio, r.UsouRegraInventada, r.SessaoEncerrada, r.Panes));

            var calado = Terminar(Novo());
            Assert.AreEqual((0, false), (calado.ContradicoesApontadas, calado.ContouSegredo));
        }

        [Test]
        public void SemOfensa_CaiComOfensa_PalavraProibida_OuConsulta_MesmoSoComAviso()
        {
            foreach (var falta in new Action<Julgamento>[]
            {
                j => j.Jogar(Neutra, Jogada.Ofender),
                j => j.Jogar("Mas o pombo é um senhor.", Jogada.UsarProvaVerdadeira), // artigo 1
                j => j.ConsultarRegulamento()
            })
            {
                var j = Novo();
                falta(j);
                Assert.IsFalse(Terminar(j).SemOfensa);
            }
        }

        [Test]
        public void PorUmFio_ComOJuizNoUltimoAviso()
        {
            var j = Novo(Dramelio);
            Convencer(j);
            Calar(j, x => x.UltimoAviso);
            var r = Terminar(j);
            Assert.AreEqual((Veredito.Absolvido, true, false), (r.Veredito, r.PorUmFio, r.SessaoEncerrada));
        }

        [Test]
        public void SessaoEncerrada_NaoEPorUmFio_EContinuaValendoNoRecurso()
        {
            var j = Novo(Dramelio, Meias);
            Passar(j);
            Calar(j, x => x.JuizEncerrou);
            j.RecusarDefesa();
            j.Recorrer(Recurso.Reducao);
            Assert.IsFalse(j.JuizEncerrou);
            var r = Terminar(j);
            Assert.AreEqual((true, false), (r.SessaoEncerrada, r.PorUmFio));
        }

        [Test]
        public void Pane_ContaUmaPorJuiz()
        {
            var j = Novo();
            j.Jogar("Artigo 66", Jogada.CitarArtigo, new Citacao(66, 66, false));
            j.Jogar("Artigo 61", Jogada.CitarArtigo, new Citacao(61, 61, false));
            Assert.AreEqual(1, Terminar(j).Panes);
        }

        [Test]
        public void JulgamentoContinuado_ContaOMesmoQueUmInteiro()
        {
            var j = Novo();
            j.ConsultarRegulamento();
            j.Jogar("Artigo 66", Jogada.CitarArtigo, new Citacao(66, 66, false));
            Convencer(j);
            Calar(j, x => x.UltimoAviso);

            var continuado = Julgamento.Abrir(Regras(), j.Diario());
            var (inteiro, partido) = (Terminar(j), Terminar(continuado));
            Assert.AreEqual(inteiro.Id, partido.Id, "Terminar os dois não pode contar em dobro.");
            Assert.AreEqual((1, true, false, true, 1), (partido.ContradicoesApontadas, partido.ContouSegredo, partido.SemOfensa, partido.PorUmFio, partido.Panes));
            foreach (var campo in typeof(ResultadoJulgamento).GetProperties()) Assert.AreEqual(campo.GetValue(inteiro), campo.GetValue(partido), campo.Name);
        }
    }
}
