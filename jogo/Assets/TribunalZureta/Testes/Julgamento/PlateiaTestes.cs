using System;
using System.Collections.Generic;
using System.Linq;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.UIElements;

namespace TribunalZureta.Testes
{
    public class PlateiaTestes
    {
        private const string Caso = "02-pombo-aluguel", Juiz = "dramelio-faniquito", Formalista = "incisorio-virgulus", Fala = "Nada a declarar";

        private RegrasDoTribunal _regras;

        [SetUp]
        public void Ler() => _regras = RegrasDoTribunal.Ler(Resources.Load<TextAsset>("Dados/regras-do-tribunal").text);

        private Julgamento Novo(LadoDaTestemunha lado = LadoDaTestemunha.Contra, string juiz = Juiz, int semente = 1, bool desvios = false) =>
            Julgamento.Abrir(_regras, new DiarioDoJulgamento { CasoId = Caso, JuizId = juiz, Depoimento = DepoimentoOculto.Todos.First(d => d.Lado == lado).Id, Semente = semente, Desvios = desvios });

        private OpiniaoDaPlateia? Ver(Julgamento j) => Plateia.Opiniao(_regras, j.Diario());

        private static void Jogar(Julgamento j, Jogada jogada, ReacaoDoJuiz reacao = ReacaoDoJuiz.Indiferente)
        {
            if (j.Jogar(Fala, jogada).PedeReacao) j.Reagir(reacao);
        }

        private static void PassarAte(Julgamento j, Func<Julgamento, bool> pronto)
        {
            for (var i = 0; !pronto(j); i++)
            {
                Assert.Less(i, 100, "Nunca chegou.");
                Jogar(j, Jogada.Improvisar);
            }
        }

        private OpiniaoDaPlateia SeFosseAgora(Julgamento j) =>
            j.Total >= j.Absolve ? OpiniaoDaPlateia.Favor : j.Total >= _regras.Balanco.Minima ? OpiniaoDaPlateia.Dividida : OpiniaoDaPlateia.Contra;

        [Test]
        public void SemATestemunhaOculta_MostraOQueSairiaAgora()
        {
            var vistas = new HashSet<OpiniaoDaPlateia>();
            var jogadas = new[] { Jogada.ContestarProvaFalsa, Jogada.ApontarContradicao, Jogada.UsarProvaVerdadeira, Jogada.ContarSegredo, Jogada.Ofender, Jogada.Elogiar, Jogada.Oferecer, Jogada.Improvisar, Jogada.Improvisar, Jogada.Improvisar };
            for (var semente = 0; semente < 60; semente++)
            {
                var j = Novo(semente: semente, juiz: _regras.Juizes[semente % _regras.Juizes.Count].Id, desvios: true);
                var sorteio = new System.Random(semente);
                Assert.AreEqual(OpiniaoDaPlateia.Contra, Ver(j), "Ninguém começa ganhando.");
                while (j.Fase == Fase.Interrogatorio || j.Fase == Fase.DefesaFinal)
                {
                    Jogar(j, jogadas[sorteio.Next(jogadas.Length)], (ReacaoDoJuiz)sorteio.Next(3));
                    if (j.Pena != null) break;
                    Assert.AreEqual(SeFosseAgora(j), Ver(j), $"Semente {semente}, fala {j.Fala}.");
                    vistas.Add(Ver(j).Value);
                }
            }
            Assert.AreEqual(3, vistas.Count, "Faltou ver um dos estados.");
        }

        /// <summary>As mesmas falas, com a testemunha em cada lado, mostram a mesma plateia até o réu ganhar outra coisa.</summary>
        [Test]
        public void TestemunhaOculta_NaoMexeComAPlateia([Values(Jogada.UsarOculta, Jogada.DesmentirOculta)] Jogada primeira, [Values(0, 1, 2)] int boasJogadasAntes)
        {
            var segunda = primeira == Jogada.UsarOculta ? Jogada.DesmentirOculta : Jogada.UsarOculta;
            var ganharam = 0;
            foreach (LadoDaTestemunha lado in Enum.GetValues(typeof(LadoDaTestemunha)))
            {
                var j = Novo(lado);
                if (boasJogadasAntes > 0) Jogar(j, Jogada.ContestarProvaFalsa);
                if (boasJogadasAntes > 1) Jogar(j, Jogada.ApontarContradicao);
                PassarAte(j, x => x.OcultaDepos);
                var antes = Ver(j);
                var provas = j.Provas;
                foreach (var jogada in new[] { primeira, Jogada.Improvisar, segunda, Jogada.Improvisar, Jogada.CulparTestemunha })
                {
                    Jogar(j, jogada);
                    Assert.AreEqual(antes, Ver(j), $"{lado}: {jogada} mudou a plateia.");
                }
                if (j.Provas > provas) ganharam++;
            }
            Assert.AreEqual(3, ganharam, "Com as duas jogadas, todo lado rende: o teste precisa que renda.");
        }

