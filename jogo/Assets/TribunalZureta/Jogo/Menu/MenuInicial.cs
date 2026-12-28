using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UIElements;
using UnityEngine.Video;

namespace TribunalZureta
{
    /// <summary>Mostra os avisos, toca o vídeo de abertura e passa para o menu, que começa no mesmo quadro em que o vídeo termina.</summary>
    [RequireComponent(typeof(PanelRenderer), typeof(VideoPlayer))]
    public sealed class MenuInicial : MonoBehaviour
    {
        private const float LimiteParaCarregarVideo = 5f;
        private const long DuracaoDoSumico = 260; // ms; um pouco mais que a transição em Menu.uss
        // O vídeo anda a cada 33 ms e o áudio, a cada bloco de uns 20 ms: menos que isto acertaria o som à toa, com um estalo.
        private const float DesvioDoSom = 0.12f; // s
        private const float EsperaEntrePulos = 0.25f; // s; o mesmo toque chega como tecla e como confirmação
        private const float GiroDoMartelo = 16f;  // igual a Posicoes.uss

        private const float BatidasPorMinuto = 112f; // da música, igual a arte/som/gerar_som.py

        [SerializeField] private AudioClip somDaAbertura, musicaDoMenu, somDeFoco, somDeConfirmar, somDeVoltar;

        private AudioSource _somDaAbertura, _musica, _efeitos;
        private Focusable _focoSemSom;
        private float _relogio; // segundos desde o começo da música

        private PanelRenderer _painel;
        private VideoPlayer _video;
        private RenderTexture _quadroDoVideo;
        private int _versaoDaTela;
        private int _recomecos;
        private float _espera; // pelo vídeo
        private bool _videoFalhou;
        private AvisosDaAbertura _avisos;
        private TelaDeCarregamento _carregamento;
        private float _ultimoPulo = -1f;

        private VisualElement _botoes, _aviso, _opcoes, _botoesDaPartida, _teste, _conquistas, _status, _perfis, _apagar, _abertura, _raios, _martelo;
        private readonly VisualElement[] _letras = new VisualElement[6];
        private readonly VisualElement[] _vultos = new VisualElement[3];
        private readonly Stack<(VisualElement placa, Focusable origem)> _placas = new Stack<(VisualElement, Focusable)>();
        private Vector3 _mouse;
        private int _slotParaApagar;
        private TelaDePerfis _listaDePerfis;
        private LivroDoRegulamento _livro;
        private LivroDosJuizes _juizes;
        private TelaDeStatus _carreira;
        private Cortina _cortina;
        private bool _saindo;
        private TelaDeOpcoes _controlesDeOpcoes;
        private LinhasDeConforto _conforto;
        private LinhaSemFiltro _semFiltro;
        private TelaDeBotoes _escolhaDeBotoes;
        private TesteDeSom _testeDeSom;
        private EstePc _estePc;
        private OpcoesDeTela _opcoesDeTela;
        private IMicrofone _microfone;
        private float _parteDaMusica = 1f; // a placa de teste a abaixa
        private TelaDeConquistas _listaDeConquistas;
        private System.Action _aoFecharAviso;

        /// <summary>De onde vem o andamento da IA. Os testes trocam, para não carregar os modelos.</summary>
        public static System.Func<CargaDaIA> LerCarga { get; set; } = () => MotorDoJogo.Carga;

        /// <summary>Carrega na IA o que as opções pedem. Os testes trocam, para não carregar os modelos.</summary>
        public static System.Action PrepararIA { get; set; } = MotorDoJogo.Preparar;

        /// <summary>O ouvido e o microfone da placa de teste. Os testes trocam, para não carregar os modelos nem gravar ninguém.</summary>
        public static System.Func<(EstadoDoOuvido Estado, IReconhecimentoDeVoz Ouvido)> LerOuvido { get; set; } = () => MotorDoJogo.OuvidoDoMenu;
        public static System.Func<GameObject, IMicrofone> CriarMicrofone { get; set; } = dono => dono.AddComponent<CapturaDeMicrofone>();

