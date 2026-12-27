using System.Collections;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;
using UnityEngine.UIElements;

namespace TribunalZureta.Testes
{
    public class MenuInicialTestes
    {
        private MenuInicial _menu;

        private int _musicaDoJogador, _efeitosDoJogador, _perfilDoJogador;
        private string _idiomaDoJogador, _pasta;
        private bool _palavraoDoJogador;
        private FormaDeResposta _respostaDoJogador;

        [TearDown]
        public void DevolverOpcoes()
        {
            Opcoes.VolumeMusica = _musicaDoJogador;
            Opcoes.VolumeEfeitos = _efeitosDoJogador;
            // Sem escolha do jogador, a opção volta a seguir o idioma do sistema.
            if (_idiomaDoJogador == null) PlayerPrefs.DeleteKey("idioma");
            else Opcoes.Idioma = _idiomaDoJogador;
            Opcoes.Resposta = _respostaDoJogador;
            Opcoes.PalavraoLivre = _palavraoDoJogador;
            Opcoes.Salvar();
            if (_perfilDoJogador == 0) PlayerPrefs.DeleteKey("ultimo-perfil");
            else Opcoes.UltimoPerfil = _perfilDoJogador;
            ServicoPerfil.Apagar(ServicoPerfil.Atual?.Slot ?? 1, out _); // só na pasta de teste; também fecha o perfil
            ServicoPerfil.Pasta = null;
            System.IO.Directory.Delete(_pasta, true);
        }

        [UnitySetUp]
        public IEnumerator Abrir()
        {
            // Perfil descartável: os testes nunca tocam no save do jogador.
            _pasta = System.IO.Path.Combine(Application.temporaryCachePath, "testes-menu-" + System.Guid.NewGuid());
            System.IO.Directory.CreateDirectory(_pasta);
            ServicoPerfil.Pasta = _pasta;
            _perfilDoJogador = PlayerPrefs.GetInt("ultimo-perfil", 0);
            PlayerPrefs.DeleteKey("ultimo-perfil");
            _musicaDoJogador = Opcoes.VolumeMusica;
            _efeitosDoJogador = Opcoes.VolumeEfeitos;
            _idiomaDoJogador = PlayerPrefs.HasKey("idioma") ? Opcoes.Idioma : null;
            _respostaDoJogador = Opcoes.Resposta;
            _palavraoDoJogador = Opcoes.PalavraoLivre;
            Opcoes.Idioma = "pt-BR";
            Opcoes.Resposta = FormaDeResposta.Voz;
            Opcoes.PalavraoLivre = false;
            Opcoes.VolumeMusica = Opcoes.VolumeEfeitos = Opcoes.VolumeMaximo;
            Partida.JaViuAbertura = false;
            yield return SceneManager.LoadSceneAsync("Menu");
            yield return EsperarMenu();
        }

        private IEnumerator EsperarMenu()
        {
            _menu = Object.FindAnyObjectByType<MenuInicial>();
            for (var i = 0; i < 60 && _menu.Tela == null; i++) yield return null;
            Assert.IsNotNull(_menu.Tela, "A tela não foi criada.");
        }

        // Abrir um save leva ao mural. Volta ao menu e reabre a lista.
        private IEnumerator IrAoMuralEVoltar()
        {
            for (var limite = Time.realtimeSinceStartup + 10f; Object.FindAnyObjectByType<SelecaoDeCasos>() == null && Time.realtimeSinceStartup < limite;) yield return null;
            Assert.IsNotNull(Object.FindAnyObjectByType<SelecaoDeCasos>(), "Abrir o save não levou aos casos.");
            yield return SceneManager.LoadSceneAsync("Menu");
            yield return EsperarMenu();
            Assert.IsTrue(_menu.AberturaTerminou, "A abertura tocou de novo.");
            Assert.IsTrue(Fonte(1).isPlaying, "O menu voltou sem música.");
            yield return new WaitForSecondsRealtime(0.8f);
            Assert.AreSame(Botao("jogar"), Foco);
            yield return Apertar("jogar");
        }

