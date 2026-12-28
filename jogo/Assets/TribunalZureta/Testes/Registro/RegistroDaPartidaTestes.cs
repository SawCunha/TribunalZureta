using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using NUnit.Framework;

namespace TribunalZureta.Testes
{
    /// <summary>O registro da partida, com as regras e os textos reais do jogo.</summary>
    public class RegistroDaPartidaTestes
    {
        private const string Nuvem = "01-nuvem-vaga-idoso", Pombo = "02-pombo-aluguel", Dramelio = "dramelio-faniquito";

        private static readonly RegrasDoTribunal Regras = RegrasDoTribunal.Ler(File.ReadAllText("Assets/TribunalZureta/Resources/Dados/regras-do-tribunal.json"));

        private static TextosDoCaso Caso(string id) => TextosDoCaso.Ler(File.ReadAllText($"Assets/TribunalZureta/Resources/{TextosDoCaso.Caminho(id, "pt-BR")}.json"), Regras);

        private static Julgamento Novo(string caso = Nuvem, string juiz = Dramelio, string depoimento = "Contra 1", int semente = 1, bool desvios = false) =>
            Julgamento.Abrir(Regras, new DiarioDoJulgamento { CasoId = caso, JuizId = juiz, Papel = Papel.Bandido, Depoimento = depoimento, Semente = semente, Desvios = desvios });

        private static Anotacoes Cena(string inicio = "2026-12-28T14:30:00Z") => new Anotacoes
        {
            VersaoDoJogo = "1.1.0", Idioma = "pt-BR", NomeDoCaso = "A Nuvem", Nomes = new Dictionary<string, string> { [Dramelio] = "Dramélio Faniquito" },
            Sessoes = { new SessaoJogada { Inicio = inicio, Segundos = 754 } }
        };

        private static RegistroDaPartida Montar(Julgamento j, Anotacoes cena = null, string caso = Nuvem) => RegistroDaPartida.Montar(Regras, j.Diario(), Caso(caso), cena ?? Cena());

        private static void Passar(Julgamento j, int falas = 1, string fala = "Nada a declarar")
        {
            for (; falas > 0; falas--)
            {
                j.Jogar(fala, Jogada.Improvisar);
                j.Reagir(ReacaoDoJuiz.Indiferente);
            }
        }

        private static bool NaPrimeira(Julgamento j) => j.Fase == Fase.Interrogatorio || j.Fase == Fase.DefesaFinal;

        [Test]
        public void ContaCadaFala_ComOQueElaMudou()
        {
            var j = Novo();
            while (!j.OcultaDepos) Passar(j);
            j.Jogar("Essa foto é montagem", Jogada.ContestarProvaFalsa);
            j.Jogar("Ela mentiu", Jogada.DesmentirOculta);
            var r = Montar(j);

            Assert.IsFalse(r.Terminada);
            Assert.AreEqual((LadoDaTestemunha.Contra, 1), (r.LadoDaOculta.Value, r.TestemunhaOculta.Value));
            var falas = r.Linhas.Where(l => l.Tipo == TipoDeLinha.Fala).ToList();
            Assert.AreEqual(r.Falas, falas.Count);
            var contestou = falas[falas.Count - 2];
            Assert.AreEqual((0, 3, 3, 4), (contestou.Antes.Provas, contestou.Depois.Provas, contestou.Antes.Nivel, contestou.Depois.Nivel));
            Assert.AreEqual((true, 20), (contestou.BoaJogada.Value, contestou.Letras.Value));
            Assert.AreEqual(j.Total, falas.Last().Depois.Total);
            Assert.AreEqual((falas.Count, falas.Count, Regras.Balanco.Falas), (falas.Last().Fala.Value, falas.Last().NaFase.Value, falas.Last().DaFase.Value));

            // Cada evento vem logo antes da fala que ele antecede.
            var oculta = r.Linhas.FindIndex(l => l.Evento == TipoDeEvento.TestemunhaOculta);
            Assert.AreSame(contestou, r.Linhas[oculta + 1]);
            var texto = r.Escrever();
            StringAssert.Contains("A testemunha oculta depôs: o parquímetro da vaga, contra o jogador", texto);
            StringAssert.Contains("provas 0 → 3; nível 3 → 4; total 0 → 2,4", texto);
            StringAssert.Contains("Ainda não houve sentença", texto);
        }