        /// <summary>Raiz da tela atual, para testes.</summary>
        public VisualElement Tela { get; private set; }

        public bool AberturaTerminou { get; private set; }

        /// <summary>Os quadros de aviso já passaram: agora é a vez do vídeo.</summary>
        public bool AvisosTerminaram => _avisos != null && _avisos.Terminou;

        private void Awake()
        {
            PrepararIA();
            _video = GetComponent<VideoPlayer>();
            _quadroDoVideo = new RenderTexture(1920, 1080, 0);
            _video.playOnAwake = false;
            _video.isLooping = false;
            _video.renderMode = VideoRenderMode.RenderTexture;
            _video.targetTexture = _quadroDoVideo;
            _video.audioOutputMode = VideoAudioOutputMode.None;
            _video.prepareCompleted += AoCarregarVideo;
            _video.loopPointReached += AoTerminarVideo;
            _video.errorReceived += AoFalharVideo;
            _video.started += AoComecarVideo;

            _somDaAbertura = CriarFonte(somDaAbertura);
            _musica = CriarFonte(musicaDoMenu);
            _musica.loop = true;
            _efeitos = CriarFonte(null);
            _microfone = CriarMicrofone(gameObject);
            AplicarVolumes();
            if (Partida.JaViuAbertura)
            {
                AberturaTerminou = true;
                _musica.Play();
                SoltarVideo();
            }

            _painel = GetComponent<PanelRenderer>();
            _painel.RegisterUIReloadCallback(AoCriarTela);
        }

        private AudioSource CriarFonte(AudioClip som)
        {
            var fonte = gameObject.AddComponent<AudioSource>();
            fonte.playOnAwake = false;
            fonte.spatialBlend = 0f;
            fonte.clip = som;
            return fonte;
        }

        private void Start()
        {
            if (!AberturaTerminou) _video.Prepare();
        }

        private void OnDestroy()
        {
            _painel.UnregisterUIReloadCallback(AoCriarTela);
            _video.prepareCompleted -= AoCarregarVideo;
            _video.loopPointReached -= AoTerminarVideo;
            _video.errorReceived -= AoFalharVideo;
            _video.started -= AoComecarVideo;
            SoltarVideo();
            _testeDeSom?.Dispose();
        }

