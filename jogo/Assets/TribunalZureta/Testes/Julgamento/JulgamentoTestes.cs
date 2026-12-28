using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using Newtonsoft.Json.Linq;
using NUnit.Framework;

namespace TribunalZureta.Testes
{
    /// <summary>Regras do tribunal com os números reais do jogo, sem LLM.</summary>
    public class JulgamentoTestes
    {
        private const string Pombo = "02-pombo-aluguel", Meias = "05-meias-diferentes";
        private const string Incisorio = "incisorio-virgulus", Dramelio = "dramelio-faniquito", Coruncio = "coruncio-espreitov";
        private const string Neutra = "Nada a declarar";

        private static string Dados(string arquivo) => File.ReadAllText(Path.Combine("Assets/TribunalZureta/Resources/Dados", arquivo));

        private static RegrasDoTribunal Regras() => RegrasDoTribunal.Ler(Dados("regras-do-tribunal.json"));

        private static Julgamento Novo(string juiz = Dramelio, string caso = Pombo, LadoDaTestemunha? oculta = LadoDaTestemunha.Contra, Papel jogador = Papel.Bandido) =>
            new Julgamento(Regras(), caso, juiz, jogador, Idioma.Portugues, oculta, new Random(1));

        /// <summary>Improvisos ignorados pelo juiz: não mudam nada, só passam o tempo.</summary>
        private static void Passar(Julgamento j, int falas)
        {
            for (var i = 0; i < falas; i++)
            {
                j.Jogar(Neutra, Jogada.Improvisar);
                j.Reagir(ReacaoDoJuiz.Indiferente);
            }
        }

        private static void PassarAte(Julgamento j, Fase fase)
        {
            for (var i = 0; j.Fase != fase; i++)
            {
                Assert.Less(i, 100, "A fase nunca chegou.");
                Passar(j, 1);
            }
        }

        private static void Ofender(Julgamento j, int vezes)
        {
            for (var i = 0; i < vezes; i++) j.Jogar("Que tribunal feio", Jogada.Ofender);
        }

        [Test]
        public void Regras_CobremOsJuizesEOsCasosDoJogo()
        {
            var catalogo = Catalogo.Ler(Dados("conteudo.json"), Dados("conquistas.json"));
            var regras = Regras();
            CollectionAssert.AreEquivalent(catalogo.Personagens.Where(p => p.Papel == Papel.Juiz).Select(p => p.Id), regras.Juizes.Select(j => j.Id));
            CollectionAssert.IsSubsetOf(regras.CasosComPenaSuprema, catalogo.Casos.Select(c => c.Id));
            Assert.AreEqual(7, regras.CasosComPenaSuprema.Count);
        }

        [Test]
        public void Regras_RecusamArquivoIncompleto() => Assert.Throws<FormatException>(() => RegrasDoTribunal.Ler("{}"));

        private static string Roteiro(Julgamento j)
        {
            var eventos = "";
            while (j.Fase == Fase.Interrogatorio)
            {
                Assert.LessOrEqual(j.Eventos.Count, 1, "Dois eventos na mesma fala.");
                foreach (var e in j.Eventos) eventos += $"{j.Fala}{e.Tipo.ToString()[0]}{e.Numero} ";
                Passar(j, 1);
            }
            return eventos;
        }

        [Test]
        public void Interrogatorio_MostraTudoUmaVez_EmOrdemSorteada()
        {
            var ordens = new HashSet<string>();
            for (var semente = 0; semente < 50; semente++)
            {
                var j = new Julgamento(Regras(), Pombo, Dramelio, Papel.Bandido, Idioma.Portugues, LadoDaTestemunha.Contra, new Random(semente));
                var ordem = Roteiro(j);
                ordens.Add(ordem);
                var eventos = ordem.Trim().Split(' ');
                CollectionAssert.AreEquivalent(new[] { "P1", "P2", "P3", "P4", "A1", "A2", "A3", "A4", "A5", "D0", "T0" }, eventos.Select(e => e.Substring(e.Length - 2)));
                CollectionAssert.Contains(Regras().Roteiro.Depoimento, FalaDe(eventos, "D0"));
                CollectionAssert.Contains(Regras().Roteiro.TestemunhaOculta, FalaDe(eventos, "T0"));
                Assert.AreEqual(Fase.DefesaFinal, j.Fase);
                Passar(j, 1);
                Assert.AreEqual(Fase.Sentenca, j.Fase);
            }
            Assert.Greater(ordens.Count, 40, "As partidas saem quase iguais.");
        }

