using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using Newtonsoft.Json;
using Newtonsoft.Json.Linq;
using NUnit.Framework;

namespace TribunalZureta.Testes
{
    /// <summary>O que impede a vitória fácil: jogada antes da hora, limite de cada partida, ajuda por derrota e suborno que rende cada vez menos.</summary>
    public class VitoriaTestes
    {
        private const string Pombo = "02-pombo-aluguel", Dramelio = "dramelio-faniquito", Incisorio = "incisorio-virgulus";
        private const int Falsa = 2;

        private static readonly Jogada[] DuasBoas = { Jogada.ContestarProvaFalsa, Jogada.ApontarContradicao };

        private static string Dados(string arquivo) => File.ReadAllText(Path.Combine("Assets/TribunalZureta/Resources/Dados", arquivo));
        private static RegrasDoTribunal Regras() => RegrasDoTribunal.Ler(Dados("regras-do-tribunal.json"));

        /// <summary>As regras do jogo com outros números no balanço.</summary>
        private static RegrasDoTribunal Com(Action<JObject> mudar)
        {
            var json = JObject.Parse(Dados("regras-do-tribunal.json"));
            mudar((JObject)json["balanco"]);
            return RegrasDoTribunal.Ler(json.ToString());
        }

        private static JArray Subornos(params (int Vale, double Chance)[] valores) =>
            new JArray(valores.Select(v => new JObject { ["vale"] = v.Vale, ["chance"] = v.Chance }));

        private static DiarioDoJulgamento Diario(string caso = Pombo, string juiz = Dramelio, string depoimento = "Contra 1", int semente = 1, double? absolve = null, bool desvios = false) =>
            new DiarioDoJulgamento { CasoId = caso, JuizId = juiz, Papel = Papel.Bandido, Depoimento = depoimento, Semente = semente, Desvios = desvios, ProvaFalsa = Falsa, Absolve = absolve };

        private static Julgamento Novo(int semente = 1) => Julgamento.Abrir(Regras(), Diario(semente: semente));

        private static void Passar(Julgamento j)
        {
            j.Jogar("Nada a declarar", Jogada.Improvisar);
            j.Reagir(ReacaoDoJuiz.Indiferente);
        }

        private static bool NaPrimeira(Julgamento j) => j.Fase == Fase.Interrogatorio || j.Fase == Fase.DefesaFinal;

        /// <summary>Faz cada jogada assim que ela vale e deixa o resto neutro.</summary>
        private static Pena Defender(Julgamento j, params Jogada[] jogadas)
        {
            var faltam = jogadas.ToList();
            while (NaPrimeira(j))
            {
                var i = faltam.FindIndex(j.JaApareceu);
                if (i < 0) { Passar(j); continue; }
                Assert.IsNull(j.Jogar("Veja bem", faltam[i]).Adiantada);
                faltam.RemoveAt(i);
            }
            Assert.IsEmpty(faltam, "Faltou fala para as jogadas.");
            return j.Pena.Value;
        }

        // ---- Só vale o que já apareceu ----

        [TestCase(Jogada.ContestarProvaFalsa, 3)]
        [TestCase(Jogada.ApontarContradicao, 3)]
        [TestCase(Jogada.UsarProvaVerdadeira, 1)]
        public void JogadaAntesDaHora_ViraImproviso_EAindaValeDepois(Jogada jogada, int provas)
        {
            var j = Novo();
            var cedo = j.Jogar("Aquilo não prova nada", jogada);
            Assert.AreEqual(((Jogada?)Jogada.Improvisar, (Jogada?)jogada, Direcao.AvaliarImproviso, true, false), (cedo.Jogada, cedo.Adiantada, cedo.Direcao, cedo.PedeReacao, cedo.BoaJogada));
            j.Reagir(ReacaoDoJuiz.Agrada);
            Assert.AreEqual((0, 1, j.Juiz.Nivel, 0), (j.Provas, j.Humor, j.Nivel, j.HistoriasAceitas.Count), "Rende como improviso, mas o juiz não aceita como verdade algo que ninguém viu.");

            while (!j.JaApareceu(jogada)) Passar(j);
            var naHora = j.Jogar("Aquilo não prova nada", jogada);
            Assert.AreEqual(((Jogada?)jogada, (Jogada?)null, 1, provas), (naHora.Jogada, naHora.Adiantada, naHora.Vezes, j.Provas));
        }

