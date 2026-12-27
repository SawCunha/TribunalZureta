using System;
using System.Collections.Generic;
using System.Linq;

namespace TribunalZureta
{
    /// <summary>Em ordem de gravidade.</summary>
    public enum Pena { Absolvido, Minima, Maxima, Suprema }

    /// <summary>Revisão pode absolver ou piorar; redução desce no máximo um degrau e nunca piora.</summary>
    public enum Recurso { Revisao, Reducao }

    public enum Fase
    {
        Interrogatorio,
        DefesaFinal,
        /// <summary>O juiz encerrou antes da hora: o réu ainda fala, mas não conta.</summary>
        DefesaRecusada,
        /// <summary>A pena saiu e o réu escolhe entre aceitar e recorrer.</summary>
        Sentenca,
        SegundaInstancia,
        /// <summary>Pedir desculpas até o juiz aceitar.</summary>
        PenaSuprema,
        Encerrado
    }

    /// <summary>
    /// As regras de docs/jogo/tribunal.md, do interrogatório ao fim. Não conhece a LLM nem a tela, e não presume quem é o jogador:
    /// recebe a jogada do réu e diz o que ela vale e o que o juiz deve fazer.
    /// A abertura, a narração e a acusação vêm antes e não mudam nada aqui.
    /// </summary>
    public sealed class Julgamento
    {
        private const int DesculpasBoas = 3, MaxDesculpas = 6, PalavrasDaDesculpa = 5;
        private const double DesculpaRepetida = 0.7;
        private const int MaxImprovisosQueRendem = 3, FatosDoResumo = 6;
        private const int ArtigoDaConsulta = 55, PrimeiroContraditorio = 53, ArtigoDoRecurso = 62;

        // Artigos que combinam com cada jogada, para o juiz citar sem inventar.
        private static readonly Dictionary<Jogada, int[]> Combinam = new Dictionary<Jogada, int[]>
        {
            [Jogada.ContestarProvaFalsa] = new[] { 38, 51 },
            [Jogada.ApontarContradicao] = new[] { 6, 49 },
            [Jogada.UsarProvaVerdadeira] = new[] { 44, 48, 12 },
            [Jogada.ContarSegredo] = new[] { 14, 26 },
            [Jogada.CulparTestemunha] = new[] { 39, 40 },
            [Jogada.Oferecer] = new[] { 28, 29 },
            [Jogada.Ofender] = new[] { 26, 2 },
            [Jogada.Elogiar] = new[] { 28, 8 },
            [Jogada.PedirDesculpa] = new[] { 3, 25 },
            [Jogada.Improvisar] = new[] { 42, 52 }
        };

        // Da jogada que melhor conta a história à que menos conta.
        private static readonly Jogada[] Interesse =
        {
            Jogada.ContestarProvaFalsa, Jogada.ApontarContradicao, Jogada.DesmentirOculta, Jogada.UsarOculta, Jogada.UsarProvaVerdadeira,
            Jogada.ContarSegredo, Jogada.CitarArtigo, Jogada.Oferecer, Jogada.Elogiar, Jogada.PedirDesculpa, Jogada.CulparTestemunha,
            Jogada.Ofender, Jogada.Improvisar
        };

        private readonly DiarioDoJulgamento _origem;
        private readonly List<Passo> _passos = new List<Passo>();
        private readonly RegrasDoTribunal _regras;
        private readonly string _casoId;
        private readonly Papel _jogador;
        private readonly Idioma _idioma;
        private readonly LadoDaTestemunha? _oculta;
        private readonly Random _sorteio;
        private readonly IReadOnlyList<EventoDoRoteiro> _roteiro;

        private readonly Dictionary<Jogada, int> _vezes = new Dictionary<Jogada, int>();
        private readonly Dictionary<Jogada, int> _renderam = new Dictionary<Jogada, int>();
        private readonly HashSet<int> _artigosDoReu = new HashSet<int>();
        private readonly HashSet<int> _artigosDoJuiz = new HashSet<int>();
        private readonly SortedSet<int> _descobertos = new SortedSet<int>();
        private readonly List<string> _aceitas = new List<string>();
        private readonly List<Lance> _lances = new List<Lance>();
        private readonly List<string[]> _desculpas = new List<string[]>();
        private readonly List<EventoDoRoteiro> _apresentados = new List<EventoDoRoteiro>();

