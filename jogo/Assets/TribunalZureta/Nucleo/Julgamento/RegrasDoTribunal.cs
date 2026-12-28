using System;
using System.Collections.Generic;
using System.Linq;

namespace TribunalZureta
{
    /// <summary>Números de equilíbrio. Ficam no JSON para ajustar depois de jogar, sem mexer no código.</summary>
    public sealed class Balanco
    {
        public int Falas { get; set; }
        public int FalasDaRevisao { get; set; }
        public int FalasDaReducao { get; set; }

        /// <summary>Total mínimo para cada resultado. Abaixo de <see cref="Maxima"/> é Pena Suprema, se o crime tiver.</summary>
        public double Absolve { get; set; }
        public double Minima { get; set; }
        public double Maxima { get; set; }

        /// <summary>Id do caso → limite dele, no lugar de <see cref="Absolve"/>. Opcional.</summary>
        public Dictionary<string, double> AbsolvePorCaso { get; set; }

        /// <summary>Null para o tribunal nunca amolecer.</summary>
        public AjudaPorDerrota AjudaPorDerrota { get; set; }

        /// <summary>O que cada suborno aceito pelo mesmo juiz rende, na ordem. Os que passam da lista não rendem nada.</summary>
        public List<ValorDoSuborno> Suborno { get; set; }

        internal bool Valido() =>
            Falas >= 1 && FalasDaRevisao >= 1 && FalasDaReducao >= 1 && Absolve > Minima && Minima > Maxima
            && (AbsolvePorCaso == null || AbsolvePorCaso.Values.All(limite => limite > Minima))
            // Abaixo da pena mínima, o tribunal absolveria quem hoje ele condena à máxima.
            && (AjudaPorDerrota == null || AjudaPorDerrota.Desconto > 0 && AjudaPorDerrota.Minimo > Minima)
            && Suborno != null && Suborno.All(s => s != null && s.Vale >= 0 && s.Chance >= 0 && s.Chance <= 1)
            // Um suborno nunca rende mais que o anterior.
            && Suborno.Skip(1).Zip(Suborno, (este, anterior) => este.Vale * este.Chance <= anterior.Vale * anterior.Chance).All(ok => ok);
    }

    /// <summary>O tribunal amolece com quem já perdeu o caso para o juiz responsável.</summary>
    public sealed class AjudaPorDerrota
    {
        /// <summary>Quanto o limite cai a cada derrota, e até onde.</summary>
        public double Desconto { get; set; }
        public double Minimo { get; set; }
    }

    public sealed class ValorDoSuborno
    {
        /// <summary>Pontos de humor.</summary>
        public int Vale { get; set; }

        /// <summary>De 0 a 1: chance de render. O juiz aceita do mesmo jeito.</summary>
        public double Chance { get; set; }
    }

    /// <summary>Limites de cada fala do réu. Quem mede é a tela.</summary>
    public sealed class Limites
    {
        public int Letras { get; set; }
        public int SegundosDeVoz { get; set; }

        /// <summary>A cada intervalo destes sem resposta, chame <see cref="Julgamento.Silenciar"/>. Digitar conta como resposta.</summary>
        public int SegundosDeSilencio { get; set; }
    }

    public enum TipoDeEvento { Prova, Assunto, Depoimento, TestemunhaOculta }

    /// <summary>O que acontece no interrogatório antes de o réu falar.</summary>
    public sealed class EventoDoRoteiro
    {
        internal EventoDoRoteiro(int fala, TipoDeEvento tipo, int numero = 0) => (Fala, Tipo, Numero) = (fala, tipo, numero);

        /// <summary>Fala do réu que este evento antecede, a partir de 1.</summary>
        public int Fala { get; }
        public TipoDeEvento Tipo { get; }

        /// <summary>Qual prova ou assunto do caso, a partir de 1. Zero nos outros eventos.</summary>
        public int Numero { get; }
    }

    /// <summary>Antes de quais falas cada coisa pode acontecer. A ordem é sorteada a cada partida.</summary>
    public sealed class Roteiro
    {
        /// <summary>Quantas provas e quantos assuntos cada caso tem.</summary>
        public int Provas { get; set; }
        public int Assuntos { get; set; }

        /// <summary>Uma fala para cada prova e assunto.</summary>
        public List<int> ProvasEAssuntos { get; set; }

        /// <summary>Falas possíveis; uma é sorteada.</summary>
        public List<int> Depoimento { get; set; }
        public List<int> TestemunhaOculta { get; set; }

        public IReadOnlyList<EventoDoRoteiro> Sortear(Random sorteio, bool comOculta)
        {
            var extras = Enumerable.Range(1, Provas).Select(n => (Tipo: TipoDeEvento.Prova, Numero: n))
                .Concat(Enumerable.Range(1, Assuntos).Select(n => (Tipo: TipoDeEvento.Assunto, Numero: n))).ToList();
            var eventos = new List<EventoDoRoteiro>();
            foreach (var fala in ProvasEAssuntos)
            {
                var i = sorteio.Next(extras.Count);
                eventos.Add(new EventoDoRoteiro(fala, extras[i].Tipo, extras[i].Numero));
                extras.RemoveAt(i);
            }
            eventos.Add(new EventoDoRoteiro(Depoimento[sorteio.Next(Depoimento.Count)], TipoDeEvento.Depoimento));
            if (comOculta) eventos.Add(new EventoDoRoteiro(TestemunhaOculta[sorteio.Next(TestemunhaOculta.Count)], TipoDeEvento.TestemunhaOculta));
            return eventos;
        }