        private void AoCriarTela(PanelRenderer painel, VisualElement raiz, int versao)
        {
            if (versao == _versaoDaTela) return;
            _versaoDaTela = versao;

            Tela = raiz.Q("tela");
            _botoes = Tela.Q("botoes");
            _aviso = Tela.Q("aviso");
            _opcoes = Tela.Q("tela-opcoes");
            _botoesDaPartida = Tela.Q("tela-botoes");
            _teste = Tela.Q("tela-teste");
            _conquistas = Tela.Q("tela-conquistas");
            _status = Tela.Q("tela-status");
            _perfis = Tela.Q("tela-perfis");
            _apagar = Tela.Q("tela-apagar");
            _placas.Clear();
            _abertura = Tela.Q("abertura");
            _raios = Tela.Q("raios");
            _martelo = Tela.Q("martelo");
            for (var i = 0; i < _letras.Length; i++) _letras[i] = Tela.Q("zureta-" + i);
            for (var i = 0; i < _vultos.Length; i++) _vultos[i] = Tela.Q("vulto-" + i);
            _raios.usageHints = _martelo.usageHints = UsageHints.DynamicTransform;
            foreach (var letra in _letras) letra.usageHints = UsageHints.DynamicTransform;
            foreach (var vulto in _vultos) vulto.usageHints = UsageHints.DynamicTransform;

            Tela.Q<Button>("jogar").clicked += AbrirPerfis;
            Tela.Q<Button>("perfis-voltar").clicked += FecharPlaca;
            Tela.Q<Button>("apagar-nao").clicked += FecharPlaca;
            Tela.Q<Button>("apagar-sim").clicked += ApagarPerfil;
            _listaDePerfis = new TelaDePerfis(_perfis, AbrirPerfil, PedirParaApagar);
            Tela.Q<Button>("conquistas").clicked += AbrirConquistas;
            Tela.Q<Button>("opcoes").clicked += AbrirOpcoes;
            LigarAtalho("artigos", "regulamento.titulo", AbrirLivro);
            LigarAtalho("juizes", "menu.juizes", AbrirJuizes);
            LigarAtalho("status", "menu.status", AbrirStatus);
            Tela.Q<Button>("status-voltar").clicked += FecharPlaca;
            Tela.Q<Button>("sair").clicked += Sair;
            Tela.Q<Button>("voltar").clicked += FecharPlaca;
            Tela.Q<Button>("opcoes-voltar").clicked += FecharPlaca;
            Tela.Q<Button>("botoes-da-partida").clicked += AbrirBotoes;
            Tela.Q<Button>("testar-som").clicked += AbrirTeste;
            Tela.Q<Button>("botoes-voltar").clicked += FecharPlaca;
            Tela.Q<Button>("conquistas-voltar").clicked += FecharPlaca;
            _escolhaDeBotoes = new TelaDeBotoes(_botoesDaPartida, () => _efeitos.PlayOneShot(somDeFoco));
            Traduzir();
            _controlesDeOpcoes = new TelaDeOpcoes(_opcoes, AoMudarSom, AoMudarIdioma, () => PrepararIA());
            _conforto = new LinhasDeConforto(_opcoes, AoMudarSom);
            LinhaDoGuia.Ligar(_opcoes, () => PerfilEmUso, AvisarNasOpcoes);
            _semFiltro = new LinhaSemFiltro(_opcoes, () => PerfilEmUso, AoMudarSom, AvisarNasOpcoes);
            _testeDeSom?.Dispose(); // a tela foi recriada
            _testeDeSom = new TesteDeSom(_teste, new TesteDeSom.Lugar
            {
                Dono = gameObject,
                Microfone = _microfone,
                Ouvido = () => LerOuvido(),
                Idioma = () => Opcoes.Idioma,
                Musica = parte =>
                {
                    _parteDaMusica = parte;
                    AplicarVolumes();
                },
                Efeito = () => _efeitos.PlayOneShot(somDeConfirmar),
                AoMudar = AoMudarSom,
                AoVoltar = FecharPlaca
            });
            _estePc = new EstePc(Tela, () => _efeitos.PlayOneShot(somDeConfirmar));
            _opcoesDeTela = new OpcoesDeTela(Tela, () => _efeitos.PlayOneShot(somDeFoco), AbrirPlaca, FecharPlaca);
            _listaDeConquistas = new TelaDeConquistas(_conquistas, LigarFoco);
            _carreira = new TelaDeStatus(_status, LigarFoco);

            // O mouse move a seleção: há sempre um único botão destacado, para mouse, teclado e controle.
            Tela.Query<Button>().ForEach(LigarFoco);
            Tela.Query<SliderInt>().ForEach(LigarFoco);
            Tela.Query<Seletor>().ForEach(LigarFoco);
            _livro = new LivroDoRegulamento(Tela.Q("regulamento"), LigarFocoDoLivro, () => FecharLivro("artigos"));
            _juizes = new LivroDosJuizes(Tela.Q("livro-dos-juizes"), LigarFocoDoLivro, () => FecharLivro("juizes"));

            // Antes dos comandos do menu, para poder segurar todos eles.
            _carregamento = new TelaDeCarregamento(Tela, () => LerCarga());
            Tela.RegisterCallback<KeyDownEvent>(_ => Pular(), TrickleDown.TrickleDown);
            Tela.RegisterCallback<PointerDownEvent>(e =>
            {
                if (AberturaTerminou) ManterFoco(e);
                Pular();
            }, TrickleDown.TrickleDown);
            Tela.RegisterCallback<PointerMoveEvent>(e => _mouse = e.position, TrickleDown.TrickleDown);
            Tela.RegisterCallback<NavigationSubmitEvent>(_ => Pular(), TrickleDown.TrickleDown);
            Tela.RegisterCallback<NavigationCancelEvent>(_ => AoCancelar(), TrickleDown.TrickleDown);

            _cortina = new Cortina(Tela.Q("palco"), AberturaTerminou);
            _cortina.Abrir();
            if (AberturaTerminou)
            {
                _abertura.style.display = DisplayStyle.None;
                LiberarBotoes();
                return;
            }
            _abertura.style.backgroundImage = Background.FromRenderTexture(_quadroDoVideo);
            var jaPassaram = AvisosTerminaram;
            _avisos = new AvisosDaAbertura(Tela.Q("avisos"), () => _efeitos.PlayOneShot(somDeConfirmar));
            if (jaPassaram) _avisos.Terminar();
            _botoes.SetEnabled(false);
            Tela.Focus();
        }