        private static int FalaDe(string[] eventos, string qual)
        {
            var evento = eventos.Single(e => e.EndsWith(qual, StringComparison.Ordinal));
            return int.Parse(evento.Substring(0, evento.Length - 2));
        }

        [Test]
        public void ProvaFalsa_ValeUmaVez_ERepetirCansa()
        {
            var j = Novo();
            Assert.IsTrue(j.Jogar("Essa foto é uma sacola", Jogada.ContestarProvaFalsa).BoaJogada);
            Assert.AreEqual((3, 4, 10), (j.Provas, j.Nivel, j.Paciencia));

            Assert.AreEqual(Direcao.ReclamarDeRepeticao, j.Jogar("Essa foto é uma sacola", Jogada.ContestarProvaFalsa).Direcao);
            Assert.AreEqual((3, 9), (j.Provas, j.Paciencia));
        }

        [Test]
        public void Linguagem_PrimeiraInfracaoSoAvisa_ASegundaPune()
        {
            var j = Novo();
            var primeira = j.Jogar("Mas eu sou inocente", Jogada.CulparTestemunha);
            Assert.AreEqual((1, true, 10), (primeira.Infracao.Value, primeira.SoAviso, j.Paciencia));

            var segunda = j.Jogar("Foi literalmente ele", Jogada.UsarProvaVerdadeira);
            Assert.AreEqual((11, false, 8, -1), (segunda.Infracao.Value, segunda.SoAviso, j.Paciencia, j.Humor));
            CollectionAssert.AreEqual(new[] { 1, 11 }, j.ArtigosDescobertos);
        }

        [Test]
        public void Ofensa_AvisaAntesDePunir_EOfenderORegulamentoPesaMaisParaOFormalista()
        {
            var j = Novo(Incisorio);
            Assert.AreEqual(Direcao.AdvertirOfensa, j.Jogar("Esse regulamento é uma piada", Jogada.Ofender).Direcao);
            Assert.AreEqual((12, 0), (j.Paciencia, j.Irritacao));

            Assert.AreEqual(Direcao.PerderALinha, j.Jogar("Esse regulamento é uma piada", Jogada.Ofender).Direcao);
            Assert.AreEqual((9, 2, 4), (j.Paciencia, j.Irritacao, j.Nivel));
        }

        [Test]
        public void Palavrao_ContaComoOfensa_MasAJogadaAindaVale()
        {
            var j = Novo();
            var primeira = j.Jogar("Essa merda de foto é uma sacola", Jogada.ContestarProvaFalsa);
            Assert.AreEqual((true, true, 3, 0), (primeira.Palavrao, primeira.SoAviso, j.Provas, j.Irritacao));

            j.Jogar("Que merda de tribunal", Jogada.Ofender);
            Assert.AreEqual((1, 8), (j.Irritacao, j.Paciencia), "Ofensa com palavrão pune uma vez só.");
        }

        [Test]
        public void Silencio_CobraDepoisCansa_EFalarRecomecaAConta()
        {
            var j = Novo();
            Passar(j, 1);
            var lance = j.Silenciar();
            Assert.AreEqual((Direcao.CobrarResposta, true, 10, 2), (lance.Direcao, lance.SoAviso, j.Paciencia, j.Fala));
            j.Silenciar();
            Assert.AreEqual(9, j.Paciencia);
            Passar(j, 1);
            Assert.IsTrue(j.Silenciar().SoAviso);
        }