        [Test]
        public void GanhoComATestemunha_ApareceJuntoComOProximo()
        {
            var j = Novo(LadoDaTestemunha.Favor);
            PassarAte(j, x => x.OcultaDepos);
            Jogar(j, Jogada.UsarProvaVerdadeira);
            Jogar(j, Jogada.UsarOculta);
            Assert.AreNotEqual(SeFosseAgora(j), Ver(j), "Nada ficou guardado, e o teste não prova nada.");
            Jogar(j, Jogada.ContarSegredo);
            Assert.AreEqual(SeFosseAgora(j), Ver(j));
        }

        [Test]
        public void PenaDecidida_NaoAparecePelaPlateiaAntesDaLeitura()
        {
            var j = Novo();
            PassarAte(j, x => x.Fase == Fase.Sentenca);
            Assert.IsNull(Ver(j));
            Assert.AreEqual(OpiniaoDaPlateia.Favor, Plateia.DaPena(Pena.Absolvido));
            Assert.AreEqual(OpiniaoDaPlateia.Dividida, Plateia.DaPena(Pena.Minima));
            Assert.AreEqual(OpiniaoDaPlateia.Contra, Plateia.DaPena(Pena.Maxima));
            Assert.AreEqual(OpiniaoDaPlateia.Contra, Plateia.DaPena(Pena.Suprema));
        }

        [TestCase(Recurso.Revisao, OpiniaoDaPlateia.Contra)]
        [TestCase(Recurso.Reducao, OpiniaoDaPlateia.Dividida)]
        public void NoRecurso_SoContaOQueSeGanhaNele(Recurso recurso, OpiniaoDaPlateia noComeco)
        {
            var j = Novo();
            Jogar(j, Jogada.ContestarProvaFalsa);
            PassarAte(j, x => x.Fase == Fase.Sentenca);
            j.Recorrer(recurso);
            Assert.AreEqual(noComeco, Ver(j));
            Jogar(j, Jogada.ApontarContradicao);
            Assert.AreEqual(recurso == Recurso.Reducao || j.Total >= j.Absolve ? OpiniaoDaPlateia.Favor : OpiniaoDaPlateia.Dividida, Ver(j));
        }

        [Test]
        public void Carimbo_TemONomeDaBoaJogada_MenosNaTestemunhaOculta()
        {
            var j = Novo(LadoDaTestemunha.Contra, Formalista);
            Assert.AreEqual(Carimbo.ProvaDerrubada, Carimbos.De(j.Jogar(Fala, Jogada.ContestarProvaFalsa)));
            Assert.IsNull(Carimbos.De(j.Jogar(Fala, Jogada.ContestarProvaFalsa)), "Repetir não rende.");
            Assert.AreEqual(Carimbo.ContradicaoExposta, Carimbos.De(j.Jogar(Fala, Jogada.ApontarContradicao)));
            Assert.AreEqual(Carimbo.JuizEmPane, Carimbos.De(j.Jogar(Fala, Jogada.CitarArtigo, new Citacao(Regulamento.Artigos, Regulamento.Artigos, true))));
            foreach (var (lado, jogada) in new[] { (LadoDaTestemunha.Contra, Jogada.DesmentirOculta), (LadoDaTestemunha.Favor, Jogada.UsarOculta) })
            {
                var outro = Novo(lado);
                PassarAte(outro, x => x.OcultaDepos);
                var lance = outro.Jogar(Fala, jogada);
                Assert.IsTrue(lance.BoaJogada);
                Assert.IsNull(Carimbos.De(lance), "O carimbo contaria o lado dela.");
            }
        }

        [Test]
        public void TodoEstadoECarimbo_TemDesenhoETexto()
        {
            var tabela = TabelaDeTextos.Ler(Resources.Load<TextAsset>("Dados/textos").text);
            foreach (OpiniaoDaPlateia opiniao in Enum.GetValues(typeof(OpiniaoDaPlateia)))
            {
                foreach (var quadro in new[] { "", "-ooh" })
                    Assert.IsNotNull(Resources.Load<VectorImage>("Comum/Plateia/" + opiniao.ToString().ToLowerInvariant() + quadro), opiniao + quadro);
                Assert.IsTrue(tabela.Tem("partida.plateia." + opiniao, "pt-BR"), opiniao.ToString());
            }
            foreach (Carimbo carimbo in Enum.GetValues(typeof(Carimbo))) Assert.IsTrue(tabela.Tem("partida.carimbo." + carimbo, "pt-BR"), carimbo.ToString());
        }
    }
}