        internal bool Valido(int falas)
        {
            if (Provas < 0 || Assuntos < 0 || ProvasEAssuntos?.Count != Provas + Assuntos || !(Depoimento?.Count > 0) || !(TestemunhaOculta?.Count > 0)) return false;
            // Sem repetição, dois eventos nunca caem na mesma fala.
            var todas = ProvasEAssuntos.Concat(Depoimento).Concat(TestemunhaOculta).ToList();
            return todas.Distinct().Count() == todas.Count && todas.All(f => f >= 1 && f <= falas);
        }
    }

    /// <summary>O que muda nas regras conforme o juiz. A personalidade fica nas instruções da LLM.</summary>
    public sealed class RegrasDoJuiz
    {
        public const int NivelMaximo = 5;

        /// <summary>O mesmo id de conteudo.json.</summary>
        public string Id { get; set; }

        /// <summary>De 1 (ignora quase todas as regras) a 5 (segue à risca).</summary>
        public int Nivel { get; set; }

        /// <summary>Quando zera, ele encerra a sessão.</summary>
        public int Paciencia { get; set; }

        /// <summary>De 0 a 1: chance de citar um artigo que combine com a jogada.</summary>
        public double ChanceDeCitar { get; set; }

        /// <summary>O desvio favorito da ficha.</summary>
        public Desvio Desvio { get; set; }

        /// <summary>Trava com artigo contraditório, aceita do setenta em diante e não perdoa ofensa ao regulamento.</summary>
        public bool Formalista { get; set; }

        /// <summary>Volta às regras quando acha que alguém escuta.</summary>
        public bool Paranoico { get; set; }
    }

    /// <summary>Lido de Resources/Dados/regras-do-tribunal.json. As regras estão em docs/jogo/tribunal.md.</summary>
    public sealed class RegrasDoTribunal
    {
        private sealed class Arquivo
        {
            public Balanco Balanco { get; set; }
            public Limites Limites { get; set; }
            public Roteiro Roteiro { get; set; }
            public RegrasDosDesvios Desvios { get; set; }
            public List<RegrasDoJuiz> Juizes { get; set; }
            public List<string> CasosComPenaSuprema { get; set; }
        }

        private readonly HashSet<string> _comPenaSuprema;

        private RegrasDoTribunal(Arquivo a)
        {
            Balanco = a.Balanco;
            Limites = a.Limites;
            Roteiro = a.Roteiro;
            Desvios = a.Desvios;
            Juizes = a.Juizes;
            _comPenaSuprema = new HashSet<string>(a.CasosComPenaSuprema, StringComparer.Ordinal);
        }

        public Balanco Balanco { get; }
        public Limites Limites { get; }
        public Roteiro Roteiro { get; }
        public RegrasDosDesvios Desvios { get; }
        public IReadOnlyList<RegrasDoJuiz> Juizes { get; }
        public IReadOnlyCollection<string> CasosComPenaSuprema => _comPenaSuprema;

        public bool TemPenaSuprema(string casoId) => _comPenaSuprema.Contains(casoId);

        /// <summary>Total mínimo para absolver neste caso.</summary>
        /// <param name="derrotas">Ver <see cref="Perfil.DerrotasQueAmolecem"/>.</param>
        public double Limite(string casoId, int derrotas = 0)
        {
            var normal = Balanco.AbsolvePorCaso != null && Balanco.AbsolvePorCaso.TryGetValue(casoId, out var doCaso) ? doCaso : Balanco.Absolve;
            var ajuda = Balanco.AjudaPorDerrota;
            return ajuda == null ? normal : Math.Min(normal, Math.Max(ajuda.Minimo, normal - ajuda.Desconto * derrotas));
        }

        public RegrasDoJuiz Juiz(string id) =>
            Juizes.FirstOrDefault(j => j.Id == id) ?? throw new ArgumentException($"Juiz sem regras: '{id}'.", nameof(id));

        public static RegrasDoTribunal Ler(string json)
        {
            var a = Json.Ler<Arquivo>(json);
            if (a?.Balanco == null || a.Limites == null || a.Roteiro == null || a.Desvios == null || a.Juizes == null || a.CasosComPenaSuprema == null)
                throw new FormatException("Regras do tribunal incompletas.");

            var b = a.Balanco;
            if (!b.Valido()) throw new FormatException("Balanço inválido.");
            if (a.Limites.Letras < 1 || a.Limites.SegundosDeVoz < 1 || a.Limites.SegundosDeSilencio < 1) throw new FormatException("Limites inválidos.");
            if (!a.Roteiro.Valido(b.Falas)) throw new FormatException("Roteiro inválido.");
            if (!a.Desvios.Valido(a.Roteiro, b.Falas)) throw new FormatException("Desvios inválidos.");
            foreach (var j in a.Juizes)
                if (string.IsNullOrWhiteSpace(j.Id) || j.Nivel < 1 || j.Nivel > RegrasDoJuiz.NivelMaximo || j.Paciencia < 1 || j.ChanceDeCitar < 0 || j.ChanceDeCitar > 1)
                    throw new FormatException($"Regras inválidas do juiz '{j.Id}'.");
            if (a.Juizes.Select(j => j.Id).Distinct().Count() != a.Juizes.Count) throw new FormatException("Juiz repetido nas regras.");

            return new RegrasDoTribunal(a);
        }
    }
}