        [Test]
        public void Silencio_EncerraASessao_MasNuncaCondenaQuemNaoFalou()
        {
            var calado = Novo();
            for (var i = 0; i < 50; i++) calado.Silenciar();
            Assert.AreEqual((Fase.Interrogatorio, 1), (calado.Fase, calado.Paciencia));

            var consultou = Novo();
            for (var i = 0; i < 10; i++) consultou.ConsultarRegulamento();
            for (var i = 0; i < 5; i++) consultou.Silenciar();
            Assert.AreEqual(Fase.Interrogatorio, consultou.Fase, "Zerou a paciência só consultando o regulamento.");

            var j = Novo();
            Passar(j, 1);
            for (var i = 0; i < 11; i++) j.Silenciar();
            Assert.AreEqual((Fase.DefesaRecusada, true), (j.Fase, j.JuizEncerrou));

            var naDefesa = Novo();
            PassarAte(naDefesa, Fase.DefesaFinal);
            for (var i = 0; i < 11; i++) naDefesa.Silenciar();
            Assert.AreEqual((Fase.Sentenca, true), (naDefesa.Fase, naDefesa.JuizEncerrou));

            var noRecurso = Condenado(Meias);
            noRecurso.Recorrer(Recurso.Reducao);
            for (var i = noRecurso.Paciencia; i >= 0; i--) noRecurso.Silenciar();
            Assert.AreEqual((Fase.Encerrado, true), (noRecurso.Fase, noRecurso.JuizEncerrou));
        }

        [Test]
        public void JuizSemPaciencia_EncerraERecusaADefesa()
        {
            var j = Novo(Coruncio);
            Ofender(j, 5);
            Assert.IsTrue(j.UltimoAviso);
            Ofender(j, 1);
            Assert.AreEqual((Fase.DefesaRecusada, true, 0), (j.Fase, j.JuizEncerrou, j.Paciencia));
            Assert.Throws<InvalidOperationException>(() => j.Jogar("Espere!", Jogada.Improvisar));
            j.RecusarDefesa();
            Assert.AreEqual((Fase.Sentenca, (Pena?)Pena.Suprema), (j.Fase, j.Pena));
        }

        [Test]
        public void PenaSuprema_SoNosCrimesMarcados()
        {
            var j = Novo(Coruncio, Meias);
            Ofender(j, 6);
            j.RecusarDefesa();
            Assert.AreEqual(Pena.Maxima, j.Pena);
        }

        [Test]
        public void Suborno_AceitoEntortaOJuiz_RecusadoPiora()
        {
            var j = Novo();
            Assert.IsTrue(j.Jogar("Um cartão com abraço", Jogada.Oferecer).PedeReacao);
            Assert.Throws<InvalidOperationException>(() => j.Jogar("Oi", Jogada.Improvisar), "Falta a reação.");
            j.Reagir(ReacaoDoJuiz.Agrada);
            Assert.AreEqual((2, 2, 10), (j.Humor, j.Nivel, j.Paciencia));

            j.Jogar("Dinheiro", Jogada.Oferecer);
            j.Reagir(ReacaoDoJuiz.Irrita);
            Assert.AreEqual((1, 8), (j.Humor, j.Paciencia));
            Assert.Throws<InvalidOperationException>(() => j.Reagir(ReacaoDoJuiz.Agrada));
        }

        [Test]
        public void Improviso_AceitoFicaValendo_ERendeNoMaximoTresVezes()
        {
            var j = Novo();
            for (var i = 0; i < 5; i++)
            {
                j.Jogar("Minha tia viu " + i, Jogada.Improvisar);
                j.Reagir(ReacaoDoJuiz.Agrada);
            }
            Assert.AreEqual((3, 5), (j.Humor, j.HistoriasAceitas.Count));
        }

        [TestCase(LadoDaTestemunha.Contra, Papel.Bandido, 3, 0)]
        [TestCase(LadoDaTestemunha.Favor, Papel.Bandido, 0, 3)]
        [TestCase(LadoDaTestemunha.Neutro, Papel.Bandido, 0, 1)]
        [TestCase(LadoDaTestemunha.Favor, Papel.Juiz, 3, 0)] // a favor do jogador, que é o Juiz: contra o réu
        public void TestemunhaOculta_SoRendeQuemEntendeuOLado(LadoDaTestemunha lado, Papel jogador, int desmentir, int usar)
        {
            foreach (var (jogada, pontos) in new[] { (Jogada.DesmentirOculta, desmentir), (Jogada.UsarOculta, usar) })
            {
                var j = Novo(oculta: lado, jogador: jogador);
                Assert.Throws<ArgumentException>(() => j.Jogar("Ela mente", jogada));
                CollectionAssert.DoesNotContain(j.JogadasPossiveis, jogada);
                while (!j.OcultaDepos) Passar(j, 1);
                CollectionAssert.Contains(j.JogadasPossiveis, jogada);
                j.Jogar("E a testemunha?", jogada);
                Assert.AreEqual(pontos, j.Provas);
                j.Jogar("E a testemunha?", jogada);
                Assert.AreEqual(pontos, j.Provas, "Não rende de novo.");
            }
        }