        private Button Botao(string nome) => _menu.Tela.Q<Button>(nome);
        private Focusable Foco => _menu.Tela.focusController.focusedElement;
        private bool AvisoAberto => _menu.Tela.Q("aviso").resolvedStyle.display == DisplayStyle.Flex;

        // Ordem de criação em MenuInicial: abertura, música, efeitos.
        private AudioSource Fonte(int i) => _menu.GetComponents<AudioSource>()[i];

        private static void Confirmar(VisualElement alvo)
        {
            using var e = NavigationSubmitEvent.GetPooled();
            e.target = alvo;
            alvo.SendEvent(e);
        }

        private static void Cancelar(VisualElement alvo)
        {
            using var e = NavigationCancelEvent.GetPooled();
            e.target = alvo;
            alvo.SendEvent(e);
        }

        // Quem testa o vídeo não precisa esperar os quadros de aviso.
        private IEnumerator PassarAvisos()
        {
            for (var limite = Time.realtimeSinceStartup + 10f; !_menu.AvisosTerminaram && Time.realtimeSinceStartup < limite;)
            {
                Confirmar(_menu.Tela);
                yield return null;
            }
            Assert.IsTrue(_menu.AvisosTerminaram);
            Assert.IsFalse(_menu.AberturaTerminou, "Pular os avisos pulou também o vídeo.");
        }

        private string QuadroVisivel()
        {
            foreach (var nome in new[] { "quadro-zueira", "quadro-doida", "quadro-ia", "quadro-creditos" })
                if (_menu.Tela.Q(nome).resolvedStyle.display == DisplayStyle.Flex) return nome;
            return null;
        }

        [UnityTest]
        public IEnumerator Avisos_PassamSozinhos_NaOrdem_ECabemNaTela()
        {
            foreach (var nome in new[] { "quadro-zueira", "quadro-doida", "quadro-ia", "quadro-creditos" })
            {
                for (var limite = Time.realtimeSinceStartup + 10f; QuadroVisivel() != nome && Time.realtimeSinceStartup < limite;) yield return null;
                Assert.AreEqual(nome, QuadroVisivel());
                yield return new WaitForSecondsRealtime(1f);
                Assert.IsFalse(_menu.GetComponent<UnityEngine.Video.VideoPlayer>().isPlaying, "O vídeo começou atrás dos avisos.");
                var palco = _menu.Tela.Q("palco").worldBound;
                var placa = _menu.Tela.Q(nome).Q(className: "quadro-placa").worldBound;
                Assert.Greater(placa.width, 100f, nome);
                Assert.IsTrue(placa.xMin >= palco.xMin && placa.xMax <= palco.xMax && placa.yMin >= palco.yMin && placa.yMax <= palco.yMax, $"{nome}: {placa}");
            }
            for (var limite = Time.realtimeSinceStartup + 10f; !_menu.AvisosTerminaram && Time.realtimeSinceStartup < limite;) yield return null;
            Assert.IsTrue(_menu.AvisosTerminaram);
            Assert.IsFalse(_menu.AberturaTerminou);
        }

        [UnityTest]
        public IEnumerator UmToque_PulaUmAvisoSo()
        {
            while (QuadroVisivel() != "quadro-zueira") yield return null;
            Confirmar(_menu.Tela);
            Confirmar(_menu.Tela); // tecla e confirmação do mesmo toque
            yield return new WaitForSecondsRealtime(0.6f);
            Assert.AreEqual("quadro-doida", QuadroVisivel());
            Cancelar(_menu.Tela);
            Assert.IsTrue(_menu.AberturaTerminou, "Cancelar não pulou tudo.");
        }