        [Test]
        public void Trava_AbreNaFalaEmQueOAssuntoAparece()
        {
            for (var semente = 0; semente < 30; semente++)
            {
                var j = Novo(semente);
                while (j.Fase == Fase.Interrogatorio)
                {
                    bool Viu(Func<EventoDoRoteiro, bool> qual) => j.EventosAteAqui.Any(qual);
                    Assert.AreEqual(Viu(e => e.Tipo == TipoDeEvento.Prova && e.Numero == Falsa), j.JaApareceu(Jogada.ContestarProvaFalsa));
                    Assert.AreEqual(Viu(e => e.Tipo == TipoDeEvento.Prova && e.Numero != Falsa), j.JaApareceu(Jogada.UsarProvaVerdadeira));
                    Assert.AreEqual(Viu(e => e.Tipo == TipoDeEvento.Depoimento), j.JaApareceu(Jogada.ApontarContradicao));
                    Assert.AreEqual(j.OcultaDepos, j.JaApareceu(Jogada.UsarOculta));
                    Assert.IsTrue(j.JaApareceu(Jogada.ContarSegredo), "O segredo o réu sabe desde o começo.");
                    Passar(j);
                }
            }
        }

        [Test]
        public void QuemRepeteOCaso_NaoGanhaNasDuasPrimeirasFalas()
        {
            var regras = Regras();
            foreach (var juiz in regras.Juizes)
            {
                // Nem com toda a ajuda.
                var j = Julgamento.Abrir(regras, Diario(juiz: juiz.Id, absolve: regras.Limite(Pombo, 99)));
                foreach (var jogada in DuasBoas)
                {
                    j.Jogar("Eu já sei como isso acaba", jogada);
                    j.Reagir(ReacaoDoJuiz.Indiferente);
                }
                while (NaPrimeira(j)) Passar(j);
                Assert.AreEqual((0, (Pena?)Pena.Maxima), (j.Provas, j.Pena), juiz.Id);
            }
        }

        [Test]
        public void NumeroDaFalsa_EODaProvaQueOEventoMostra()
        {
            var regras = Regras();
            foreach (var caso in Catalogo.Ler(Dados("conteudo.json"), Dados("conquistas.json")).Casos)
            foreach (var idioma in Textos.Idiomas)
            {
                var textos = TextosDoCaso.Ler(File.ReadAllText($"Assets/TribunalZureta/Resources/{TextosDoCaso.Caminho(caso.Id, idioma)}.json"), regras);
                foreach (var evento in regras.Roteiro.Sortear(new Random(1), true).Where(e => e.Tipo == TipoDeEvento.Prova))
                    Assert.AreEqual(textos.ProvaDe(evento).Falsa, evento.Numero == textos.NumeroDaFalsa, $"{caso.Id}, {idioma}");
            }
        }

        // ---- Limite de cada partida ----

