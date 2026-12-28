using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;
using System.Threading;
using System.Threading.Tasks;
using Unity.Scripting.LifecycleManagement;
using UnityEngine;
using UnityEngine.UIElements;

namespace TribunalZureta
{
    /// <summary>
    /// Conduz o julgamento na tela, da narração ao resultado: lê os textos, espera a fala do jogador, passa tudo à
    /// <see cref="SessaoDoTribunal"/> e segue a fase em que o <see cref="Julgamento"/> está.
    /// </summary>
    public sealed partial class JulgamentoEmCena : MonoBehaviour
    {
        private const float SegurarParaFalar = 0.35f; // menos que isso é um toque: a gravação para sozinha no silêncio
        private const int TentativasSemOuvir = 2;
        private const string SemMicrofone = "partida.sem-microfone", SemOuvido = "partida.sem-ouvido";

        /// <summary>Só os testes trocam, para não abrir os modelos de verdade.</summary>
        [AutoStaticsCleanup] public static Func<GameObject, IMotorDaPartida> CriarMotor { get; set; }

        [AutoStaticsCleanup] public static Func<GameObject, IMicrofone> CriarMicrofone { get; set; }

        /// <summary>Multiplica o tempo de leitura de quem joga sem voz e o das aberturas. Só os testes trocam.</summary>
        public static float Leitura { get; set; } = 1f;

        private readonly CancellationTokenSource _parar = new CancellationTokenSource();
        private SynchronizationContext _principal;
        private TribunalEmCena _cena;
        private QuadroDoJulgamento _quadro;
        private QuadroDaHistoria _historia;
        private QuadroDaAta _ata;
        private IMotorDaPartida _motor;
        private IMicrofone _microfone;
        private TesteDeSom _teste;
        private Action _aoFecharTeste;
        private DepoimentoOculto _depoimento;
        private Perfil _perfil;
        private Catalogo _catalogo;
        private RegrasDoTribunal _regras;
        private Dictionary<string, Ator> _atores;
        private TextosDoCaso _caso;
        private SessaoDoTribunal _sessao;
        private string _idioma;
        private const float EsperaDaRedacao = 4f; // s, até a primeira notícia da LLM

        private JornalDoCarregamento _jornal;
        private bool _temVoz, _naCena;
        private bool _continuando; // a cena ainda não chegou ao ponto em que o julgamento guardado parou
        private bool _guardado;
        private bool _penaLida; // antes disso, a plateia não pode adiantar a sentença
        private FormaDeResposta _resposta; // uma só até o fim, inclusive no recurso
        private bool _semFiltro; // idem: desligar o modo nas Opções não muda um julgamento já começado
        private GravadorDoRegistro _registro; // null se o jogador não o ligou

        private readonly StringBuilder _dizendo = new StringBuilder();
        private readonly List<string> _provas = new List<string>();
        private string _depoimentos;
        private string _quemFala;
        private Boca _boca;
        private bool _lendo, _pensando;
        private float _comecouAFalar;

        private bool _minhaVez, _consultou, _apertouFalar;
        private string _dita;
        private int _semOuvir; // tentativas seguidas
        private float _abriuAVez, _tempoDaVez; // o juiz pode interromper a vez para cobrar, e ela continua depois

        private Julgamento J => _sessao.Julgamento;
        /// <summary>Uma folha opaca tapa a sala: o jornal ou a ata.</summary>
        internal bool TapaASala => (_jornal?.Aberto ?? false) || (_ata?.Aberto ?? false);

        private CancellationToken Sinal { get; set; }
        /// <summary>A cena fechou, e o que estava esperando pode acordar com a tela já desmontada.</summary>
        private bool Saiu => Sinal.IsCancellationRequested;

        internal void Comecar(TribunalEmCena cena, DepoimentoOculto depoimento, Action<VisualElement, bool> ligarFoco)
        {
            _cena = cena;
            Sinal = _parar.Token;
            _depoimento = depoimento;
            _principal = SynchronizationContext.Current;
            _perfil = ServicoPerfil.Atual ?? ServicoPerfil.Abrir(Opcoes.UltimoPerfil);
            _catalogo = ServicoPerfil.LerCatalogo();
            _regras = RegrasDoTribunal.Ler(ServicoPerfil.LerTexto("Dados/regras-do-tribunal"));
            _atores = Ator.LerTodos(ServicoPerfil.LerTexto("Dados/atores"));
            _cena.PrepararRostos(Partida.OponenteId, _atores[Partida.OponenteId]);
            _quadro = new QuadroDoJulgamento(cena, ligarFoco, _regras.Limites.Letras);
            _historia = new QuadroDaHistoria(cena.Tela.Q("historia"), ligarFoco, _cena.SairParaSelecao);
            _ata = new QuadroDaAta(cena.Tela.Q("ata"), ligarFoco, cena.Confirmou, c => cena.DesenharAtaAsync(c, Sinal), Sinal);
            _microfone = CriarMicrofone != null ? CriarMicrofone(gameObject) : gameObject.AddComponent<CapturaDeMicrofone>();
            ResponderPor(Opcoes.Resposta);

            _motor = CriarMotor != null ? CriarMotor(gameObject) : MotorDoJogo.DoJogoTodo;

            var placa = cena.Tela.Q("tela-teste");
            _teste = new TesteDeSom(placa, new TesteDeSom.Lugar
            {
                Dono = gameObject,
                Microfone = _microfone,
                Ouvido = () => (_motor.Ouvido != null ? EstadoDoOuvido.Pronto : EstadoDoOuvido.Falhou, _motor.Ouvido),
                Idioma = () => _idioma,
                Musica = cena.MudarMusica,
                MusicaDeSempre = TribunalEmCena.MusicaNoJulgamento,
                Efeito = cena.Confirmou,
                AoMudar = cena.Confirmou,
                AoVoltar = FecharTeste
            });
            placa.Query<Button>().ForEach(b => ligarFoco(b, true));
            placa.Query<Seletor>().ForEach(s => ligarFoco(s, true));

            _jornal = new JornalDoCarregamento(cena.Tela);
            if (Leitura > 0f)
            {
                _jornal.Abrir(Partida.CasoId, NumeroDoCaso);
                _cena.Esperar();
            }

            cena.ConsultouOsArtigos += AoConsultar;
            Conduzir();
        }

        /// <summary>Esc ou Voltar. Sem nada aberto, pergunta antes de perder o julgamento.</summary>
        /// <returns>False se a cena pode sair.</returns>
        internal bool Cancelar()
        {
            if (_historia.Aberto) _historia.Fechar();
            else if (_ata.Aberto) _ata.Fechar();
            else if (_teste.Aberto) FecharTeste();
            else if (_naCena && !_quadro.TemPlaca) _quadro.Pular(); // numa cena, Esc só adianta
            else if (_quadro.TemPlaca) { if (!_quadro.CancelarPlaca()) PerguntarSeSai(); }
            else if (_quadro.Escrevendo) _quadro.FecharCampo();
            else PerguntarSeSai();
            return true;
        }

