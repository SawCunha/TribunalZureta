using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using Newtonsoft.Json.Linq;
using NUnit.Framework;

namespace TribunalZureta.Testes
{
    public class PerfilTestes
    {
        private const string Caso = "01-nuvem-vaga-idoso";

        private const string ConteudoDeTeste = @"{
            ""casos"": [ {""id"":""c1"",""juiz"":""j1""}, {""id"":""c2"",""juiz"":""j2""}, {""id"":""c3"",""juiz"":""j3""} ],
            ""personagens"": [
                {""id"":""j1"",""nome"":""J"",""papel"":""Juiz""},
                {""id"":""j2"",""nome"":""K"",""papel"":""Juiz""},
                {""id"":""j3"",""nome"":""L"",""papel"":""Juiz""},
                {""id"":""b1"",""nome"":""B"",""papel"":""Bandido""} ] }";

        private string _pasta;
        private RepositorioPerfil _repo;

        [SetUp]
        public void Preparar()
        {
            _pasta = Path.Combine(Path.GetTempPath(), "tribunal-zureta-teste-" + Guid.NewGuid().ToString("N"));
            _repo = new RepositorioPerfil(_pasta);
        }

        [TearDown]
        public void Limpar()
        {
            ServicoPerfil.Pasta = null;
            if (Directory.Exists(_pasta)) Directory.Delete(_pasta, true);
        }

        private Perfil Abrir() => Perfil.Abrir(_repo, ServicoPerfil.LerCatalogo(), 1);

        private static ResultadoJulgamento Resultado(Veredito v) => DoCaso(Caso, ServicoPerfil.LerCatalogo().Casos.Single(c => c.Id == Caso).Juiz, v);

        private static ResultadoJulgamento DoCaso(string caso, string juiz, Veredito v, string recurso = null) =>
            new ResultadoJulgamento { Papel = Papel.Bandido, CasoId = caso, OponenteId = juiz, JuizDoRecursoId = recurso, Veredito = v };

        private static string[] Ids(IEnumerable<Conquista> c) => c.Select(x => x.Id).ToArray();

        private void Escrever(string final, string texto)
        {
            Directory.CreateDirectory(_pasta);
            File.WriteAllText(_repo.Caminho(1) + final, texto);
        }

        // ---- Save ----

        [Test]
        public void SlotVazio_AbrePerfilNovo_SemCriarArquivo()
        {
            Assert.AreEqual(EstadoCarga.Novo, Abrir().EstadoCarga);
            Assert.IsFalse(File.Exists(_repo.Caminho(1)));
        }

        [Test]
        public void SalvaEReabre_ComOsMesmosDados()
        {
            var r = Resultado(Veredito.PenaSuprema);
            r.ProvasFalsasDerrubadas = 2;
            r.SubornosAceitos = 1;
            r.SubornosRecusados = 3;
            Assert.IsTrue(Abrir().RegistrarJulgamento(r).Salvo);

            var p = Abrir();
            var e = p.Estatisticas(Papel.Bandido);
            Assert.AreEqual(EstadoCarga.Carregado, p.EstadoCarga);
            Assert.AreEqual(1, e.Julgamentos);
            Assert.AreEqual(0, e.Absolvicoes);
            Assert.AreEqual(1, e.Condenacoes);
            Assert.AreEqual(1, e.PenasSupremas);
            Assert.AreEqual(2, e.ProvasFalsasDerrubadas);
            Assert.AreEqual(1, e.SubornosAceitos);
            Assert.AreEqual(3, e.SubornosRecusados);
            Assert.AreEqual(1, e.Casos[Caso].Julgamentos);
            Assert.AreEqual(1, e.Oponentes[r.OponenteId].Julgamentos);
            Assert.AreEqual(0, p.Estatisticas(Papel.Juiz).Julgamentos);
            Assert.IsTrue(p.Conquistou("bandido-pena-suprema"));
            Assert.IsFalse(File.Exists(_repo.Caminho(1) + ".tmp"));
        }

        [Test]
        public void SlotsSaoIndependentes()
        {
            Abrir().RegistrarJulgamento(Resultado(Veredito.Absolvido));
            Assert.AreEqual(EstadoCarga.Novo, Perfil.Abrir(_repo, ServicoPerfil.LerCatalogo(), 2).EstadoCarga);
            Assert.Throws<ArgumentOutOfRangeException>(() => _repo.Caminho(0));
            Assert.Throws<ArgumentOutOfRangeException>(() => _repo.Caminho(4));
        }

        [TestCase("{\"versao\": 1, \"band")]
        [TestCase("")]
        [TestCase("null")]
        [TestCase("[]")]
        [TestCase("{}")]
        [TestCase("{\"versao\": 1, \"bandido\": 7}")]
        [TestCase("{\"versao\": 1, \"bandido\": {\"julgamentos\": 99999999999999}}")]
        public void PrincipalCorrompido_RecuperaDoBackup_ENaoPerdeOBackupNoSaveSeguinte(string lixo)
        {
            var p = Abrir();
            p.RegistrarJulgamento(Resultado(Veredito.Absolvido));
            p.RegistrarJulgamento(Resultado(Veredito.Absolvido));
            Escrever("", lixo);

            p = Abrir();
            Assert.AreEqual(EstadoCarga.RecuperadoDoBackup, p.EstadoCarga);
            Assert.AreEqual(1, p.TotalJulgamentos);
            Assert.AreEqual(1, Directory.GetFiles(_pasta, "*.corrompido-*").Length);

            Assert.IsTrue(p.RegistrarJulgamento(Resultado(Veredito.Condenado)).Salvo);
            StringAssert.Contains("\"julgamentos\": 1", File.ReadAllText(_repo.Caminho(1) + ".bak"));
            Assert.AreEqual(2, Abrir().TotalJulgamentos);
        }