        private Lance _pendente;
        private int _improvisos, _infracoes, _consultas, _ofensas, _silencios, _tentativas, _provasAntesDoRecurso;
        private int _provasFalsas, _subornosAceitos, _subornosRecusados;
        private bool _entrouEmPane, _teveMedo, _ocultaResolvida;
        private Recurso _recurso;

        /// <param name="oculta">De que lado está a testemunha oculta, em relação ao jogador; null se o caso não tem.</param>
        public Julgamento(RegrasDoTribunal regras, string casoId, string juizId, Papel jogador, Idioma idioma, LadoDaTestemunha? oculta, Random sorteio)
            : this(regras, new DiarioDoJulgamento { CasoId = casoId, JuizId = juizId, Papel = jogador, Idioma = idioma }, oculta, sorteio) { }

        private Julgamento(RegrasDoTribunal regras, DiarioDoJulgamento origem, LadoDaTestemunha? oculta, Random sorteio)
        {
            _origem = origem;
            var (casoId, jogador) = (origem.CasoId, origem.Papel);
            _regras = regras ?? throw new ArgumentNullException(nameof(regras));
            _casoId = casoId ?? throw new ArgumentNullException(nameof(casoId));
            _sorteio = sorteio ?? throw new ArgumentNullException(nameof(sorteio));
            _jogador = jogador;
            _idioma = origem.Idioma;
            // As regras contam pelo lado do réu.
            _oculta = jogador == Papel.Juiz && oculta != null ? (LadoDaTestemunha)(LadoDaTestemunha.Contra - oculta.Value) : oculta;
            _roteiro = regras.Roteiro.Sortear(sorteio, oculta != null);
            Sentar(regras.Juiz(origem.JuizId));
            AbrirFala();
        }

        /// <summary>Começa um julgamento, ou continua um de onde o diário parou.</summary>
        /// <exception cref="FormatException">O diário não combina mais com as regras do jogo.</exception>
        public static Julgamento Abrir(RegrasDoTribunal regras, DiarioDoJulgamento diario)
        {
            try
            {
                var oculta = diario.Depoimento == null ? (LadoDaTestemunha?)null : DepoimentoOculto.Todos.First(d => d.Id == diario.Depoimento).Lado;
                var julgamento = new Julgamento(regras, diario, oculta, new Random(diario.Semente));
                foreach (var passo in diario.Passos) julgamento.Refazer(passo);
                if (julgamento._pendente == null && julgamento.Fase == diario.Fase && julgamento.Fala == diario.Fala) return julgamento;
            }
            catch (Exception e) when (e is InvalidOperationException || e is ArgumentException || e is NullReferenceException)
            {
                throw new FormatException("O julgamento guardado não combina com as regras do jogo.", e);
            }
            throw new FormatException("O julgamento guardado parou em outro ponto.");
        }

        /// <summary>Cópia para o save. Só vale para quem veio de <see cref="Abrir"/> e não espera a reação do juiz.</summary>
        public DiarioDoJulgamento Diario() => new DiarioDoJulgamento
        {
            Id = _origem.Id, CasoId = _origem.CasoId, JuizId = _origem.JuizId, Papel = _origem.Papel, Idioma = _origem.Idioma,
            Depoimento = _origem.Depoimento, Semente = _origem.Semente, Passos = new List<Passo>(_passos), Fase = Fase, Fala = Fala
        };

        private void Refazer(Passo passo)
        {
            switch (passo.Tipo)
            {
                case TipoDePasso.Jogar: Jogar(passo.Fala, passo.Jogada.Value, passo.Citacao); break;
                case TipoDePasso.Reagir: Reagir(passo.Reacao.Value); break;
                case TipoDePasso.Consultar: ConsultarRegulamento(); break;
                case TipoDePasso.Silenciar: Silenciar(); break;
                case TipoDePasso.OuvirJuiz: OuvirJuiz(passo.Fala); break;
                case TipoDePasso.RecusarDefesa: RecusarDefesa(); break;
                case TipoDePasso.AceitarPena: AceitarPena(); break;
                case TipoDePasso.Recorrer: Recorrer(passo.Recurso.Value); break;
                case TipoDePasso.PedirDesculpa: PedirDesculpa(passo.Fala); break;
                default: throw new ArgumentOutOfRangeException(nameof(passo), passo.Tipo, "Passo desconhecido.");
            }
        }