        private void PerguntarSeSai()
        {
            if (_sessao != null) Pausar();
            else _quadro.Mostrar(Textos.De("partida.sair"), Textos.De("partida.sair.texto"),
                new[] { Textos.De("partida.ficar"), Textos.De("menu.sair") }, i => { if (i == 1) _cena.SairParaSelecao(); }, () => { });
        }

        private void Update()
        {
            _historia?.Animar(RitmoDeQuadros.Passo);
            _jornal?.Animar(RitmoDeQuadros.Passo);
            _quadro?.Animar(RitmoDeQuadros.Passo);
            _teste?.Atualizar(RitmoDeQuadros.Passo);
            // A voz não para numa travada, e a legenda ficaria para trás com o passo das animações. O teto é para quem volta de outra janela.
            AnimarFalas(Mathf.Min(Time.unscaledDeltaTime, 0.5f));
            SeguirVolume();
            if (_cena == null) return;
            _cena.Falando = !_pausado && (_temVoz ? _motor.Nivel > AberturaDaBoca.Silencio : _lendo) ? _boca : Boca.Ninguem;
            _cena.NivelDaVoz = _temVoz ? _motor.Nivel : (float?)null;
            _cena.Pensando = _pensando;
            _cena.Pausada = _pausado;
        }

        private void OnDestroy()
        {
            MedicaoDoDesenho.Marcar(MedicaoDoDesenho.FimDaSessao);
            _parar.Cancel();
            _motor?.Calar();
            _motor?.Pausar(false); // ele atravessa as cenas
            _teste?.Dispose();
            _ata?.Dispose();
            if (_cena != null) _cena.ConsultouOsArtigos -= AoConsultar;
        }

        // ---- Andamento ----

        private async void Conduzir()
        {
            try
            {
                var guardada = await EscolherPartidaAsync();
                if (!await LigarAsync(guardada)) return;
                if (_jornal.Aberto)
                {
                    await LerJornalAsync();
                    _cena.Entrar();
                }
                MedicaoDoDesenho.Marcar(MedicaoDoDesenho.Sessao);
                if (guardada != null) Continuar();
                else await AbrirSessaoAsync(null);
                await JulgarAsync();
            }
            catch (OperationCanceledException) { /* O jogador saiu da cena. */ }
            catch (Exception e)
            {
                if (Saiu) return;
                Debug.LogException(e);
                _quadro.Mostrar(Textos.De("partida.sem-ia"), Textos.De("partida.engasgou"), new[] { Textos.De("menu.voltar") }, _ => _cena.SairParaSelecao(), null);
            }
        }

        /// <summary>Se este caso ficou pela metade com este juiz, o jogador escolhe entre continuar e começar de novo.</summary>
        /// <returns>O julgamento guardado, ou null para começar.</returns>
        private async Task<PartidaSalva> EscolherPartidaAsync()
        {
            var guardada = _perfil.Andamento(Partida.CasoId);
            if (guardada == null || guardada.Diario.JuizId != Partida.OponenteId || guardada.Diario.Papel != Partida.Papel) return null;
            string juiz;
            try
            {
                juiz = NomeDe(Julgamento.Abrir(_regras, guardada.Diario).Juiz.Id);
                if (Resources.Load<TextAsset>(TextosDaIA.Caminho(guardada.Idioma)) == null) throw new FormatException("Falta o idioma " + guardada.Idioma);
            }
            catch (FormatException e)
            {
                // As regras mudaram com uma atualização do jogo: não dá para refazer.
                Debug.LogWarning("O julgamento guardado foi descartado: " + e.Message);
                await EscolherAsync("partida.prescreveu", Textos.De("partida.prescreveu.texto"), "partida.recomecar");
                _perfil.EsquecerAndamento(Partida.CasoId);
                Salvar();
                return null;
            }
            return await EscolherAsync("partida.continuar", string.Format(Textos.De("partida.continuar.texto"), juiz), "casos.continuar", "partida.recomecar") == 0 ? guardada : null;
        }

        private async Task<bool> LigarAsync(PartidaSalva guardada)
        {
            // O julgamento guardado segue no idioma em que começou, mesmo que o jogador tenha trocado o do jogo.
            _idioma = guardada?.Idioma ?? Opcoes.Idioma;
            ResponderPor(guardada?.Resposta ?? Opcoes.Resposta);
            _semFiltro = guardada?.SemFiltro ?? _perfil.SemFiltro;
            var idioma = Idiomas.DoCodigo(_idioma);
            _caso = TextosDoCaso.Ler(ServicoPerfil.LerTexto(TextosDoCaso.Caminho(Partida.CasoId, _idioma)), _regras);

            while (true)
            {
                try
                {
                    var ligar = _motor.LigarAsync(idioma, _resposta == FormaDeResposta.Voz, Sinal);
                    if (!ligar.IsCompleted) Esperar(_idioma == Opcoes.Idioma ? "partida.ligando" : "partida.outro-idioma");
                    await ligar;
                    break;
                }
                catch (FalhaDeMotorException e)
                {
                    Debug.LogWarning("A IA não ligou: " + e.Message);
                    _quadro.Avisar(null);
                    if (await EscolherAsync("partida.sem-ia", Textos.De("partida.sem-ia.texto"), "partida.tentar", "menu.voltar") == 0) continue;
                    _cena.SairParaSelecao();
                    return false;
                }
            }

            await ConferirVozAsync(); // no mudo, a legenda segue quem lê
            if (guardada != null) _depoimento = DepoimentoOculto.Todos.First(d => d.Id == guardada.Diario.Depoimento);
            var causa = new Causa(TextosDaIA.Ler(ServicoPerfil.LerTexto(TextosDaIA.Caminho(_idioma))), _caso, n => Textos.De("artigo." + n, _idioma), _depoimento);
            var diario = guardada?.Diario ?? new DiarioDoJulgamento
            {
                CasoId = Partida.CasoId, JuizId = Partida.OponenteId, Papel = Partida.Papel, Idioma = idioma,
                Depoimento = _depoimento.Id, Semente = new System.Random().Next(), Desvios = true
            };
            // Quem continua já traz os dois, a não ser que ainda não tenha dito nada num jogo mais antigo.
            diario.ProvaFalsa ??= _caso.NumeroDaFalsa;
            diario.Absolve ??= _regras.Limite(diario.CasoId, _perfil.DerrotasQueAmolecem(diario.Papel, diario.CasoId, diario.JuizId));
            var julgamento = Julgamento.Abrir(_regras, diario);
            _sessao = new SessaoDoTribunal(julgamento, _motor.Llm, causa,
                id => FichaDoJuiz.Ler(ServicoPerfil.LerTexto(FichaDoJuiz.Caminho(id, _idioma))),
                NovaConversa,
                idioma, Opcoes.PalavraoLivre, id => VozDe(id, aoVivo: true), guardada?.Sessao, _semFiltro) { Lembrar = LembrarDoReu, FalasDoReu = ListarFalas };
            _cena.Acoes.IgnorarToque = EhToqueAMais;
            if (Opcoes.GuardarRegistro) AbrirRegistro(guardada == null ? null : diario.Id);
            _quadro.Avisar(null);
            return true;
        }