        [UnityTest]
        public IEnumerator Abertura_TocaAteOFim_EPassaParaOMenu()
        {
            yield return PassarAvisos();
            var inicio = Time.realtimeSinceStartup;
            var video = _menu.GetComponent<UnityEngine.Video.VideoPlayer>();
            var maiorDesvio = 0f;
            while (!_menu.AberturaTerminou && Time.realtimeSinceStartup - inicio < 12f)
            {
                if (video.time > 1 && video.time < 3) maiorDesvio = Mathf.Max(maiorDesvio, Mathf.Abs((float)video.time - Fonte(0).time));
                yield return null;
            }
            Debug.Log($"[UI check] maior desvio entre som e vídeo: {maiorDesvio * 1000:0} ms");
            Assert.Less(maiorDesvio, 0.1f, "Som e imagem da abertura fora de sincronia.");
            Assert.IsTrue(Fonte(1).isPlaying, "A música não começou.");
            Assert.IsTrue(Fonte(0).isPlaying, "O fim do som da abertura foi cortado.");
            var durou = Time.realtimeSinceStartup - inicio;
            Assert.IsTrue(_menu.AberturaTerminou);
            Assert.Greater(durou, 2.5f, "O vídeo foi interrompido antes do fim.");
            yield return new WaitForSecondsRealtime(0.5f);
            Assert.AreEqual(DisplayStyle.None, _menu.Tela.Q("abertura").resolvedStyle.display);
            Assert.AreSame(Botao("jogar"), Foco);
        }

        [UnityTest]
        public IEnumerator Travada_NoCarregamento_NaoPulaAAbertura()
        {
            yield return SceneManager.LoadSceneAsync("Menu");
            _menu = Object.FindAnyObjectByType<MenuInicial>();
            yield return EsperarMenu();
            yield return PassarAvisos();
            System.Threading.Thread.Sleep(5500);
            for (var i = 0; i < 10; i++) yield return null;
            Assert.IsFalse(_menu.AberturaTerminou);
        }

        [UnityTest]
        public IEnumerator FimFalsoDoVideo_RecomecaAAbertura()
        {
            yield return PassarAvisos();
            var video = _menu.GetComponent<UnityEngine.Video.VideoPlayer>();
            for (var vez = 0; vez < 2; vez++)
            {
                while (!video.isPlaying || video.time < 0.2 || video.time > 1) yield return null;
                _menu.SendMessage("AoTerminarVideo", video); // o que a Unity faz quando erra
                yield return null;
                Assert.IsFalse(_menu.AberturaTerminou);
            }
            var maiorTempo = 0.0;
            var limite = Time.realtimeSinceStartup + 10f;
            while (!_menu.AberturaTerminou && Time.realtimeSinceStartup < limite)
            {
                maiorTempo = System.Math.Max(maiorTempo, video.time);
                yield return null;
            }
            Assert.IsTrue(_menu.AberturaTerminou);
            Assert.Greater(maiorTempo, 3.3, "A abertura não tocou inteira depois de recomeçar.");
        }

        [UnityTest]
        public IEnumerator Travada_NoComecoDoVideo_SomAcompanhaAImagem()
        {
            yield return PassarAvisos();
            var video = _menu.GetComponent<UnityEngine.Video.VideoPlayer>();
            while (!video.isPlaying) yield return null;
            System.Threading.Thread.Sleep(1500);
            for (var i = 0; i < 30; i++) yield return null;
            Assert.IsFalse(_menu.AberturaTerminou);
            Assert.Less(Mathf.Abs((float)video.time - Fonte(0).time), 0.12f);
        }

        [UnityTest]
        public IEnumerator PularAbertura_NaoApertaJogarSemQuerer()
        {
            yield return PassarAvisos();
            Assert.IsFalse(Botao("jogar").enabledInHierarchy);
            yield return new WaitForSecondsRealtime(0.3f); // passa do intervalo entre dois pulos
            Confirmar(_menu.Tela);
            Assert.IsTrue(_menu.AberturaTerminou);
            Assert.IsFalse(Botao("jogar").enabledInHierarchy);
            yield return new WaitForSecondsRealtime(0.5f);
            Assert.IsFalse(Fonte(0).isPlaying, "O som da abertura continuou depois de pular.");
            Assert.IsTrue(Fonte(1).isPlaying && Fonte(1).loop, "A música não está tocando em laço.");
            Assert.IsFalse(Fonte(2).isPlaying, "Um efeito tocou sem o jogador mexer.");
            Assert.IsFalse(AvisoAberto);
            Assert.AreSame(Botao("jogar"), Foco);
        }

        private static void Mover(VisualElement alvo, NavigationMoveEvent.Direction direcao)
        {
            using var e = NavigationMoveEvent.GetPooled(direcao);
            e.target = alvo;
            alvo.SendEvent(e);
        }