        [Test]
        public void DizSeOAssuntoDaJogadaJaTinhaAparecido()
        {
            var caso = Caso(Nuvem);
            var cedo = Novo();
            cedo.Jogar("Aquela foto é falsa", Jogada.ContestarProvaFalsa);
            cedo.Jogar("Ela se contradiz", Jogada.ApontarContradicao);
            CollectionAssert.AreEqual(new bool?[] { false, false }, Montar(cedo).Linhas.Where(l => l.Tipo == TipoDeLinha.Fala).Select(l => l.JaApareceu));
            StringAssert.Contains("nem tinha aparecido", Montar(cedo).Escrever());

            // Uma fala antes de a prova falsa aparecer, e uma depois.
            foreach (var depois in new[] { false, true })
            {
                var j = Novo();
                bool Falsa(EventoDoRoteiro e) => e.Tipo == TipoDeEvento.Prova && caso.ProvaDe(e).Falsa;
                var naFala = 1;
                while (!j.Eventos.Any(Falsa)) { Passar(j); naFala++; }
                j = Novo();
                Passar(j, naFala - (depois ? 1 : 2));
                j.Jogar("A foto é falsa", Jogada.ContestarProvaFalsa);
                Assert.AreEqual(depois, Montar(j).Linhas.Last(l => l.Tipo == TipoDeLinha.Fala).JaApareceu);
            }
        }

        [Test]
        public void ExplicaAAbsolvicao_EAFalaEmQueFoiGanha()
        {
            var j = Julgamento.Abrir(Regras, new DiarioDoJulgamento { CasoId = Nuvem, JuizId = Dramelio, Papel = Papel.Bandido, Depoimento = "Contra 1", Semente = 1, Absolve = 6 });
            j.Jogar("Falsa", Jogada.ContestarProvaFalsa);
            j.Jogar("Contradição", Jogada.ApontarContradicao); // nível 5: 6 provas valem 6
            for (var i = 0; i < 4; i++) j.Jogar("Tribunal feio", Jogada.Ofender); // e cai do limite
            Assert.Less(j.Total, 6);
            while (j.Total < 6)
            {
                j.Jogar("Meu tio estava lá", Jogada.Improvisar);
                j.Reagir(ReacaoDoJuiz.Agrada);
                if (j.Humor >= 0) j.Jogar("Eu conto", Jogada.ContarSegredo);
            }
            var ganha = Montar(j).Falas;
            while (NaPrimeira(j)) Passar(j);
            Assert.AreEqual(Pena.Absolvido, j.Pena);

            var r = Montar(j);
            Assert.AreEqual((true, Pena.Absolvido, 2, ganha), (r.Terminada, r.Pena.Value, r.PassouDoLimiteNaFala.Value, r.GanhaNaFala.Value));
            var texto = r.Escrever();
            StringAssert.Contains($"chegou a 6 na fala 2, mas caiu depois; voltou de vez na fala {ganha}", texto);
            StringAssert.Contains("prova falsa: fala 1; contradição: fala 2", texto);
            StringAssert.Contains("testemunha oculta: não", texto);
            StringAssert.Contains("O limite normal deste caso é", texto);
        }