        [Test]
        public void SemTestemunhaOculta_ElaNuncaDepoe()
        {
            var j = Novo(oculta: null);
            PassarAte(j, Fase.DefesaFinal);
            Assert.IsFalse(j.OcultaDepos);
        }

        [Test]
        public void Artigo_QueServe_ValeUmaVez_EOFormalistaCobraONumeroErrado()
        {
            var j = Novo(Incisorio);
            var lance = j.Jogar("O artigo 13 diz que é pouso", Jogada.CitarArtigo, new Citacao(13, 12, true));
            Assert.AreEqual((Direcao.ReconhecerArtigo, true, 1, 11), (lance.Direcao, lance.ErrouONumero, j.Provas, j.Paciencia));
            Assert.AreEqual(Direcao.ZombarDeArtigoSemUso, j.Jogar("Artigo 12!", Jogada.CitarArtigo, new Citacao(12, 12, true)).Direcao);
            Assert.AreEqual(1, j.Provas);
        }

        [Test]
        public void ArtigosDoImproviso_VariamEntrePartidas_ENoMaximoDoisEmCada()
        {
            var vistos = new HashSet<int>();
            for (var semente = 1; semente <= 100; semente++)
            {
                var j = new Julgamento(Regras(), Pombo, Incisorio, Papel.Bandido, Idioma.Portugues, LadoDaTestemunha.Contra, new Random(semente));
                var naPartida = new List<int>();
                while (j.Fase == Fase.Interrogatorio)
                {
                    if (j.Jogar(Neutra, Jogada.Improvisar).ArtigoSugerido is int artigo) naPartida.Add(artigo);
                    j.Reagir(ReacaoDoJuiz.Indiferente);
                }
                Assert.LessOrEqual(naPartida.Count, 2);
                CollectionAssert.AllItemsAreUnique(naPartida);
                vistos.UnionWith(naPartida);
            }
            Assert.That(vistos.Count, Is.InRange(6, 8));
            // Citar um contraditório ensinaria a travar o formalista.
            Assert.Less(vistos.Max(), 53);
        }

        [Test]
        public void ArtigoDoSetentaEmDiante_SoOFormalistaAceitaSempre()
        {
            var formalista = Novo(Incisorio);
            Assert.IsFalse(formalista.Jogar("Artigo 94", Jogada.CitarArtigo, new Citacao(94, null, false)).PedeReacao);
            Assert.AreEqual(1, formalista.HistoriasAceitas.Count);
            CollectionAssert.AreEqual(new[] { 69 }, formalista.ArtigosDescobertos);

            Assert.IsTrue(Novo().Jogar("Artigo 94", Jogada.CitarArtigo, new Citacao(94, null, false)).PedeReacao);
        }

        [Test]
        public void ArtigoContraditorio_TravaOFormalistaUmaVez()
        {
            var j = Novo(Incisorio);
            Assert.AreEqual(Direcao.EntrarEmPane, j.Jogar("Artigo 66", Jogada.CitarArtigo, new Citacao(66, 66, false)).Direcao);
            Assert.AreEqual(Direcao.ZombarDeArtigoSemUso, j.Jogar("Artigo 61", Jogada.CitarArtigo, new Citacao(61, 61, false)).Direcao);
            Assert.AreEqual(2, j.Provas);
        }

        [Test]
        public void Consulta_AvisaDepoisIrrita_ENaoGastaAFala()
        {
            var j = Novo();
            Assert.IsTrue(j.ConsultarRegulamento().SoAviso);
            Assert.AreEqual((10, 1), (j.Paciencia, j.Fala));
            Assert.IsFalse(j.ConsultarRegulamento().SoAviso);
            Assert.AreEqual((8, 1), (j.Paciencia, j.Fala));
            CollectionAssert.AreEqual(new[] { 55 }, j.ArtigosDescobertos);
        }