        private VisualElement FocoAtual => (VisualElement)Foco;
        private bool Aberta(string placa) => _menu.Tela.Q(placa).resolvedStyle.display == DisplayStyle.Flex;

        private IEnumerator Apertar(string botao)
        {
            Assert.IsTrue(Botao(botao).enabledInHierarchy, botao + " está desligado.");
            Botao(botao).Focus();
            Confirmar(Botao(botao));
            yield return null;
            yield return null;
        }

        private string Acao(int slot) => _menu.Tela.Q("perfil-" + slot).Q<Label>(className: "perfil-acao").text;
        private bool Existe(int slot) => System.IO.File.Exists(System.IO.Path.Combine(_pasta, $"perfil_{slot}.json"));

        [UnityTest]
        public IEnumerator Saves_CriaContinuaEApagaComConfirmacao()
        {
            _menu.TerminarAbertura();
            yield return new WaitForSecondsRealtime(0.5f);
            Botao("sair").Focus();
            yield return null;
            Assert.IsTrue(Fonte(2).isPlaying, "Mudar a seleção não fez som.");

            yield return Apertar("jogar");
            Assert.IsTrue(Aberta("tela-perfis"));
            Assert.IsFalse(Botao("jogar").enabledInHierarchy, "O menu atrás da placa ficou ativo.");
            Assert.AreSame(Botao("perfil-1"), Foco);
            for (var slot = 1; slot <= 3; slot++)
            {
                Assert.AreEqual("Novo jogo", Acao(slot));
                Assert.IsFalse(Existe(slot), "Só olhar a lista criou um arquivo.");
                Assert.AreEqual(Visibility.Hidden, Botao("apagar-" + slot).resolvedStyle.visibility);
            }

            // Novo
            yield return Apertar("perfil-2");
            Assert.IsTrue(Existe(2));
            Assert.AreEqual(2, ServicoPerfil.Atual.Slot);
            Assert.IsFalse(AvisoAberto);
            yield return IrAoMuralEVoltar();
            Assert.AreSame(Botao("perfil-2"), Foco);
            Assert.AreEqual("Continuar", Acao(2));

            // Continuar mantém o progresso
            var catalogo = ServicoPerfil.LerCatalogo();
            ServicoPerfil.Atual.RegistrarJulgamento(new ResultadoJulgamento
            {
                Id = "a", Papel = Papel.Bandido, Veredito = Veredito.Absolvido, CasoId = catalogo.Casos[0].Id,
                OponenteId = catalogo.Casos[0].Juiz
            });
            yield return Apertar("perfil-2");
            Assert.AreEqual(1, ServicoPerfil.Atual.TotalJulgamentos);
            yield return IrAoMuralEVoltar();
            StringAssert.Contains("Julgamentos: 1", _menu.Tela.Q("perfil-2").Q<Label>(className: "perfil-detalhe").text);

            // Desistir de apagar, pelo botão e pelo cancelar
            foreach (var cancelar in new[] { false, true })
            {
                yield return Apertar("apagar-2");
                Assert.IsTrue(Aberta("tela-apagar"));
                Assert.AreEqual("Apagar o Save 2?", _menu.Tela.Q<Label>("apagar-pergunta").text);
                Assert.AreSame(Botao("apagar-nao"), Foco, "A seleção tem de começar em Manter.");
                if (cancelar) Cancelar(FocoAtual); else Confirmar(FocoAtual);
                yield return null;
                yield return null;
                Assert.IsTrue(Existe(2));
                Assert.IsTrue(Aberta("tela-perfis"));
                Assert.AreSame(Botao("apagar-2"), Foco);
            }

            // Apagar
            yield return Apertar("apagar-2");
            Mover(FocoAtual, NavigationMoveEvent.Direction.Right);
            yield return null;
            Assert.AreSame(Botao("apagar-sim"), Foco);
            yield return Apertar("apagar-sim");
            Assert.IsFalse(Existe(2));
            Assert.IsNull(ServicoPerfil.Atual, "O save apagado continuou aberto.");
            Assert.AreEqual("Novo jogo", Acao(2));
            Assert.AreSame(Botao("perfil-2"), Foco);

            Cancelar(FocoAtual);
            yield return null;
            yield return null;
            Assert.IsFalse(Aberta("tela-perfis"));
            Assert.AreSame(Botao("jogar"), Foco);
        }