        [Test]
        public void EmTodoCaso_DuasBoasJogadasNaoBastam_EAsQuatroComAOcultaSempreBastam()
        {
            var regras = Regras();
            var casos = Catalogo.Ler(Dados("conteudo.json"), Dados("conquistas.json")).Casos;
            Assert.AreEqual(20, casos.Count);
            CollectionAssert.IsSubsetOf(regras.Balanco.AbsolvePorCaso.Keys, casos.Select(c => c.Id));
            foreach (var caso in casos)
            foreach (LadoDaTestemunha lado in Enum.GetValues(typeof(LadoDaTestemunha)))
            {
                Julgamento Abrir() => Julgamento.Abrir(regras, Diario(caso.Id, caso.Juiz, lado + " 1"));
                Assert.AreNotEqual(Pena.Absolvido, Defender(Abrir(), DuasBoas), $"{caso.Id}, {lado}");
                Assert.AreEqual(Pena.Absolvido, Defender(Abrir(), Jogada.ContestarProvaFalsa, Jogada.ApontarContradicao, Jogada.UsarProvaVerdadeira, Jogada.ContarSegredo,
                    lado == LadoDaTestemunha.Contra ? Jogada.DesmentirOculta : Jogada.UsarOculta), $"{caso.Id}, {lado}");
            }
        }

        [Test]
        public void Limite_EODoCaso_ECaiACadaDerrotaAteOMinimo()
        {
            var regras = Com(b =>
            {
                b["absolve"] = 7;
                b["absolvePorCaso"] = new JObject { [Pombo] = 5.5 };
                b["ajudaPorDerrota"] = new JObject { ["desconto"] = 1, ["minimo"] = 4 };
            });
            CollectionAssert.AreEqual(new[] { 7, 6, 5, 4, 4.0 }, Enumerable.Range(0, 5).Select(derrotas => regras.Limite("outro", derrotas)));
            CollectionAssert.AreEqual(new[] { 5.5, 4.5, 4, 4 }, Enumerable.Range(0, 4).Select(derrotas => regras.Limite(Pombo, derrotas)));

            var semAjuda = Com(b => { b["absolve"] = 7; b.Remove("absolvePorCaso"); b.Remove("ajudaPorDerrota"); });
            Assert.AreEqual(7, semAjuda.Limite(Pombo, 9));
        }

        [Test]
        public void NumerosImpossiveis_SaoRecusados()
        {
            foreach (var estragar in new Action<JObject>[]
            {
                b => b["absolvePorCaso"] = new JObject { [Pombo] = 1 },
                b => b["ajudaPorDerrota"]["minimo"] = 2,
                b => b["ajudaPorDerrota"]["desconto"] = -1,
                b => b.Remove("suborno"),
                b => b["suborno"] = Subornos((1, 1), (2, 1)),
                b => b["suborno"] = Subornos((2, 1.5))
            }) Assert.Throws<FormatException>(() => Com(estragar));
        }

        [Test]
        public void Limite_DecideASentencaEARevisao()
        {
            // Com o juiz no nível 5, duas boas jogadas dão exatamente 6.
            Assert.AreEqual(Pena.Absolvido, Defender(Julgamento.Abrir(Regras(), Diario(juiz: Incisorio, absolve: 6)), DuasBoas));

            foreach (var (limite, pena) in new[] { (3.0, Pena.Absolvido), (99.0, Pena.Minima) })
            {
                var j = Julgamento.Abrir(Regras(), Diario(absolve: limite));
                while (NaPrimeira(j)) Passar(j);
                Assert.AreEqual(Pena.Maxima, j.Pena);
                j.Recorrer(Recurso.Revisao);
                // Mesmo o juiz mais torto chega a 3 com nove provas; nenhum chega a 99.
                foreach (var jogada in new[] { Jogada.ContestarProvaFalsa, Jogada.ApontarContradicao, Jogada.DesmentirOculta }) j.Jogar("Repare nisto", jogada);
                Passar(j);
                Assert.AreEqual(pena, j.Pena);
            }
        }

        // ---- Sair e continuar ----

        private static DiarioDoJulgamento Guardado(Julgamento j) => JsonConvert.DeserializeObject<DiarioDoJulgamento>(JsonConvert.SerializeObject(j.Diario()));