        /// <param name="continuando">Id do julgamento guardado, ou null se este começa agora.</param>
        private void AbrirRegistro(string continuando)
        {
            _perfil.Estatisticas(Partida.Papel).Casos.TryGetValue(Partida.CasoId, out var antes);
            _registro = new GravadorDoRegistro(_regras, _caso, new Anotacoes
            {
                VersaoDoJogo = Application.version, Idioma = _idioma, NomeDoCaso = Textos.De($"caso.{Partida.CasoId}.nome", "pt-BR"),
                Nomes = _catalogo.Personagens.ToDictionary(p => p.Id, p => p.Nome),
                PartidasAntes = antes?.Julgamentos ?? 0, JaVencido = _perfil.CasoVencido(Partida.Papel, Partida.CasoId)
            });
            if (continuando != null) _registro.Continuar(J, continuando);
        }

        // ---- Jornal do carregamento ----

        private int NumeroDoCaso => 1 + _catalogo.Casos.ToList().FindIndex(c => c.Id == Partida.CasoId);

        /// <summary>A LLM ainda está acordando: até lá, saem as notícias prontas.</summary>
        private void Esperar(string aviso)
        {
            _quadro.Avisar(aviso);
            if (!_jornal.Aberto) return;
            _jornal.Avisar(aviso);
            if (!_jornal.TemNoticia) PublicarProntas();
        }

        private void PublicarProntas()
        {
            var prontas = _caso.Jornal ?? new List<Manchete> { new Manchete { Titulo = Textos.De($"caso.{Partida.CasoId}.nome", _idioma), Linha = string.Format(Textos.De("abertura.acusacao", _idioma), _caso.Crime) } };
            var sorteio = new System.Random();
            foreach (var noticia in prontas.OrderBy(_ => sorteio.Next())) _jornal.Publicar(noticia);
        }

        /// <summary>Com a LLM ligada, ela escreve as notícias. O jornal fica até a manchete na tela ser lida.</summary>
        private async Task LerJornalAsync()
        {
            _jornal.UltimaManchete();
            _jornal.Avisar("jornal.escrevendo");
            using (var parar = CancellationTokenSource.CreateLinkedTokenSource(Sinal))
            {
                var textos = TextosDaIA.Ler(ServicoPerfil.LerTexto(TextosDaIA.Caminho(_idioma))).Jornal;
                var redacao = Redator.EscreverAsync(_motor.Llm, textos, _caso, Opcoes.PalavraoLivre,
                    noticia => _principal.Post(_ => { if (!Saiu && _jornal.Aberto) _jornal.Publicar(noticia); }, null), parar.Token);
                var limite = Time.realtimeSinceStartup + EsperaDaRedacao;
                var prontaNaTela = _jornal.TemNoticia;
                while (!_jornal.Lida || prontaNaTela && !redacao.IsCompleted && Time.realtimeSinceStartup < limite)
                {
                    if (!_jornal.TemNoticia && (redacao.IsCompleted || Time.realtimeSinceStartup >= limite)) PublicarProntas();
                    await Task.Delay(50, Sinal);
                }
                // A resposta do juiz não divide a GPU com o jornal.
                parar.Cancel();
                try { await redacao; }
                catch (OperationCanceledException) { Sinal.ThrowIfCancellationRequested(); }
            }
            _jornal.Fechar(false);
        }

        /// <summary>Devolve à tela o que o jogador já tinha visto.</summary>
        private void Continuar()
        {
            _continuando = _guardado = true;
            _penaLida = J.Fase == Fase.Sentenca || J.Fase == Fase.PenaSuprema || J.Fase == Fase.Encerrado;
            foreach (var evento in J.EventosAteAqui) Arquivar(evento);
            LembrarConversa();
            _cena.PrepararRostos(J.Juiz.Id, _atores[J.Juiz.Id]);
            _cena.Sentar(J.Juiz.Id);
            if (_sessao.UltimaFala != null) _quadro.Legendar(_sessao.Juiz.Nome, _sessao.UltimaFala);
        }

        /// <summary>True só na primeira vez depois de continuar: o que viria agora já aconteceu.</summary>
        private bool JaPassou()
        {
            var passou = _continuando;
            _continuando = false;
            return passou;
        }

        private async Task JulgarAsync()
        {
            AtualizarPainel();
            _cena.Acoes.Ligar(AcaoRapida.Segredo, () => MostrarPapel("partida.segredo", _caso.Segredo));
            if (!_continuando)
            {
                // Quem já perdeu este caso ouve uma piada, e só: o jogo não conta que o limite baixou.
                var narracao = J.Amoleceu ? _caso.Narracao.Prepend(Textos.De("partida.conhecido", _idioma)) : _caso.Narracao;
                await LerAsync("partida.narrador", narracao, VozDe("narrador"), _perfil.Jogado(Partida.CasoId), "calmo");
                if (J.Troca != null) await ContarTrocaAsync();
                await DizerBordaoAsync(_sessao.Juiz.Abertura);
                await JuizAsync(_sessao.AbrirAsync);
            }
            if (J.Fase == Fase.DefesaFinal && J.Troca == TrocaDeFase.DefesaPrimeiro)
            {
                _continuando = false;
                while (J.Fase == Fase.DefesaFinal) await RodadaAsync();
                if (J.Fase == Fase.Interrogatorio) await JuizAsync(_sessao.ComecarPerguntasAsync);
            }

            while (J.Fase == Fase.Interrogatorio)
            {
                if (!JaPassou())
                    foreach (var evento in J.Eventos.ToList()) await ApresentarAsync(evento);
                await RodadaAsync();
            }
            if (J.Fase == Fase.DefesaFinal)
            {
                if (!JaPassou())
                {
                    if (J.Troca != null) await ContarTrocaAsync();
                    await JuizAsync(_sessao.PedirDefesaFinalAsync);
                }
                while (J.Fase == Fase.DefesaFinal) await RodadaAsync();
            }
            // Também chega aqui quem ficou calado até o fim.
            if (J.Fase == Fase.DefesaRecusada)
            {
                _sessao.Tom = VozDe(J.Juiz.Id, aoVivo: true, sobPressao: true);
                if (!JaPassou()) await JuizAsync(_sessao.EncerrarAsync);
                var fala = await EsperarFalaAsync(false);
                await JuizAsync((dizer, sinal) => _sessao.RecusarDefesaAsync(fala, dizer, sinal));
                _sessao.Tom = null;
            }
            if (J.Fase == Fase.SegundaInstancia) await JulgarRecursoAsync(); // só quem continua chega aqui nesta fase
            else if (!JaPassou()) await SentenciarAsync();

            if (J.Fase == Fase.Sentenca)
            {
                var escolha = await EscolherAsync("partida.recurso", string.Format(Textos.De("partida.recurso.texto"), TextoDaPena()), "partida.aceitar", "partida.revisao", "partida.reducao");
                if (escolha == 0) J.AceitarPena();
                else await RecorrerAsync(escolha == 1 ? Recurso.Revisao : Recurso.Reducao);
            }
            if (J.Fase == Fase.PenaSuprema) _cena.TocarPenaSuprema();
            while (J.Fase == Fase.PenaSuprema)
            {
                var fala = await EsperarFalaAsync(false);
                await JuizAsync((dizer, sinal) => _sessao.PedirDesculpaAsync(fala, dizer, sinal));
            }
            await EncerrarAsync();
        }