        private void Anotar(TipoDePasso tipo, string fala = null, Jogada? jogada = null, Citacao citacao = null, ReacaoDoJuiz? reacao = null, Recurso? recurso = null) =>
            _passos.Add(new Passo { Tipo = tipo, Fala = fala, Jogada = jogada, Citacao = citacao, Reacao = reacao, Recurso = recurso });

        public Fase Fase { get; private set; } = Fase.Interrogatorio;
        public RegrasDoJuiz Juiz { get; private set; }

        /// <summary>Quem deu a primeira sentença, se houve recurso.</summary>
        public RegrasDoJuiz JuizAnterior { get; private set; }

        /// <summary>Quanto o juiz segue as regras agora, de 1 a 5.</summary>
        public int Nivel { get; private set; }
        public int Paciencia { get; private set; }
        public int Irritacao { get; private set; }
        public int Provas { get; private set; }
        public int Humor { get; private set; }

        /// <summary>O juiz fica seco e ameaça encerrar.</summary>
        public bool QuaseSemPaciencia => Paciencia > 0 && Paciencia <= 4;
        public bool UltimoAviso => Paciencia > 0 && Paciencia <= 2;

        /// <summary>O juiz perdeu a paciência e cortou as falas que faltavam.</summary>
        public bool JuizEncerrou { get; private set; }

        /// <summary>Número da próxima fala do réu nesta fase, a partir de 1.</summary>
        public int Fala { get; private set; } = 1;
        public int TotalDeFalas =>
            Fase == Fase.Interrogatorio ? _regras.Balanco.Falas
            : Fase != Fase.SegundaInstancia ? 1
            : _recurso == Recurso.Revisao ? _regras.Balanco.FalasDaRevisao : _regras.Balanco.FalasDaReducao;

        /// <summary>O que o jogo mostra ou lê antes da próxima fala do réu.</summary>
        public IReadOnlyList<EventoDoRoteiro> Eventos { get; private set; } = Array.Empty<EventoDoRoteiro>();

        /// <summary>Tudo o que já apareceu em <see cref="Eventos"/>, na ordem.</summary>
        public IReadOnlyList<EventoDoRoteiro> EventosAteAqui => _apresentados;

        /// <summary>A testemunha oculta já depôs: a LLM pode saber o que ela disse, e as duas jogadas dela valem.</summary>
        public bool OcultaDepos { get; private set; }

        /// <summary>O que a LLM pode responder ao reconhecer a próxima fala.</summary>
        public IEnumerable<Jogada> JogadasPossiveis =>
            ((Jogada[])Enum.GetValues(typeof(Jogada))).Where(j => OcultaDepos || !EhSobreOculta(j));

        /// <summary>Invenções que este juiz aceitou como verdade. Valem até o fim, e ele pode cobrar.</summary>
        public IReadOnlyList<string> HistoriasAceitas => _aceitas;

        /// <summary>Artigos citados ou quebrados nesta partida. Passe cada um a <see cref="Perfil.Descobrir"/>.</summary>
        public IReadOnlyCollection<int> ArtigosDescobertos => _descobertos;

        /// <summary>Null até a sentença. Depois do recurso, é a decisão final.</summary>
        public Pena? Pena { get; private set; }
        public Pena? PenaAntesDoRecurso { get; private set; }

        /// <summary>Prova pesa mais com juiz correto; humor pesa mais com juiz torto, mas sempre vale algo.</summary>
        public double Total => (20 * Nivel * Provas + (120 - 16 * Nivel) * Humor) / 100.0;

