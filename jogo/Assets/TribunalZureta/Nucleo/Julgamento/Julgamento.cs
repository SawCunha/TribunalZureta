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
        private const int MaxImprovisosQueRendem = 3, FatosDoResumo = 6, PacienciaDoUltimoAviso = 2;
        // O improviso é quase toda a partida: sem este teto, mais opções virariam o triplo de citações.
        private const int MaxArtigosNoImproviso = 2;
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
            // Os que servem a quase toda história inventada. Nenhum contraditório: ele ensinaria a travar o formalista.
            [Jogada.Improvisar] = new[] { 10, 31, 33, 37, 42, 43, 50, 52 }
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
        private readonly List<RegraInventada> _regrasInventadas = new List<RegraInventada>();
        private readonly bool _desvia;

        private Lance _pendente;
        private int _improvisos, _infracoes, _consultas, _ofensas, _silencios, _tentativas, _provasAntesDoRecurso;
        private int _provasFalsas, _subornosAceitos, _subornosRecusados;
        // Do julgamento inteiro, para as conquistas: o recurso não zera.
        private int _contradicoes, _panes, _encerramentos;
        private bool _contouSegredo, _usouRegraInventada;
        private bool _entrouEmPane, _teveMedo, _ocultaResolvida;
        private Recurso _recurso;
        private TrocaDeFase? _trocaPlanejada;
        private int _falaDoCorte, _falaDaUltimaRegra;

        /// <param name="oculta">De que lado está a testemunha oculta, em relação ao jogador; null se o caso não tem.</param>
        /// <param name="desvios">Ver <see cref="DiarioDoJulgamento.Desvios"/>, assim como os dois seguintes.</param>
        public Julgamento(RegrasDoTribunal regras, string casoId, string juizId, Papel jogador, Idioma idioma, LadoDaTestemunha? oculta, Random sorteio, bool desvios = false,
            int? provaFalsa = null, double? absolve = null)
            : this(regras, new DiarioDoJulgamento { CasoId = casoId, JuizId = juizId, Papel = jogador, Idioma = idioma, Desvios = desvios, ProvaFalsa = provaFalsa, Absolve = absolve }, oculta, sorteio) { }

        private Julgamento(RegrasDoTribunal regras, DiarioDoJulgamento origem, LadoDaTestemunha? oculta, Random sorteio)
        {
            _origem = origem;
            var (casoId, jogador) = (origem.CasoId, origem.Papel);
            _regras = regras ?? throw new ArgumentNullException(nameof(regras));
            _casoId = casoId ?? throw new ArgumentNullException(nameof(casoId));
            _sorteio = sorteio ?? throw new ArgumentNullException(nameof(sorteio));
            _jogador = jogador;
            _idioma = origem.Idioma;
            Absolve = origem.Absolve ?? regras.Limite(casoId);
            // As regras contam pelo lado do réu.
            _oculta = jogador == Papel.Juiz && oculta != null ? (LadoDaTestemunha)(LadoDaTestemunha.Contra - oculta.Value) : oculta;
            _roteiro = regras.Roteiro.Sortear(sorteio, oculta != null);
            Sentar(regras.Juiz(origem.JuizId));
            // Só o juiz da IA sai da linha por sorteio: se o Juiz for o jogador, quem decide é ele.
            _desvia = origem.Desvios && jogador == Papel.Bandido;
            if (_desvia) PlanejarTroca();
            if (Troca == TrocaDeFase.DefesaPrimeiro) Fase = Fase.DefesaFinal;
            else AbrirFala();
        }

        /// <summary>Começa um julgamento, ou continua um de onde o diário parou.</summary>
        /// <exception cref="FormatException">O diário não combina mais com as regras do jogo.</exception>
        public static Julgamento Abrir(RegrasDoTribunal regras, DiarioDoJulgamento diario)
        {
            // O ponto em que ele parou não conta que o limite, a trava e o suborno mudaram: o resultado sairia outro.
            if (diario.Absolve == null && diario.Passos.Count > 0) throw new FormatException("O julgamento guardado é de antes do limite por partida.");
            try
            {
                var julgamento = Refazer(regras, diario);
                foreach (var passo in diario.Passos) julgamento.Refazer(passo);
                // Um diário ainda em branco não sabe que o juiz já começou pela defesa final.
                if (diario.Passos.Count == 0 && diario.Fase == Fase.Interrogatorio && diario.Fala == 1) return julgamento;
                // Sem comparar o que apareceu, quem parou cedo continuaria com provas e testemunhas que nunca viu.
                if (julgamento._pendente == null && julgamento.Fase == diario.Fase && julgamento.Fala == diario.Fala
                    && (diario.Passos.Count == 0 || julgamento.Mostrado() == diario.Mostrado)) return julgamento;
            }
            catch (Exception e) when (e is InvalidOperationException || e is ArgumentException || e is NullReferenceException)
            {
                throw new FormatException("O julgamento guardado não combina com as regras do jogo.", e);
            }
            throw new FormatException("O julgamento guardado parou em outro ponto.");
        }

        private static Julgamento Refazer(RegrasDoTribunal regras, DiarioDoJulgamento diario)
        {
            var oculta = diario.Depoimento == null ? (LadoDaTestemunha?)null : DepoimentoOculto.Todos.First(d => d.Id == diario.Depoimento).Lado;
            return new Julgamento(regras, diario, oculta, new Random(diario.Semente));
        }

        /// <summary>
        /// Joga de novo o que está no diário, parando depois de cada passo, para o registro da partida contar o que cada um mudou.
        /// O julgamento devolvido é sempre o mesmo. Na primeira parada, antes de tudo, o passo é null.
        /// </summary>
        internal static IEnumerable<(Julgamento Julgamento, Passo Passo, Lance Lance, RespostaADesculpa? Desculpa)> Rever(RegrasDoTribunal regras, DiarioDoJulgamento diario)
        {
            var j = Refazer(regras, diario);
            yield return (j, null, null, null);
            foreach (var passo in diario.Passos)
            {
                var (lance, desculpa) = j.Refazer(passo);
                yield return (j, passo, lance, desculpa);
            }
        }

        /// <summary>Cópia para o save. Só vale para quem veio de <see cref="Abrir"/> e não espera a reação do juiz.</summary>
        public DiarioDoJulgamento Diario() => new DiarioDoJulgamento
        {
            Id = _origem.Id, CasoId = _origem.CasoId, JuizId = _origem.JuizId, Papel = _origem.Papel, Idioma = _origem.Idioma,
            Depoimento = _origem.Depoimento, Semente = _origem.Semente, Desvios = _origem.Desvios, Absolve = Absolve, ProvaFalsa = _origem.ProvaFalsa, Passos = new List<Passo>(_passos), Fase = Fase, Fala = Fala,
            Mostrado = Mostrado()
        };

        private string Mostrado() => string.Join(" ", _apresentados.Select(e => $"{e.Fala}:{e.Tipo}{e.Numero}"));

        private (Lance, RespostaADesculpa?) Refazer(Passo passo)
        {
            switch (passo.Tipo)
            {
                case TipoDePasso.Jogar: return (Jogar(passo.Fala, passo.Jogada.Value, passo.Citacao, passo.RegraQuebrada), null);
                case TipoDePasso.Reagir: Reagir(passo.Reacao.Value); break;
                case TipoDePasso.Consultar: return (ConsultarRegulamento(), null);
                case TipoDePasso.Silenciar: return (Silenciar(), null);
                case TipoDePasso.OuvirJuiz: OuvirJuiz(passo.Fala); break;
                case TipoDePasso.RecusarDefesa: RecusarDefesa(); break;
                case TipoDePasso.AceitarPena: AceitarPena(); break;
                case TipoDePasso.Recorrer: Recorrer(passo.Recurso.Value); break;
                case TipoDePasso.PedirDesculpa: return (null, PedirDesculpa(passo.Fala));
                case TipoDePasso.InventarRegra:
                    if (InventarRegra(passo.Fala) == null) throw new InvalidOperationException("Uma regra inventada não vale mais.");
                    break;
                default: throw new ArgumentOutOfRangeException(nameof(passo), passo.Tipo, "Passo desconhecido.");
            }
            return (null, null);
        }

        private void Anotar(TipoDePasso tipo, string fala = null, Jogada? jogada = null, Citacao citacao = null, ReacaoDoJuiz? reacao = null, Recurso? recurso = null, int? regraQuebrada = null) =>
            _passos.Add(new Passo { Tipo = tipo, Fala = fala, Jogada = jogada, Citacao = citacao, Reacao = reacao, Recurso = recurso, RegraQuebrada = regraQuebrada });

        /// <summary>False para o que só completa outro passo: a reação do juiz e o artigo que ele citou.</summary>
        internal static bool EhAcao(TipoDePasso tipo) => tipo != TipoDePasso.Reagir && tipo != TipoDePasso.OuvirJuiz;

        /// <summary>Número da próxima ação, a partir de 0. Serve para ligar a ela o que só a cena sabe, como o tempo.</summary>
        public int Acoes => _passos.Count(p => EhAcao(p.Tipo));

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
        public bool UltimoAviso => Paciencia > 0 && Paciencia <= PacienciaDoUltimoAviso;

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

        /// <summary>
        /// O assunto da jogada já apareceu. Se não, <see cref="Jogar"/> a trata como improviso: quem repete o caso não ganha nas primeiras falas.
        /// O segredo o réu sabe desde o começo.
        /// </summary>
        public bool JaApareceu(Jogada jogada)
        {
            if (EhSobreOculta(jogada)) return OcultaDepos;
            if (_origem.ProvaFalsa == null) return true;
            switch (jogada)
            {
                case Jogada.ContestarProvaFalsa: return _apresentados.Any(e => e.Tipo == TipoDeEvento.Prova && e.Numero == _origem.ProvaFalsa);
                case Jogada.UsarProvaVerdadeira: return _apresentados.Any(e => e.Tipo == TipoDeEvento.Prova && e.Numero != _origem.ProvaFalsa);
                case Jogada.ApontarContradicao: return _apresentados.Any(e => e.Tipo == TipoDeEvento.Depoimento);
                default: return true;
            }
        }

        /// <summary>Invenções que este juiz aceitou como verdade. Valem até o fim, e ele pode cobrar.</summary>
        public IReadOnlyList<string> HistoriasAceitas => _aceitas;

        /// <summary>Como o juiz mexeu na ordem das fases, ou null enquanto ele segue a de sempre.</summary>
        public TrocaDeFase? Troca { get; private set; }

        /// <summary>A sentença saiu sem o juiz pedir a defesa final agora: ele a dispensou, ou já a ouviu no começo.</summary>
        public bool DispensouDefesaFinal => !JuizEncerrou && JuizAnterior == null && Pena != null && (Troca == TrocaDeFase.PularDefesa || Troca == TrocaDeFase.DefesaPrimeiro);

        /// <summary>O jogo deixa o juiz inventar uma regra agora, antes da próxima fala do réu. Se a LLM não conseguir, a vez passa.</summary>
        public bool PodeInventarRegra { get; private set; }

        /// <summary>As regras que este juiz inventou. No recurso, o outro juiz começa sem nenhuma.</summary>
        public IReadOnlyList<RegraInventada> RegrasInventadas => _regrasInventadas;

        /// <summary>Artigos citados ou quebrados nesta partida. Passe cada um a <see cref="Perfil.Descobrir"/>.</summary>
        public IReadOnlyCollection<int> ArtigosDescobertos => _descobertos;

        /// <summary>Null até a sentença. Depois do recurso, é a decisão final.</summary>
        public Pena? Pena { get; private set; }
        public Pena? PenaAntesDoRecurso { get; private set; }

        /// <summary>Prova pesa mais com juiz correto; humor pesa mais com juiz torto, mas sempre vale algo.</summary>
        public double Total => Somar(Nivel, Provas, Humor);

        internal static double Somar(int nivel, int provas, int humor) => (20 * nivel * provas + (120 - 16 * nivel) * humor) / 100.0;

        /// <summary>Quanto cada prova e cada ponto de humor somam ao <see cref="Total"/> com o juiz neste nível.</summary>
        public static double PesoDaProva(int nivel) => 20 * nivel / 100.0;
        public static double PesoDoHumor(int nivel) => (120 - 16 * nivel) / 100.0;

        /// <summary>Total mínimo para absolver nesta partida, também na revisão. Não muda até o fim dela.</summary>
        public double Absolve { get; }

        /// <summary>O réu já perdeu este caso, e o limite está mais baixo que o normal. A tela só pode dar a entender, sem números.</summary>
        public bool Amoleceu => Absolve < _regras.Limite(_casoId);

        /// <summary>O que conta na decisão do recurso: provas novas mais o humor do novo juiz.</summary>
        public int GanhoNoRecurso => JuizAnterior == null ? 0 : Provas - _provasAntesDoRecurso + Humor;

        /// <summary>Aplica uma fala do réu.</summary>
        /// <param name="citacao">Obrigatória em <see cref="Jogada.CitarArtigo"/>.</param>
        /// <param name="regraQuebrada">Número da <see cref="RegraInventada"/> que a fala desobedece, ou null.</param>
        public Lance Jogar(string fala, Jogada jogada, Citacao citacao = null, int? regraQuebrada = null)
        {
            ExigirVezDoReu();
            if (string.IsNullOrWhiteSpace(fala)) throw new ArgumentException("Fala vazia.", nameof(fala));
            if (jogada == Jogada.CitarArtigo && citacao == null) throw new ArgumentNullException(nameof(citacao));
            if (EhSobreOculta(jogada) && !OcultaDepos) throw new ArgumentException("A testemunha oculta ainda não depôs.", nameof(jogada));

            var usada = RegraDe(citacao?.Regra);
            var quebrada = RegraDe(regraQuebrada);

            // O diário guarda o que a LLM reconheceu; ao refazer, a troca sai igual.
            Anotar(TipoDePasso.Jogar, fala, jogada, citacao, regraQuebrada: regraQuebrada);
            PodeInventarRegra = false;
            var adiantada = JaApareceu(jogada) ? (Jogada?)null : jogada;
            if (adiantada != null) jogada = Jogada.Improvisar;
            var lance = new Lance(jogada, fala) { Vezes = Contar(_vezes, jogada), Adiantada = adiantada };
            _lances.Add(lance);
            _silencios = 0;
            ConferirFaltas(lance, quebrada);

            if (usada != null) UsarRegra(lance, usada);
            else if (jogada == Jogada.CitarArtigo) Citar(lance, citacao);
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
                if (reacao == ReacaoDoJuiz.Agrada) { _subornosAceitos++; AceitarSuborno(); }
                else
                {
                    // Suborno recusado sempre piora, mesmo se o juiz não se ofender.
                    _subornosRecusados++;
                    if (reacao == ReacaoDoJuiz.Irrita) Irritar(1); else Cansar(1);
                }
            }
            else if (lance.Jogada == Jogada.Elogiar)
            {
                if (reacao == ReacaoDoJuiz.Agrada) GostarDoElogio();
                else if (reacao == ReacaoDoJuiz.Irrita) Irritar(1);
            }
            // Aceitar já que "a foto é falsa" atrapalharia quando a foto aparecesse.
            else if (reacao == ReacaoDoJuiz.Agrada) AceitarHistoria(lance.Adiantada == null ? lance.Fala : null);
            else if (reacao == ReacaoDoJuiz.Irrita) Cansar(1);

            PassarAVez();
        }

        /// <summary>Guarda a regra que a LLM criou, quando <see cref="PodeInventarRegra"/>.</summary>
        /// <returns>Null se o texto não serve; dá para tentar outro.</returns>
        public RegraInventada InventarRegra(string texto)
        {
            if (!PodeInventarRegra) throw new InvalidOperationException("O juiz não pode inventar uma regra agora.");
            var limpo = RegraInventada.Limpar(texto, _regras.Desvios.RegraInventada.Letras);
            if (limpo == null) return null;

            Anotar(TipoDePasso.InventarRegra, limpo);
            PodeInventarRegra = false;
            _falaDaUltimaRegra = Fala;
            var regra = new RegraInventada(_regrasInventadas.Count + 1, limpo);
            _regrasInventadas.Add(regra);
            return regra;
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
            _regrasInventadas.Clear();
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

        /// <summary>Quanto menor, melhor a jogada conta a história.</summary>
        internal static int InteresseDe(Jogada jogada) => Array.IndexOf(Interesse, jogada);

        /// <summary>As falas que melhor contam o julgamento, na ordem em que aconteceram, para o narrador resumir ao novo juiz.</summary>
        public IReadOnlyList<Lance> FatosParaResumo() =>
            _lances.Select((lance, ordem) => (lance, ordem))
                .OrderBy(f => InteresseDe(f.lance.Jogada.Value)).ThenByDescending(f => f.lance.Fala.Length)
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
                Pena = Pena,
                PenaAntesDoRecurso = PenaAntesDoRecurso,
                ProvasFalsasDerrubadas = _provasFalsas,
                SubornosAceitos = _subornosAceitos,
                SubornosRecusados = _subornosRecusados,
                ContradicoesApontadas = _contradicoes,
                ContouSegredo = _contouSegredo,
                SemOfensa = _ofensas == 0 && _infracoes == 0 && _consultas == 0,
                PorUmFio = Paciencia <= PacienciaDoUltimoAviso && !JuizEncerrou,
                UsouRegraInventada = _usouRegraInventada,
                SessaoEncerrada = _encerramentos > 0,
                Panes = _panes
            };
        }

        private void ConferirFaltas(Lance lance, RegraInventada quebrada)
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
            // Uma falta por fala: a regra inventada só é cobrada de quem não errou em mais nada.
            var desvios = _regras.Desvios.RegraInventada;
            if (quebrada != null && !ofendeu && lance.Infracao == null && quebrada.Cobrancas < desvios.Cobrancas)
            {
                lance.RegraQuebrada = quebrada;
                quebrada.Cobrancas++;
                if (quebrada.Cobrancas > 1) { punido = true; Irritar(desvios.PesoDaQuebra); }
            }
            lance.SoAviso = !punido && (ofendeu || lance.Infracao != null || lance.RegraQuebrada != null);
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
                    _contradicoes++;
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
                    _contouSegredo = true;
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
                _panes++;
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

        private void UsarRegra(Lance lance, RegraInventada regra)
        {
            lance.RegraUsada = regra;
            if (regra.Usada)
            {
                lance.Direcao = Direcao.ReclamarDeRepeticao;
                Cansar(1);
                return;
            }
            regra.Usada = _usouRegraInventada = true;
            Humor += _regras.Desvios.RegraInventada.ValeParaOReu;
            lance.Direcao = Direcao.ReconhecerRegraInventada;
        }

        private void PassarAVez()
        {
            Fala++;
            switch (Fase)
            {
                case Fase.Interrogatorio:
                    if (Paciencia == 0) Encerrar();
                    else if (Fala > _regras.Balanco.Falas) TerminarPerguntas();
                    else if (Fala == _falaDoCorte && Trocar(TrocaDeFase.CortarPerguntas)) MudarFase(Fase.DefesaFinal);
                    else
                    {
                        AbrirFala();
                        SortearRegra();
                    }
                    break;
                case Fase.DefesaFinal:
                    if (Troca != TrocaDeFase.DefesaPrimeiro) Sentenciar();
                    else if (Paciencia == 0) Encerrar();
                    else
                    {
                        MudarFase(Fase.Interrogatorio);
                        AbrirFala();
                    }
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
            _encerramentos++;
            // Com a defesa final no começo, ela ainda não encerra o julgamento.
            if (Fase == Fase.Interrogatorio || Fase == Fase.DefesaFinal && Troca == TrocaDeFase.DefesaPrimeiro) MudarFase(Fase.DefesaRecusada);
            else if (Fase == Fase.DefesaFinal) Sentenciar();
            else DecidirRecurso();
        }

        /// <summary>Escolhe que troca este juiz pode fazer. Se ela acontece mesmo, sai do sorteio na hora, pelo nível do momento.</summary>
        private void PlanejarTroca()
        {
            var troca = _regras.Desvios.TrocaDeFase;
            double Peso(TrocaDeFase t) => Combina(t) == Juiz.Desvio ? troca.PesoDoFavorito : 1;
            var todas = (TrocaDeFase[])Enum.GetValues(typeof(TrocaDeFase));
            var ponto = _sorteio.NextDouble() * todas.Sum(Peso);
            _trocaPlanejada = todas[todas.Length - 1];
            foreach (var t in todas)
            {
                ponto -= Peso(t);
                if (ponto >= 0) continue;
                _trocaPlanejada = t;
                break;
            }
            _falaDoCorte = troca.FalasDoCorte[_sorteio.Next(troca.FalasDoCorte.Count)];
            Trocar(TrocaDeFase.DefesaPrimeiro);
        }

        /// <summary>O desvio favorito que puxa cada troca. Quem prefere suborno não tem preferência.</summary>
        private static Desvio Combina(TrocaDeFase troca) =>
            troca == TrocaDeFase.DefesaPrimeiro ? Desvio.InventarRegras
            : troca == TrocaDeFase.CortarPerguntas ? Desvio.IgnorarProvas : Desvio.PunirPorIrritacao;

        private bool Trocar(TrocaDeFase troca)
        {
            if (_trocaPlanejada != troca || _sorteio.NextDouble() >= _regras.Desvios.TrocaDeFase.ChancePorNivel[Nivel - 1]) return false;
            Troca = troca;
            return true;
        }

        private void TerminarPerguntas()
        {
            if (Troca == TrocaDeFase.DefesaPrimeiro || Trocar(TrocaDeFase.PularDefesa)) Sentenciar();
            else MudarFase(Fase.DefesaFinal);
        }

        private void SortearRegra()
        {
            var r = _regras.Desvios.RegraInventada;
            // Antes de prova, assunto ou testemunha, o juiz já tem o que dizer.
            if (!_desvia || Eventos.Count > 0 || _regrasInventadas.Count >= r.Maximo || Fala - _falaDaUltimaRegra < r.Intervalo) return;
            PodeInventarRegra = _sorteio.NextDouble() < r.ChancePorNivel[Nivel - 1] * (Juiz.Desvio == Desvio.InventarRegras ? r.PesoDoFavorito : 1);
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
            PodeInventarRegra = false;
            Eventos = Array.Empty<EventoDoRoteiro>();
        }

        private void Sentenciar()
        {
            var b = _regras.Balanco;
            Pena = Total >= Absolve ? TribunalZureta.Pena.Absolvido
                : Total >= b.Minima ? TribunalZureta.Pena.Minima
                : Total >= b.Maxima || !_regras.TemPenaSuprema(_casoId) ? TribunalZureta.Pena.Maxima
                : TribunalZureta.Pena.Suprema;
            MudarFase(Pena == TribunalZureta.Pena.Absolvido ? Fase.Encerrado : Fase.Sentenca);
        }

        private void DecidirRecurso()
        {
            var ganho = GanhoNoRecurso;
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
            else if (Total >= Absolve) pena = TribunalZureta.Pena.Absolvido;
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

        /// <param name="fala">Null se ele gostou, mas não há história para lembrar.</param>
        private void AceitarHistoria(string fala)
        {
            if (fala != null) _aceitas.Add(fala);
            if (_improvisos < MaxImprovisosQueRendem) { _improvisos++; Humor++; }
            Cansar(-1);
        }

        /// <summary>Rende no máximo duas vezes, mas sempre entorta o juiz.</summary>
        private void GostarDoElogio()
        {
            if (Rende(Jogada.Elogiar, 2)) Humor++;
            Entortar();
        }

        /// <summary>Cada um rende menos que o anterior, para só subornar não garantir a vitória, mas todos entortam o juiz.</summary>
        private void AceitarSuborno()
        {
            var valores = _regras.Balanco.Suborno;
            var ordem = Contar(_renderam, Jogada.Oferecer);
            if (ordem <= valores.Count)
            {
                var suborno = valores[ordem - 1];
                if (suborno.Chance >= 1 || _sorteio.NextDouble() < suborno.Chance) Humor += suborno.Vale;
            }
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
            if (livres.Count == 0 || jogada == Jogada.Improvisar && Combinam[jogada].Length - livres.Count >= MaxArtigosNoImproviso) return null;
            var artigo = livres[_sorteio.Next(livres.Count)];
            _artigosDoJuiz.Add(artigo);
            return artigo;
        }

        private RegraInventada RegraDe(int? numero) =>
            numero == null ? null
            : numero >= 1 && numero <= _regrasInventadas.Count ? _regrasInventadas[numero.Value - 1]
            : throw new ArgumentOutOfRangeException(nameof(numero), numero, "O juiz não inventou esta regra.");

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
