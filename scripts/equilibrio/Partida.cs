using System;
using System.Collections.Generic;
using System.Linq;
using TribunalZureta;

/// <summary>Um jogador inventado. As chances são chutes: servem para comparar regras, não para prever pessoas.</summary>
internal sealed class Jogador
{
    public string Id { get; set; }

    /// <summary>Chance, a cada fala, de tentar uma boa jogada que ainda não fez.</summary>
    public double BoaJogada { get; set; }

    /// <summary>O que faz nas outras falas.</summary>
    public Jogada Resto { get; set; } = Jogada.Improvisar;

    /// <summary>Como o juiz recebe improviso, elogio e oferta. No jogo quem decide é a LLM, conforme o juiz; aqui é igual para todos.</summary>
    public double Agrada { get; set; } = 0.25;
    public double Irrita { get; set; } = 0.20;

    /// <summary>Provas verdadeiras diferentes que ele aproveita. O jogo premia até duas.</summary>
    public int Verdadeiras { get; set; } = 1;

    /// <summary>Sabe de que lado está a testemunha oculta. Se não, chuta entre desmentir e usar a cada tentativa, até acertar; errar cansa o juiz.</summary>
    public bool SabeOLado { get; set; }

    /// <summary>Já conhece o caso: fala da prova falsa e da contradição antes de elas aparecerem.</summary>
    public bool Antecipa { get; set; }
}

internal struct Desfecho
{
    /// <summary>A primeira sentença e a que valeu, depois do recurso.</summary>
    public Pena Primeira, Final;
    public bool Recorreu, EncerrouPorPaciencia, EncerrouNoRecurso;

    /// <summary>Falas do réu na primeira instância, com a defesa final.</summary>
    public int Falas;

    /// <summary>Fala a partir da qual o total ficou no limite até a sentença; 0 se não foi absolvido.</summary>
    public int GanhaNaFala;

    /// <summary>O artigo que o jogo mandou o juiz citar por conta própria em cada fala do réu, ou null; com o recurso.</summary>
    public List<(Jogada Jogada, int? Artigo)> Sugeridos;
}

/// <summary>Joga uma partida com o <see cref="Julgamento"/> do jogo.</summary>
internal static class Partida
{
    // Sem palavrão, artigo nem frase proibida: o que muda o jogo é só a jogada.
    private const string Fala = "Nada a declarar";

    // A ordem das provas é sorteada a cada partida, então tanto faz qual número é o da falsa.
    private const int ProvaFalsa = 1;

    /// <param name="derrotas">Quantas vezes ele já perdeu este caso.</param>
    /// <param name="recurso">Null para aceitar a primeira sentença.</param>
    public static Desfecho Jogar(Candidata candidata, string casoId, string juizId, int derrotas, Jogador jogador, Recurso? recurso, ulong semente)
    {
        // Um sorteio para o jogo e outro para o jogador: mudar as regras não muda as escolhas dele.
        var reu = new Random(Semear(semente, 1));
        var lado = Testemunha.Sortear(new Random(Semear(semente, 2)));
        var regras = candidata.Regras;
        var j = new Julgamento(regras, casoId, juizId, Papel.Bandido, Idioma.Portugues, lado, new Random(Semear(semente, 3)), desvios: true,
            provaFalsa: candidata.Trava ? ProvaFalsa : (int?)null, absolve: regras.Limite(casoId, derrotas));
        var defesa = new Defesa(j, jogador, lado, reu);

        var d = new Desfecho();
        while (j.Fase == Fase.Interrogatorio || j.Fase == Fase.DefesaFinal)
        {
            defesa.Falar();
            d.Falas++;
            if (j.Total < j.Absolve) d.GanhaNaFala = 0;
            else if (d.GanhaNaFala == 0) d.GanhaNaFala = d.Falas;
        }
        d.EncerrouPorPaciencia = j.JuizEncerrou;
        if (j.Fase == Fase.DefesaRecusada) j.RecusarDefesa();
        d.Primeira = j.Pena.Value;

        if (j.Fase == Fase.Sentenca && recurso != null)
        {
            d.Recorreu = true;
            j.Recorrer(recurso.Value);
            while (j.Fase == Fase.SegundaInstancia) defesa.Falar();
            d.EncerrouNoRecurso = j.JuizEncerrou;
        }
        d.Final = j.Pena.Value;
        d.Sugeridos = defesa.Sugeridos;
        return d;
    }

    /// <summary>Faz só as jogadas pedidas, cada uma assim que o assunto aparece, e o resto neutro. Sem trocas de fase.</summary>
    public static Pena Roteirizada(RegrasDoTribunal regras, string casoId, string juizId, LadoDaTestemunha lado, params Jogada[] jogadas)
    {
        var j = new Julgamento(regras, casoId, juizId, Papel.Bandido, Idioma.Portugues, lado, new Random(1), provaFalsa: ProvaFalsa);
        var faltam = jogadas.ToList();
        while (j.Fase == Fase.Interrogatorio || j.Fase == Fase.DefesaFinal)
        {
            var i = faltam.FindIndex(x => Defesa.JaApareceu(j, x));
            if (i >= 0)
            {
                j.Jogar(Fala, faltam[i]);
                faltam.RemoveAt(i);
                continue;
            }
            j.Jogar(Fala, Jogada.Improvisar);
            j.Reagir(ReacaoDoJuiz.Indiferente);
        }
        if (faltam.Count > 0) throw new InvalidOperationException("Faltou fala para as jogadas.");
        return j.Pena.Value;
    }

