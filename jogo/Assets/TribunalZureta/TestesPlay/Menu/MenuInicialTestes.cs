using System.Collections;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;
using UnityEngine.UIElements;

namespace TribunalZureta.Testes
{
    public partial class MenuInicialTestes
    {
        private MenuInicial _menu;

        private int _musicaDoJogador, _efeitosDoJogador, _perfilDoJogador;
        private string _idiomaDoJogador, _pasta;
        private bool _palavraoDoJogador, _registroDoJogador;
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
            Opcoes.GuardarRegistro = _registroDoJogador;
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
            _registroDoJogador = Opcoes.GuardarRegistro;
            PlayerPrefs.DeleteKey("guardar-registro");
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
        public IEnumerator Carregamento_AvisaNaAbertura_ECobreOMenuAteAIaFicarPronta()
        {
            var leitura = MenuInicial.LerCarga;
            var carga = CargaDaIA.Abrindo;
            MenuInicial.LerCarga = () => carga;
            try
            {
                yield return null;
                yield return null;
                var tela = _menu.Tela.Q("carregamento");
                var texto = tela.Q<Label>("carregamento-texto");
                Assert.AreEqual(DisplayStyle.Flex, _menu.Tela.Q("carregamento-selo").resolvedStyle.display, "A abertura não avisou.");
                Assert.IsFalse(tela.ClassListContains("carregamento--aberto"), "A tela cobriu a abertura.");

                _menu.TerminarAbertura();
                yield return new WaitForSecondsRealtime(0.8f);
                Assert.AreEqual(Visibility.Visible, tela.resolvedStyle.visibility);
                Assert.AreEqual(Textos.De("carregamento.abrindo"), texto.text);
                Confirmar(Botao("jogar"));
                Cancelar(Botao("jogar"));
                yield return null;
                Assert.IsFalse(_menu.Tela.Q("tela-perfis").ClassListContains("aviso--aberto"), "O menu respondeu por trás da tela.");

                carga = CargaDaIA.Parada;
                yield return new WaitForSecondsRealtime(1.2f);
                Assert.AreEqual(Visibility.Hidden, tela.resolvedStyle.visibility, "A tela não saiu.");
                Assert.AreSame(Botao("jogar"), Foco);

                foreach (var idioma in new[] { "pt-BR", "en", "es", "es-ES" })
                {
                    Opcoes.Idioma = idioma;
                    Textos.Traduzir(_menu.Tela);
                    carga = CargaDaIA.TrocandoDeIdioma;
                    yield return new WaitForSecondsRealtime(0.4f);
                    Assert.AreEqual(Textos.De("carregamento.idioma"), texto.text);
                    var placa = tela.Q(className: "quadro-placa").worldBound;
                    Assert.IsTrue(placa.yMin >= 0 && placa.yMax <= _menu.Tela.worldBound.yMax, $"{idioma}: a placa saiu da tela.");
                    carga = CargaDaIA.Parada;
                    yield return new WaitForSecondsRealtime(1f);
                }
                yield return Apertar("jogar");
                Assert.IsTrue(_menu.Tela.Q("tela-perfis").ClassListContains("aviso--aberto"), "O menu não voltou a responder.");
            }
            finally { MenuInicial.LerCarga = leitura; }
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

            foreach (var nome in new[] { "volume-voz", "saida", "microfone", "testar-som", "opcoes-voltar" })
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
        public IEnumerator Opcoes_AbasTrocamSemMouse()
        {
            _menu.TerminarAbertura();
            yield return new WaitForSecondsRealtime(0.5f);
            yield return Apertar("opcoes");
            Assert.IsTrue(Visivel("painel-som"));
            Assert.IsFalse(Visivel("painel-jogo"));
            Assert.IsFalse(Visivel("painel-tela"));

            foreach (var (direcao, foco, painel) in new[]
            {
                (NavigationMoveEvent.Direction.Up, "aba-som", "painel-som"), (NavigationMoveEvent.Direction.Left, "aba-som", "painel-som"),
                (NavigationMoveEvent.Direction.Right, "aba-tela", "painel-tela"), (NavigationMoveEvent.Direction.Down, "modo-de-tela", "painel-tela"),
                (NavigationMoveEvent.Direction.Up, "aba-tela", "painel-tela"),
                (NavigationMoveEvent.Direction.Right, "aba-jogo", "painel-jogo"), (NavigationMoveEvent.Direction.Right, "aba-conforto", "painel-conforto"),
                (NavigationMoveEvent.Direction.Right, "aba-conforto", "painel-conforto"), (NavigationMoveEvent.Direction.Down, "legenda-tamanho", "painel-conforto"),
                (NavigationMoveEvent.Direction.Down, "legenda-ritmo", "painel-conforto"), (NavigationMoveEvent.Direction.Down, "menos-movimento", "painel-conforto"),
                (NavigationMoveEvent.Direction.Down, "opcoes-voltar", "painel-conforto"), (NavigationMoveEvent.Direction.Up, "menos-movimento", "painel-conforto"),
                (NavigationMoveEvent.Direction.Up, "legenda-ritmo", "painel-conforto"), (NavigationMoveEvent.Direction.Up, "legenda-tamanho", "painel-conforto"),
                (NavigationMoveEvent.Direction.Up, "aba-conforto", "painel-conforto"), (NavigationMoveEvent.Direction.Left, "aba-jogo", "painel-jogo"),
                (NavigationMoveEvent.Direction.Down, "idioma", "painel-jogo"), (NavigationMoveEvent.Direction.Down, "resposta", "painel-jogo"),
                (NavigationMoveEvent.Direction.Down, "palavrao", "painel-jogo"), (NavigationMoveEvent.Direction.Down, "sem-filtro", "painel-jogo"),
                (NavigationMoveEvent.Direction.Down, "registro", "painel-jogo"),
                (NavigationMoveEvent.Direction.Down, "abrir-registros", "painel-jogo"), (NavigationMoveEvent.Direction.Down, "botoes-da-partida", "painel-jogo"),
                (NavigationMoveEvent.Direction.Right, "rever-guia", "painel-jogo"), (NavigationMoveEvent.Direction.Up, "abrir-registros", "painel-jogo"),
                (NavigationMoveEvent.Direction.Down, "botoes-da-partida", "painel-jogo"), (NavigationMoveEvent.Direction.Right, "rever-guia", "painel-jogo"),
                (NavigationMoveEvent.Direction.Right, "rever-guia", "painel-jogo"), (NavigationMoveEvent.Direction.Left, "botoes-da-partida", "painel-jogo"),
                (NavigationMoveEvent.Direction.Right, "rever-guia", "painel-jogo"),
                (NavigationMoveEvent.Direction.Down, "opcoes-voltar", "painel-jogo"), (NavigationMoveEvent.Direction.Up, "botoes-da-partida", "painel-jogo"),
                (NavigationMoveEvent.Direction.Up, "abrir-registros", "painel-jogo"), (NavigationMoveEvent.Direction.Up, "registro", "painel-jogo"),
                (NavigationMoveEvent.Direction.Up, "sem-filtro", "painel-jogo"), (NavigationMoveEvent.Direction.Up, "palavrao", "painel-jogo"), (NavigationMoveEvent.Direction.Up, "resposta", "painel-jogo"),
                (NavigationMoveEvent.Direction.Up, "idioma", "painel-jogo"), (NavigationMoveEvent.Direction.Up, "aba-jogo", "painel-jogo"),
                (NavigationMoveEvent.Direction.Left, "aba-tela", "painel-tela"),
                (NavigationMoveEvent.Direction.Left, "aba-som", "painel-som"), (NavigationMoveEvent.Direction.Down, "volume-musica", "painel-som")
            })
            {
                Mover(FocoAtual, direcao);
                yield return null;
                yield return null;
                Assert.AreEqual(foco, FocoAtual.name, direcao.ToString());
                Assert.IsTrue(Visivel(painel), $"{foco}: {painel}");
            }

            // O mouse seleciona ao passar por cima, mas só o clique troca de aba.
            Botao("aba-jogo").Focus();
            yield return null;
            Assert.IsTrue(Visivel("painel-som"));
            yield return Apertar("aba-jogo");
            Assert.IsTrue(Visivel("painel-jogo"));

            foreach (var idioma in Textos.Idiomas)
            {
                Opcoes.Idioma = idioma;
                _menu.SendMessage("Traduzir");
                foreach (var aba in new[] { "aba-som", "aba-jogo", "aba-conforto" })
                {
                    yield return Apertar(aba);
                    var paineis = _menu.Tela.Q("opcoes-paineis").worldBound;
                    var painel = _menu.Tela.Q(aba.Replace("aba", "painel"));
                    foreach (var linha in painel.Children()) Assert.LessOrEqual(linha.worldBound.yMax, paineis.yMax + 1f, $"{idioma}: {linha.name}");
                    painel.Query<TextElement>().ForEach(t =>
                    {
                        Assert.LessOrEqual(t.worldBound.xMax, paineis.xMax, $"{idioma}: \"{t.text}\" saiu da placa.");
                        if (string.IsNullOrEmpty(t.text) || t.parent.ClassListContains("seletor--longo")) return; // nomes de aparelho quebram a linha
                        var largura = t.MeasureTextSize(t.text, 0, VisualElement.MeasureMode.Undefined, 0, VisualElement.MeasureMode.Undefined).x;
                        Assert.LessOrEqual(largura, t.contentRect.width + 1f, $"{idioma}: \"{t.text}\" não cabe.");
                    });
                }
            }
        }

        [UnityTest]
        public IEnumerator ReverDicas_EsvaziaOGuiaDoSave_EAvisaPorCimaDasOpcoes([Values] bool comSave)
        {
            if (comSave)
            {
                ServicoPerfil.Abrir(1).EncerrarGuia();
                Assert.IsTrue(ServicoPerfil.Atual.Salvar(out var erro), erro);
            }
            _menu.TerminarAbertura();
            yield return new WaitForSecondsRealtime(0.5f);
            yield return Apertar("opcoes");
            yield return Apertar("aba-jogo");
            Botao("rever-guia").Focus();
            foreach (var idioma in Textos.Idiomas)
            {
                Opcoes.Idioma = idioma;
                _menu.SendMessage("Traduzir");
                yield return Apertar("rever-guia");
                Assert.IsTrue(AvisoAberto);
                Assert.AreSame(Botao("voltar"), Foco);
                var palco = _menu.Tela.Q("palco");
                Assert.Greater(palco.IndexOf(_menu.Tela.Q("aviso")), palco.IndexOf(_menu.Tela.Q("tela-opcoes")), "O aviso ficou atrás das opções.");
                var texto = _menu.Tela.Q<Label>("aviso-texto");
                Assert.AreEqual(Textos.De("opcoes.guia.pronto", idioma), texto.text);
                Assert.LessOrEqual(texto.MeasureTextSize(texto.text, texto.contentRect.width, VisualElement.MeasureMode.Exactly, 0f, VisualElement.MeasureMode.Undefined).y, texto.contentRect.height + 1f, idioma);
                yield return Apertar("voltar");
                Assert.IsFalse(AvisoAberto);
                Assert.AreSame(Botao("rever-guia"), Foco);
            }
            Assert.AreEqual(comSave ? EstadoCarga.Carregado : EstadoCarga.Novo, ServicoPerfil.Resumir(1).Estado, "Rever as dicas não pode criar um save.");
            foreach (var aviso in GuiaDaPartida.Avisos) Assert.IsFalse(ServicoPerfil.Abrir(1).ViuAviso(aviso), aviso);
        }

        [UnityTest]
        public IEnumerator Registro_ComecaDesligado_EOBotaoAbreAPasta()
        {
            _menu.TerminarAbertura();
            yield return new WaitForSecondsRealtime(0.5f);
            yield return Apertar("opcoes");
            yield return Apertar("aba-jogo");
            var registro = _menu.Tela.Q<Seletor>("registro");
            Assert.IsFalse(Opcoes.GuardarRegistro);
            Assert.AreEqual("Desligado", registro.Valor);
            Mover(registro, NavigationMoveEvent.Direction.Right);
            Assert.IsTrue(Opcoes.GuardarRegistro);
            Assert.AreEqual("Ligado", registro.Valor);

            var mostrar = RegistrosDaPartida.Mostrar;
            string aberta = null;
            RegistrosDaPartida.Mostrar = pasta => aberta = pasta;
            try { yield return Apertar("abrir-registros"); }
            finally { RegistrosDaPartida.Mostrar = mostrar; }
            Assert.AreEqual(System.IO.Path.Combine(_pasta, "registros"), aberta);
            Assert.IsTrue(System.IO.Directory.Exists(aberta), "Antes da primeira partida, a pasta não existiria.");
        }

        [UnityTest]
        public IEnumerator Registro_ValorCabeEntreAsSetas_NosQuatroIdiomas()
        {
            _menu.TerminarAbertura();
            yield return new WaitForSecondsRealtime(0.5f);
            yield return Apertar("opcoes");
            yield return Apertar("aba-jogo");
            var registro = _menu.Tela.Q<Seletor>("registro");
            float Direita(string linha) => _menu.Tela.Q(linha).Query(className: "seletor-seta").Last().worldBound.xMax;
            for (var i = 0; i < 8; i++)
            {
                yield return null;
                yield return null;
                Assert.AreEqual(Direita("palavrao"), Direita("registro"), 1f, $"{Opcoes.Idioma}: \"{registro.Valor}\" empurra a seta.");
                Mover(registro, NavigationMoveEvent.Direction.Right);
                if (i % 2 == 1) Mover(_menu.Tela.Q<Seletor>("idioma"), NavigationMoveEvent.Direction.Right);
            }
        }

        [UnityTest]
        public IEnumerator Idioma_TrocaATelaToda_SemPerderOFoco()
        {
            _menu.TerminarAbertura();
            yield return new WaitForSecondsRealtime(0.5f);
            Confirmar(Botao("opcoes"));
            yield return null;
            yield return null;
            yield return Apertar("aba-jogo");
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
                var feitoCom = _menu.Tela.Q<Label>("feito-com");
                StringAssert.Contains("80%", feitoCom.text);
                Assert.Greater(feitoCom.worldBound.width, 100f);
                Assert.Less(feitoCom.worldBound.xMax, _menu.Tela.Q("versao").worldBound.xMin, "A frase bate na versão.");
                _menu.Tela.Query<TextElement>().ForEach(t => Assert.IsFalse(t.text.StartsWith("#") || t.text.StartsWith("menu.") || t.text.StartsWith("opcoes.") || t.text.StartsWith("teste.") || t.text.StartsWith("conquista") || t.text.StartsWith("perfis."), t.text));
            }

            var preparar = MenuInicial.PrepararIA;
            var pedidos = new System.Collections.Generic.List<FormaDeResposta>();
            MenuInicial.PrepararIA = () => pedidos.Add(Opcoes.Resposta);
            try
            {
                Mover(resposta, NavigationMoveEvent.Direction.Left);
                Assert.AreEqual(FormaDeResposta.Texto, Opcoes.Resposta);
                Assert.AreEqual("Texto", resposta.Valor);
                Mover(resposta, NavigationMoveEvent.Direction.Left);
                Mover(resposta, NavigationMoveEvent.Direction.Left);
                CollectionAssert.AreEqual(new[] { FormaDeResposta.Texto, FormaDeResposta.Voz, FormaDeResposta.Texto }, pedidos, "A IA não soube da troca.");
            }
            finally { MenuInicial.PrepararIA = preparar; }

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
            foreach (var (id, veredito) in new[] { ("a", Veredito.Absolvido), ("b", Veredito.Condenado), ("c", Veredito.Condenado), ("d", Veredito.Condenado) })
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
            var medalhas = _menu.Tela.Q("medalhas-Carreira");
            var rolo = _menu.Tela.Q<ScrollView>("medalhas-rolo");
            var situacao = _menu.Tela.Q<Label>("detalhe-situacao");
            Assert.AreEqual(25, medalhas.childCount);
            Assert.IsNull(_menu.Tela.Q("medalhas-CasoDaIA"), "O modo ainda não existe: nada dele aparece.");
            Assert.AreEqual("3 de 25", _menu.Tela.Q<Label>("conquistas-total").text);
            Assert.AreSame(medalhas[0], Foco);
            StringAssert.StartsWith("Ganha em ", situacao.text);
            Assert.IsFalse(medalhas[0].ClassListContains("medalha--falta"));

            Mover(FocoAtual, NavigationMoveEvent.Direction.Right);
            yield return null;
            Assert.AreSame(medalhas[1], Foco, "Direita não foi para a medalha ao lado.");
            Assert.AreEqual("Cliente da Casa", _menu.Tela.Q<Label>("detalhe-nome").text);
            Assert.AreEqual("4 de 10", situacao.text);
            Assert.IsTrue(medalhas[1].ClassListContains("medalha--falta"));

            // Só com as setas dá para ver a lista inteira.
            for (var fileira = 1; fileira < 5; fileira++)
            {
                Mover(FocoAtual, NavigationMoveEvent.Direction.Down);
                yield return null;
                yield return null;
                Assert.AreSame(medalhas[fileira * 5 + 1], Foco, "Baixo não foi para a medalha de baixo.");
                var janela = rolo.contentViewport.worldBound;
                Assert.IsTrue(FocoAtual.worldBound.yMin >= janela.yMin - 1f && FocoAtual.worldBound.yMax <= janela.yMax + 1f, "A selecionada ficou fora da lista: " + FocoAtual.name);
                Assert.LessOrEqual(FocoAtual.worldBound.xMax, janela.xMax + 1f, FocoAtual.name);
            }
            Mover(FocoAtual, NavigationMoveEvent.Direction.Down);
            yield return null;
            Assert.AreSame(Botao("conquistas-voltar"), Foco);
            Mover(FocoAtual, NavigationMoveEvent.Direction.Up);
            yield return null;
            Assert.AreSame(medalhas[21], Foco, "De Voltar, cima devolve à última medalha.");

            foreach (var medalha in medalhas.Children()) Assert.IsNotNull(medalha[0].resolvedStyle.backgroundImage.vectorImage, medalha.name);
            var tela = _menu.Tela.Q("palco").worldBound;
            Assert.LessOrEqual(rolo.worldBound.yMax, Botao("conquistas-voltar").worldBound.yMin);
            Assert.LessOrEqual(Botao("conquistas-voltar").worldBound.yMax, tela.yMax, "A placa passou da tela.");

            // Secreta: nem nome, nem quanto falta.
            medalhas.Q("bandido-pane").Focus();
            yield return null;
            Assert.AreEqual("???", _menu.Tela.Q<Label>("detalhe-nome").text);
            Assert.AreEqual("???", medalhas.Q("bandido-pane").Q<Label>(className: "medalha-nome").text);
            Assert.AreEqual("Você vai saber quando acontecer.", _menu.Tela.Q<Label>("detalhe-descricao").text);
            Assert.AreEqual("Reincidente", medalhas.Q("bandido-condenado-tres-vezes").Q<Label>(className: "medalha-nome").text, "Depois de ganha, ela se mostra.");
            Cancelar(FocoAtual);
            yield return null;
            yield return null;
            Assert.AreSame(Botao("conquistas"), Foco);
        }