        private async Task RodadaAsync()
        {
            await AvisarSemVozAsync();
            await GuiarAsync();
            var fala = await EsperarFalaAsync(true);
            if (fala == null) return; // a paciência acabou enquanto o réu não respondia
            await JuizAsync((dizer, sinal) =>
            {
                int paciencia = J.Paciencia, provas = J.Provas, humor = J.Humor;
                return _sessao.ResponderAsync(fala, lance =>
                {
                    var ator = _atores[J.Juiz.Id];
                    var irritou = J.Paciencia < paciencia || J.Humor < humor;
                    _sessao.Tom = irritou ? VozDe(J.Juiz.Id, aoVivo: true, sobPressao: true) : null;
                    _cena.Expressar(irritou ? ator.Irrita : J.Provas > provas || J.Humor > humor ? ator.Agrada : "calmo");
                    AtualizarPainel(!Plateia.EhDaOculta(lance.Jogada));
                    var carimbo = Carimbos.De(lance);
                    if (carimbo == Carimbo.ContradicaoExposta) _cena.AssustarTestemunha();
                    if (carimbo != null) _cena.Festejar(Textos.De("partida.carimbo." + carimbo));
                    else if (lance.PedeReacao && J.Humor > humor) _cena.Rir(); // a cara do juiz já mostra que ele gostou
                    GuardarArtigos();
                }, dizer, sinal);
            });
            _sessao.Tom = null;
            if (J.PodeInventarRegra) await JuizAsync(_sessao.InventarRegraAsync);
            await GuiarAsync(); // a paciência pode ter caído agora
        }

        /// <summary>O narrador avisa que a ordem mudou de propósito, antes de o juiz dar o motivo dele.</summary>
        private Task ContarTrocaAsync() => LerAsync("partida.narrador", new[] { Textos.De("partida.troca." + J.Troca, _idioma) }, VozDe("narrador"), false, "calmo");

        private async Task ApresentarAsync(EventoDoRoteiro evento)
        {
            if (evento.Tipo == TipoDeEvento.Depoimento)
            {
                await LerDepoimentoAsync();
            }
            else if (evento.Tipo == TipoDeEvento.TestemunhaOculta)
            {
                await LerAsync("partida.narrador", new[] { _caso.Ocultas[_depoimento.Testemunha - 1].Entrada }, VozDe("narrador"), false, "calmo");
                await LerAsync("partida.oculta", _caso.Oculta(_depoimento).Texto, VozDe("testemunha-oculta", disfarcada: true), false);
                _perfil.OuvirDepoimento(Partida.CasoId, _depoimento);
                Salvar();
            }
            Arquivar(evento);
            await JuizAsync((dizer, sinal) => _sessao.ComentarAsync(evento, dizer, sinal));
        }

        /// <summary>O depoimento é em primeira pessoa: o narrador avisa de quem é antes de ler, e que acabou. Quem pula não ouve o fecho.</summary>
        private async Task LerDepoimentoAsync()
        {
            var anuncio = string.Format(Textos.De("partida.depoimento.anuncio", _idioma), _caso.Testemunha);
            await LerAsync("partida.narrador", new[] { anuncio }, VozDe("narrador"), false, "calmo");
            var dono = string.Format(Textos.De("partida.depoimento.de", _idioma), _caso.Testemunha);
            if (await LerAsync("partida.narrador", _caso.Depoimento, VozDe("narrador"), _perfil.Jogado(Partida.CasoId), "lendo", dono))
                await LerAsync("partida.narrador", new[] { Textos.De("partida.depoimento.fim", _idioma) }, VozDe("narrador"), false, "calmo");
        }

        /// <summary>Deixa a prova ou o depoimento à mão do jogador, na barra de ações.</summary>
        private void Arquivar(EventoDoRoteiro evento)
        {
            _guia.Mostrou(evento.Tipo);
            if (evento.Tipo == TipoDeEvento.Prova)
            {
                var prova = _caso.ProvaDe(evento);
                _provas.Add($"<b>{prova.Nome}</b>\n{prova.Acusacao}");
                _cena.Acoes.Ligar(AcaoRapida.Provas, () => MostrarPapel("partida.provas", string.Join("\n\n", _provas)));
            }
            else if (evento.Tipo == TipoDeEvento.Depoimento) GuardarDepoimento(_caso.Testemunha, _caso.Depoimento);
            else if (evento.Tipo == TipoDeEvento.TestemunhaOculta) GuardarDepoimento(Textos.De("partida.oculta"), _caso.Oculta(_depoimento).Texto);
        }

        private async Task SentenciarAsync()
        {
            GuardarPartida(); // sair agora não dá outra chance na defesa
            AtualizarPainel();
            if (J.DispensouDefesaFinal)
            {
                if (J.Troca == TrocaDeFase.PularDefesa) await ContarTrocaAsync();
                await JuizAsync(_sessao.DispensarDefesaAsync);
            }
            _cena.Expressar("sentenca");
            _cena.BaterMartelo(2, ForcaDoMartelo.Forte);
            _cena.LuzNoJuiz = true;
            await LerAsync("partida.narrador", new[] { TextoDaPena() }, VozDe("narrador"), false, "lendo");
            _penaLida = true;
            if (J.Pena == Pena.Absolvido)
            {
                _cena.LuzNoJuiz = false;
                _cena.Aplaudir();
            }
            AtualizarPlateia();
            await JuizAsync(_sessao.ComentarSentencaAsync);
            await DizerBordaoAsync(_sessao.Juiz.Sentenca);
            _registro?.Gravar(J.Diario());
        }