        [UnityTest]
        public IEnumerator Saves_ComProblema_AvisamENaoSomem()
        {
            var danificado = System.IO.Path.Combine(_pasta, "perfil_1.json");
            var novo = System.IO.Path.Combine(_pasta, "perfil_3.json");
            System.IO.File.WriteAllText(danificado, "{ lixo");
            System.IO.File.WriteAllText(novo, "{\"versao\": 999}");
            _menu.TerminarAbertura();
            yield return new WaitForSecondsRealtime(0.5f);
            for (var vez = 0; vez < 2; vez++) // olhar a lista não pode mudar o que ela mostra
            {
                yield return Apertar("jogar");
                Assert.AreEqual("Começar de novo", Acao(1));
                Assert.AreEqual("Novo jogo", Acao(2));
                Assert.IsFalse(Botao("perfil-3").enabledSelf, "Um save de versão mais nova não pode ser aberto.");
                Assert.AreEqual(Visibility.Visible, Botao("apagar-3").resolvedStyle.visibility);
                yield return Apertar("perfis-voltar");
            }
            Assert.AreEqual("{ lixo", System.IO.File.ReadAllText(danificado));

            yield return Apertar("jogar");
            Botao("apagar-3").Focus();
            Mover(FocoAtual, NavigationMoveEvent.Direction.Down);
            yield return null;
            Assert.AreSame(Botao("perfis-voltar"), Foco);
        }

        [UnityTest]
        public IEnumerator Opcoes_MudamOVolumeNaHora_ELembramDepois()
        {
            _menu.TerminarAbertura();
            yield return new WaitForSecondsRealtime(0.5f);
            Botao("opcoes").Focus();
            Confirmar(Botao("opcoes"));
            yield return null;
            yield return null;
            var musica = _menu.Tela.Q<SliderInt>("volume-musica");
            var efeitos = _menu.Tela.Q<SliderInt>("volume-efeitos");
            Assert.AreEqual(DisplayStyle.Flex, _menu.Tela.Q("tela-opcoes").resolvedStyle.display);
            Assert.AreSame(musica, Foco);
            Assert.AreEqual(10, musica.value);

            // Só com direcional: esquerda diminui, baixo troca de linha.
            for (var i = 0; i < 5; i++) { Mover(FocoAtual, NavigationMoveEvent.Direction.Left); yield return null; }
            Assert.AreEqual(5, musica.value);
            Assert.AreEqual(0.25f, Fonte(1).volume, 0.001f);
            Assert.AreEqual(1f, Fonte(2).volume, 0.001f, "A música mudou o volume dos efeitos.");
            Assert.AreEqual("50%", _menu.Tela.Q<Label>("volume-musica-valor").text);

            Mover(FocoAtual, NavigationMoveEvent.Direction.Down);
            yield return null;
            Assert.AreSame(efeitos, Foco);
            for (var i = 0; i < 12; i++) { Mover(FocoAtual, NavigationMoveEvent.Direction.Left); yield return null; }
            Assert.AreEqual(0f, Fonte(2).volume);
            Assert.AreEqual(0f, Fonte(0).volume, "A abertura ignora o volume dos efeitos.");
            Assert.AreEqual("Mudo", _menu.Tela.Q<Label>("volume-efeitos-valor").text);

            foreach (var nome in new[] { "volume-voz", "saida", "microfone", "idioma", "resposta", "palavrao", "botoes-da-partida", "opcoes-voltar" })
            {
                Mover(FocoAtual, NavigationMoveEvent.Direction.Down);
                yield return null;
                Assert.AreEqual(nome, FocoAtual.name);
            }
            Mover(FocoAtual, NavigationMoveEvent.Direction.Down);
            yield return null;
            Assert.IsTrue(_menu.Tela.Q("tela-opcoes").Contains(FocoAtual), "O foco escapou das opções.");
            Cancelar(FocoAtual);
            yield return null;
            yield return null;
            Assert.AreEqual(DisplayStyle.None, _menu.Tela.Q("tela-opcoes").resolvedStyle.display);
            Assert.AreSame(Botao("opcoes"), Foco);

            // Abrindo o jogo de novo, tudo continua como foi deixado.
            yield return SceneManager.LoadSceneAsync("Menu");
            _menu = Object.FindAnyObjectByType<MenuInicial>();
            for (var i = 0; i < 60 && _menu.Tela == null; i++) yield return null;
            Assert.AreEqual(0.25f, Fonte(1).volume, 0.001f);
            Assert.AreEqual(0f, Fonte(0).volume);
            Assert.AreEqual(5, _menu.Tela.Q<SliderInt>("volume-musica").value);
        }