        [Test]
        public void QuedaEntreAsDuasTrocas_UsaOBackup()
        {
            var p = Abrir();
            p.RegistrarJulgamento(Resultado(Veredito.Absolvido));
            File.Move(_repo.Caminho(1), _repo.Caminho(1) + ".bak");
            p = Abrir();
            Assert.AreEqual(EstadoCarga.RecuperadoDoBackup, p.EstadoCarga);
            Assert.AreEqual(1, p.TotalJulgamentos);
        }

        [Test]
        public void TudoCorrompido_GuardaOsArquivosEComecaDoZero()
        {
            Escrever("", "lixo");
            Escrever(".bak", "lixo");
            Assert.AreEqual(EstadoCarga.Corrompido, Abrir().EstadoCarga);
            Assert.AreEqual(2, Directory.GetFiles(_pasta, "*.corrompido-*").Length);
        }

        [TestCase("")]
        [TestCase(".bak")]
        public void SaveDeVersaoMaisNova_NuncaESobrescrito(string final)
        {
            const string futuro = "{\"versao\": 999}";
            Escrever(final, futuro);
            var p = Abrir();
            Assert.AreEqual(EstadoCarga.VersaoMaisNova, p.EstadoCarga);

            var resumo = p.RegistrarJulgamento(Resultado(Veredito.Absolvido));
            Assert.IsFalse(resumo.Salvo);
            Assert.IsNotEmpty(resumo.ErroAoSalvar);
            Assert.AreEqual(futuro, File.ReadAllText(_repo.Caminho(1) + final));
            Assert.AreEqual(1, Directory.GetFiles(_pasta).Length);
        }

        [Test]
        public void FalhaAoGravar_AvisaEMantemOProgressoNaMemoria()
        {
            var p = Abrir();
            Directory.CreateDirectory(_repo.Caminho(1) + ".tmp"); // impede criar o temporário
            var resumo = p.RegistrarJulgamento(Resultado(Veredito.Absolvido));
            Assert.IsFalse(resumo.Salvo);
            Assert.IsNotEmpty(resumo.ErroAoSalvar);
            Assert.AreEqual(1, p.TotalJulgamentos);

            Directory.Delete(_repo.Caminho(1) + ".tmp");
            Assert.IsTrue(p.Salvar(out _));
            Assert.AreEqual(1, Abrir().TotalJulgamentos);
        }

        [Test]
        public void SaveRealDaVersao1_ContinuaAbrindo()
        {
            Directory.CreateDirectory(_pasta);
            File.Copy("Assets/TribunalZureta/Testes/Fixtures/perfil_v1.json", _repo.Caminho(1));
            var p = Abrir();
            Assert.AreEqual(EstadoCarga.Carregado, p.EstadoCarga);
            Assert.AreEqual(2, p.TotalJulgamentos);
            Assert.AreEqual(1, p.Estatisticas(Papel.Bandido).Oponentes["incisorio-virgulus"].Absolvicoes);
            Assert.IsTrue(p.Venceu(Papel.Bandido, "incisorio-virgulus"));
            Assert.IsFalse(p.CasoVencido(Papel.Bandido, "02-pombo-aluguel"), "O save antigo não diz se foi o responsável.");
            Assert.AreEqual(0, p.ArtigosDescobertos);
            Assert.IsEmpty(p.Historico);
        }

        [Test]
        public void Historico_GuardaCadaJulgamento_NaOrdem()
        {
            var p = Abrir();
            p.RegistrarJulgamento(Resultado(Veredito.Condenado));
            var recurso = Resultado(Veredito.Absolvido);
            recurso.JuizDoRecursoId = "coruncio-espreitov";
            p.RegistrarJulgamento(recurso);
            p.RegistrarJulgamento(recurso); // o mesmo de novo não conta

            p = Abrir();
            Assert.AreEqual(2, p.Historico.Count);
            Assert.AreEqual(Veredito.Condenado, p.Historico[0].Veredito);
            Assert.AreEqual("coruncio-espreitov", p.Historico[1].JuizDoRecursoId);
            Assert.AreEqual(recurso.CasoId, p.Historico[1].CasoId);
            Assert.IsNotNull(Perfil.LerData(p.Historico[1].Data));
            var placar = p.PlacarContra(Papel.Bandido, recurso.OponenteId);
            Assert.AreEqual(0, placar.Absolvicoes, "Absolvição no recurso não é vitória contra o primeiro juiz.");
            Assert.AreEqual(2, placar.Derrotas);
        }