        private void Update()
        {
            if (Tela == null) return;
            _carregamento.Atualizar(RitmoDeQuadros.Passo, !AberturaTerminou);
            if (!AberturaTerminou)
            {
                if (!_avisos.Terminou)
                {
                    _avisos.Atualizar(RitmoDeQuadros.Passo);
                    if (_avisos.Terminou) TocarVideo();
                    return;
                }
                // Uma travada no carregamento conta como um quadro só: ela não pode pular a abertura.
                if (!_video.isPrepared) _espera += RitmoDeQuadros.Passo;
                if (_espera > LimiteParaCarregarVideo) TerminarAbertura();
                else AcertarSomDaAbertura();
                return;
            }
            var segundos = RitmoDeQuadros.Passo;
            _cortina.Atualizar(segundos);
            _livro.Animar(segundos);
            _juizes.Animar(segundos);
            _escolhaDeBotoes.Atualizar();
            _testeDeSom.Atualizar(segundos);
            _estePc.Atualizar(segundos, !_carregamento.Aberta);
            _opcoesDeTela.Atualizar();
            _relogio += Time.unscaledDeltaTime;
            AcertarRelogio();
            AnimarFundo(MenosMovimento.Ligado ? 0f : _relogio);
        }

        // A posição do áudio só anda a cada bloco mixado: o relógio segue os quadros e corrige só o desvio.
        private void AcertarRelogio()
        {
            if (!_musica.isPlaying) return;
            var volta = musicaDoMenu.length;
            var desvio = Mathf.Repeat(_musica.time - _relogio + volta / 2, volta) - volta / 2;
            if (Mathf.Abs(desvio) > 0.06f) _relogio += desvio;
        }

        // Tudo parte do repouso (t = 0), a pose do último quadro do vídeo.
        private void AnimarFundo(float t)
        {
            var forca = Mathf.Clamp01(t);
            _raios.style.rotate = new Rotate(t * 2f);
            for (var i = 0; i < _letras.Length; i++)
            {
                _letras[i].style.rotate = new Rotate(forca * 1.6f * Mathf.Sin(t * 1.3f + i));
                _letras[i].style.translate = new Translate(0, forca * 5f * Mathf.Sin(t * 1.8f + i * 0.9f));
            }

            // A cada quatro compassos, duas marteladas junto com as da música, nas batidas 14 e 15.
            var batida = t * BatidasPorMinuto / 60f % 16f - 14f;
            var golpe = batida > -0.5f && batida < 1.5f ? -22f * Mathf.Abs(Mathf.Cos(batida * Mathf.PI)) : 0f;
            _martelo.style.rotate = new Rotate(GiroDoMartelo + forca * 3f * Mathf.Sin(t * 1.5f) + golpe);

            // De vez em quando, cada um do público se abaixa e volta.
            for (var i = 0; i < _vultos.Length; i++)
            {
                var ciclo = Mathf.Repeat(t - 3f - i * 2.3f, 7f + i);
                var abaixado = t > 3f + i * 2.3f && ciclo < 1.2f ? Mathf.Sin(ciclo / 1.2f * Mathf.PI) : 0f;
                _vultos[i].style.translate = new Translate(0, 150f * abaixado);
            }
        }