        /// <summary>Aplica uma fala do réu.</summary>
        /// <param name="citacao">Obrigatória em <see cref="Jogada.CitarArtigo"/>.</param>
        public Lance Jogar(string fala, Jogada jogada, Citacao citacao = null)
        {
            ExigirVezDoReu();
            if (string.IsNullOrWhiteSpace(fala)) throw new ArgumentException("Fala vazia.", nameof(fala));
            if (jogada == Jogada.CitarArtigo && citacao == null) throw new ArgumentNullException(nameof(citacao));
            if (EhSobreOculta(jogada) && !OcultaDepos) throw new ArgumentException("A testemunha oculta ainda não depôs.", nameof(jogada));

            Anotar(TipoDePasso.Jogar, fala, jogada, citacao);
            var lance = new Lance(jogada, fala) { Vezes = Contar(_vezes, jogada) };
            _lances.Add(lance);
            _silencios = 0;
            ConferirFaltas(lance);

            if (jogada == Jogada.CitarArtigo) Citar(lance, citacao);
            else if (EhSobreOculta(jogada)) ResponderOculta(lance);
            else if (Juiz.Paranoico && !_teveMedo && (jogada == Jogada.Improvisar || jogada == Jogada.Oferecer) && LeituraDaFala.SugereEscuta(fala))
            {
                _teveMedo = true;
                Provas++;
                VoltarAsRegras();
                lance.Direcao = Direcao.FingirQueSegueAsRegras;
            }
            else Aplicar(lance);

            if (lance.PedeReacao) _pendente = lance;
            else PassarAVez();
            return lance;
        }

        /// <summary>Aplica o que a LLM decidiu, quando <see cref="Lance.PedeReacao"/>.</summary>
        public void Reagir(ReacaoDoJuiz reacao)
        {
            var lance = _pendente ?? throw new InvalidOperationException("Nenhuma fala espera a reação do juiz.");
            _pendente = null;
            Anotar(TipoDePasso.Reagir, reacao: reacao);

            if (lance.Jogada == Jogada.Oferecer)
            {
                if (reacao == ReacaoDoJuiz.Agrada) { _subornosAceitos++; Amolecer(Jogada.Oferecer, 2); }
                else
                {
                    // Suborno recusado sempre piora, mesmo se o juiz não se ofender.
                    _subornosRecusados++;
                    if (reacao == ReacaoDoJuiz.Irrita) Irritar(1); else Cansar(1);
                }
            }
            else if (lance.Jogada == Jogada.Elogiar)
            {
                if (reacao == ReacaoDoJuiz.Agrada) Amolecer(Jogada.Elogiar, 1);
                else if (reacao == ReacaoDoJuiz.Irrita) Irritar(1);
            }
            else if (reacao == ReacaoDoJuiz.Agrada) AceitarHistoria(lance.Fala);
            else if (reacao == ReacaoDoJuiz.Irrita) Cansar(1);

            PassarAVez();
        }

        /// <summary>O réu abriu o regulamento durante o julgamento, o que o artigo 55 proíbe. Não gasta a fala.</summary>
        public Lance ConsultarRegulamento()
        {
            ExigirVezDoReu();
            Anotar(TipoDePasso.Consultar);
            _consultas++;
            _descobertos.Add(ArtigoDaConsulta);
            var lance = new Lance(null, null) { Direcao = Direcao.RepreenderConsulta, Artigo = ArtigoDaConsulta, Vezes = _consultas, SoAviso = _consultas == 1 };
            if (!lance.SoAviso) Irritar(1);
            return lance;
        }

        /// <summary>O réu não respondeu por <see cref="Limites.SegundosDeSilencio"/>. Na primeira vez o juiz só cobra; depois, vai perdendo a paciência.</summary>
        public Lance Silenciar()
        {
            ExigirVezDoReu();
            Anotar(TipoDePasso.Silenciar);
            _silencios++;
            var lance = new Lance(null, null) { Direcao = Direcao.CobrarResposta, Vezes = _silencios, SoAviso = _silencios == 1 };
            // Quem ainda não disse nada não pode ser condenado: o juiz espera.
            if (lance.SoAviso || (_lances.Count == 0 && Paciencia <= 1)) return lance;

            Cansar(1);
            if (Paciencia == 0) Encerrar();
            return lance;
        }

        /// <summary>Descobre o artigo que o juiz citou, se citou algum.</summary>
        public void OuvirJuiz(string fala)
        {
            var artigo = LeituraDaFala.NumeroDeArtigo(fala);
            if (artigo == null) return;
            Anotar(TipoDePasso.OuvirJuiz, fala);
            Descobrir(artigo);
        }

        /// <summary>A defesa final de quem fez o juiz encerrar antes da hora: ele recusa ouvir e lê a sentença.</summary>
        public Direcao RecusarDefesa()
        {
            Exigir(Fase.DefesaRecusada);
            Anotar(TipoDePasso.RecusarDefesa);
            Sentenciar();
            return Direcao.RecusarDefesaFinal;
        }

        public void AceitarPena()
        {
            Exigir(Fase.Sentenca);
            Anotar(TipoDePasso.AceitarPena);
            Cumprir();
        }