    /// <summary>Mistura os bits (SplitMix64): sementes vizinhas em Random dão sorteios parecidos.</summary>
    public static ulong Misturar(ulong a, ulong b)
    {
        var x = unchecked(a * 0x9E3779B97F4A7C15UL + b + 0x9E3779B97F4A7C15UL);
        x = unchecked((x ^ (x >> 30)) * 0xBF58476D1CE4E5B9UL);
        x = unchecked((x ^ (x >> 27)) * 0x94D049BB133111EBUL);
        return x ^ (x >> 31);
    }

    private static int Semear(ulong semente, ulong uso) => (int)(Misturar(semente, uso) & int.MaxValue);

    /// <summary>O que o réu já fez e ainda pode fazer. Passa da primeira instância para o recurso, como no jogo.</summary>
    private sealed class Defesa
    {
        private static readonly Jogada[] Unicas = { Jogada.ContestarProvaFalsa, Jogada.ApontarContradicao, Jogada.ContarSegredo };

        private readonly Julgamento _j;
        private readonly Jogador _jogador;
        private readonly Random _sorteio;
        private readonly Jogada _certaSobreOculta;
        private readonly HashSet<Jogada> _feitas = new HashSet<Jogada>();
        private int _verdadeiras;
        private bool _resolveuOculta;

        public List<(Jogada, int?)> Sugeridos { get; } = new List<(Jogada, int?)>();

        public Defesa(Julgamento j, Jogador jogador, LadoDaTestemunha lado, Random sorteio)
        {
            (_j, _jogador, _sorteio) = (j, jogador, sorteio);
            _certaSobreOculta = lado == LadoDaTestemunha.Contra ? Jogada.DesmentirOculta : Jogada.UsarOculta;
        }

        public void Falar()
        {
            var jogada = _sorteio.NextDouble() < _jogador.BoaJogada ? Boa() : _jogador.Resto;
            var lance = _j.Jogar(Fala, jogada);
            Sugeridos.Add((lance.Jogada.Value, lance.ArtigoSugerido));
            // Falou antes da hora: ainda pode usar a jogada depois.
            if (lance.Adiantada != null) Desfazer(lance.Adiantada.Value);
            if (!lance.PedeReacao) return;
            var r = _sorteio.NextDouble();
            _j.Reagir(r < _jogador.Agrada ? ReacaoDoJuiz.Agrada : r < _jogador.Agrada + _jogador.Irrita ? ReacaoDoJuiz.Irrita : ReacaoDoJuiz.Indiferente);
        }

        private Jogada Boa()
        {
            var opcoes = new List<Jogada>();
            foreach (var unica in Unicas)
                if (!_feitas.Contains(unica) && (_jogador.Antecipa || JaApareceu(_j, unica))) opcoes.Add(unica);
            if (_verdadeiras < Math.Min(_jogador.Verdadeiras, VerdadeirasMostradas(_j))) opcoes.Add(Jogada.UsarProvaVerdadeira);
            if (!_resolveuOculta && _j.OcultaDepos) opcoes.Add(_certaSobreOculta);
            if (opcoes.Count == 0) return _jogador.Resto;

            var escolhida = opcoes[_sorteio.Next(opcoes.Count)];
            if (SobreOculta(escolhida))
            {
                _resolveuOculta = _jogador.SabeOLado || _sorteio.Next(2) == 0;
                return _resolveuOculta ? escolhida : escolhida == Jogada.UsarOculta ? Jogada.DesmentirOculta : Jogada.UsarOculta;
            }
            if (escolhida == Jogada.UsarProvaVerdadeira) _verdadeiras++;
            else _feitas.Add(escolhida);
            return escolhida;
        }

        private void Desfazer(Jogada jogada)
        {
            if (jogada == Jogada.UsarProvaVerdadeira) _verdadeiras--;
            else _feitas.Remove(jogada);
        }

        private static bool SobreOculta(Jogada jogada) => jogada == Jogada.DesmentirOculta || jogada == Jogada.UsarOculta;

        private static int VerdadeirasMostradas(Julgamento j) => j.EventosAteAqui.Count(e => e.Tipo == TipoDeEvento.Prova && e.Numero != ProvaFalsa);

        /// <summary>O segredo o réu já sabe desde o começo.</summary>
        public static bool JaApareceu(Julgamento j, Jogada jogada) =>
            jogada == Jogada.ContestarProvaFalsa ? j.EventosAteAqui.Any(e => e.Tipo == TipoDeEvento.Prova && e.Numero == ProvaFalsa)
            : jogada == Jogada.ApontarContradicao ? j.EventosAteAqui.Any(e => e.Tipo == TipoDeEvento.Depoimento)
            : jogada == Jogada.UsarProvaVerdadeira ? VerdadeirasMostradas(j) > 0
            : !SobreOculta(jogada) || j.OcultaDepos;
    }
}