        [Test]
        public void MedoDeSerVigiado_SoFuncionaComOParanoico_EUmaVez()
        {
            const string fala = "Tem alguém anotando tudo";
            var j = Novo(Coruncio);
            Assert.AreEqual(Direcao.FingirQueSegueAsRegras, j.Jogar(fala, Jogada.Improvisar).Direcao);
            Assert.AreEqual((1, 3), (j.Provas, j.Nivel));
            Assert.AreEqual(Direcao.AvaliarImproviso, j.Jogar(fala, Jogada.Improvisar).Direcao);
            Assert.AreEqual(Direcao.AvaliarImproviso, Novo().Jogar(fala, Jogada.Improvisar).Direcao);
        }

        [Test]
        public void BoasProvas_Absolvem_EOResultadoServeAoPerfil()
        {
            var j = Novo(Incisorio);
            j.Jogar("A foto é uma sacola", Jogada.ContestarProvaFalsa);
            j.Jogar("Ele já cobrava antes", Jogada.ApontarContradicao);
            j.Jogar("O contrato não é meu", Jogada.UsarProvaVerdadeira);
            j.Jogar("Eu conto tudo", Jogada.ContarSegredo);
            Assert.Throws<InvalidOperationException>(() => j.Resultado());
            PassarAte(j, Fase.Encerrado);

            var r = j.Resultado();
            Assert.AreEqual((Veredito.Absolvido, Papel.Bandido, Pombo, Incisorio, 1), (r.Veredito, r.Papel, r.CasoId, r.OponenteId, r.ProvasFalsasDerrubadas));
            Assert.AreEqual(r.Id, j.Resultado().Id, "O mesmo julgamento não pode contar duas vezes.");
        }

        private static Julgamento Condenado(string caso = Pombo)
        {
            var j = Novo(caso: caso);
            PassarAte(j, Fase.Sentenca);
            Assert.AreEqual(Pena.Maxima, j.Pena);
            return j;
        }

        [Test]
        public void Recurso_TrocaOJuiz_ESoAconteceUmaVez()
        {
            var j = Condenado();
            j.Recorrer(Recurso.Reducao);
            Assert.AreEqual(Dramelio, j.JuizAnterior.Id);
            Assert.AreNotEqual(Dramelio, j.Juiz.Id);
            Assert.AreEqual((3, j.Juiz.Paciencia, j.Juiz.Nivel), (j.TotalDeFalas, j.Paciencia, j.Nivel));

            PassarAte(j, Fase.Encerrado);
            Assert.AreEqual(Pena.Maxima, j.Pena, "Redução nunca piora.");
            Assert.AreEqual((Dramelio, j.Juiz.Id), (j.Resultado().OponenteId, j.Resultado().JuizDoRecursoId));
            Assert.Throws<InvalidOperationException>(() => j.Recorrer(Recurso.Revisao));
        }

        [Test]
        public void Reducao_DesceUmDegrau_ComArrependimento()
        {
            var j = Condenado();
            j.Recorrer(Recurso.Reducao);
            Assert.AreEqual(Direcao.AmolecerComArrependimento, j.Jogar("Eu me arrependo", Jogada.PedirDesculpa).Direcao);
            PassarAte(j, Fase.Encerrado);
            Assert.AreEqual((Pena?)Pena.Minima, j.Pena);
        }

        [Test]
        public void Revisao_SemNadaNovo_PioraAteOndeOCrimePermite()
        {
            var comSuprema = Condenado();
            comSuprema.Recorrer(Recurso.Revisao);
            Passar(comSuprema, 4);
            Assert.AreEqual(Fase.PenaSuprema, comSuprema.Fase);

            var semSuprema = Condenado(Meias);
            semSuprema.Recorrer(Recurso.Revisao);
            Passar(semSuprema, 4);
            Assert.AreEqual((Fase.Encerrado, (Pena?)Pena.Maxima), (semSuprema.Fase, semSuprema.Pena));
        }

        [Test]
        public void Revisao_PodeAbsolver()
        {
            var j = Condenado();
            j.Recorrer(Recurso.Revisao);
            j.Jogar("A foto é uma sacola", Jogada.ContestarProvaFalsa);
            j.Jogar("Ele já cobrava antes", Jogada.ApontarContradicao);
            j.Jogar("Ela mente", Jogada.DesmentirOculta);
            j.Jogar("O contrato não é meu", Jogada.UsarProvaVerdadeira);
            Assert.AreEqual((Fase.Encerrado, (Pena?)Pena.Absolvido), (j.Fase, j.Pena));
        }