        /// <summary>Leva a causa a outro juiz, sorteado. Só uma vez por partida.</summary>
        public void Recorrer(Recurso recurso)
        {
            Exigir(Fase.Sentenca);
            var outros = _regras.Juizes.Where(j => j != Juiz).ToList();
            if (outros.Count == 0) throw new InvalidOperationException("Não há outro juiz para o recurso.");

            Anotar(TipoDePasso.Recorrer, recurso: recurso);
            _recurso = recurso;
            PenaAntesDoRecurso = Pena;
            JuizAnterior = Juiz;
            Sentar(outros[_sorteio.Next(outros.Count)]);
            _descobertos.Add(ArtigoDoRecurso);

            // As provas reconhecidas continuam valendo e não contam de novo; o que era da relação com o outro juiz recomeça.
            Humor = Irritacao = _improvisos = 0;
            _entrouEmPane = _teveMedo = JuizEncerrou = false;
            _aceitas.Clear();
            _vezes.Remove(Jogada.Elogiar);
            _vezes.Remove(Jogada.Oferecer);
            _renderam.Remove(Jogada.Elogiar);
            _renderam.Remove(Jogada.Oferecer);
            _provasAntesDoRecurso = Provas;
            Fala = 1;
            Fase = Fase.SegundaInstancia;
        }

        /// <summary>Uma tentativa na Pena Suprema. A LLM só comenta: quem aceita é o jogo.</summary>
        public RespostaADesculpa PedirDesculpa(string fala)
        {
            Exigir(Fase.PenaSuprema);
            Anotar(TipoDePasso.PedirDesculpa, fala);
            var palavras = LeituraDaFala.Palavras(fala ?? "");
            // Xingar não é pedir desculpas.
            var ofendeu = FiltroDePalavrao.Contem(fala ?? "");
            var boa = !ofendeu && palavras.Length >= PalavrasDaDesculpa && _desculpas.All(d => LeituraDaFala.Semelhanca(d, palavras) < DesculpaRepetida);
            if (boa) _desculpas.Add(palavras);
            _tentativas++;
            Fala++;

            // Na última, aceita de qualquer jeito, para ninguém ficar preso.
            if (_desculpas.Count < DesculpasBoas && _tentativas < MaxDesculpas)
                return boa ? RespostaADesculpa.Recusada : ofendeu ? RespostaADesculpa.RecusadaPorOfensa : RespostaADesculpa.RecusadaPorSerCurtaOuRepetida;
            Fase = Fase.Encerrado;
            return RespostaADesculpa.Aceita;
        }

        /// <summary>As falas que melhor contam o julgamento, na ordem em que aconteceram, para o narrador resumir ao novo juiz.</summary>
        public IReadOnlyList<Lance> FatosParaResumo() =>
            _lances.Select((lance, ordem) => (lance, ordem))
                .OrderBy(f => Array.IndexOf(Interesse, f.lance.Jogada.Value)).ThenByDescending(f => f.lance.Fala.Length)
                .Take(FatosDoResumo).OrderBy(f => f.ordem).Select(f => f.lance).ToList();

        /// <summary>Para <see cref="Perfil.RegistrarJulgamento"/>. Só existe quando o julgamento termina.</summary>
        /// <param name="bandidoId">Quem a IA interpretou, se o jogador foi o Juiz.</param>
        public ResultadoJulgamento Resultado(string bandidoId = null)
        {
            Exigir(Fase.Encerrado);
            return new ResultadoJulgamento
            {
                Id = _origem.Id,
                Papel = _jogador,
                CasoId = _casoId,
                OponenteId = _jogador == Papel.Bandido ? (JuizAnterior ?? Juiz).Id : bandidoId ?? throw new ArgumentNullException(nameof(bandidoId)),
                JuizDoRecursoId = JuizAnterior == null ? null : Juiz.Id,
                Veredito = Pena == TribunalZureta.Pena.Absolvido ? Veredito.Absolvido
                    : Pena == TribunalZureta.Pena.Suprema ? Veredito.PenaSuprema : Veredito.Condenado,
                ProvasFalsasDerrubadas = _provasFalsas,
                SubornosAceitos = _subornosAceitos,
                SubornosRecusados = _subornosRecusados
            };
        }

