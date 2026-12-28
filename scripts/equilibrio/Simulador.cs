using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using TribunalZureta;

/// <summary>O que saiu de muitas partidas iguais. Tudo em porcentagem ou média.</summary>
internal sealed class Resumo
{
    public Resumo(IReadOnlyCollection<Desfecho> partidas)
    {
        double Parte(Func<Desfecho, bool> quais) => 100.0 * partidas.Count(quais) / partidas.Count;
        Absolvido = Parte(d => d.Primeira == Pena.Absolvido);
        Minima = Parte(d => d.Primeira == Pena.Minima);
        Maxima = Parte(d => d.Primeira == Pena.Maxima);
        Suprema = Parte(d => d.Primeira == Pena.Suprema);
        ComRecurso = Parte(d => d.Final == Pena.Absolvido);
        Encerradas = Parte(d => d.EncerrouPorPaciencia);
        Falas = partidas.Average(d => d.Falas);
        var ganhas = partidas.Where(d => d.Primeira == Pena.Absolvido).ToList();
        GanhaNaFala = ganhas.Count == 0 ? (double?)null : ganhas.Average(d => d.GanhaNaFala);

        var recursos = partidas.Where(d => d.Recorreu).ToList();
        double NoRecurso(Func<Desfecho, bool> quais) => recursos.Count == 0 ? 0 : 100.0 * recursos.Count(quais) / recursos.Count;
        RecursoAbsolve = NoRecurso(d => d.Final == Pena.Absolvido);
        RecursoMelhora = NoRecurso(d => d.Final != Pena.Absolvido && d.Final < d.Primeira);
        RecursoPiora = NoRecurso(d => d.Final > d.Primeira);
        RecursoEncerrado = NoRecurso(d => d.EncerrouNoRecurso);
    }

    public double Absolvido { get; }
    public double Minima { get; }
    public double Maxima { get; }
    public double Suprema { get; }
    public double ComRecurso { get; }
    public double Encerradas { get; }
    public double Falas { get; }
    public double? GanhaNaFala { get; }

    // Entre os que recorreram.
    public double RecursoAbsolve { get; }
    public double RecursoMelhora { get; }
    public double RecursoPiora { get; }
    public double RecursoEncerrado { get; }
}

/// <summary>Repete partidas. A mesma semente dá sempre o mesmo resultado, com qualquer número de núcleos.</summary>
internal sealed class Simulador
{
    // Quem nunca vence não pode prender o programa.
    private const int MaxTentativas = 500;

    private readonly ulong _semente;
    private readonly int _partidas;

    public Simulador(int semente, int partidas, IReadOnlyList<Caso> casos) => (_semente, _partidas, Casos) = (unchecked((ulong)semente), partidas, casos);

    /// <summary>Cada caso com o juiz responsável, na ordem da carreira.</summary>
    public IReadOnlyList<Caso> Casos { get; }

    /// <summary>Todas as partidas, caso a caso, sempre na primeira tentativa.</summary>
    public Desfecho[][] Jogar(Candidata candidata, Jogador jogador, Recurso? recurso) => PorCaso((caso, i, semente) =>
        Partida.Jogar(candidata, caso.Id, caso.Juiz, 0, jogador, recurso, semente));

    /// <summary>Todas as partidas de quem já perdeu tanto que a ajuda não cresce mais.</summary>
    public Desfecho[][] JogarComAjudaMaxima(Candidata candidata, Jogador jogador) => PorCaso((caso, i, semente) =>
        Partida.Jogar(candidata, caso.Id, caso.Juiz, MaxTentativas, jogador, Recurso.Revisao, semente));

    /// <summary>Quantas partidas o jogador leva para vencer cada caso, em média. Sempre pede revisão; a derrota só conta depois dela. Infinito se alguma carreira desistiu.</summary>
    public double[] PartidasAteVencer(Candidata candidata, Jogador jogador) => PorCaso((caso, i, semente) =>
    {
        for (var derrotas = 0; derrotas < MaxTentativas; derrotas++)
            if (Partida.Jogar(candidata, caso.Id, caso.Juiz, derrotas, jogador, Recurso.Revisao, Partida.Misturar(semente, (ulong)derrotas)).Final == Pena.Absolvido)
                return derrotas + 1;
        return double.PositiveInfinity;
    }).Select(caso => caso.Average()).ToArray();

    private T[][] PorCaso<T>(Func<Caso, int, ulong, T> jogar)
    {
        var saida = Casos.Select(_ => new T[_partidas]).ToArray();
        // Um terço dos núcleos fica livre para a Unity e a LLM, que costumam rodar junto.
        var opcoes = new ParallelOptions { MaxDegreeOfParallelism = Math.Max(1, Environment.ProcessorCount * 2 / 3) };
        Parallel.For(0, Casos.Count * _partidas, opcoes, n =>
        {
            var (c, i) = (n / _partidas, n % _partidas);
            saida[c][i] = jogar(Casos[c], i, Partida.Misturar(Partida.Misturar(_semente, (ulong)c), (ulong)i));
        });
        return saida;
    }
}