        private void AoCarregarVideo(VideoPlayer video) => TocarVideo();

        // O vídeo carrega durante os avisos e espera o último sair.
        private void TocarVideo()
        {
            if (AberturaTerminou || !AvisosTerminaram) return;
            if (_videoFalhou) TerminarAbertura();
            else if (_video.isPrepared) _video.Play();
        }

        private void AoComecarVideo(VideoPlayer video)
        {
            if (!AberturaTerminou) _somDaAbertura.Play();
        }

        // A Unity às vezes avisa o fim com só alguns décimos tocados (visto na 6000.7.1f1, logo após importar arquivos).
        private void AoTerminarVideo(VideoPlayer video)
        {
            if (AberturaTerminou) return;
            if (video.time < video.length - 0.5 && _recomecos < 2)
            {
                _recomecos++;
                _somDaAbertura.Stop();
                video.Stop();
                video.Prepare(); // AoCarregarVideo toca de novo, do começo
                return;
            }
            TerminarAbertura(false); // o acorde final termina por cima da música
        }

        // Depois de uma travada o vídeo pula para a hora certa, mas o som continuaria de onde parou.
        private void AcertarSomDaAbertura()
        {
            if (!_video.isPlaying || !_somDaAbertura.isPlaying) return;
            var hora = (float)_video.time;
            if (Mathf.Abs(_somDaAbertura.time - hora) > DesvioDoSom && hora < somDaAbertura.length) _somDaAbertura.time = hora;
        }

        private void AoFalharVideo(VideoPlayer video, string erro)
        {
            Debug.LogWarning("Abertura não tocou: " + erro);
            _videoFalhou = true;
            TocarVideo();
        }

        // Cada toque pula um quadro de aviso ou o vídeo; Esc (AoCancelar) pula tudo.
        private void Pular()
        {
            if (AberturaTerminou || Time.unscaledTime - _ultimoPulo < EsperaEntrePulos) return;
            _ultimoPulo = Time.unscaledTime;
            if (AvisosTerminaram) TerminarAbertura();
            else _avisos.Avancar();
        }

        /// <summary>Mostra o menu, no fim do vídeo ou quando o jogador pula tudo.</summary>
        public void TerminarAbertura() => TerminarAbertura(true);

        private void TerminarAbertura(bool calarAbertura)
        {
            if (AberturaTerminou || Tela == null) return;
            AberturaTerminou = Partida.JaViuAbertura = true;
            if (calarAbertura)
            {
                _somDaAbertura.Stop();
                _efeitos.Stop();
            }
            _musica.Play();
            _abertura.AddToClassList("abertura--fora");
            // Espera a abertura sumir: o mesmo toque que pulou não pode apertar "Jogar".
            _abertura.schedule.Execute(() =>
            {
                _abertura.style.display = DisplayStyle.None;
                _abertura.style.backgroundImage = StyleKeyword.None;
                SoltarVideo();
                LiberarBotoes();
            }).StartingIn(DuracaoDoSumico);
        }

        private void LiberarBotoes()
        {
            _botoes.RemoveFromClassList("botoes--fora");
            _botoes.SetEnabled(true);
            FocarSemSom(Tela.Q<Button>("jogar"));
            Tela.focusable = false; // senão as setas do teclado podem escolher o fundo
        }