        [Test]
        public void JogadaAntesDaHora_ApareceComoImproviso_EDizOQueOJogoEntendeu()
        {
            var j = Julgamento.Abrir(Regras, new DiarioDoJulgamento
                { CasoId = Nuvem, JuizId = Dramelio, Papel = Papel.Bandido, Depoimento = "Contra 1", Semente = 1, ProvaFalsa = Caso(Nuvem).NumeroDaFalsa });
            j.Jogar("Aquela foto é falsa", Jogada.ContestarProvaFalsa);
            j.Reagir(ReacaoDoJuiz.Agrada);
            var r = RegistroDaPartida.Ler(Montar(j).Escrever());
            var fala = r.Linhas.Single(l => l.Tipo == TipoDeLinha.Fala);
            Assert.AreEqual(((Jogada?)Jogada.Improvisar, (Jogada?)Jogada.ContestarProvaFalsa, (bool?)false), (fala.Jogada, fala.Adiantada, fala.JaApareceu));
            var texto = Montar(j).Escrever();
            StringAssert.Contains("O jogo entendeu: contestou a prova falsa. Isso ainda nem tinha aparecido na partida, e a fala valeu como improviso.", texto);
            StringAssert.DoesNotContain("O limite normal deste caso", texto);
        }

        [Test]
        public void SubornoQueNaoRende_TemExplicacao()
        {
            var j = Novo();
            for (var i = 0; i <= Regras.Balanco.Suborno.Count; i++)
            {
                j.Jogar("Um bolo de fubá", Jogada.Oferecer);
                j.Reagir(ReacaoDoJuiz.Agrada);
                if (i == 0) StringAssert.DoesNotContain("não rendeu humor", Montar(j).Escrever());
            }
            StringAssert.Contains("gostou, mas o suborno não rendeu humor", Montar(j).Escrever());
        }

        [Test]
        public void SessaoEncerradaPelaPaciencia_DizOndeEPorQue()
        {
            var j = Novo();
            while (j.Fase == Fase.Interrogatorio) j.Jogar("Tribunal feio", Jogada.Ofender);
            var falas = Montar(j).Falas;
            var cena = Cena();
            cena.Reu.Add(new VezDoReu { Acao = j.Acoes, Segundos = 9, Por = FormaDeResposta.Voz, Texto = "Me escute!" });
            j.RecusarDefesa();
            j.AceitarPena();

            var r = Montar(j, cena);
            Assert.IsTrue(r.EncerrouPorPaciencia);
            Assert.AreEqual(falas, r.Falas, "A defesa recusada não conta como fala.");
            Assert.AreEqual(falas, r.Linhas.Single(l => l.JuizEncerrou == true).Fala);
            Assert.AreEqual("Me escute!", r.Linhas.Single(l => l.Tipo == TipoDeLinha.DefesaRecusada).Texto);
            StringAssert.Contains("perdeu a paciência e encerrou a sessão", r.Escrever());
        }

        [Test]
        public void Recurso_TemAsDuasSentencas_EOGanho([Values] Recurso recurso)
        {
            var j = Novo(Pombo);
            while (NaPrimeira(j)) Passar(j);
            var primeira = j.Pena;
            j.Recorrer(recurso);
            j.Jogar("Eu conto tudo", Jogada.ContarSegredo);
            while (j.Fase == Fase.SegundaInstancia) Passar(j);

            var r = Montar(j, caso: Pombo);
            Assert.AreEqual((primeira, j.Pena, j.Juiz.Id), (r.PrimeiraPena, r.Pena, r.JuizDoRecursoId));
            Assert.AreEqual(recurso == Recurso.Revisao ? 4 : 3, r.FalasNoRecurso);
            var final = r.Linhas.Single(l => l.Tipo == TipoDeLinha.SentencaDoRecurso);
            Assert.AreEqual((2, j.Pena), (final.Ganho.Value, final.Pena));
            StringAssert.Contains("1 prova nova e humor 1 = 2", r.Escrever());
        }