        [Test]
        public void Historico_Estragado_NaoDerrubaOSave()
        {
            Escrever("", "{\"versao\":5,\"historico\":[null,{\"data\":\"ontem\",\"casoId\":\"x\",\"oponenteId\":\"y\"},{}]}");
            var p = Abrir();
            Assert.AreEqual(EstadoCarga.Carregado, p.EstadoCarga);
            Assert.AreEqual(1, p.Historico.Count);
            Assert.IsNull(Perfil.LerData(p.Historico[0].Data));
        }

        [Test]
        public void CamposNulosOuNegativos_SaoConsertados()
        {
            Escrever("", "{\"versao\":1,\"juiz\":null,\"conquistas\":null,\"bandido\":{\"julgamentos\":-5,\"casos\":{\"x\":null}}}");
            var p = Abrir();
            Assert.AreEqual(EstadoCarga.Carregado, p.EstadoCarga);
            Assert.AreEqual(0, p.TotalJulgamentos);
            Assert.IsEmpty(p.Estatisticas(Papel.Bandido).Casos);
            Assert.IsTrue(p.RegistrarJulgamento(Resultado(Veredito.Absolvido)).Salvo);
        }

        [Test]
        public void Migracoes_RodamEmOrdemAteAVersaoAtual()
        {
            var passos = new Dictionary<int, Func<JObject, JObject>>
            {
                [1] = o => { o["trilha"] = "1"; return o; },
                [2] = o => { o["trilha"] = (string)o["trilha"] + "2"; return o; }
            };
            var save = Migracoes.Atualizar(JObject.Parse("{\"versao\":1}"), 3, passos);
            Assert.AreEqual(3, (int)save["versao"]);
            Assert.AreEqual("12", (string)save["trilha"]);
        }

        [Test]
        public void Artigos_DescobertosUmaVez_FicamNoSave()
        {
            var p = Abrir();
            Assert.IsTrue(p.Descobrir(55));
            Assert.IsFalse(p.Descobrir(55), "O mesmo artigo foi descoberto duas vezes.");
            Assert.Throws<ArgumentOutOfRangeException>(() => p.Descobrir(70));
            Assert.IsTrue(p.Salvar(out _));
            p = Abrir();
            Assert.AreEqual(1, p.ArtigosDescobertos);
            Assert.IsTrue(p.Descobriu(55));
            Assert.IsFalse(p.Descobriu(54));
        }

        [Test]
        public void ArtigosImpossiveis_SaemDoSave()
        {
            Escrever("", "{\"versao\":2,\"artigos\":[0,3,3,70]}");
            var p = Abrir();
            Assert.AreEqual(1, p.ArtigosDescobertos);
            Assert.IsTrue(p.Descobriu(3));
        }

        [Test]
        public void SaveDaVersao2_GuardaOsArtigos_EComecaSemDepoimentos()
        {
            Directory.CreateDirectory(_pasta);
            File.Copy("Assets/TribunalZureta/Testes/Fixtures/perfil_v2.json", _repo.Caminho(1));
            var p = Abrir();
            Assert.AreEqual(EstadoCarga.Carregado, p.EstadoCarga);
            Assert.AreEqual(2, p.ArtigosDescobertos);
            Assert.IsNotNull(p.SortearDepoimento(Caso, new Random(1)));
        }

        [Test]
        public void SaveDaVersao6_Abre_MasOJulgamentoDe34FalasNaoContinua()
        {
            Directory.CreateDirectory(_pasta);
            File.Copy("Assets/TribunalZureta/Testes/Fixtures/perfil_v6.json", _repo.Caminho(1));
            var p = Abrir();
            Assert.AreEqual(EstadoCarga.Carregado, p.EstadoCarga);
            var diario = p.Andamento("02-pombo-aluguel").Diario;
            Assert.IsFalse(diario.Desvios);
            Assert.AreEqual((26, true), (diario.Fala, diario.Passos.Count > 0));
            Assert.Throws<FormatException>(() => Julgamento.Abrir(Regras(), diario));
        }

        private static RegrasDoTribunal Regras() => RegrasDoTribunal.Ler(File.ReadAllText("Assets/TribunalZureta/Resources/Dados/regras-do-tribunal.json"));