        private void SoltarVideo()
        {
            if (_quadroDoVideo == null) return;
            _video.Stop();
            _video.targetTexture = null;
            _quadroDoVideo.Release();
            Destroy(_quadroDoVideo);
            _quadroDoVideo = null;
        }

        private void LigarFoco(VisualElement alvo)
        {
            alvo.RegisterCallback<PointerEnterEvent>(e =>
            {
                // Uma placa que abre debaixo do mouse parado não pode tirar a seleção de quem usa teclado ou controle.
                if (e.position == _mouse) return;
                _mouse = e.position;
                if (!_escolhaDeBotoes.Esperando) alvo.Focus();
            });
            alvo.RegisterCallback<FocusEvent>(_ => AoFocar(alvo));
        }

        // O botão do livro já foi ligado junto com os outros da tela.
        private void LigarFocoDoLivro(VisualElement alvo, bool mouseEscolhe)
        {
            if (alvo is Button) return;
            if (mouseEscolhe) LigarFoco(alvo);
            else alvo.RegisterCallback<FocusEvent>(_ => AoFocar(alvo));
        }

        private void AoMudarSom()
        {
            AplicarVolumes();
            _efeitos.PlayOneShot(somDeFoco);
        }

        private void AoMudarIdioma()
        {
            PrepararIA();
            Traduzir();
            _controlesDeOpcoes.Traduzir();
            _conforto.Traduzir();
            _semFiltro.Mostrar();
            _estePc.Traduzir();
            _opcoesDeTela.Mostrar();
            _efeitos.PlayOneShot(somDeFoco);
        }

        private void Traduzir()
        {
            Textos.Traduzir(Tela);
            _escolhaDeBotoes.Traduzir();
            Tela.Q<Label>("versao").text = string.Format(Textos.De("menu.versao"), Application.version);
        }

        // Clicar no vazio não tira a seleção: sem ela, teclado e controle ficariam sem ponto de partida.
        private void ManterFoco(PointerDownEvent e)
        {
            for (var alvo = e.target as VisualElement; alvo != null; alvo = alvo.parent)
                if (alvo.canGrabFocus) return;
            Tela.focusController.IgnoreEvent(e);
        }

        private void AplicarVolumes()
        {
            _musica.volume = Opcoes.Ganho(Opcoes.VolumeMusica) * _parteDaMusica;
            _efeitos.volume = _somDaAbertura.volume = Opcoes.Ganho(Opcoes.VolumeEfeitos);
            MotorDoJogo.AplicarVolume();
        }

        // Só faz som quando é o jogador que muda a seleção.
        private void AoFocar(Focusable alvo)
        {
            if (alvo != _focoSemSom) _efeitos.PlayOneShot(somDeFoco);
            _focoSemSom = null;
        }

        private void FocarSemSom(Focusable alvo)
        {
            _focoSemSom = alvo;
            alvo.Focus();
        }

        private void AbrirAviso(string titulo, string texto, Focusable origem)
        {
            Tela.Q<Label>("aviso-titulo").text = titulo;
            Tela.Q<Label>("aviso-texto").text = texto;
            Tela.Q<Button>("voltar").text = Textos.De("menu.voltar");
            _aoFecharAviso = null;
            AbrirPlaca(_aviso, origem, Tela.Q<Button>("voltar"));
        }

        private void AbrirPerfis() => AbrirPlaca(_perfis, Tela.Q<Button>("jogar"), _listaDePerfis.Mostrar());

        private void AvisarNasOpcoes(string titulo, string texto, Focusable origem)
        {
            _aviso.PlaceInFront(_opcoes);
            AbrirAviso(titulo, texto, origem);
        }

