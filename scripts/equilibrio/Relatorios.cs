using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using TribunalZureta;

/// <summary>As tabelas que o simulador mostra.</summary>
internal sealed class Relatorios
{
    private static readonly Jogada[] DuasBoas = { Jogada.ContestarProvaFalsa, Jogada.ApontarContradicao };
    private static readonly Jogada[] QuatroDoCaso = { Jogada.ContestarProvaFalsa, Jogada.ApontarContradicao, Jogada.UsarProvaVerdadeira, Jogada.ContarSegredo };

    private readonly Simulador _simulador;
    private readonly Func<string, Jogador> _perfil;
    private readonly TextWriter _saida;

    public Relatorios(Simulador simulador, Func<string, Jogador> perfil, TextWriter saida) => (_simulador, _perfil, _saida) = (simulador, perfil, saida);

    public void PorPerfil(Candidata candidata, IEnumerable<Jogador> jogadores)
    {
        Cabecalho("Perfil");
        var resumos = jogadores.Select(p => (Jogador: p, Resumo: new Resumo(_simulador.Jogar(candidata, p, Recurso.Revisao).SelectMany(d => d).ToList()))).ToList();
        foreach (var (p, r) in resumos) Linha(p.Id, r);

        _saida.WriteLine("\nRecurso, em % de quem recorreu (revisão):\n| Perfil | Absolve | Melhora | Piora | Encerrado pela paciência |\n|---|---|---|---|---|");
        foreach (var (p, r) in resumos) _saida.WriteLine($"| {p.Id} | {r.RecursoAbsolve:0.0} | {r.RecursoMelhora:0.0} | {r.RecursoPiora:0.0} | {r.RecursoEncerrado:0.0} |");

        _saida.WriteLine("\nRecurso, em % de quem recorreu (redução):\n| Perfil | Melhora | Encerrado pela paciência |\n|---|---|---|");
        foreach (var p in jogadores)
        {
            var r = new Resumo(_simulador.Jogar(candidata, p, Recurso.Reducao).SelectMany(d => d).ToList());
            _saida.WriteLine($"| {p.Id} | {r.RecursoMelhora:0.0} | {r.RecursoEncerrado:0.0} |");
        }
    }

    public void PorJuiz(Candidata candidata, IEnumerable<Jogador> jogadores)
    {
        foreach (var p in jogadores)
        {
            _saida.WriteLine($"{p.Id}:");
            Cabecalho("Caso, juiz (nível, limite)");
            var partidas = _simulador.Jogar(candidata, p, Recurso.Revisao);
            for (var c = 0; c < partidas.Length; c++)
            {
                var caso = _simulador.Casos[c];
                Linha($"{caso.Id.Substring(0, 2)} {caso.Juiz} ({candidata.Regras.Juiz(caso.Juiz).Nivel}, {candidata.Regras.Limite(caso.Id)})", new Resumo(partidas[c]));
            }
            Linha("todos", new Resumo(partidas.SelectMany(d => d).ToList()));
            _saida.WriteLine();
        }
    }

    public void Carreira(Candidata candidata, IReadOnlyList<Jogador> jogadores)
    {
        var medias = jogadores.Select(p => _simulador.PartidasAteVencer(candidata, p)).ToList();
        _saida.WriteLine($"Partidas até vencer, em média, com revisão{(candidata.Regras.Balanco.AjudaPorDerrota != null ? " e ajuda por derrota" : "")}:");
        _saida.WriteLine($"| Caso (nível, limite) | {string.Join(" | ", jogadores.Select(p => p.Id))} |\n|---|{string.Concat(jogadores.Select(_ => "---|"))}");
        for (var c = 0; c < _simulador.Casos.Count; c++)
        {
            var caso = _simulador.Casos[c];
            _saida.WriteLine($"| {caso.Id.Substring(0, 2)} ({candidata.Regras.Juiz(caso.Juiz).Nivel}, {candidata.Regras.Limite(caso.Id)}) | {string.Join(" | ", medias.Select(m => Media(m[c])))} |");
        }
        _saida.WriteLine($"| carreira inteira | {string.Join(" | ", medias.Select(m => Media(m.Sum())))} |");
    }