        [UnityTest]
        public IEnumerator Idioma_TrocaATelaToda_SemPerderOFoco()
        {
            _menu.TerminarAbertura();
            yield return new WaitForSecondsRealtime(0.5f);
            Confirmar(Botao("opcoes"));
            yield return null;
            yield return null;
            var idioma = _menu.Tela.Q<Seletor>("idioma");
            var resposta = _menu.Tela.Q<Seletor>("resposta");
            idioma.Focus();
            yield return null;
            Assert.AreEqual("Português", idioma.Valor);

            foreach (var (jogar, musica, voz) in new[] { ("Play", "Music", "Voice"), ("Jugar", "Música", "Voz"), ("Jugar", "Música", "Voz"), ("Jogar", "Música", "Voz") })
            {
                Mover(idioma, NavigationMoveEvent.Direction.Right);
                yield return null;
                yield return null;
                Assert.AreSame(idioma, Foco);
                Assert.AreEqual(jogar, Botao("jogar").text);
                Assert.AreEqual(musica, _menu.Tela.Q<SliderInt>("volume-musica").label);
                Assert.AreEqual(voz, resposta.Valor);
                _menu.Tela.Query<TextElement>().ForEach(t => Assert.IsFalse(t.text.StartsWith("#") || t.text.StartsWith("menu.") || t.text.StartsWith("opcoes.") || t.text.StartsWith("conquista") || t.text.StartsWith("perfis."), t.text));
            }

            Mover(resposta, NavigationMoveEvent.Direction.Left);
            Assert.AreEqual(FormaDeResposta.Texto, Opcoes.Resposta);
            Assert.AreEqual("Texto", resposta.Valor);

            var palavrao = _menu.Tela.Q<Seletor>("palavrao");
            Assert.AreEqual("Bloqueado", palavrao.Valor);
            Mover(palavrao, NavigationMoveEvent.Direction.Right);
            Assert.IsTrue(Opcoes.PalavraoLivre);
            Assert.AreEqual("Livre", palavrao.Valor);
        }

        [UnityTest]
        public IEnumerator ClicarNoVazio_NaoTiraASelecao()
        {
            _menu.TerminarAbertura();
            yield return new WaitForSecondsRealtime(0.5f);
            using (var e = PointerDownEvent.GetPooled(new Event { type = EventType.MouseDown, button = 0, mousePosition = new Vector2(5, 5) }))
            {
                e.target = _menu.Tela;
                _menu.Tela.SendEvent(e);
            }
            yield return null;
            Assert.AreSame(Botao("jogar"), Foco);
        }