        private void AbrirPerfil(int slot)
        {
            if (_saindo) return;
            var botao = _listaDePerfis.BotaoAbrir(slot);
            var gravou = true;
            var estado = ServicoPerfil.Resumir(slot).Estado;
            if (estado == EstadoCarga.Novo || estado == EstadoCarga.Corrompido) gravou = ServicoPerfil.Criar(slot, out _);
            else ServicoPerfil.Abrir(slot);
            Opcoes.UltimoPerfil = slot;
            Opcoes.Salvar();
            _listaDePerfis.Mostrar();
            if (!gravou)
            {
                AbrirAviso(string.Format(Textos.De("perfis.nome"), slot), Textos.De("perfis.erro-gravar"), botao);
                return;
            }
            var novas = ServicoPerfil.Atual.TirarNovas();
            var semFiltro = ServicoPerfil.Atual.TirarAvisoSemFiltro();
            if (semFiltro) ServicoPerfil.Atual.Salvar(out _); // se falhar, o aviso só se repete na próxima vez
            if (novas.Count > 0 || semFiltro) AvisarNovidades(novas, semFiltro, botao);
            else IrParaOsCasos();
        }

        // Uma atualização do jogo pode premiar o que já foi feito, com conquistas ou com o modo sem filtro: um aviso só, antes dos casos.
        private void AvisarNovidades(IReadOnlyList<Conquista> novas, bool semFiltro, Button origem)
        {
            var partes = new List<string>();
            if (novas.Count > 0) partes.Add(TextoDasConquistas(novas));
            if (semFiltro) partes.Add(string.Format(Textos.De("semfiltro.liberado"), ServicoPerfil.Atual.ModoSemFiltro.Total));
            AbrirAviso(Textos.De(novas.Count > 0 ? "conquistas.novas" : "opcoes.semfiltro"), string.Join("\n\n", partes), origem);
            Tela.Q<Button>("voltar").text = Textos.De("perfis.continuar");
            _aoFecharAviso = IrParaOsCasos;
        }

        private static string TextoDasConquistas(IReadOnlyList<Conquista> novas)
        {
            var nomes = string.Join(", ", novas.Select(TelaDeConquistas.Nome));
            var texto = novas.Count == 1 ? string.Format(Textos.De("conquistas.novas.uma"), nomes) : string.Format(Textos.De("conquistas.novas.varias"), novas.Count, nomes);
            return texto + "\n\n" + Textos.De("conquistas.novas.onde");
        }

        private void IrParaOsCasos()
        {
            _saindo = true;
            _efeitos.PlayOneShot(somDeConfirmar);
            Partida.CasoId = null; // cada save começa a olhar o mural do seu ponto
            _cortina.Fechar(() => SceneManager.LoadSceneAsync(Partida.CenaSelecao));
        }

        private void PedirParaApagar(int slot)
        {
            _slotParaApagar = slot;
            Tela.Q<Label>("apagar-pergunta").text = string.Format(Textos.De("perfis.apagar.pergunta"), slot);
            // A seleção começa em "Manter": apertar duas vezes sem querer não apaga nada.
            AbrirPlaca(_apagar, _listaDePerfis.BotaoApagar(slot), Tela.Q<Button>("apagar-nao"));
        }

        private void ApagarPerfil()
        {
            var apagou = ServicoPerfil.Apagar(_slotParaApagar, out _);
            FecharPlaca();
            _listaDePerfis.Mostrar();
            if (apagou) FocarSemSom(_listaDePerfis.BotaoAbrir(_slotParaApagar));
            else AbrirAviso(string.Format(Textos.De("perfis.nome"), _slotParaApagar), Textos.De("perfis.erro-apagar"), _listaDePerfis.BotaoApagar(_slotParaApagar));
        }

        private void AbrirOpcoes()
        {
            _opcoesDeTela.Mostrar();
            _semFiltro.Mostrar();
            AbrirPlaca(_opcoes, Tela.Q<Button>("opcoes"), _controlesDeOpcoes.Mostrar());
        }

        private void AbrirTeste() => AbrirPlaca(_teste, Tela.Q<Button>("testar-som"), _testeDeSom.Abrir(gravar: false));