        /// <summary>Um save que, com a lista de hoje, já merece quatro conquistas.</summary>
        private void GuardarSaveAntigo() => Assert.IsTrue(new RepositorioPerfil(_pasta).Salvar(1, new DadosPerfil { Bandido = { SubornosAceitos = 10, ProvasFalsasDerrubadas = 10 } }, out _));

        [UnityTest]
        public IEnumerator ConquistasJaMerecidas_SaemNumAvisoSo_EOJogoSegue()
        {
            GuardarSaveAntigo();
            _menu.TerminarAbertura();
            yield return new WaitForSecondsRealtime(0.5f);
            yield return Apertar("jogar");
            yield return Apertar("perfil-1");
            Assert.IsTrue(AvisoAberto);
            Assert.AreEqual("Conquistas novas", _menu.Tela.Q<Label>("aviso-titulo").text);
            StringAssert.StartsWith("O que você já fez valeu 4 conquistas: ", _menu.Tela.Q<Label>("aviso-texto").text);
            Assert.AreSame(Botao("voltar"), Foco);
            Assert.AreEqual("Continuar", Botao("voltar").text);
            yield return Apertar("voltar");
            yield return IrAoMuralEVoltar();
            yield return Apertar("perfil-1");
            Assert.IsFalse(AvisoAberto, "O aviso saiu de novo.");
            yield return IrAoMuralEVoltar();
        }