        [UnityTest]
        public IEnumerator Conquistas_MostramGanhasAndamentoEDetalhe()
        {
            var perfil = ServicoPerfil.Abrir(1);
            var catalogo = ServicoPerfil.LerCatalogo();
            foreach (var (id, veredito) in new[] { ("a", Veredito.Absolvido), ("b", Veredito.Condenado), ("c", Veredito.Condenado) })
                perfil.RegistrarJulgamento(new ResultadoJulgamento
                {
                    Id = id, Papel = Papel.Bandido, Veredito = veredito, CasoId = catalogo.Casos[0].Id,
                    OponenteId = catalogo.Casos[0].Juiz
                });

            _menu.TerminarAbertura();
            yield return new WaitForSecondsRealtime(0.5f);
            Botao("conquistas").Focus();
            Confirmar(Botao("conquistas"));
            yield return null;
            yield return null;
            var medalhas = _menu.Tela.Q("medalhas");
            var situacao = _menu.Tela.Q<Label>("detalhe-situacao");
            Assert.AreEqual(10, medalhas.childCount);
            Assert.AreEqual("2 de 10", _menu.Tela.Q<Label>("conquistas-total").text);
            Assert.AreSame(medalhas[0], Foco);
            StringAssert.StartsWith("Ganha em ", situacao.text);
            Assert.IsFalse(medalhas[0].ClassListContains("medalha--falta"));

            Mover(FocoAtual, NavigationMoveEvent.Direction.Right);
            yield return null;
            Assert.AreSame(medalhas[1], Foco, "Direita não foi para a medalha ao lado.");
            Assert.AreEqual("Cliente da Casa", _menu.Tela.Q<Label>("detalhe-nome").text);
            Assert.AreEqual("3 de 10", situacao.text);
            Assert.IsTrue(medalhas[1].ClassListContains("medalha--falta"));

            Mover(FocoAtual, NavigationMoveEvent.Direction.Down);
            yield return null;
            Assert.AreSame(medalhas[6], Foco, "Baixo não foi para a medalha de baixo.");
            Mover(FocoAtual, NavigationMoveEvent.Direction.Down);
            yield return null;
            Assert.AreSame(Botao("conquistas-voltar"), Foco);

            var tela = _menu.Tela.Q("palco").worldBound;
            foreach (var medalha in medalhas.Children())
            {
                Assert.IsNotNull(medalha[0].resolvedStyle.backgroundImage.vectorImage, medalha.name);
                Assert.IsTrue(tela.Overlaps(medalha.worldBound) && medalha.worldBound.yMax < Botao("conquistas-voltar").worldBound.yMin, medalha.name);
            }
            Cancelar(FocoAtual);
            yield return null;
            yield return null;
            Assert.AreSame(Botao("conquistas"), Foco);
        }

        [UnityTest]
        public IEnumerator Artigos_AbremAoLadoDeJogar()
        {
            ServicoPerfil.Abrir(1).Descobrir(1);
            _menu.TerminarAbertura();
            yield return new WaitForSecondsRealtime(0.8f);
            var jogar = Botao("jogar").layout; // sem o giro de quem está selecionado
            var artigos = Botao("artigos").layout;
            Assert.AreEqual(jogar.center.y, artigos.center.y, 6f);
            Assert.Greater(artigos.xMin, jogar.xMax);
            Assert.IsEmpty(Botao("artigos").text, "O usuário pediu só o livro.");

            Mover(FocoAtual, NavigationMoveEvent.Direction.Right);
            yield return null;
            Assert.AreSame(Botao("artigos"), Foco);
            Confirmar(FocoAtual);
            yield return new WaitForSecondsRealtime(1.2f);
            Assert.AreEqual("artigo-1", FocoAtual.name);
            Assert.AreEqual("Descobertos: 1 de 69", _menu.Tela.Q<Label>("livro-total").text);
            StringAssert.StartsWith("O réu não pode começar", _menu.Tela.Q<Label>("artigo-texto").text);
            Assert.IsFalse(Botao("jogar").enabledInHierarchy);

            Cancelar(FocoAtual);
            yield return null;
            Assert.AreSame(Botao("artigos"), Foco);
            Mover(FocoAtual, NavigationMoveEvent.Direction.Left);
            yield return null;
            Assert.AreSame(Botao("jogar"), Foco);
        }

        [UnityTest]
        public IEnumerator Pecas_TemTamanhoEFicamDentroDaTela()
        {
            _menu.TerminarAbertura();
            yield return new WaitForSecondsRealtime(0.8f);
            var palco = _menu.Tela.Q("palco").worldBound;
            foreach (var nome in new[] { "tribunal", "zureta-0", "zureta-5", "martelo", "jogar", "artigos", "sair", "versao" })
            {
                var area = _menu.Tela.Q(nome).worldBound;
                Assert.Greater(area.width, 10, nome);
                Assert.IsTrue(area.xMin >= palco.xMin && area.xMax <= palco.xMax && area.yMin >= palco.yMin - 30 && area.yMax <= palco.yMax, $"{nome}: {area}");
            }
        }
    }
}