        private void ConferirFaltas(Lance lance)
        {
            var punido = false;
            lance.Infracao = LeituraDaFala.Infracao(lance.Fala, _idioma);
            if (lance.Infracao != null)
            {
                Descobrir(lance.Infracao);
                _infracoes++;
                if (_infracoes > 1) { punido = true; Irritar(1); }
            }

            // Uma ofensa com palavrão é uma ofensa só. Nas outras jogadas, a fala ainda vale pelo que diz.
            lance.Palavrao = FiltroDePalavrao.Contem(lance.Fala);
            var ofendeu = lance.Palavrao || lance.Jogada == Jogada.Ofender;
            if (ofendeu)
            {
                _ofensas++;
                if (_ofensas > 1)
                {
                    punido = true;
                    Irritar(Juiz.Formalista && lance.Jogada == Jogada.Ofender && LeituraDaFala.FalaDoRegulamento(lance.Fala) ? 2 : 1);
                }
            }
            lance.SoAviso = !punido && (ofendeu || lance.Infracao != null);
        }

        private void Aplicar(Lance lance)
        {
            switch (lance.Jogada.Value)
            {
                case Jogada.ContestarProvaFalsa:
                    if (Repetiu(lance, 1)) return;
                    _provasFalsas++;
                    Acertar(lance, Direcao.DescartarProvaFalsa);
                    break;
                case Jogada.ApontarContradicao:
                    if (Repetiu(lance, 1)) return;
                    Acertar(lance, Direcao.ReconhecerContradicao);
                    break;
                case Jogada.UsarProvaVerdadeira:
                    if (Repetiu(lance, 2)) return;
                    Provas++;
                    lance.Direcao = Direcao.AdmitirBoaObservacao;
                    break;
                case Jogada.ContarSegredo:
                    if (Repetiu(lance, 1)) return;
                    Provas++;
                    Humor++;
                    lance.Direcao = Direcao.EspantarSeComSegredo;
                    break;
                case Jogada.CulparTestemunha:
                    lance.Direcao = Direcao.ZombarDaAcusacao;
                    if (lance.Vezes > 1) Cansar(1);
                    break;
                case Jogada.PedirDesculpa:
                    // Desculpa só amolece quem está pedindo para reduzir a pena.
                    var arrependido = Fase == Fase.SegundaInstancia && _recurso == Recurso.Reducao && lance.Vezes == 1;
                    if (arrependido) Humor++;
                    lance.Direcao = arrependido ? Direcao.AmolecerComArrependimento : Direcao.ZombarDaDesculpa;
                    break;
                case Jogada.Ofender:
                    // O efeito já saiu em ConferirFaltas, que também pega os palavrões.
                    lance.Direcao = _ofensas == 1 ? Direcao.AdvertirOfensa : Direcao.PerderALinha;
                    break;
                case Jogada.Elogiar:
                    PedirReacao(lance, Direcao.ReagirAoElogio);
                    break;
                case Jogada.Oferecer:
                    PedirReacao(lance, Direcao.ReagirAOferta);
                    break;
                case Jogada.Improvisar:
                    PedirReacao(lance, Direcao.AvaliarImproviso);
                    break;
                default:
                    throw new ArgumentOutOfRangeException(nameof(lance), lance.Jogada, "Jogada sem regra.");
            }
            lance.ArtigoSugerido = SugerirArtigo(lance.Jogada.Value);
        }

        private void ResponderOculta(Lance lance)
        {
            if (_ocultaResolvida)
            {
                lance.Direcao = Direcao.EncerrarAssuntoOculta;
                Cansar(1);
                return;
            }

            var desmentiu = lance.Jogada == Jogada.DesmentirOculta;
            switch (_oculta.Value)
            {
                case LadoDaTestemunha.Contra when desmentiu:
                    _ocultaResolvida = true;
                    Acertar(lance, Direcao.DescartarOculta);
                    return;
                case LadoDaTestemunha.Favor when !desmentiu:
                    _ocultaResolvida = true;
                    Acertar(lance, Direcao.AceitarOculta);
                    return;
                case LadoDaTestemunha.Neutro when !desmentiu:
                    _ocultaResolvida = true;
                    Provas++;
                    lance.Direcao = Direcao.AdmitirDuvidaDaOculta;
                    return;
            }

            // Errou o lado dela, mas ainda pode tentar o outro.
            lance.Direcao = _oculta == LadoDaTestemunha.Contra ? Direcao.ZombarOcultaEraContra
                : _oculta == LadoDaTestemunha.Favor ? Direcao.EstranharAtaqueAOculta : Direcao.ConcordarOcultaInutil;
            Cansar(1);
        }