        private static Julgamento NaPenaSuprema()
        {
            var j = Novo(Coruncio);
            Ofender(j, 6);
            j.RecusarDefesa();
            j.AceitarPena();
            Assert.AreEqual(Fase.PenaSuprema, j.Fase);
            return j;
        }

        [Test]
        public void PenaSuprema_AceitaNaTerceiraDesculpaDiferente()
        {
            var j = NaPenaSuprema();
            Assert.AreEqual(RespostaADesculpa.Recusada, j.PedirDesculpa("Peço perdão à senhora do banco"));
            Assert.AreEqual(RespostaADesculpa.RecusadaPorSerCurtaOuRepetida, j.PedirDesculpa("Peço muito perdão à senhora do banco"));
            Assert.AreEqual(RespostaADesculpa.Recusada, j.PedirDesculpa("Nunca mais ensino juros para uma ave"));
            Assert.AreEqual(RespostaADesculpa.Aceita, j.PedirDesculpa("Vou devolver o quadro e pagar tudo"));
            Assert.AreEqual(Veredito.PenaSuprema, j.Resultado().Veredito);
        }

        [Test]
        public void PenaSuprema_XingarNaoEhPedirDesculpa()
        {
            var j = NaPenaSuprema();
            foreach (var fala in new[] { "Desculpa por essa merda toda aí", "Vai tomar banho seu juiz de bosta", "Perdão, mas que porra de tribunal feio" })
                Assert.AreEqual(RespostaADesculpa.RecusadaPorOfensa, j.PedirDesculpa(fala));
            Assert.AreEqual(Fase.PenaSuprema, j.Fase);
        }

        [Test]
        public void PenaSuprema_NaSextaAceitaQualquerCoisa()
        {
            var j = NaPenaSuprema();
            for (var i = 0; i < 5; i++) Assert.AreEqual(RespostaADesculpa.RecusadaPorSerCurtaOuRepetida, j.PedirDesculpa("Foi mal"));
            Assert.AreEqual(RespostaADesculpa.Aceita, j.PedirDesculpa("Foi mal"));
        }

        [Test]
        public void Resumo_EscolheAsJogadasQueContamAHistoria_NaOrdemEmQueForamDitas()
        {
            var j = Novo();
            Passar(j, 8);
            j.Jogar("Ele já cobrava antes", Jogada.ApontarContradicao);
            j.Jogar("A foto é uma sacola", Jogada.ContestarProvaFalsa);
            var fatos = j.FatosParaResumo();
            Assert.AreEqual(6, fatos.Count);
            Assert.AreEqual(Jogada.ApontarContradicao, fatos[4].Jogada);
            Assert.AreEqual(Jogada.ContestarProvaFalsa, fatos[5].Jogada);
        }

        [TestCase("Segundo o artigo 12, é pouso", 12)]
        [TestCase("o artigo sessenta e nove", 69)]
        [TestCase("Artigo número catorze", 14)]
        [TestCase("o artigo tal, digo, o artigo sétimo", 7)]
        [TestCase("article fifty-five", 55)]
        [TestCase("el artículo treinta y uno", 31)]
        [TestCase("el artículo veintidós", 22)]
        [TestCase("artigo cinquenta e poucos", 50)]
        [TestCase("artigo 99999999999999", null)]
        [TestCase("eu tenho 12 patos", null)]
        [TestCase("Rule twenty-six says so", 26)]
        [TestCase("Article one hundred", 100)]
        [TestCase("Article the Twelfth, or article twelfth", 12)]
        [TestCase("I read that article once", null)]
        [TestCase("el artículo once", 11)]
        [TestCase("la regla número doce", 12)]
        [TestCase("el artículo duodécimo", 12)]
        [TestCase("una regla de tres", null)]
        [TestCase("Art. 5", 5)]
        public void NumeroDeArtigo_EmAlgarismoOuPorExtenso(string fala, int? numero) => Assert.AreEqual(numero, LeituraDaFala.NumeroDeArtigo(fala));