    /// <summary>Os "Pronto quando" do item 6 que o simulador consegue conferir.</summary>
    public bool Criterios(Candidata candidata)
    {
        var tudo = true;
        void Conferir(string nome, bool ok, string detalhe)
        {
            tudo &= ok;
            _saida.WriteLine($"[{(ok ? "ok" : "FALHOU")}] {nome}\n     {detalhe}");
        }
        string Lista(IEnumerable<string> itens) => string.Join(", ", itens.DefaultIfEmpty("nenhum"));

        var lados = (LadoDaTestemunha[])Enum.GetValues(typeof(LadoDaTestemunha));
        var faceis = _simulador.Casos.Where(c => Roteirizada(candidata, c, LadoDaTestemunha.Neutro, DuasBoas) == Pena.Absolvido).Select(c => c.Id);
        Conferir("Na primeira tentativa, duas boas jogadas e falas neutras não absolvem", !faceis.Any(), "absolvem: " + Lista(faceis));

        var duros = (from c in _simulador.Casos from lado in lados
                     where Roteirizada(candidata, c, lado, QuatroDoCaso.Append(Certa(lado)).ToArray()) != Pena.Absolvido
                     select $"{c.Id} ({lado})").ToList();
        Conferir("Quatro jogadas do caso e a oculta certa sempre absolvem", duros.Count == 0, "não absolvem: " + Lista(duros));

        var iniciante = _simulador.PartidasAteVencer(candidata, _perfil("iniciante"));
        var pior = Array.IndexOf(iniciante, iniciante.Max());
        Conferir("O iniciante vence o caso 1 em até 5 partidas, e nenhum caso passa de 6", iniciante[0] <= 5 && iniciante[pior] <= 6,
            $"caso 1: {Media(iniciante[0])}; pior: {Media(iniciante[pior])}, no {_simulador.Casos[pior].Id}");

        foreach (var id in new[] { "iniciante", "atento", "veterano" })
        {
            var partidas = _simulador.Jogar(candidata, _perfil(id), null);
            var (comeco, fim) = (new Resumo(partidas.Take(6).SelectMany(d => d).ToList()).Absolvido, new Resumo(partidas.Skip(13).SelectMany(d => d).ToList()).Absolvido);
            Conferir($"Absolvição dos casos 14 a 20 menor que a dos casos 1 a 6 ({id})", fim < comeco, $"casos 1 a 6: {comeco:0.0}%; 14 a 20: {fim:0.0}%");
        }

        foreach (var id in new[] { "so-suborna", "suborno-sempre-aceito" })
        {
            var partidas = _simulador.JogarComAjudaMaxima(candidata, _perfil(id));
            var porCaso = partidas.Select(p => new Resumo(p).ComRecurso).ToList();
            var qual = porCaso.IndexOf(porCaso.Max());
            var media = new Resumo(partidas.SelectMany(p => p).ToList()).ComRecurso;
            Conferir($"Só subornando, com a ajuda no máximo, vence no máximo 1 em 4 ({id})", porCaso[qual] <= 25, $"em média, {media:0.0}%; pior: {porCaso[qual]:0.0}%, no {_simulador.Casos[qual].Id}");
        }
        return tudo;
    }

    /// <summary>Quanto o juiz cita por conta própria, e o que se repete de uma partida para outra. Com recurso (revisão).</summary>
    public void Artigos(Candidata candidata, IEnumerable<Jogador> jogadores)
    {
        foreach (var p in jogadores)
        {
            var casos = _simulador.Jogar(candidata, p, Recurso.Revisao);
            var todas = casos.SelectMany(d => d).ToList();
            var artigos = todas.SelectMany(d => d.Sugeridos).Where(s => s.Artigo != null).GroupBy(s => s.Artigo.Value).OrderByDescending(g => g.Count()).ThenBy(g => g.Key);
            _saida.WriteLine($"## {p.Id}\n| Artigo | Jogadas | % das partidas em que sai |\n|---|---|---|");
            // Cada artigo sai no máximo uma vez por partida: contar as citações é contar as partidas.
            foreach (var g in artigos) _saida.WriteLine($"| {g.Key} | {string.Join(", ", g.Select(s => s.Jogada).Distinct().OrderBy(j => j))} | {100.0 * g.Count() / todas.Count:0.0} |");

            _saida.WriteLine("\n| Juiz do caso | Citações por partida | No improviso | % dos improvisos com artigo | Artigo mais comum, % das partidas |\n|---|---|---|---|---|");
            for (var c = 0; c < casos.Length; c++) LinhaDosArtigos(_simulador.Casos[c].Juiz, casos[c]);
            LinhaDosArtigos("todos", todas);
            _saida.WriteLine();
        }
    }

    private void LinhaDosArtigos(string nome, IReadOnlyCollection<Desfecho> partidas)
    {
        var citou = partidas.SelectMany(d => d.Sugeridos).Where(s => s.Artigo != null).ToList();
        var improvisos = partidas.SelectMany(d => d.Sugeridos).Where(s => s.Jogada == Jogada.Improvisar).ToList();
        var comArtigo = improvisos.Count(s => s.Artigo != null);
        var comum = citou.GroupBy(s => s.Artigo.Value).OrderByDescending(g => g.Count()).First();
        _saida.WriteLine($"| {nome} | {1.0 * citou.Count / partidas.Count:0.0} | {1.0 * comArtigo / partidas.Count:0.0} | {100.0 * comArtigo / improvisos.Count:0.0} | {comum.Key}: {100.0 * comum.Count() / partidas.Count:0.0} |");
    }