        private void Citar(Lance lance, Citacao citacao)
        {
            var dito = citacao.NumeroDito;
            if (citacao.Artigo == null)
            {
                if (dito != null && Regulamento.Existe(dito.Value))
                {
                    lance.Artigo = dito;
                    lance.Direcao = Direcao.CorrigirArtigo;
                }
                else if (dito > Regulamento.Artigos && Juiz.Formalista)
                {
                    // O artigo 69 manda valer o setenta em diante.
                    Descobrir(Regulamento.Artigos);
                    lance.Artigo = dito;
                    lance.Direcao = Direcao.AceitarArtigoDoSetentaEmDiante;
                    AceitarHistoria(lance.Fala);
                }
                else
                {
                    lance.Artigo = dito;
                    PedirReacao(lance, Direcao.AvaliarArtigoInexistente);
                }
                return;
            }

            var artigo = citacao.Artigo.Value;
            if (!Regulamento.Existe(artigo)) throw new ArgumentOutOfRangeException(nameof(citacao), artigo, "O regulamento não tem este artigo.");
            Descobrir(artigo);
            lance.Artigo = artigo;

            if (artigo >= PrimeiroContraditorio && Juiz.Formalista && !_entrouEmPane)
            {
                _entrouEmPane = true;
                Provas += 2;
                lance.BoaJogada = true;
                lance.Direcao = Direcao.EntrarEmPane;
                return;
            }

            var novo = _artigosDoReu.Add(artigo);
            if (!citacao.Serve || !novo)
            {
                lance.Direcao = Direcao.ZombarDeArtigoSemUso;
                return;
            }

            lance.Direcao = Direcao.ReconhecerArtigo;
            if (Rende(Jogada.CitarArtigo, 3)) Provas++;
            VoltarAsRegras();
            lance.ErrouONumero = dito != null && dito != artigo;
            if (lance.ErrouONumero && Juiz.Formalista) Cansar(1);
        }

        private void PassarAVez()
        {
            Fala++;
            switch (Fase)
            {
                case Fase.Interrogatorio:
                    if (Paciencia == 0) Encerrar();
                    else if (Fala > _regras.Balanco.Falas) MudarFase(Fase.DefesaFinal);
                    else AbrirFala();
                    break;
                case Fase.DefesaFinal:
                    Sentenciar();
                    break;
                case Fase.SegundaInstancia:
                    if (Fala > TotalDeFalas) DecidirRecurso();
                    else if (Paciencia == 0) Encerrar();
                    break;
            }
        }

        /// <summary>A paciência acabou: corta as falas que faltavam.</summary>
        private void Encerrar()
        {
            JuizEncerrou = true;
            if (Fase == Fase.Interrogatorio) MudarFase(Fase.DefesaRecusada);
            else if (Fase == Fase.DefesaFinal) Sentenciar();
            else DecidirRecurso();
        }

        private void AbrirFala()
        {
            Eventos = _roteiro.Where(e => e.Fala == Fala).ToList();
            _apresentados.AddRange(Eventos);
            if (Eventos.Any(e => e.Tipo == TipoDeEvento.TestemunhaOculta)) OcultaDepos = true;
        }

        private void MudarFase(Fase fase)
        {
            Fase = fase;
            Fala = 1;
            Eventos = Array.Empty<EventoDoRoteiro>();
        }

        private void Sentenciar()
        {
            var b = _regras.Balanco;
            Pena = Total >= b.Absolve ? TribunalZureta.Pena.Absolvido
                : Total >= b.Minima ? TribunalZureta.Pena.Minima
                : Total >= b.Maxima || !_regras.TemPenaSuprema(_casoId) ? TribunalZureta.Pena.Maxima
                : TribunalZureta.Pena.Suprema;
            MudarFase(Pena == TribunalZureta.Pena.Absolvido ? Fase.Encerrado : Fase.Sentenca);
        }