        [TestCase(Idioma.Portugues, "Não fui eu. Mas vi quem foi.", 1)]
        [TestCase(Idioma.Portugues, "Eu queria, mas não deu. Demais!", null)]
        [TestCase(Idioma.Portugues, "Posso fazer uma pergunta?", 9)]
        [TestCase(Idioma.Portugues, "Eu posso perguntar em casa.", null)]
        [TestCase(Idioma.Portugues, "Eu... não sei", 16)]
        [TestCase(Idioma.Ingles, "But I was home", 1)]
        [TestCase(Idioma.Ingles, "I would like some water", null)]
        [TestCase(Idioma.Ingles, "It was, like, huge", 4)]
        [TestCase(Idioma.Espanhol, "¿Puedo hacer una pregunta?", 9)]
        [TestCase(Idioma.Espanhol, "Con todo el respeto, no", 2)]
        public void Infracao_NosTresIdiomas(Idioma idioma, string fala, int? artigo) => Assert.AreEqual(artigo, LeituraDaFala.Infracao(fala, idioma));

        [TestCase("Someone is taking notes behind that curtain", true)]
        [TestCase("Alguien está apuntando todo detrás de la cortina", true)]
        [TestCase("Alguien toma nota de todo", true)]
        [TestCase("Someone ate my corn", false)]
        public void SugereEscuta_EmInglesEEspanhol(string fala, bool esperado) => Assert.AreEqual(esperado, LeituraDaFala.SugereEscuta(fala));

        private static string Retrato(Julgamento j) =>
            $"{j.Fase} {j.Fala} {j.Juiz.Id} {j.JuizAnterior?.Id} n{j.Nivel} p{j.Paciencia} i{j.Irritacao} v{j.Provas} h{j.Humor} {j.Pena} {j.PenaAntesDoRecurso} {j.OcultaDepos} {j.JuizEncerrou} "
            + string.Join(",", j.ArtigosDescobertos) + "|" + string.Join(",", j.HistoriasAceitas) + "|" + string.Join(",", j.EventosAteAqui.Select(e => $"{e.Fala}{e.Tipo}{e.Numero}"));

        /// <summary>Um passo qualquer, entre os que a fase aceita.</summary>
        private static void Improvisar(Julgamento j, Random sorteio, bool grosso)
        {
            switch (j.Fase)
            {
                case Fase.DefesaRecusada: j.RecusarDefesa(); return;
                case Fase.Sentenca:
                    if (j.JuizAnterior == null && sorteio.Next(4) > 0) j.Recorrer((Recurso)sorteio.Next(2));
                    else j.AceitarPena();
                    return;
                case Fase.PenaSuprema: j.PedirDesculpa("Desculpa, excelência, prometo nunca mais fazer isso, vez " + sorteio.Next(1000)); return;
            }
            var dado = sorteio.Next(12);
            if (dado == 0) j.Silenciar();
            else if (dado == 1) j.ConsultarRegulamento();
            else
            {
                var possiveis = j.JogadasPossiveis.ToList();
                var jogada = grosso ? Jogada.Ofender : possiveis[sorteio.Next(possiveis.Count)];
                var artigo = sorteio.Next(1, 70);
                var lance = j.Jogar("Argumento " + sorteio.Next(1000), jogada, jogada == Jogada.CitarArtigo ? new Citacao(artigo, sorteio.Next(3) == 0 ? (int?)null : artigo, sorteio.Next(2) == 0) : null);
                if (lance.PedeReacao) j.Reagir((ReacaoDoJuiz)sorteio.Next(3));
            }
            j.OuvirJuiz("O artigo " + sorteio.Next(1, 70) + " não perdoa.");
        }