        [Test]
        public void SaveDaVersao7_GuardaACarreira_MesmoSemContinuarOJulgamento()
        {
            Directory.CreateDirectory(_pasta);
            File.Copy("Assets/TribunalZureta/Testes/Fixtures/perfil_v7.json", _repo.Caminho(1));
            for (var vez = 0; vez < 3; vez++) // a segunda já é da versão 8, e a terceira, depois de esquecer o julgamento
            {
                var p = Abrir();
                Assert.AreEqual(EstadoCarga.Carregado, p.EstadoCarga);
                Assert.AreEqual((2, 2, 2), (p.TotalJulgamentos, p.Historico.Count, p.ArtigosDescobertos));
                Assert.IsTrue(p.CasoVencido(Papel.Bandido, Caso));
                Assert.IsTrue(p.Conquistou("bandido-suborno-aceito"));
                Assert.IsTrue(GuiaDaPartida.Avisos.All(p.ViuAviso), "Quem já jogava não precisa do guia.");

                var partida = p.Andamento("02-pombo-aluguel");
                if (vez == 2)
                {
                    Assert.IsNull(partida);
                    break;
                }
                Assert.AreEqual(((FormaDeResposta?)null, false, (CasoInventado)null, (double?)null), (partida.Resposta, partida.SemFiltro, partida.Caso, partida.Diario.Absolve));
                Assert.AreEqual("Prossiga, réu.", partida.Sessao.Conversa[1].Texto);
                Assert.AreEqual((24, true), (partida.Diario.Fala, partida.Diario.Passos.Count > 0));
                Assert.Throws<FormatException>(() => Julgamento.Abrir(Regras(), partida.Diario), "O roteiro era o de 34 falas.");
                if (vez == 1) p.EsquecerAndamento("02-pombo-aluguel");
                Assert.IsTrue(p.Salvar(out _));
            }
            StringAssert.Contains("\"versao\": 8", File.ReadAllText(_repo.Caminho(1)));
        }

        [Test]
        public void SaveDaVersao7_SemJulgamentoTerminado_AindaTemOGuia([Values("{\"julgamentos\":0}", "{}", "null", "{\"julgamentos\":\"x\"}")] string bandido)
        {
            var save = Migracoes.Atualizar(JObject.Parse("{\"versao\":7,\"bandido\":" + bandido + "}"));
            Assert.AreEqual(0, ((JArray)save["guiaVisto"]).Count);
        }

        [Test]
        public void Guia_LembraOsAvisos_AcabaComOPrimeiroJulgamento_EPodeSerRevisto()
        {
            var p = Abrir();
            Assert.IsFalse(GuiaDaPartida.Avisos.Any(p.ViuAviso));
            p.AnotarAviso(GuiaDaPartida.Prova);
            Assert.IsTrue(p.Salvar(out _));
            p = Abrir();
            CollectionAssert.AreEqual(new[] { GuiaDaPartida.Prova }, GuiaDaPartida.Avisos.Where(p.ViuAviso));

            p.RegistrarJulgamento(Resultado(Veredito.Condenado));
            p = Abrir();
            Assert.IsTrue(GuiaDaPartida.Avisos.All(p.ViuAviso), "O guia continuou no segundo julgamento.");

            p.ReverGuia();
            Assert.IsTrue(p.Salvar(out _));
            p = Abrir();
            Assert.IsFalse(GuiaDaPartida.Avisos.Any(p.ViuAviso));
            Assert.AreEqual(1, p.TotalJulgamentos, "Rever as dicas mexeu na carreira.");
            p.EncerrarGuia();
            Assert.IsTrue(GuiaDaPartida.Avisos.All(p.ViuAviso));
        }

        [Test]
        public void CamposDaVersao8_VaoEVoltam()
        {
            var dados = new DadosPerfil { SemFiltro = true };
            dados.GuiaVisto.Add("prova");
            var contas = typeof(EstatisticasPapel).GetProperties().Where(c => c.PropertyType == typeof(int)).ToList();
            for (var i = 0; i < contas.Count; i++) contas[i].SetValue(dados.Bandido, i + 1);
            var textos = TextosDoCaso.Ler(File.ReadAllText($"Assets/TribunalZureta/Resources/{TextosDoCaso.Caminho(Caso, "pt-BR")}.json"), Regras());
            textos.Desfechos = null; // um caso da IA pode não ter todos os textos de um do catálogo
            var diario = new DiarioDoJulgamento { CasoId = "ia-1", JuizId = "incisorio-virgulus", Depoimento = "Contra 1", Semente = 3, Desvios = true, Absolve = 6.5, ProvaFalsa = 2 };
            dados.Andamentos["ia-1"] = new PartidaSalva
            {
                Diario = Julgamento.Abrir(Regras(), diario).Diario(), Sessao = new EstadoDaSessao(), Idioma = "pt-BR", Resposta = FormaDeResposta.Texto, SemFiltro = true,
                Caso = new CasoInventado { Nome = "O cone que fugiu", Testemunha = Caso, Objeto = "02-pombo-aluguel", Cenario = "05-meias-diferentes", Textos = textos }
            };
            Assert.IsTrue(_repo.Salvar(1, dados, out var erro), erro);

            var carga = _repo.Carregar(1);
            Assert.AreEqual(EstadoCarga.Carregado, carga.Estado, carga.Erro);
            Assert.IsTrue(carga.Dados.SemFiltro);
            CollectionAssert.AreEqual(new[] { "prova" }, carga.Dados.GuiaVisto);
            for (var i = 0; i < contas.Count; i++) Assert.AreEqual(i + 1, contas[i].GetValue(carga.Dados.Bandido), contas[i].Name);
            var partida = carga.Dados.Andamentos["ia-1"];
            Assert.AreEqual(((FormaDeResposta?)FormaDeResposta.Texto, true, (double?)6.5), (partida.Resposta, partida.SemFiltro, partida.Diario.Absolve), "O diário perdeu o limite ao ser refeito.");
            Assert.AreEqual(2, partida.Diario.ProvaFalsa);
            Assert.AreEqual(("O cone que fugiu", Caso, "02-pombo-aluguel", "05-meias-diferentes"), (partida.Caso.Nome, partida.Caso.Testemunha, partida.Caso.Objeto, partida.Caso.Cenario));
            Assert.AreEqual((textos.Crime, textos.PenaSuprema), (partida.Caso.Textos.Crime, partida.Caso.Textos.PenaSuprema));
            CollectionAssert.AreEqual(textos.Provas.Select(x => (x.Nome, x.Falsa)), partida.Caso.Textos.Provas.Select(x => (x.Nome, x.Falsa)));
            Assert.AreEqual(textos.Ocultas[0].Versoes[LadoDaTestemunha.Favor].Chave, partida.Caso.Textos.Ocultas[0].Versoes[LadoDaTestemunha.Favor].Chave);
            Assert.DoesNotThrow(() => Julgamento.Abrir(Regras(), partida.Diario));
        }