        private async Task RecorrerAsync(Recurso recurso)
        {
            _quadro.Avisar("partida.pensando");
            var resumo = await _sessao.RecorrerAsync(recurso, Sinal);
            await EsperarPausaAsync(Sinal);
            _penaLida = false;
            _cena.PrepararRostos(J.Juiz.Id, _atores[J.Juiz.Id]);
            _quadro.Avisar(null);
            GuardarArtigos();
            await AbrirSessaoAsync(J.Juiz.Id);
            AtualizarPainel();
            await LerAsync("partida.narrador", new[] { resumo }, VozDe("narrador"), false, "lendo");
            await DizerBordaoAsync(_sessao.Juiz.Abertura);
            await JuizAsync(_sessao.AssumirRecursoAsync);
            await JulgarRecursoAsync();
        }

        private async Task JulgarRecursoAsync()
        {
            _continuando = false;
            while (J.Fase == Fase.SegundaInstancia) await RodadaAsync();
            await SentenciarAsync();
        }

        private async Task EncerrarAsync()
        {
            GuardarArtigos();
            _registro?.Gravar(J.Diario());
            var r = J.Resultado();
            var resumo = _perfil.RegistrarJulgamento(r);
            var absolvido = r.Veredito == Veredito.Absolvido;
            var responsavel = _catalogo.Casos.First(c => c.Id == r.CasoId).Juiz;

            var linhas = new List<string> { TextoDaPena() };
            if (absolvido) linhas.Add(r.OponenteId == responsavel ? Textos.De("resultado.vencido") : string.Format(Textos.De("resultado.nao-vence"), NomeDe(responsavel)));
            if (resumo.HistoriaLiberada != null) linhas.Add(string.Format(Textos.De("resultado.novo-juiz"), NomeDe(resumo.HistoriaLiberada)));
            if (resumo.CasoLiberado != null) linhas.Add(string.Format(Textos.De("resultado.novo-caso"), Textos.De($"caso.{resumo.CasoLiberado.Id}.nome")));
            if (resumo.AbriuSemFiltro) linhas.Add(string.Format(Textos.De("semfiltro.liberado"), _perfil.ModoSemFiltro.Total));
            // As primeiras caem na placa; as que não cabem vão por escrito.
            foreach (var conquista in resumo.NovasConquistas.Skip(MedalhasGanhas.Maximo)) linhas.Add(string.Format(Textos.De("resultado.conquista"), Textos.De($"conquista.{conquista.Id}.nome")));
            if (!resumo.Salvo)
            {
                Debug.LogWarning("O resultado não foi salvo: " + resumo.ErroAoSalvar);
                linhas.Add(Textos.De("resultado.nao-salvou"));
            }

            var ata = EscolherAtaAsync();
            await MostrarDesfechoAsync();
            await MostrarResultadoAsync(absolvido ? "resultado.absolvido" : r.Veredito == Veredito.PenaSuprema ? "resultado.suprema" : "resultado.condenado",
                string.Join("\n\n", linhas), resumo.NovasConquistas, ata);
            if (resumo.HistoriaLiberada == null)
            {
                _cena.SairParaSelecao();
                return;
            }
            _cena.Bloquear(true);
            _cena.Selecionar(_historia.Abrir(_catalogo.Personagens.First(p => p.Id == resumo.HistoriaLiberada)));
        }

        // ---- Cenas ----

        /// <param name="juizDoRecurso">Null na primeira instância.</param>
        private async Task AbrirSessaoAsync(string juizDoRecurso)
        {
            // O cartaz é da interface: sai no idioma do jogador, mesmo quando o julgamento guardado segue em outro.
            var textos = TextosDoCaso.Ler(ServicoPerfil.LerTexto(TextosDoCaso.Caminho(Partida.CasoId, Opcoes.Idioma)), _regras);
            var recurso = juizDoRecurso != null;
            var numero = NumeroDoCaso;
            _naCena = true;
            _quadro.PrepararCena();
            _cena.MostrarPlateia(null);
            var acabou = _cena.AbrirSessaoAsync(juizDoRecurso, string.Format(Textos.De(recurso ? "abertura.recurso" : "abertura.caso"), numero, recurso ? NomeDe(juizDoRecurso) : null),
                Textos.De($"caso.{Partida.CasoId}.nome"), recurso ? textos.AberturaDoRecurso : string.Format(Textos.De("abertura.acusacao"), textos.Crime), Leitura);
            _quadro.PermitirPular(_cena.PularAbertura);
            await EsperarCenaAsync(acabou);
            _quadro.PermitirPular(null);
            _quadro.TerminarCena();
            _naCena = false;
        }

        private async Task MostrarDesfechoAsync()
        {
            var recurso = J.JuizAnterior != null;
            var nome = CenaDoCaso.DesfechoDe(J.Pena.Value, recurso);
            _naCena = true;
            _quadro.PrepararCena();
            await EsperarCenaAsync(_cena.MostrarDesfechoAsync(nome, recurso));
            var texto = nome == CenaDoCaso.Suprema ? Textos.De("desfecho.suprema", _idioma) : _caso.Desfechos[nome];
            await LerAsync("partida.narrador", new[] { texto }, VozDe("narrador"), true);
            _naCena = false;
        }

        // Se o jogador sair da partida, a cena nunca termina.
        private async Task EsperarCenaAsync(Task cena)
        {
            var saiu = new TaskCompletionSource<bool>();
            using (Sinal.Register(() => saiu.TrySetCanceled())) await await Task.WhenAny(cena, saiu.Task);
        }

        // ---- Vez do jogador ----

        /// <param name="valendo">O silêncio e a consulta ao regulamento custam paciência.</param>
        /// <returns>Null se a fase mudou antes de o jogador responder.</returns>
        private async Task<string> EsperarFalaAsync(bool valendo)
        {
            var fase = J.Fase;
            var calado = 0f;
            _tempoDaVez = 0f;
            _dita = null;
            AbrirVez();
            try
            {
                while (true)
                {
                    await Awaitable.NextFrameAsync(Sinal);
                    if (_dita != null)
                    {
                        MedicaoDoDesenho.Marcar(MedicaoDoDesenho.ReuRespondeu);
                        _quadro.Legendar(Textos.De("partida.voce"), _dita);
                        Anotar(Textos.De("partida.voce"), _dita, false);
                        FecharVez();
                        _registro?.ReuRespondeu(J.Acoes, _tempoDaVez, _resposta, _dita);
                        return _dita;
                    }
                    if (_apertouFalar)
                    {
                        var falha = await OuvirAsync();
                        if (falha != null)
                        {
                            FecharVez();
                            await OferecerTextoAsync(falha);
                            AbrirVez();
                        }
                        calado = 0f;
                        continue;
                    }
                    if (_cena.LivroAberto || _quadro.TemPlaca) continue;
                    if (_quadro.Escrevendo) calado = 0f; // quem está digitando não perde
                    else calado += Time.unscaledDeltaTime;

                    var cobrar = calado >= _regras.Limites.SegundosDeSilencio;
                    if (!valendo || !cobrar && !_consultou) continue;
                    FecharVez();
                    _cena.BaterMartelo(1, ForcaDoMartelo.Fraco);
                    if (_consultou) await JuizAsync(_sessao.ConsultarAsync);
                    else await JuizAsync(_sessao.CobrarAsync);
                    _consultou = false;
                    calado = 0f;
                    if (J.Fase != fase) return null;
                    await GuiarAsync();
                    AbrirVez();
                }
            }
            finally
            {
                FecharVez();
            }
        }