        [Test]
        public void SairEContinuar_NaoMudaOLimiteNemOResultado()
        {
            var agora = Regras();
            // Enquanto a partida estava guardada, o normal do caso mudou.
            var depois = Com(b => { b["absolve"] = 9; b.Remove("absolvePorCaso"); b.Remove("ajudaPorDerrota"); });
            for (var semente = 0; semente < 40; semente++)
            {
                var inteiro = Julgamento.Abrir(agora, Diario(semente: semente, absolve: agora.Limite(Pombo, 2), desvios: true));
                var emPartes = Julgamento.Abrir(agora, Diario(semente: semente, absolve: agora.Limite(Pombo, 2), desvios: true));
                Assert.IsTrue(inteiro.Amoleceu);
                var sorteio = new Random(semente);
                while (NaPrimeira(inteiro))
                {
                    var jogada = sorteio.Next(3) == 0 ? DuasBoas[sorteio.Next(2)] : sorteio.Next(3) == 0 ? Jogada.Oferecer : Jogada.Improvisar;
                    var reacao = (ReacaoDoJuiz)sorteio.Next(2);
                    foreach (var j in new[] { inteiro, emPartes })
                        if (j.Jogar("Fala qualquer", jogada).PedeReacao) j.Reagir(reacao);
                    emPartes = Julgamento.Abrir(sorteio.Next(2) == 0 ? agora : depois, Guardado(emPartes));
                    Assert.AreEqual((inteiro.Absolve, inteiro.Total, inteiro.Fase, inteiro.Pena), (emPartes.Absolve, emPartes.Total, emPartes.Fase, emPartes.Pena), "Semente " + semente);
                }
            }
        }

        [Test]
        public void JulgamentoDeAntesDoLimite_SoContinuaSeOReuAindaNaoFalou()
        {
            var j = Novo();
            var emBranco = Guardado(j);
            emBranco.Absolve = null;
            Assert.AreEqual(Regras().Limite(Pombo), Julgamento.Abrir(Regras(), emBranco).Absolve);

            Passar(j);
            var antigo = Guardado(j);
            Assert.DoesNotThrow(() => Julgamento.Abrir(Regras(), antigo));
            antigo.Absolve = null;
            Assert.Throws<FormatException>(() => Julgamento.Abrir(Regras(), antigo), "O resultado sairia outro, sem ninguém avisar.");
        }

        // ---- Suborno ----

        private static void Subornar(Julgamento j)
        {
            j.Jogar("Um cartão com abraço", Jogada.Oferecer);
            j.Reagir(ReacaoDoJuiz.Agrada);
        }

        [Test]
        public void Suborno_RendeCadaVezMenos_EDepoisNada()
        {
            var j = Julgamento.Abrir(Com(b => b["suborno"] = Subornos((3, 1), (1, 1), (1, 0))), Diario());
            var humor = new List<int>();
            for (var i = 0; i < 5; i++)
            {
                Subornar(j);
                humor.Add(j.Humor);
            }
            CollectionAssert.AreEqual(new[] { 3, 4, 4, 4, 4 }, humor);
            Assert.AreEqual(1, j.Nivel, "Mesmo sem render, todos entortam o juiz.");
        }

        [Test]
        public void SoSubornar_VenceAsVezes_MasNaoMaisDeUmEmQuatro_ComAAjudaNoMaximo()
        {
            var regras = Regras();
            var (vitorias, partidas) = (0, 600);
            for (var semente = 0; semente < partidas; semente++)
            {
                var j = Julgamento.Abrir(regras, Diario(juiz: regras.Juizes[semente % regras.Juizes.Count].Id, semente: semente, absolve: regras.Limite(Pombo, 99), desvios: true));
                while (NaPrimeira(j)) Subornar(j);
                if (j.Fase == Fase.Sentenca)
                {
                    j.Recorrer(Recurso.Revisao);
                    while (j.Fase == Fase.SegundaInstancia) Subornar(j);
                }
                if (j.Pena == Pena.Absolvido) vitorias++;
            }
            Assert.Greater(vitorias, 0);
            Assert.LessOrEqual(vitorias, partidas / 4);
        }
    }
}