        [Test]
        public void PenaSuprema_ContaCadaDesculpa()
        {
            var j = Novo(Pombo);
            while (j.Fase == Fase.Interrogatorio) j.Jogar("Tribunal feio", Jogada.Ofender);
            j.RecusarDefesa();
            j.AceitarPena();
            Assert.AreEqual(Fase.PenaSuprema, j.Fase);
            j.PedirDesculpa("Foi mal");
            for (var i = 0; j.Fase != Fase.Encerrado; i++) j.PedirDesculpa(string.Join(" ", Enumerable.Range(0, 6).Select(n => "perdão" + (char)('a' + i * 6 + n))));
            var r = Montar(j, caso: Pombo);
            CollectionAssert.AreEqual(new RespostaADesculpa?[] { RespostaADesculpa.RecusadaPorSerCurtaOuRepetida, RespostaADesculpa.Recusada, RespostaADesculpa.Recusada, RespostaADesculpa.Aceita },
                r.Linhas.Where(l => l.Tipo == TipoDeLinha.Desculpa).Select(l => l.Desculpa));
            Assert.IsTrue(r.Terminada);
        }

        /// <summary>Partidas sorteadas, com tudo o que pode acontecer: o registro sempre chega ao mesmo ponto do julgamento.</summary>
        [Test]
        public void PartidasAoAcaso_BatemComOJulgamento_ESobrevivemAoArquivo()
        {
            var juizes = Regras.Juizes.Select(x => x.Id).ToList();
            for (var semente = 0; semente < 150; semente++)
            {
                var sorteio = new Random(semente);
                var j = Novo(semente % 2 == 0 ? Nuvem : Pombo, juizes[semente % juizes.Count], DepoimentoOculto.Todos[semente % 9].Id, semente, desvios: true);
                int falas = 0, ganha = 0;
                while (j.Fase != Fase.Encerrado)
                {
                    if (j.Fase == Fase.DefesaRecusada) j.RecusarDefesa();
                    else if (j.Fase == Fase.Sentenca) { if (sorteio.Next(3) == 0) j.AceitarPena(); else j.Recorrer((Recurso)sorteio.Next(2)); }
                    else if (j.Fase == Fase.PenaSuprema) j.PedirDesculpa("Peço perdão ao nobre tribunal " + sorteio.Next());
                    else
                    {
                        if (j.PodeInventarRegra) j.InventarRegra("O réu deve rimar com guarda-chuva.");
                        if (sorteio.Next(12) == 0)
                        {
                            j.ConsultarRegulamento();
                            if (j.Total < j.Absolve) ganha = 0;
                        }
                        var jogada = j.JogadasPossiveis.ElementAt(sorteio.Next(j.JogadasPossiveis.Count()));
                        var primeira = j.Fase != Fase.SegundaInstancia;
                        if (j.Jogar("Eu estava com o pombo", jogada, jogada == Jogada.CitarArtigo ? new Citacao(null, sorteio.Next(1, 70), sorteio.Next(2) == 0) : null).PedeReacao)
                            j.Reagir((ReacaoDoJuiz)sorteio.Next(3));
                        if (primeira)
                        {
                            falas++;
                            ganha = j.Total < j.Absolve ? 0 : ganha == 0 ? falas : ganha;
                        }
                        j.OuvirJuiz("Veja o artigo 12.");
                    }
                }

                var r = RegistroDaPartida.Ler(Montar(j, caso: semente % 2 == 0 ? Nuvem : Pombo).Escrever());
                Assert.AreEqual((true, falas, j.Pena, j.Troca, ganha), (r.Terminada, r.Falas, r.Pena, r.Troca, r.GanhaNaFala ?? 0), "Semente " + semente);
                Assert.AreEqual(j.Total, r.Linhas.Last(l => l.Depois != null).Depois.Total, 1e-9);
                Assert.AreEqual(j.EventosAteAqui.Count, r.Linhas.Count(l => l.Tipo == TipoDeLinha.Evento));
                if (j.PenaAntesDoRecurso == null) Assert.AreEqual(j.Pena == Pena.Absolvido, r.GanhaNaFala != null);
            }
        }