        [Test]
        public void CamposDaVersao8_Estragados_NaoDerrubamACarreira()
        {
            Escrever("", @"{""versao"":8,""guiaVisto"":null,""bandido"":{""julgamentos"":3,""panes"":-2},""andamentos"":{""ia-1"":{
                ""diario"":{""id"":""a"",""casoId"":""ia-1"",""juizId"":""j"",""passos"":[]},""sessao"":{""conversa"":[]},""idioma"":""en"",""caso"":{""nome"":""x""}}}}");
            var p = Abrir();
            Assert.AreEqual(EstadoCarga.Carregado, p.EstadoCarga);
            Assert.AreEqual((3, 0), (p.TotalJulgamentos, p.Estatisticas(Papel.Bandido).Panes));
            Assert.IsNull(p.Andamento("ia-1"), "Um caso sem os textos não dá para jogar.");
            Assert.IsTrue(p.Salvar(out _));
        }

        [Test]
        public void Depoimentos_SoRepetemDepoisDeOuvirTodos()
        {
            var sorteio = new Random(1);
            for (var rodada = 0; rodada < 2; rodada++)
            {
                var ouvidos = new HashSet<string>();
                for (var i = 0; i < 9; i++)
                {
                    var p = Abrir(); // de novo a cada vez: tem de vir do save
                    var d = p.SortearDepoimento(Caso, sorteio);
                    Assert.IsTrue(ouvidos.Add(d.Id), $"Repetiu {d.Id}.");
                    p.OuvirDepoimento(Caso, d);
                    Assert.IsTrue(p.Salvar(out _));
                }
            }
        }

        [Test]
        public void DepoimentosImpossiveis_SaemDoSave()
        {
            Escrever("", "{\"versao\":3,\"depoimentosOuvidos\":{\"x\":null,\"" + Caso + "\":[\"Contra 9\",\"Contra 1\"]}}");
            var p = Abrir();
            Assert.AreEqual(EstadoCarga.Carregado, p.EstadoCarga);
            for (var i = 0; i < 100; i++) Assert.AreNotEqual("Contra 1", p.SortearDepoimento(Caso, new Random(i)).Id);
        }

        // ---- Progressão ----

        [Test]
        public void MesmoJulgamentoRegistradoDuasVezes_ContaUmaSo()
        {
            var r = Resultado(Veredito.Absolvido);
            Abrir().RegistrarJulgamento(r);
            var p = Abrir();
            var repetido = p.RegistrarJulgamento(r);
            Assert.AreEqual(1, p.TotalJulgamentos);
            Assert.IsEmpty(repetido.NovasConquistas);
        }

        [Test]
        public void Casos_SoAbremComAAbsolvicaoDoResponsavel()
        {
            var catalogo = Catalogo.Ler(ConteudoDeTeste, "[]");
            var p = Perfil.Abrir(_repo, catalogo, 1);

            CollectionAssert.AreEqual(new[] { true, false, false }, catalogo.Casos.Select(c => p.Liberado(c.Id)));
            Assert.Throws<ArgumentException>(() => p.RegistrarJulgamento(DoCaso("c2", "j2", Veredito.Absolvido)));

            Assert.IsNull(p.RegistrarJulgamento(DoCaso("c1", "j1", Veredito.Condenado)).CasoLiberado);
            Assert.AreEqual("c2", p.RegistrarJulgamento(DoCaso("c1", "j1", Veredito.Absolvido)).CasoLiberado.Id);
            Assert.IsNull(p.RegistrarJulgamento(DoCaso("c1", "j1", Veredito.Absolvido)).CasoLiberado); // revisitar não abre outro

            p = Perfil.Abrir(_repo, catalogo, 1);
            Assert.IsNull(p.RegistrarJulgamento(DoCaso("c2", "j1", Veredito.Absolvido)).CasoLiberado, "O juiz não é o do caso.");
            Assert.IsFalse(p.CasoVencido(Papel.Bandido, "c2"));
            Assert.AreEqual("c3", p.RegistrarJulgamento(DoCaso("c2", "j2", Veredito.Absolvido)).CasoLiberado.Id);
            Assert.IsNull(p.RegistrarJulgamento(DoCaso("c1", "j1", Veredito.Condenado)).CasoLiberado);
            Assert.IsTrue(p.CasoVencido(Papel.Bandido, "c1"), "Perder depois não desfaz a vitória.");
            Assert.IsFalse(p.Liberado("nao-existe"));
        }

        [Test]
        public void TribunalAmolece_SoComDerrotaFinalParaOResponsavel_ESoAteAVitoria()
        {
            Perfil Reabrir() => Perfil.Abrir(_repo, Catalogo.Ler(ConteudoDeTeste, "[]"), 1);
            var p = Reabrir();
            int Derrotas(string caso, string juiz) => p.DerrotasQueAmolecem(Papel.Bandido, caso, juiz);
            Assert.AreEqual(0, Derrotas("c1", "j1"));

            p.RegistrarJulgamento(DoCaso("c1", "j1", Veredito.Condenado));
            p.RegistrarJulgamento(DoCaso("c1", "j1", Veredito.Condenado, "j3"));
            p.RegistrarJulgamento(DoCaso("c1", "j1", Veredito.PenaSuprema));
            p = Reabrir();
            Assert.AreEqual((3, 0, 0), (Derrotas("c1", "j1"), Derrotas("c2", "j2"), p.DerrotasQueAmolecem(Papel.Juiz, "c1", "j1")));

            p.RegistrarJulgamento(DoCaso("c1", "j1", Veredito.Absolvido));
            Assert.AreEqual(0, Derrotas("c1", "j1"), "Depois da vitória, volta ao normal.");
            p.RegistrarJulgamento(DoCaso("c1", "j1", Veredito.Condenado));
            Assert.AreEqual(0, Derrotas("c1", "j1"), "Quem já venceu não precisa de ajuda.");

            p.RegistrarJulgamento(DoCaso("c2", "j1", Veredito.Condenado));
            Assert.AreEqual((0, 0), (Derrotas("c2", "j1"), Derrotas("c2", "j2")), "Perder para outro juiz não conta.");
            p.RegistrarJulgamento(DoCaso("c2", "j2", Veredito.Condenado));
            Assert.AreEqual((0, 1), (Derrotas("c2", "j1"), Derrotas("c2", "j2")));

            // Absolvido por outro juiz não vence o caso: a ajuda continua.
            p.RegistrarJulgamento(DoCaso("c2", "j1", Veredito.Absolvido));
            Assert.AreEqual(1, Derrotas("c2", "j2"));
        }

        [Test]
        public void Juizes_FicamDisponiveisDepoisDeAbsolver()
        {
            var p = Perfil.Abrir(_repo, Catalogo.Ler(ConteudoDeTeste, "[]"), 1);
            string Disponiveis(string caso) => string.Join(" ", p.OponentesDisponiveis(Papel.Bandido, caso).Select(o => o.Id));

            Assert.AreEqual("j1", Disponiveis("c1"));
            Assert.Throws<ArgumentException>(() => p.RegistrarJulgamento(DoCaso("c1", "j2", Veredito.Absolvido)));
            Assert.IsNull(p.RegistrarJulgamento(DoCaso("c1", "j1", Veredito.Condenado)).HistoriaLiberada);
            Assert.AreEqual("j2", Disponiveis("c2"));

            Assert.AreEqual("j1", p.RegistrarJulgamento(DoCaso("c1", "j1", Veredito.Absolvido)).HistoriaLiberada);
            Assert.IsNull(p.RegistrarJulgamento(DoCaso("c1", "j1", Veredito.Absolvido)).HistoriaLiberada, "Só na primeira vez.");
            Assert.AreEqual("j2 j1", Disponiveis("c2"), "O responsável vem primeiro.");
            Assert.AreEqual("j1", Disponiveis("c1"));
            Assert.AreEqual("b1", p.OponentesDisponiveis(Papel.Juiz, "c1").Single().Id);
        }

        [Test]
        public void AbsolvicaoNoRecurso_VenceOCaso_MasNaoLiberaNenhumJuiz()
        {
            var p = Perfil.Abrir(_repo, Catalogo.Ler(ConteudoDeTeste, "[]"), 1);
            Assert.Throws<ArgumentException>(() => p.RegistrarJulgamento(DoCaso("c1", "j1", Veredito.Absolvido, "j1")));

            var resumo = p.RegistrarJulgamento(DoCaso("c1", "j1", Veredito.Absolvido, "j3"));
            Assert.AreEqual("c2", resumo.CasoLiberado.Id);
            Assert.IsNull(resumo.HistoriaLiberada);
            p = Perfil.Abrir(_repo, Catalogo.Ler(ConteudoDeTeste, "[]"), 1);
            Assert.IsTrue(p.CasoVencido(Papel.Bandido, "c1"));
            Assert.IsFalse(p.Venceu(Papel.Bandido, "j1"));
            Assert.IsFalse(p.Venceu(Papel.Bandido, "j3"));

            p.RegistrarJulgamento(DoCaso("c1", "j1", Veredito.Absolvido));
            Assert.IsNull(p.RegistrarJulgamento(DoCaso("c2", "j1", Veredito.Absolvido, "j3")).CasoLiberado, "O recurso não era contra o responsável.");
        }

        [Test]
        public void CasoNovoAntesDoJaJogado_NaoFechaOQueEstavaAberto()
        {
            Abrir().RegistrarJulgamento(Resultado(Veredito.Absolvido));
            var novo = Catalogo.Ler("{\"casos\":[{\"id\":\"01-novo\",\"juiz\":\"a\"},{\"id\":\"" + Caso + "\",\"juiz\":\"b\"}],\"personagens\":[{\"id\":\"a\",\"nome\":\"A\",\"papel\":\"Juiz\"},{\"id\":\"b\",\"nome\":\"B\",\"papel\":\"Juiz\"}]}", "[]");
            var p = Perfil.Abrir(_repo, novo, 1);
            Assert.IsTrue(p.Liberado("01-novo"));
            Assert.IsTrue(p.Liberado(Caso));
        }

        [Test]
        public void PapeisTemEstatisticasSeparadas()
        {
            var p = Perfil.Abrir(_repo, Catalogo.Ler(ConteudoDeTeste, "[]"), 1);
            p.RegistrarJulgamento(new ResultadoJulgamento { Papel = Papel.Bandido, CasoId = "c1", OponenteId = "j1" });
            p.RegistrarJulgamento(new ResultadoJulgamento { Papel = Papel.Juiz, CasoId = "c1", OponenteId = "b1" });
            Assert.AreEqual(1, p.Estatisticas(Papel.Juiz).Julgamentos);
            Assert.AreEqual(1, p.Estatisticas(Papel.Bandido).Julgamentos);
        }

        [Test]
        public void ResultadoInvalido_ERecusadoSemMudarNada()
        {
            var p = Abrir();
            var casoErrado = Resultado(Veredito.Absolvido);
            casoErrado.CasoId = "nao-existe";
            var mesmoPapel = Resultado(Veredito.Absolvido);
            mesmoPapel.Papel = Papel.Juiz;
            var negativo = Resultado(Veredito.Absolvido);
            negativo.SubornosAceitos = -1;

            foreach (var r in new[] { casoErrado, mesmoPapel, negativo })
                Assert.Throws<ArgumentException>(() => p.RegistrarJulgamento(r));
            Assert.AreEqual(0, p.TotalJulgamentos);
        }

        // ---- Conquistas ----

        [Test]
        public void Conquistas_SaemNaHoraCertaEUmaVezSo()
        {
            var p = Perfil.Abrir(_repo, Catalogo.Ler(ConteudoDeTeste, File.ReadAllText("Assets/TribunalZureta/Resources/Dados/conquistas.json")), 1);
            string[] Julgar(string caso, string juiz, Veredito v, string recurso = null) => Ids(p.RegistrarJulgamento(DoCaso(caso, juiz, v, recurso)).NovasConquistas);

            CollectionAssert.AreEquivalent(new[] { "bandido-primeiro-julgamento", "bandido-primeira-absolvicao" }, Julgar("c1", "j1", Veredito.Absolvido));
            Assert.IsEmpty(Julgar("c1", "j1", Veredito.Absolvido));
            Assert.IsEmpty(Julgar("c2", "j2", Veredito.Absolvido));
            Assert.IsEmpty(Julgar("c3", "j3", Veredito.Condenado));
            CollectionAssert.AreEqual(new[] { "bandido-absolvido-no-recurso" }, Julgar("c3", "j3", Veredito.Absolvido, "j1"));
            Assert.IsEmpty(Julgar("c3", "j3", Veredito.Absolvido), "Três juízes já não bastam: ver ConquistasTestes.");
        }

        [Test]
        public void ConquistaNovaNoJogo_ERetroativa()
        {
            Perfil.Abrir(_repo, Catalogo.Ler(ConteudoDeTeste, "[]"), 1)
                .RegistrarJulgamento(new ResultadoJulgamento { Papel = Papel.Bandido, CasoId = "c1", OponenteId = "j1" });

            var p = Abrir();
            CollectionAssert.Contains(Ids(p.ConquistasAoAbrir), "bandido-primeiro-julgamento");
            Assert.IsEmpty(Abrir().ConquistasAoAbrir);
        }

        [Test]
        public void Andamento_ParaNaMeta()
        {
            var p = Abrir();
            var dez = ServicoPerfil.LerCatalogo().Conquistas.Single(c => c.Id == "bandido-dez-julgamentos");
            for (var i = 1; i <= 12; i++)
            {
                p.RegistrarJulgamento(Resultado(Veredito.Condenado));
                Assert.AreEqual(Math.Min(i, 10), p.Andamento(dez));
                Assert.AreEqual(i >= 10, p.Conquistou(dez.Id));
            }
        }

        [Test]
        public void ConquistasRaras_ExigemOResultadoEmCadaUmDos20Crimes()
        {
            var casos = string.Join(",", Enumerable.Range(1, 20).Select(i => $"{{\"id\":\"c{i}\",\"juiz\":\"j{i}\"}}"));
            var juizes = string.Join(",", Enumerable.Range(1, 20).Select(i => $"{{\"id\":\"j{i}\",\"nome\":\"J\",\"papel\":\"Juiz\"}}"));
            var conteudo = $"{{\"casos\":[{casos}],\"personagens\":[{juizes}]}}";
            var conquistas = File.ReadAllText("Assets/TribunalZureta/Resources/Dados/conquistas.json");
            var p = Perfil.Abrir(_repo, Catalogo.Ler(conteudo, conquistas), 1);

            void Julgar(int caso, Veredito v) => p.RegistrarJulgamento(new ResultadoJulgamento
                { Papel = Papel.Bandido, CasoId = "c" + caso, OponenteId = "j" + caso, Veredito = v });

            for (var i = 0; i < 25; i++) Julgar(1, Veredito.Absolvido); // repetir o mesmo crime não vale
            for (var i = 2; i <= 19; i++) Julgar(i, Veredito.Absolvido);
            Assert.IsFalse(p.Conquistou("bandido-absolvido-em-tudo"));
            Julgar(20, Veredito.Absolvido);
            Assert.IsTrue(p.Conquistou("bandido-absolvido-em-tudo"));

            Assert.IsFalse(p.Conquistou("bandido-condenado-em-tudo"));
            for (var i = 1; i <= 19; i++) Julgar(i, Veredito.Condenado);
            Assert.IsFalse(p.Conquistou("bandido-condenado-em-tudo"));
            Julgar(20, Veredito.PenaSuprema); // Pena Suprema também é condenação
            Assert.IsTrue(p.Conquistou("bandido-condenado-em-tudo"));
        }

        [Test]
        public void TodaMetricaTemCalculo()
        {
            foreach (Metrica m in Enum.GetValues(typeof(Metrica)))
            {
                var json = $"[{{\"id\":\"x\",\"nome\":\"n\",\"descricao\":\"d\",\"papel\":\"Juiz\",\"metrica\":\"{m}\",\"meta\":1}}]";
                Assert.DoesNotThrow(() => Perfil.Abrir(_repo, Catalogo.Ler(ConteudoDeTeste, json), 1), m.ToString());
            }
        }

        [Test]
        public void CatalogoComErro_ERecusado()
        {
            const string semMeta = "[{\"id\":\"x\",\"nome\":\"n\",\"descricao\":\"d\",\"papel\":\"Juiz\",\"metrica\":\"Julgamentos\"}]";
            Assert.Throws<FormatException>(() => Catalogo.Ler(ConteudoDeTeste, semMeta));
            Assert.Throws<FormatException>(() => Catalogo.Ler("{\"casos\":[{\"id\":\"a\"},{\"id\":\"a\"}],\"personagens\":[]}", "[]"));
            Assert.Throws<FormatException>(() => Catalogo.Ler(ConteudoDeTeste.Replace("\"juiz\":\"j2\"", "\"juiz\":\"j1\""), "[]"), "Dois casos com o mesmo juiz.");
            Assert.Throws<FormatException>(() => Catalogo.Ler(ConteudoDeTeste.Replace("\"juiz\":\"j2\"", "\"juiz\":\"b1\""), "[]"), "O responsável não é juiz.");
        }

        [Test]
        public void Apagar_TiraOSaveEACopia_SemTocarNosOutros()
        {
            foreach (var slot in new[] { 1, 2 })
                for (var i = 0; i < 2; i++) Assert.IsTrue(_repo.Salvar(slot, new DadosPerfil(), out _)); // a segunda cria o .bak
            Assert.IsTrue(_repo.Apagar(1, out _));
            Assert.AreEqual(EstadoCarga.Novo, _repo.Carregar(1).Estado, "O save apagado voltou pela cópia.");
            Assert.AreEqual(EstadoCarga.Carregado, _repo.Carregar(2).Estado);
            Assert.IsTrue(_repo.Apagar(3, out _), "Apagar um slot vazio não é erro.");
        }

        [Test]
        public void Resumir_ContaSemMexerNosArquivos()
        {
            Assert.IsTrue(Abrir().RegistrarJulgamento(Resultado(Veredito.Absolvido)).Salvo);
            File.WriteAllText(_repo.Caminho(2), "{ lixo");
            var antes = Directory.GetFiles(_pasta).OrderBy(a => a).ToArray();

            var um = _repo.Resumir(1);
            Assert.AreEqual((1, 1), (um.Julgamentos, um.CasosTerminados));
            Assert.Greater(um.Conquistas, 0);
            Assert.Less((DateTime.UtcNow - um.SalvoEm.Value).TotalMinutes, 1);
            Assert.AreEqual(EstadoCarga.Corrompido, _repo.Resumir(2).Estado);
            Assert.IsTrue(_repo.Resumir(2).PodeAbrir);
            Assert.AreEqual(EstadoCarga.Novo, _repo.Resumir(3).Estado);
            Assert.IsNull(_repo.Resumir(3).SalvoEm);

            CollectionAssert.AreEqual(antes, Directory.GetFiles(_pasta).OrderBy(a => a).ToArray());
        }

        [Test]
        public void ServicoPerfil_AbreComOsDadosDoJogo()
        {
            ServicoPerfil.Pasta = _pasta;
            var p = ServicoPerfil.Abrir(1);
            Assert.AreSame(p, ServicoPerfil.Atual);
            Assert.IsTrue(p.RegistrarJulgamento(Resultado(Veredito.Absolvido)).Salvo);
        }
    }
}