        private void AbrirVez()
        {
            GuardarPartida();
            _minhaVez = true;
            _abriuAVez = Agora;
            _apertouFalar = false;
            var porVoz = _resposta == FormaDeResposta.Voz;
            _quadro.Avisar(porVoz ? "partida.sua-vez.voz" : "partida.sua-vez.texto");
            // Sem ouvido, Falar também funciona: é por ela que o jogador chega à saída por texto.
            if (porVoz) _cena.Acoes.Ligar(AcaoRapida.Falar, () => _apertouFalar = true);
            else _cena.Acoes.Ligar(AcaoRapida.Escrever, () => _quadro.AbrirCampo(texto => _dita = texto));
            if (!_quadro.TemPlaca && !_cena.LivroAberto) _cena.Selecionar(_cena.Tela.Q(porVoz ? "acao-falar" : "acao-escrever"));
        }

        private void FecharVez()
        {
            if (!_minhaVez || Saiu) return;
            _minhaVez = false;
            _tempoDaVez += Agora - _abriuAVez;
            _quadro.Avisar(null);
            _cena.Acoes.Ligar(AcaoRapida.Falar, null);
            _cena.Acoes.Ligar(AcaoRapida.Escrever, null);
        }

        private void ResponderPor(FormaDeResposta resposta)
        {
            _resposta = resposta;
            _cena.Acoes.Mostrar(AcaoRapida.Falar, resposta == FormaDeResposta.Voz);
            _cena.Acoes.Mostrar(AcaoRapida.Escrever, resposta == FormaDeResposta.Texto);
        }

        /// <summary>A voz não funciona: sem outra saída, o jogador ficaria preso sem poder responder. Não gasta a fala nem conta silêncio.</summary>
        /// <param name="motivo">Chave do texto que explica.</param>
        private async Task OferecerTextoAsync(string motivo)
        {
            var escolha = await EscolherAsync("partida.sem-voz", Textos.De(motivo), "partida.tentar", "partida.por-texto", "partida.testar");
            while (escolha == 2)
            {
                if (await TestarSomAsync()) return; // já funciona: não há mais o que perguntar
                escolha = await EscolherAsync("partida.sem-voz", Textos.De(motivo), "partida.tentar", "partida.por-texto", "partida.testar");
            }
            if (escolha == 1)
            {
                ResponderPor(FormaDeResposta.Texto);
                await PedirOuvidoAsync(false);
            }
            else if (motivo == SemOuvido)
            {
                _quadro.Avisar("partida.ligando");
                await PedirOuvidoAsync(false); // o que falhou no meio de uma fala sai antes
                await PedirOuvidoAsync(true);
            }
        }

        /// <summary>Abre a placa de teste, a mesma das Opções.</summary>
        /// <returns>True se a IA entendeu o jogador nela.</returns>
        private async Task<bool> TestarSomAsync()
        {
            var fechou = new TaskCompletionSource<bool>();
            using (Sinal.Register(() => fechou.TrySetCanceled()))
            {
                _aoFecharTeste = () => fechou.TrySetResult(_teste.Entendeu);
                _cena.Bloquear(true);
                _cena.Tela.Q("tela-teste").AddToClassList("aviso--aberto");
                _cena.Selecionar(_teste.Abrir(gravar: true));
                return await fechou.Task;
            }
        }

        private void FecharTeste()
        {
            _cena.Voltou();
            _teste.Fechar();
            _cena.Tela.Q("tela-teste").RemoveFromClassList("aviso--aberto");
            _cena.Bloquear(false);
            _quadro.SelecionarAlgo();
            _aoFecharTeste();
        }

        // Se não der, Falar traz a placa de volta.
        private async Task PedirOuvidoAsync(bool ligado)
        {
            try { await _motor.PedirOuvidoAsync(ligado, Sinal); }
            catch (Exception e) when (!(e is OperationCanceledException)) { Debug.LogWarning("O ouvido da IA falhou: " + e.Message); }
        }

        /// <returns>Chave do motivo se a voz não funciona. Null se deu para ouvir, mesmo que ninguém tenha falado.</returns>
        private async Task<string> OuvirAsync()
        {
            _apertouFalar = false;
            if (_motor.Ouvido == null) return SemOuvido;
            var antes = _quadro.Legenda;
            try
            {
                var falha = await GravarAsync();
                if (_dita != null && await QuerRefazerAsync()) _dita = null;
                if (_dita == null) _quadro.Legendar(antes.Quem, antes.Texto); // a pergunta do juiz volta para a tela
                return falha;
            }
            // Seja qual for a falha, o julgamento não pode acabar por causa dela.
            catch (Exception e) when (!(e is OperationCanceledException))
            {
                Debug.LogWarning("O ouvido da IA falhou: " + e.Message);
                _quadro.Legendar(antes.Quem, antes.Texto);
                return SemOuvido;
            }
        }

        private async Task<string> GravarAsync()
        {
            using (var escuta = _motor.Ouvido.Escutar(Idiomas.DoCodigo(_idioma)))
            {
                if (!_microfone.Comecar(escuta, Microfones.ParaGravar())) return SemMicrofone;
                _quadro.Avisar("partida.ouvindo");
                // Na hora, para o jogador saber que já pode falar: a primeira palavra leva um instante.
                var parcial = escuta.Parcial;
                _quadro.Legendar(Textos.De("partida.voce"), parcial.Length > 0 ? parcial : "…");
                bool segurou = false, interrompeu = false;
                _gravando = true;
                try
                {
                    for (var tempo = 0f; tempo < _regras.Limites.SegundosDeVoz; tempo += Time.unscaledDeltaTime)
                    {
                        await Awaitable.NextFrameAsync(Sinal);
                        if (_microfone.Perdido) return SemMicrofone;
                        interrompeu = _cena.LivroAberto || _quadro.TemPlaca;
                        var segurando = BotoesDeAcao.Segurando(AcaoRapida.Falar);
                        segurou |= segurando && tempo > SegurarParaFalar;
                        if (_apertouFalar || interrompeu || (segurou ? !segurando : escuta.FimDaFala)) break;
                        if (escuta.Parcial == parcial) continue;
                        parcial = escuta.Parcial;
                        _quadro.Legendar(Textos.De("partida.voce"), parcial);
                    }
                }
                finally
                {
                    _apertouFalar = _gravando = false;
                    _microfone.Parar();
                }
                _quadro.Avisar("partida.transcrevendo");
                MedicaoDoDesenho.Marcar(MedicaoDoDesenho.SoltouOMicrofone);
                var texto = (await escuta.TerminarAsync(Sinal)).Trim();
                MedicaoDoDesenho.Marcar(MedicaoDoDesenho.Transcreveu);
                if (texto.Length > 0)
                {
                    _dita = texto;
                    _semOuvir = 0;
                    return null;
                }
                _quadro.Avisar("partida.nao-ouvi");
                // Um microfone no mudo grava silêncio para sempre.
                if (interrompeu || ++_semOuvir < TentativasSemOuvir) return null;
                _semOuvir = 0;
                return "partida.mudo";
            }
        }