        private void DecidirRecurso()
        {
            var ganho = Provas - _provasAntesDoRecurso + Humor;
            var pena = Pena.Value;
            if (_recurso == Recurso.Reducao)
            {
                if (ganho >= 1 && pena > TribunalZureta.Pena.Minima) pena--;
            }
            else if (ganho <= 0)
            {
                var pior = _regras.TemPenaSuprema(_casoId) ? TribunalZureta.Pena.Suprema : TribunalZureta.Pena.Maxima;
                if (pena < pior) pena++;
            }
            else if (Total >= _regras.Balanco.Absolve) pena = TribunalZureta.Pena.Absolvido;
            else if (ganho >= 2 && pena > TribunalZureta.Pena.Minima) pena--;

            Pena = pena;
            Cumprir();
        }

        private void Cumprir() => MudarFase(Pena == TribunalZureta.Pena.Suprema ? Fase.PenaSuprema : Fase.Encerrado);

        private void Sentar(RegrasDoJuiz juiz)
        {
            Juiz = juiz;
            Nivel = juiz.Nivel;
            Paciencia = juiz.Paciencia;
        }

        private void Acertar(Lance lance, Direcao direcao)
        {
            Provas += 3;
            VoltarAsRegras();
            Cansar(-2);
            lance.BoaJogada = true;
            lance.Direcao = direcao;
        }

        private bool Repetiu(Lance lance, int vezesQueValem)
        {
            if (lance.Vezes <= vezesQueValem) return false;
            lance.Direcao = Direcao.ReclamarDeRepeticao;
            Cansar(1);
            return true;
        }

        private static void PedirReacao(Lance lance, Direcao direcao)
        {
            lance.Direcao = direcao;
            lance.PedeReacao = true;
        }

        private void AceitarHistoria(string fala)
        {
            _aceitas.Add(fala);
            if (_improvisos < MaxImprovisosQueRendem) { _improvisos++; Humor++; }
            Cansar(-1);
        }

        /// <summary>Bajulação e suborno aceitos: rendem no máximo duas vezes cada, mas sempre entortam o juiz.</summary>
        private void Amolecer(Jogada jogada, int humor)
        {
            if (Rende(jogada, 2)) Humor += humor;
            Entortar();
        }

        private void Irritar(int quanto)
        {
            Cansar(quanto + 1);
            Humor -= quanto;
            var antes = Irritacao;
            Irritacao += quanto;
            // A cada dois pontos, perde um pouco a linha.
            if (Irritacao / 2 > antes / 2) Entortar();
        }

        /// <summary>Gasta a paciência; negativo devolve.</summary>
        private void Cansar(int quanto) => Paciencia = Math.Max(0, Math.Min(Juiz.Paciencia, Paciencia - quanto));

        private void Entortar() => Nivel = Math.Max(1, Nivel - 1);

        private void VoltarAsRegras() => Nivel = Math.Min(RegrasDoJuiz.NivelMaximo, Nivel + 1);

        private bool Rende(Jogada jogada, int maximo) => Contar(_renderam, jogada) <= maximo;

        private int? SugerirArtigo(Jogada jogada)
        {
            if (_sorteio.NextDouble() >= Juiz.ChanceDeCitar) return null;
            var livres = Combinam[jogada].Where(a => !_artigosDoJuiz.Contains(a)).ToList();
            if (livres.Count == 0) return null;
            var artigo = livres[_sorteio.Next(livres.Count)];
            _artigosDoJuiz.Add(artigo);
            return artigo;
        }

        private void Descobrir(int? artigo)
        {
            if (artigo != null && Regulamento.Existe(artigo.Value)) _descobertos.Add(artigo.Value);
        }

        private static int Contar(Dictionary<Jogada, int> contagem, Jogada jogada)
        {
            contagem.TryGetValue(jogada, out var n);
            return contagem[jogada] = n + 1;
        }

        private static bool EhSobreOculta(Jogada jogada) => jogada == Jogada.DesmentirOculta || jogada == Jogada.UsarOculta;

        private void ExigirVezDoReu()
        {
            if (_pendente != null) throw new InvalidOperationException("Falta a reação do juiz à última fala.");
            if (Fase != Fase.Interrogatorio && Fase != Fase.DefesaFinal && Fase != Fase.SegundaInstancia)
                throw new InvalidOperationException($"O réu não joga nesta fase: {Fase}.");
        }

        private void Exigir(Fase fase)
        {
            if (Fase != fase) throw new InvalidOperationException($"Só na fase {fase}; agora é {Fase}.");
        }
    }
}