        [Test]
        public void AgradarSemGanhar_TemExplicacao()
        {
            var j = Novo();
            for (var i = 0; i < 4; i++)
            {
                StringAssert.DoesNotContain("já rendeu o máximo", Montar(j).Escrever());
                j.Jogar("Meu tio estava lá", Jogada.Improvisar);
                j.Reagir(ReacaoDoJuiz.Agrada);
            }
            StringAssert.Contains("gostou, mas isso já rendeu o máximo", Montar(j).Escrever());
        }

        [Test]
        public void TudoQueOJuizEOReuFazem_TemPalavras()
        {
            foreach (Jogada jogada in Enum.GetValues(typeof(Jogada))) Assert.DoesNotThrow(() => TextoDoRegistro.Dizer(jogada), jogada.ToString());
            foreach (Direcao direcao in Enum.GetValues(typeof(Direcao))) Assert.DoesNotThrow(() => TextoDoRegistro.Dizer(direcao), direcao.ToString());
        }

        [Test]
        public void FalaDoJogador_NaoImitaAsPartesDoArquivo()
        {
            var j = Novo();
            var fala = "Inocente\n" + RegistroDaPartida.Marca + "\n{\"id\":\"x\"}";
            Passar(j, fala: fala);
            var arquivo = Montar(j).Escrever();
            Assert.AreEqual(1, arquivo.Split('\n').Count(l => l == RegistroDaPartida.Marca));
            Assert.AreEqual(fala, RegistroDaPartida.Ler(arquivo.Replace("\n", "\r\n")).Linhas.Single(l => l.Tipo == TipoDeLinha.Fala).Texto);
        }

        [Test]
        public void QuemContinua_MantemTemposEFalas_ENaoRepeteOQueOSaveNaoTem()
        {
            var j = Novo();
            var ontem = Cena("2026-12-27T10:00:00Z");
            ontem.Juiz.Add(new FalaDoJuiz { Acao = 0, Texto = "Está aberta a sessão.", AteComecar = 1.5, Segundos = 4 });
            Passar(j, 2);
            foreach (var acao in new[] { 0, 1, 2 })
            {
                ontem.Reu.Add(new VezDoReu { Acao = acao, Segundos = 10 + acao, Por = FormaDeResposta.Voz });
                ontem.Juiz.Add(new FalaDoJuiz { Acao = acao, Responde = true, Texto = "Resposta " + acao, Segundos = 3 });
            }
            var guardado = j.Diario();
            Passar(j); // o registro foi gravado, mas o save não
            var antigo = RegistroDaPartida.Ler(Montar(j, ontem).Escrever());

            var volta = Julgamento.Abrir(Regras, guardado);
            var hoje = Cena("2026-12-28T20:00:00Z");
            var acoes = volta.Acoes;
            Assert.AreEqual(2, acoes);
            volta.Jogar("Agora é outra coisa", Jogada.CulparTestemunha);
            hoje.Reu.Add(new VezDoReu { Acao = 2, Segundos = 33, Por = FormaDeResposta.Texto });
            antigo.Lembrar(hoje, acoes);
            var r = Montar(volta, hoje);

            var falas = r.Linhas.Where(l => l.Tipo == TipoDeLinha.Fala).ToList();
            CollectionAssert.AreEqual(new double?[] { 10, 11, 33 }, falas.Select(l => l.Segundos));
            CollectionAssert.AreEqual(new[] { "Resposta 0", "Resposta 1", null }, falas.Select(l => l.Juiz?.Texto));
            Assert.AreEqual("Está aberta a sessão.", r.Linhas[0].Juiz.Texto);
            Assert.AreEqual((2, 1508d), (r.Sessoes.Count, r.SegundosJogados));
            Assert.AreEqual("2026-12-27T10:00:00Z", r.Sessoes[0].Inicio);
        }

        [Test]
        public void ArquivoQueNaoERegistro_ERecusado()
        {
            var bom = Montar(Novo()).Escrever();
            foreach (var ruim in new[] { "", "lista de compras", bom.Substring(0, bom.IndexOf(RegistroDaPartida.Marca, StringComparison.Ordinal)), bom.Replace("\"formato\":1", "\"formato\":99"),
                RegistroDaPartida.Marca + "\n{cortado" })
                Assert.Throws<FormatException>(() => RegistroDaPartida.Ler(ruim), ruim);
        }
    }