        [UnityTest]
        public IEnumerator ConquistasJaMerecidas_VistasNaLista_LevamAMarcaDeNova()
        {
            GuardarSaveAntigo();
            _menu.TerminarAbertura();
            yield return new WaitForSecondsRealtime(0.5f);
            yield return Apertar("conquistas");
            Assert.AreEqual(4, _menu.Tela.Q("medalhas").Query(className: "medalha-nova").ToList().Count);
            Cancelar(FocoAtual);
            yield return null;
            yield return null;
            yield return Apertar("conquistas");
            Assert.AreEqual(0, _menu.Tela.Q("medalhas").Query(className: "medalha-nova").ToList().Count);
        }

        [UnityTest]
        public IEnumerator Conquistas_ComOModoDaIA_FicamEmDoisGrupos()
        {
            string Texto(string nome) => Resources.Load<TextAsset>("Dados/" + nome).text;
            var catalogo = Catalogo.Ler(Texto("conteudo"), Texto("conquistas").Replace(", \"aguarda\": true", ""));
            _menu.TerminarAbertura();
            yield return new WaitForSecondsRealtime(0.5f);
            yield return Apertar("conquistas");
            var lista = new TelaDeConquistas(_menu.Tela.Q("tela-conquistas"), _ => { });
            lista.Mostrar(Perfil.Abrir(new RepositorioPerfil(_pasta), catalogo, 1));
            yield return null;
            yield return null;
            var (carreira, ia) = (_menu.Tela.Q("medalhas-Carreira"), _menu.Tela.Q("medalhas-CasoDaIA"));
            Assert.AreEqual((25, 4), (carreira.childCount, ia.childCount));
            CollectionAssert.AreEqual(new[] { "Carreira", "Caso da IA" }, _menu.Tela.Query<Label>(className: "medalhas-titulo").ToList().ConvertAll(t => t.text));

            carreira[24].Focus();
            Mover(FocoAtual, NavigationMoveEvent.Direction.Down);
            yield return null;
            Assert.AreSame(ia[3], Foco, "A fileira de baixo é mais curta.");
            Mover(FocoAtual, NavigationMoveEvent.Direction.Up);
            yield return null;
            Assert.AreSame(carreira[23], Foco);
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

        private static ResultadoJulgamento Julgado(Caso caso, Veredito veredito, string recurso = null) => new ResultadoJulgamento
        {
            Papel = Papel.Bandido, Veredito = veredito, CasoId = caso.Id, OponenteId = caso.Juiz, JuizDoRecursoId = recurso
        };

        private string Escrito(string nome) => _menu.Tela.Q<Label>(nome).text;
        private bool Visivel(string nome) => _menu.Tela.Q(nome).resolvedStyle.display == DisplayStyle.Flex;

        [UnityTest]
        public IEnumerator Juizes_AHistoriaSoAbreDepoisDeUmaVitoria()
        {
            var casos = ServicoPerfil.LerCatalogo().Casos;
            var perfil = ServicoPerfil.Abrir(1);
            perfil.RegistrarJulgamento(Julgado(casos[0], Veredito.Condenado));
            perfil.RegistrarJulgamento(Julgado(casos[0], Veredito.Absolvido));
            perfil.RegistrarJulgamento(Julgado(casos[1], Veredito.Condenado));
            _menu.TerminarAbertura();
            yield return new WaitForSecondsRealtime(0.8f);

            // Sem mouse: do botão Conquistas, à direita.
            Botao("conquistas").Focus();
            Mover(FocoAtual, NavigationMoveEvent.Direction.Right);
            yield return null;
            Assert.AreSame(Botao("juizes"), Foco);
            Assert.AreEqual("Juízes e histórias", Escrito("atalho-nome"));
            Confirmar(FocoAtual);
            yield return new WaitForSecondsRealtime(1.2f);
            Assert.AreEqual("juiz-" + casos[0].Juiz, FocoAtual.name);
            Assert.IsFalse(Botao("jogar").enabledInHierarchy);
            Assert.AreEqual("Histórias: 1 de 20", Escrito("juizes-total"));
            Assert.AreEqual("Ganhou: 1", Escrito("juizes-vitorias"));
            Assert.AreEqual("Perdeu: 1", Escrito("juizes-derrotas"));
            Assert.AreEqual(5, _menu.Tela.Q("juizes-historia").childCount);
            Assert.IsFalse(Visivel("juizes-lacre"));

            Mover(FocoAtual, NavigationMoveEvent.Direction.Right);
            yield return new WaitForSecondsRealtime(0.5f);
            Assert.AreEqual("Incisório Vírgulus", Escrito("juizes-nome"));
            Assert.AreEqual("Ganhou: 0", Escrito("juizes-vitorias"));
            Assert.AreEqual("Perdeu: 1", Escrito("juizes-derrotas"));
            Assert.AreEqual(0, _menu.Tela.Q("juizes-historia").childCount, "A história apareceu sem vitória.");
            Assert.AreEqual("Vença Incisório Vírgulus ao menos uma vez para ler esta história.", Escrito("juizes-aviso"));

            Mover(FocoAtual, NavigationMoveEvent.Direction.Right);
            yield return null;
            Assert.AreEqual("Quem será?", Escrito("juizes-nome"), "O juiz de um caso fechado é surpresa.");

            Mover(FocoAtual, NavigationMoveEvent.Direction.Down);
            Mover(FocoAtual, NavigationMoveEvent.Direction.Down);
            Mover(FocoAtual, NavigationMoveEvent.Direction.Down);
            Mover(FocoAtual, NavigationMoveEvent.Direction.Down);
            Assert.AreSame(Botao("juizes-voltar"), Foco);
            Cancelar(FocoAtual);
            yield return null;
            Assert.AreSame(Botao("juizes"), Foco);
        }

        [UnityTest]
        public IEnumerator Juizes_TodasAsHistoriasCabemNaPagina()
        {
            var perfil = ServicoPerfil.Abrir(1);
            foreach (var caso in ServicoPerfil.LerCatalogo().Casos) perfil.RegistrarJulgamento(Julgado(caso, Veredito.Absolvido));
            _menu.TerminarAbertura();
            yield return new WaitForSecondsRealtime(0.8f);
            foreach (var idioma in Textos.Idiomas)
            {
                Opcoes.Idioma = idioma;
                yield return Apertar("juizes");
                yield return new WaitForSecondsRealtime(1f);
                foreach (var caso in perfil.Casos)
                {
                    _menu.Tela.Q("juiz-" + caso.Juiz).Focus();
                    yield return null;
                    yield return null;
                    var historia = _menu.Tela.Q("juizes-historia");
                    Assert.AreEqual(5, historia.childCount);
                    Assert.LessOrEqual(historia[4].worldBound.yMax, Botao("juizes-voltar").worldBound.yMin, $"{idioma} {caso.Juiz}");
                    var titulo = _menu.Tela.Q<Label>("juizes-titulo");
                    var nome = _menu.Tela.Q<Label>("juizes-nome");
                    foreach (var linha in new[] { titulo, nome })
                        Assert.LessOrEqual(linha.MeasureTextSize(linha.text, 0, VisualElement.MeasureMode.Undefined, 0, VisualElement.MeasureMode.Undefined).x, linha.layout.width, $"{idioma}: {linha.text}");
                }
                Cancelar(FocoAtual);
                yield return null;
            }
        }

        [UnityTest]
        public IEnumerator Status_MostraComoEstaEComoFoi()
        {
            var casos = ServicoPerfil.LerCatalogo().Casos;
            var perfil = ServicoPerfil.Abrir(1);
            for (var i = 0; i < 7; i++) perfil.RegistrarJulgamento(Julgado(casos[0], i == 0 ? Veredito.PenaSuprema : Veredito.Condenado));
            perfil.RegistrarJulgamento(Julgado(casos[0], Veredito.Absolvido, casos[4].Juiz));
            perfil.Descobrir(3);
            _menu.TerminarAbertura();
            yield return new WaitForSecondsRealtime(0.8f);

            Botao("opcoes").Focus();
            Mover(FocoAtual, NavigationMoveEvent.Direction.Right);
            yield return null;
            Assert.AreSame(Botao("status"), Foco);
            yield return Apertar("status");
            Assert.IsTrue(Aberta("tela-status"));
            string Valor(string nome) => _menu.Tela.Q(nome).Q<Label>(className: "status-valor").text;
            Assert.AreEqual("8", Valor("status-julgamentos"));
            Assert.AreEqual("1", Valor("status-absolvicoes"));
            Assert.AreEqual("7", Valor("status-condenacoes"));
            Assert.AreEqual("1", Valor("status-supremas"));
            Assert.AreEqual("1 de 20", Valor("status-casos"));
            Assert.AreEqual("0 de 20", Valor("status-juizes"));
            Assert.AreEqual("1 de 69", Valor("status-artigos"));

            var linhas = _menu.Tela.Q("status-linhas");
            Assert.AreEqual(6, linhas.childCount);
            Assert.AreEqual("Absolvido", linhas[0].Q<Label>(className: "status-veredito").text, "O mais novo vem primeiro.");
            StringAssert.Contains("recurso com Vetústia", linhas[0].Q<Label>(className: "status-juiz").text);
            Assert.AreEqual("status-lista", FocoAtual.name);
            for (var i = 0; i < 2; i++) { Mover(FocoAtual, NavigationMoveEvent.Direction.Down); yield return null; }
            Assert.AreEqual("status-lista", FocoAtual.name);
            Assert.AreEqual("Pena Suprema", linhas[5].Q<Label>(className: "status-veredito").text);
            Mover(FocoAtual, NavigationMoveEvent.Direction.Down);
            yield return null;
            Assert.AreSame(Botao("status-voltar"), Foco);
            var palco = _menu.Tela.Q("palco").worldBound;
            var placa = _menu.Tela.Q(className: "placa--status").worldBound;
            Assert.IsTrue(placa.yMin >= palco.yMin && placa.yMax <= palco.yMax, placa.ToString());
            Cancelar(FocoAtual);
            yield return null;
            yield return null;
            Assert.AreSame(Botao("status"), Foco);
        }

        [UnityTest]
        public IEnumerator Status_SaveNovo_ConvidaAJogar()
        {
            _menu.TerminarAbertura();
            yield return new WaitForSecondsRealtime(0.8f);
            yield return Apertar("status");
            Assert.AreSame(Botao("status-voltar"), Foco);
            Assert.AreEqual("Nenhum julgamento ainda. O primeiro espera em Jogar.", Escrito("status-nota"));
            Assert.IsFalse(Existe(1), "Só olhar criou um save.");
        }

        [UnityTest]
        public IEnumerator Pecas_TemTamanhoEFicamDentroDaTela()
        {
            _menu.TerminarAbertura();
            yield return new WaitForSecondsRealtime(0.8f);
            var palco = _menu.Tela.Q("palco").worldBound;
            foreach (var nome in new[] { "tribunal", "zureta-0", "zureta-5", "martelo", "jogar", "artigos", "juizes", "status", "sair", "versao" })
            {
                var area = _menu.Tela.Q(nome).worldBound;
                Assert.Greater(area.width, 10, nome);
                Assert.IsTrue(area.xMin >= palco.xMin && area.xMax <= palco.xMax && area.yMin >= palco.yMin - 30 && area.yMax <= palco.yMax, $"{nome}: {area}");
            }
        }
    }
}