        private void AoConsultar()
        {
            // Fora da vez do réu, o juiz está ocupado e não vê.
            if (_minhaVez) _consultou = true;
        }

        // ---- Falas ----

        private Voz VozDe(string id, bool aoVivo = false, bool sobPressao = false, bool disfarcada = false)
        {
            if (!_temVoz) return null;
            var ator = _atores[id].Em(Idiomas.DoCodigo(_idioma));
            return ator.CriarVoz(MotorDoJogo.Arquivos().VozDeTeste(ator.Voz), Idiomas.DoCodigo(_idioma), aoVivo, sobPressao, disfarcada);
        }

        private Task DizerBordaoAsync(string bordao) => LerAsync(null, new[] { bordao }, VozDe(J.Juiz.Id), false);

        /// <summary>Lê um texto pronto, com voz ou só na legenda.</summary>
        /// <param name="quem">Chave do nome, ou null para o juiz.</param>
        /// <param name="narrador">Expressão com que o narrador aparece na sala. Null se quem lê é outro ou se uma cena ocupa a tela.</param>
        /// <param name="legenda">Nome já pronto para a legenda, no lugar do de <paramref name="quem"/>.</param>
        /// <returns>False se o jogador pulou.</returns>
        private async Task<bool> LerAsync(string quem, IEnumerable<string> paragrafos, Voz voz, bool podePular, string narrador = null, string legenda = null)
        {
            ComecarFala();
            PrepararPulo(false);
            _quemFala = legenda ?? (quem == null ? _sessao.Juiz.Nome : Textos.De(quem));
            _boca = quem == null ? Boca.Juiz : narrador != null ? Boca.Narrador : Boca.Ninguem;
            _cena.MostrarNarrador(narrador);
            using (var pular = CancellationTokenSource.CreateLinkedTokenSource(Sinal))
            {
                if (podePular) _quadro.PermitirPular(pular.Cancel);
                try
                {
                    foreach (var paragrafo in paragrafos)
                    {
                        _dizendo.Clear();
                        if (_temVoz && voz != null && quem == null) await DizerProntoAsync(paragrafo, voz, pular.Token);
                        else if (_temVoz && voz != null) await _motor.Locutor.NarrarAsync(paragrafo, voz, AoFalar(false), pular.Token);
                        else Dizer(paragrafo, false);
                        await EsperarLeituraAsync(pular.Token);
                    }
                    return true;
                }
                catch (OperationCanceledException) when (!Saiu) { return false; }
                catch (FalhaDeMotorException e)
                {
                    PerderVoz(e);
                    return Saiu || await LerAsync(quem, paragrafos, null, podePular, narrador, legenda);
                }
                finally
                {
                    _boca = Boca.Ninguem;
                    if (!Saiu) _cena.MostrarNarrador(null);
                    if (podePular || quem == null) EsconderPulo();
                    TerminarFala();
                }
            }
        }

        /// <summary>Uma fala do juiz feita pela IA. Se ela falhar, o julgamento segue de onde está.</summary>
        private async Task JuizAsync(Func<Action<string>, CancellationToken, Task> falar)
        {
            ComecarFala();
            PrepararPulo(true);
            _quemFala = _sessao.Juiz.Nome;
            _dizendo.Clear();
            _comecouAFalar = 0f;
            _quadro.Avisar("partida.pensando");
            _boca = Boca.Juiz;
            _pensando = true;
            var (acao, pediu, falhou) = (J.Acoes, Agora, false);
            try
            {
                await falar(AoFalar(true), Sinal);
                _escrevendo = false;
                await EsperarLeituraAsync(Sinal);
                _quadro.Avisar(null);
            }
            catch (FalhaDeMotorException e)
            {
                Debug.LogWarning("A IA falhou: " + e.Message);
                _quadro.Avisar("partida.engasgou");
                _pensando = false;
                falhou = true;
                await Task.Delay(Milissegundos(2f), Sinal);
            }
            finally
            {
                _boca = Boca.Ninguem;
                _pensando = false;
                EsconderPulo();
                TerminarFala();
            }
            _registro?.JuizFalou(acao, J.Acoes > acao, _dizendo.ToString(), _dizendo.Length == 0 ? (double?)null : _comecouAFalar - pediu,
                Agora - pediu, falhou);
            AtualizarPainel();
            GuardarArtigos();
        }

        // Sem voz, as frases chegam de outra thread; com voz, no instante em que são ouvidas.
        private Action<string> AoFalar(bool juntar) => frase => _principal.Post(_ => { if (!Saiu) Dizer(frase, juntar); }, null);

        private void Dizer(string frase, bool juntar)
        {
            if (!juntar) _dizendo.Clear();
            else if (_dizendo.Length > 0) _dizendo.Append(' ');
            var novo = _dizendo.Length;
            _dizendo.Append(frase);
            if (novo == 0) _comecouAFalar = _lendoDesde = Agora;
            _pensando = false;
            _quadro.Avisar(null);
            _quadro.LegendarFala(_quemFala, _dizendo.ToString(), novo, _temVoz && !_calado, (_temVoz && !_calado ? PorLetraFalada : PorLetra) * Ritmo);
            if (_boca != Boca.Juiz) return;
            if (novo == 0) _quadro.PermitirPular(PularJuiz);
            if (novo == 0) MedicaoDoDesenho.Marcar(_temVoz ? MedicaoDoDesenho.JuizFalou : MedicaoDoDesenho.JuizNaLegenda);
            Anotar(_quemFala, frase, novo > 0);
        }

        // Com voz, a fala já dura mais que isso: só espera quem lê.
        private async Task EsperarLeituraAsync(CancellationToken sinal)
        {
            await Task.Yield(); // as últimas frases ainda podem estar na fila da thread principal
            var duracao = (1.4f + PorLetra * _dizendo.Length) * Ritmo;
            try
            {
                while (_pausado || !_passou && Agora - _lendoDesde < duracao)
                {
                    _lendo = true;
                    await Awaitable.NextFrameAsync(sinal);
                }
            }
            finally { _lendo = false; }
        }