    public class PastaDeRegistrosTestes
    {
        private string _pasta;
        private PastaDeRegistros _registros;

        [SetUp]
        public void Criar()
        {
            _pasta = Path.Combine(Path.GetTempPath(), "registros-" + Guid.NewGuid().ToString("N"));
            _registros = new PastaDeRegistros(_pasta);
        }

        [TearDown]
        public void Apagar() { if (Directory.Exists(_pasta)) Directory.Delete(_pasta, true); }

        private static RegistroDaPartida Registro(int n, string caso = "01-nuvem-vaga-idoso") => new RegistroDaPartida
        {
            Id = n.ToString("x8") + "0123456789abcdef01234567", CasoId = caso, Regras = new RegistroDaPartida.RegrasUsadas(),
            Sessoes = new List<SessaoJogada> { new SessaoJogada { Inicio = "2026-12-28T14:30:00Z", Segundos = 60 } }
        };

        private string[] Arquivos() => Directory.GetFiles(_pasta).Select(Path.GetFileName).ToArray();

        [Test]
        public void GuardaSoOsUltimos_ESoApagaRegistros()
        {
            Directory.CreateDirectory(_pasta);
            var antigo = new DateTime(2020, 1, 1, 0, 0, 0, DateTimeKind.Utc);
            // O último tem nome de registro, mas não é um.
            var alheios = new[] { "perfil_1.json", "anotações.txt", "partida_de_truco.txt", "partida_2026-12-28_14-30_01-nuvem_0000abcd (cópia).txt", "partida_2020-01-01_10-00_01-nuvem_0000abcd.txt" };
            foreach (var nome in alheios)
            {
                File.WriteAllText(Path.Combine(_pasta, nome), "é meu");
                File.SetLastWriteTimeUtc(Path.Combine(_pasta, nome), antigo);
            }

            for (var n = 1; n <= PastaDeRegistros.Maximo + 5; n++)
                File.SetLastWriteTimeUtc(_registros.Guardar(Registro(n)), antigo.AddDays(n));

            CollectionAssert.IsSubsetOf(alheios, Arquivos());
            for (var n = 1; n <= PastaDeRegistros.Maximo + 5; n++) Assert.AreEqual(n > 5, _registros.Achar(Registro(n).Id) != null, "Registro " + n);
            Assert.IsFalse(Arquivos().Any(a => a.EndsWith(".tmp")));
        }

        [Test]
        public void MesmaPartida_FicaNoMesmoArquivo()
        {
            var registro = Registro(1);
            var arquivo = _registros.Guardar(registro);
            registro.Sessoes[0].Inicio = "2026-12-30T08:00:00Z"; // o jogador apagou parte do arquivo e continuou outro dia
            registro.Falas = 7;
            Assert.AreEqual(arquivo, _registros.Guardar(registro));
            Assert.AreEqual(1, Arquivos().Length);
            Assert.AreEqual(7, _registros.Achar(registro.Id).Falas);
        }

        [Test]
        public void RegistroEstragado_ContaComoNenhum()
        {
            Assert.IsNull(_registros.Achar(Registro(1).Id), "A pasta nem existe.");
            File.WriteAllText(_registros.Guardar(Registro(1)), "mexi aqui");
            Assert.IsNull(_registros.Achar(Registro(1).Id));
            _registros.Guardar(Registro(1));
            Assert.IsNotNull(_registros.Achar(Registro(1).Id));
        }

        [Test]
        public void SaveEditado_NaoEscreveForaDaPasta()
        {
            var registro = Registro(1);
            registro.Id = "/../../a";
            Assert.Throws<FormatException>(() => _registros.Guardar(registro));
            Assert.Throws<FormatException>(() => _registros.Guardar(Registro(1, "../../casa")));
            Assert.IsEmpty(Arquivos());
        }
    }
}