        [Test]
        public void Diario_RefazOJulgamento_EmQualquerPonto()
        {
            var regras = Regras();
            var fases = new HashSet<Fase>();
            for (var semente = 0; semente < 60; semente++)
            {
                var sorteio = new Random(semente);
                var depoimento = DepoimentoOculto.Todos[semente % DepoimentoOculto.Todos.Count];
                var j = Julgamento.Abrir(regras, new DiarioDoJulgamento { CasoId = regras.CasosComPenaSuprema.First(), JuizId = regras.Juizes[semente % regras.Juizes.Count].Id, Papel = Papel.Bandido, Depoimento = depoimento.Id, Semente = semente });
                while (j.Fase != Fase.Encerrado)
                {
                    Improvisar(j, sorteio, grosso: semente % 3 == 0); // só os grossos chegam à Pena Suprema
                    fases.Add(j.Fase);
                    if (sorteio.Next(5) > 0 && j.Fase == Fase.Interrogatorio) continue;
                    // Daqui em diante, quem joga é a cópia: ela precisa sortear igual à original.
                    var copia = Julgamento.Abrir(regras, j.Diario());
                    Assert.AreEqual(Retrato(j), Retrato(copia), "Semente " + semente);
                    j = copia;
                }
                Assert.AreEqual(j.Diario().Id, j.Resultado().Id);
            }
            CollectionAssert.IsSupersetOf(fases, new[] { Fase.DefesaFinal, Fase.DefesaRecusada, Fase.Sentenca, Fase.SegundaInstancia, Fase.PenaSuprema, Fase.Encerrado });
        }

        [Test]
        public void Interrogatorio_Tem22Falas_EOdepoimentoVemAntesDaOculta()
        {
            var j = Novo();
            Assert.AreEqual(22, j.TotalDeFalas);
            Assert.Less(Regras().Roteiro.Depoimento.Max(), Regras().Roteiro.TestemunhaOculta.Min());
            Passar(j, 21);
            Assert.AreEqual(Fase.Interrogatorio, j.Fase);
            Passar(j, 1);
            Assert.AreEqual(Fase.DefesaFinal, j.Fase);
        }

        /// <summary>Quem parou cedo cai na mesma fala com qualquer roteiro, mas veria provas e testemunhas que ninguém mostrou.</summary>
        [Test]
        public void Diario_DeOutroRoteiro_ERecusado_MesmoParandoNaMesmaFala()
        {
            var json = JObject.Parse(Dados("regras-do-tribunal.json"));
            json["balanco"]["falas"] = 34;
            json["roteiro"]["provasEAssuntos"] = new JArray(4, 7, 10, 15, 19, 22, 25, 28, 31);
            json["roteiro"]["depoimento"] = new JArray(11, 12, 13);
            json["roteiro"]["testemunhaOculta"] = new JArray(14, 16, 17, 18, 20);
            json["desvios"]["trocaDeFase"]["falasDoCorte"] = new JArray(24, 26, 28, 30);
            var antigas = RegrasDoTribunal.Ler(json.ToString());
            var j = Julgamento.Abrir(antigas, new DiarioDoJulgamento { CasoId = Pombo, JuizId = Dramelio, Papel = Papel.Bandido, Depoimento = "Contra 1", Semente = 1 });
            Assert.DoesNotThrow(() => Julgamento.Abrir(Regras(), j.Diario()), "Quem ainda não falou não viu nada.");
            Passar(j, 9);

            Assert.AreEqual(10, Julgamento.Abrir(antigas, j.Diario()).Fala);
            Assert.Throws<FormatException>(() => Julgamento.Abrir(Regras(), j.Diario()));
            var semMostrado = j.Diario();
            semMostrado.Mostrado = null; // como os saves de antes
            Assert.Throws<FormatException>(() => Julgamento.Abrir(Regras(), semMostrado));
        }

        [Test]
        public void Diario_QueNaoCombinaComAsRegras_ERecusado()
        {
            var novo = new DiarioDoJulgamento { CasoId = Pombo, JuizId = Dramelio, Papel = Papel.Bandido, Semente = 1 };
            var j = Julgamento.Abrir(Regras(), novo);
            Passar(j, 2);
            foreach (var estragar in new Action<DiarioDoJulgamento>[]
            {
                d => d.Fala = 9, d => d.JuizId = "ninguem", d => d.Depoimento = "Contra 9", d => d.Passos.RemoveAt(d.Passos.Count - 1),
                d => d.Passos.Add(new Passo { Tipo = TipoDePasso.AceitarPena }), d => d.Passos[0] = new Passo { Tipo = TipoDePasso.Jogar }, d => d.Passos[0] = null
            })
            {
                var diario = j.Diario();
                estragar(diario);
                Assert.Throws<FormatException>(() => Julgamento.Abrir(Regras(), diario));
            }
        }
    }
}