        private const float PorLetra = 0.05f, PorLetraFalada = 0.065f; // s

        // A escolha do jogador é para quem lê: com voz, quem manda é ela.
        private float Ritmo => Leitura * (_temVoz ? 1f : Opcoes.RitmoDaLegenda == RitmoDaLegenda.Lento ? 1.7f : Opcoes.RitmoDaLegenda == RitmoDaLegenda.Rapido ? 0.6f : 1f);

        private static int Milissegundos(float segundos) => (int)(segundos * 1000f);

        private void PerderVoz(Exception e)
        {
            Debug.LogWarning("A voz da IA parou: " + e.Message);
            _temVoz = false;
            _vozParou = true;
        }

        // ---- Tela e save ----

        /// <param name="avisar">False: o medidor que piorou não pisca.</param>
        private void AtualizarPainel(bool avisar = true)
        {
            _quadro.Atualizar(J, _sessao.Juiz.Nome, avisar);
            _cena.Trilha.Tensao = TensaoDoJulgamento.De(J.Paciencia, J.Juiz.Paciencia);
            AtualizarPlateia();
        }

        private void AtualizarPlateia()
        {
            var opiniao = _penaLida ? Plateia.DaPena(J.Pena.Value) : Plateia.Opiniao(_regras, J.Diario());
            if (opiniao != null) _cena.MostrarPlateia(opiniao);
        }

        private string TextoDaPena() => J.Pena.Value switch
        {
            Pena.Absolvido => Textos.De("partida.absolvido", _idioma),
            Pena.Suprema => Textos.De("partida.suprema", _idioma),
            Pena.Maxima => string.Format(Textos.De("partida.condenado", _idioma), _caso.PenaMaxima),
            _ => string.Format(Textos.De("partida.condenado", _idioma), _caso.PenaMinima)
        };

        private string NomeDe(string id) => _catalogo.Personagens.First(p => p.Id == id).Nome;

        private void MostrarPapel(string titulo, string texto) => _quadro.Mostrar(Textos.De(titulo), texto, new[] { Textos.De("partida.fechar") }, _ => { }, () => { });

        private void GuardarDepoimento(string quem, IEnumerable<string> texto)
        {
            _depoimentos += (_depoimentos == null ? "" : "\n\n") + $"<b>{char.ToUpperInvariant(quem[0]) + quem.Substring(1)}</b>\n" + string.Join("\n", texto);
            _cena.Acoes.Ligar(AcaoRapida.Depoimento, () => MostrarPapel("partida.depoimento", _depoimentos));
        }

        private async Task<int> EscolherAsync(string titulo, string texto, params string[] escolhas)
        {
            await EsperarPausaAsync(Sinal);
            var escolha = new TaskCompletionSource<int>();
            Sinal.Register(() => escolha.TrySetCanceled());
            _quadro.Mostrar(Textos.De(titulo), texto, escolhas.Select(Textos.De).ToArray(), i => escolha.TrySetResult(i), null);
            return await escolha.Task;
        }

        private async Task MostrarResultadoAsync(string titulo, string texto, IReadOnlyList<Conquista> conquistas, Task<Ata> ata)
        {
            await EsperarPausaAsync(Sinal);
            _cena.MostrarMedalhas(conquistas);
            ConteudoDaAta conteudo = null;
            while (true)
            {
                var escolha = new TaskCompletionSource<int>();
                using (Sinal.Register(() => escolha.TrySetCanceled()))
                {
                    _quadro.Mostrar(Textos.De(titulo), texto, new[] { Textos.De("resultado.continuar"), Textos.De("resultado.ata") }, i => escolha.TrySetResult(i), null, conquistas.Count > 0);
                    if (conteudo != null) _cena.Selecionar(_cena.Tela.Q("escolha-1"));
                    if (await escolha.Task == 0) break;
                }
                _cena.Bloquear(true);
                var fechou = _ata.AbrirAsync(conteudo ??= MontarAta(await ata));
                _cena.Selecionar(_ata.Primeiro);
                await fechou;
                _cena.Voltou();
            }
            _cena.MostrarMedalhas(Array.Empty<Conquista>()); // as que ainda cairiam não tocam mais
        }

        /// <summary>Compara cada fala com os segredos do caso. Fica pronta enquanto o desfecho passa, sem perder quadros.</summary>
        private async Task<Ata> EscolherAtaAsync()
        {
            var (diario, respostas, textos, casos) = (J.Diario(), _sessao.Respostas, Textos.Todos(_idioma), new List<string>());
            foreach (var caso in _catalogo.Casos)
            {
                casos.Add(ServicoPerfil.LerTexto(TextosDoCaso.Caminho(caso.Id, _idioma)));
                await Awaitable.NextFrameAsync(Sinal);
            }
            return await Task.Run(() => Ata.Escolher(FalasMarcantes.Listar(_regras, diario, respostas), new SigiloDoCaso(_caso, textos, casos)));
        }

        /// <summary>Só o que quem não jogou pode ver, no idioma do julgamento.</summary>
        private ConteudoDaAta MontarAta(Ata ata)
        {
            var juiz = NomeDe(J.Juiz.Id);
            return new ConteudoDaAta
            {
                Idioma = _idioma, CasoId = Partida.CasoId, JuizId = J.Juiz.Id, Sentenca = J.Pena.Value,
                Numero = string.Format(Textos.De("abertura.caso", _idioma), NumeroDoCaso), Data = Textos.Data(DateTime.UtcNow, _idioma),
                Caso = Textos.De($"caso.{Partida.CasoId}.nome", _idioma), Crime = _caso.Crime, Pena = TextoDaPena(),
                Juiz = J.JuizAnterior == null ? juiz : string.Format(Textos.De("ata.no-recurso", _idioma), juiz, NomeDe(J.JuizAnterior.Id)),
                FalaDoReu = ata.FalaDoReu, QuemRespondeu = ata.JuizId == null ? null : NomeDe(ata.JuizId), Resposta = ata.RespostaDoJuiz
            };
        }

        private void GuardarArtigos()
        {
            var novo = false;
            foreach (var artigo in J.ArtigosDescobertos) novo |= _perfil.Descobrir(artigo);
            if (novo) Salvar();
        }

        /// <summary>Só na vez do jogador ou com a pena decidida: no meio de uma resposta, o julgamento e a conversa não combinam.</summary>
        private void GuardarPartida()
        {
            _perfil.GuardarAndamento(new PartidaSalva { Diario = J.Diario(), Sessao = _sessao.Guardar(), Idioma = _idioma, Resposta = _resposta, SemFiltro = _semFiltro });
            _guardado = Salvar();
            _registro?.Gravar(J.Diario());
        }

        private bool Salvar()
        {
            var salvou = _perfil.Salvar(out var erro);
            if (!salvou) Debug.LogWarning("O progresso não foi salvo: " + erro);
            return salvou;
        }
    }
}