        private void AbrirBotoes() => AbrirPlaca(_botoesDaPartida, Tela.Q<Button>("botoes-da-partida"), _escolhaDeBotoes.Mostrar());

        private void AbrirConquistas()
        {
            var primeira = _listaDeConquistas.Mostrar(PerfilEmUso);
            AbrirPlaca(_conquistas, Tela.Q<Button>("conquistas"), primeira);
        }

        private void AbrirStatus() => AbrirPlaca(_status, Tela.Q<Button>("status"), _carreira.Mostrar(PerfilEmUso));

        private void AbrirLivro() => AbrirLivro(_livro.Abrir(PerfilEmUso));
        private void AbrirJuizes() => AbrirLivro(_juizes.Abrir(PerfilEmUso));

        private void AbrirLivro(Focusable primeiro)
        {
            _efeitos.PlayOneShot(somDeConfirmar);
            FocarSemSom(primeiro);
            _botoes.SetEnabled(false);
        }

        private void FecharLivro(string origem)
        {
            _efeitos.PlayOneShot(somDeVoltar);
            _botoes.SetEnabled(true);
            FocarSemSom(Tela.Q<Button>(origem));
        }

        /// <summary>O save aberto por último, para quem olha o progresso antes de apertar Jogar.</summary>
        private static Perfil PerfilEmUso => ServicoPerfil.Atual ?? ServicoPerfil.Abrir(Opcoes.UltimoPerfil);

        // Botão só com desenho: o nome aparece ao lado enquanto ele está selecionado.
        private void LigarAtalho(string nome, string chave, System.Action abrir)
        {
            var botao = Tela.Q<Button>(nome);
            var rotulo = Tela.Q<Label>("atalho-nome");
            botao.clicked += abrir;
            botao.RegisterCallback<FocusEvent>(_ =>
            {
                rotulo.text = Textos.De(chave);
                rotulo.style.top = botao.layout.center.y - 28f;
                rotulo.style.display = DisplayStyle.Flex;
            });
            botao.RegisterCallback<BlurEvent>(_ => rotulo.style.display = DisplayStyle.None);
        }

        // Só a placa de cima recebe comandos; fechar devolve a seleção para onde ela estava.
        private void AbrirPlaca(VisualElement placa, Focusable origem, Focusable primeiroFoco)
        {
            _efeitos.PlayOneShot(somDeConfirmar);
            Topo.SetEnabled(false);
            _placas.Push((placa, origem));
            placa.SetEnabled(true);
            placa.AddToClassList("aviso--aberto");
            FocarSemSom(primeiroFoco);
        }

        private void FecharPlaca()
        {
            if (_placas.Count == 0) return;
            var (placa, origem) = _placas.Pop();
            if (placa == _opcoes || placa == _botoesDaPartida) Opcoes.Salvar();
            if (placa == _opcoesDeTela.Placa) _opcoesDeTela.AoFechar();
            if (placa == _teste)
            {
                _testeDeSom.Fechar();
                _controlesDeOpcoes.ProcurarAparelhos();
            }
            _efeitos.PlayOneShot(somDeVoltar);
            placa.RemoveFromClassList("aviso--aberto");
            Topo.SetEnabled(true);
            FocarSemSom(origem);
            if (placa != _aviso) return;
            var seguir = _aoFecharAviso;
            _aoFecharAviso = null;
            seguir?.Invoke();
        }

        private VisualElement Topo => _placas.Count > 0 ? _placas.Peek().placa : _botoes;

        private void AoCancelar()
        {
            if (!AberturaTerminou) TerminarAbertura();
            else if (_livro.Aberto) _livro.Fechar();
            else if (_juizes.Aberto) _juizes.Fechar();
            else if (!_saindo && !_escolhaDeBotoes.CancelarEspera()) FecharPlaca();
        }

        private static void Sair()
        {
#if UNITY_EDITOR
            UnityEditor.EditorApplication.isPlaying = false;
#else
            Application.Quit();
#endif
        }
    }
}