    /// <summary>As tabelas de docs/plano-1.1.0.md. Os números do plano estão copiados aqui para comparar.</summary>
    public void TabelasDoPlano(Candidata com34, Candidata com22, Candidata com15, Candidata nova)
    {
        _saida.WriteLine("Duas boas jogadas (e mais uma prova verdadeira e o segredo), por nível do juiz:\n| Nível | Juízes | Só as duas | Com as quatro |\n|---|---|---|---|");
        foreach (var nivel in _simulador.Casos.GroupBy(c => com34.Regras.Juiz(c.Juiz).Nivel).OrderBy(g => g.Key))
        {
            string Penas(Jogada[] jogadas) => string.Join("/", nivel.Select(c => Roteirizada(com34, c, LadoDaTestemunha.Neutro, jogadas) == Pena.Absolvido ? "absolvido" : "condenado").Distinct());
            _saida.WriteLine($"| {nivel.Key} | {nivel.Count()} | {Penas(DuasBoas)} | {Penas(QuatroDoCaso)} |");
        }

        var linhas = new (Candidata Base, double Limite, int Falas, double[] Plano)[]
        {
            (com34, 6, 34, new double[] { 16, 61, 96, 23 }), (com34, 7, 34, new double[] { 10, 49, 94, 25 }),
            (com34, 8, 34, new double[] { 7, 41, 90, 25 }), (com34, 9, 34, new double[] { 4, 31, 81, 27 }),
            (com22, 6, 22, new double[] { 7, 39, 92, 16 }), (com22, 7, 22, new double[] { 6, 29, 86, 17 }), (com22, 8, 22, new double[] { 3, 22, 81, 18 }),
            (com15, 6, 15, new double[] { 4, 20, 78, 12 }), (com15, 7, 15, new double[] { 2, 13, 68, 13 }), (com15, 8, 15, new double[] { 1, 8, 60, 13 })
        };
        _saida.WriteLine("\nAbsolvição na primeira instância, em %, e fala em que o atento já tinha vencido (plano → simulador):");
        _saida.WriteLine("| Falas | Limite | Iniciante | Atento | Veterano | Fala |\n|---|---|---|---|---|---|");
        var maior = 0.0;
        foreach (var (regras, limite, falas, plano) in linhas)
        {
            var r = new[] { "iniciante", "atento", "veterano" }
                .Select(id => new Resumo(_simulador.Jogar(regras.SoComLimite(limite), _perfil(id), null).SelectMany(d => d).ToList())).ToArray();
            var medidos = new[] { r[0].Absolvido, r[1].Absolvido, r[2].Absolvido, r[1].GanhaNaFala ?? 0 };
            maior = Math.Max(maior, medidos.Zip(plano, (a, b) => Math.Abs(a - b)).Max());
            _saida.WriteLine($"| {falas} | {limite} | {string.Join(" | ", medidos.Zip(plano, (a, b) => $"{b} → {a:0.0}"))} |");
        }
        _saida.WriteLine($"Maior diferença: {maior:0.0}. O roteiro de 15 falas da medição original se perdeu: o de candidatas/15-falas.json é uma aproximação.");

        _saida.WriteLine("\nPartidas até vencer, com recurso (plano → simulador):\n| Regras | Iniciante, caso 1 | Iniciante, pior caso | Atento, carreira |\n|---|---|---|---|");
        foreach (var (nome, regras, plano) in new[]
        {
            ("34 falas, limite 6", com34, new[] { "5", "9", "31" }),
            ("22 falas, limite 7, sem ajuda", com22.SoComLimite(7), new[] { "16", "26", "60" }),
            ("1.1.0: limite por caso e ajuda", nova, new[] { "4 a 5", "5 a 6", "45" })
        })
        {
            var iniciante = _simulador.PartidasAteVencer(regras, _perfil("iniciante"));
            var atento = _simulador.PartidasAteVencer(regras, _perfil("atento"));
            _saida.WriteLine($"| {nome} | {plano[0]} → {iniciante[0]:0.0} | {plano[1]} → {iniciante.Max():0.0} | {plano[2]} → {atento.Sum():0.0} |");
        }
    }

    private static Pena Roteirizada(Candidata candidata, Caso caso, LadoDaTestemunha lado, params Jogada[] jogadas) =>
        Partida.Roteirizada(candidata.Regras, caso.Id, caso.Juiz, lado, jogadas);

    private static Jogada Certa(LadoDaTestemunha lado) => lado == LadoDaTestemunha.Contra ? Jogada.DesmentirOculta : Jogada.UsarOculta;

    private static string Media(double partidas) => double.IsPositiveInfinity(partidas) ? "alguém desistiu" : $"{partidas:0.00}";

    private void Cabecalho(string primeira)
    {
        _saida.WriteLine("Penas na primeira sentença, em %; a causa ganha e as falas são médias:");
        _saida.WriteLine($"| {primeira} | Absolvido | Mínima | Máxima | Suprema | Absolvido com a revisão | Ganha na fala | Falas | Encerradas pela paciência |\n|---|---|---|---|---|---|---|---|---|");
    }

    private void Linha(string nome, Resumo r) =>
        _saida.WriteLine($"| {nome} | {r.Absolvido:0.0} | {r.Minima:0.0} | {r.Maxima:0.0} | {r.Suprema:0.0} | {r.ComRecurso:0.0} | {(r.GanhaNaFala == null ? "-" : $"{r.GanhaNaFala:0.0}")} | {r.Falas:0.0} | {r.Encerradas:0.0} |");
}
