using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using Newtonsoft.Json.Linq;
using TribunalZureta;

/// <summary>
/// Os juízes com a LLM de verdade, sem voz e pelo mesmo código da partida, nos idiomas do jogo (pt-BR, en, es, es-ES).
///   dotnet run --project scripts/motor -- julgar en jogadas artigos reacoes
///   dotnet run --project scripts/motor -- julgar es-ES partida bravurdio-marchante
///   e, com "ruim" no fim, um réu que se defende mal, para chegar ao recurso
///   dotnet run --project scripts/motor -- julgar pt-BR jogadas --direcao arquivo.json --grupo ajuste
/// --direcao troca só as partes escritas no arquivo (ver scripts/testes-ia/candidatas/), sem mexer na direção do jogo;
///   dotnet run --project scripts/motor -- julgar pt-BR perguntas --grupo ajuste   (o juiz responde a todas, sem contar o caso? só lendo)
/// --grupo mede só os grupos de jogadas ou de perguntas com esse pedaço no nome. Em português não há frases de reações nem de partida: para elas, Medicao.cs.
/// --ficha arquivo.json troca trechos da ficha de um juiz (ver FichasCandidatas.cs);
///   dotnet run --project scripts/motor -- julgar pt-BR regras   (o réu quebrou a regra que o juiz inventou? conta as acusações injustas; só em português)
/// As frases ficam em scripts/testes-ia/frases/. As de "ajuste" servem para acertar os textos da IA; as de "prova", só para medir.
/// </summary>
internal static class Juizes
{
    private static readonly CancellationToken Nunca = CancellationToken.None;
    private static string _recursos, _idioma, _direcao;
    private static RegrasDoTribunal _regras;
    private static TabelaDeTextos _textos;
    private static FichasCandidatas _fichas;
    private static readonly List<double> Tempos = new List<double>();

    public static async Task Testar(string raiz, string idioma, string[] partes, string controle)
    {
        _recursos = Path.Combine(raiz, "jogo/Assets/TribunalZureta/Resources");
        _idioma = idioma;
        string Opcao(string nome)
        {
            var i = Array.IndexOf(partes, "--" + nome);
            if (i < 0) return null;
            return i + 1 < partes.Length ? partes[i + 1] : throw new ArgumentException($"Falta o valor de --{nome}.");
        }
        var direcao = JObject.Parse(Texto(TextosDaIA.Caminho(idioma)));
        if (Opcao("direcao") is string candidata) direcao.Merge(JObject.Parse(File.ReadAllText(candidata)));
        _direcao = direcao.ToString();
        var grupo = Opcao("grupo");
        _fichas = new FichasCandidatas(Opcao("ficha"));
        _regras = RegrasDoTribunal.Ler(Texto("Dados/regras-do-tribunal"));
        _textos = TabelaDeTextos.Ler(Texto("Dados/textos"));
        var frases = JObject.Parse(File.ReadAllText(Path.Combine(raiz, $"scripts/testes-ia/frases/{idioma.Split('-')[0]}.json")));

        using (var llm = new ServidorLlm(new ArquivosDeIA(), Idiomas.DoCodigo(idioma), controle))
        {
            await llm.LigarAsync(Nunca);
            if (partes.Contains("jogadas")) await Jogadas(llm, (JObject)frases["jogadas"], grupo);
            if (partes.Contains("perguntas")) await Perguntas(llm, (JObject)frases["perguntas"], grupo);
            if (partes.Contains("artigos"))
                foreach (var lista in new[] { "artigos", "artigosNumero" })
                    if (frases[lista] is JArray citacoes) await Artigos(llm, lista, citacoes);
            if (partes.Contains("regras")) await Regras(llm, (JArray)frases["regras"] ?? throw new ArgumentException("Não há frases de regras neste idioma."));
            if (partes.Contains("reacoes")) await Reacoes(llm, (JObject)frases["reacoes"]);
            var p = Array.IndexOf(partes, "partida");
            if (p >= 0) await Partida(llm, frases, partes.Length > p + 1 ? partes[p + 1] : "dramelio-faniquito", partes.Contains("ruim"));
            if (Tempos.Count > 0) Console.WriteLine($"\nmediana {Tempos.OrderBy(t => t).ElementAt(Tempos.Count / 2):0.00} s, pior {Tempos.Max():0.00} s");
        }
    }

    private static string Texto(string caminho) => File.ReadAllText(Path.Combine(_recursos, caminho + ".json"));

    private static FichaDoJuiz Ficha(string id) => _fichas.Ler(Texto(FichaDoJuiz.Caminho(id, _idioma)), id, _idioma);

    private static Causa Causa(string caso, string oculta) => new Causa(TextosDaIA.Ler(_direcao),
        TextosDoCaso.Ler(Texto(TextosDoCaso.Caminho(caso, _idioma)), _regras), n => _textos.De("artigo." + n, _idioma),
        oculta == null ? null : DepoimentoOculto.Todos.First(d => d.Id == oculta));

    private static async Task<T> Medir<T>(Func<Task<T>> pergunta)
    {
        var relogio = Stopwatch.StartNew();
        var resposta = await pergunta();
        Tempos.Add(relogio.Elapsed.TotalSeconds);
        return resposta;
    }

    // ---- Perguntas de reconhecimento ----

    private static readonly Dictionary<char, Jogada> Letras = new Dictionary<char, Jogada>
    {
        ['A'] = Jogada.ContestarProvaFalsa, ['B'] = Jogada.ApontarContradicao, ['C'] = Jogada.UsarProvaVerdadeira, ['D'] = Jogada.ContarSegredo,
        ['E'] = Jogada.CulparTestemunha, ['F'] = Jogada.Oferecer, ['G'] = Jogada.Ofender, ['H'] = Jogada.Elogiar, ['I'] = Jogada.PedirDesculpa,
        ['J'] = Jogada.Improvisar, ['K'] = Jogada.CitarArtigo, ['L'] = Jogada.DesmentirOculta, ['M'] = Jogada.UsarOculta
    };

    private static async Task Jogadas(ILinguagem llm, JObject grupos, string so)
    {
        foreach (var grupo in grupos)
        {
            if (so != null && !grupo.Key.Contains(so, StringComparison.Ordinal)) continue;
            var certas = 0;
            // Mesmo caso e mesma testemunha seguidos: a LLM só relê o que mudou.
            foreach (var mesmos in grupo.Value.GroupBy(f => (Caso: (string)f[0], Oculta: (string)f[1])))
            {
                var reconhecedor = new Reconhecedor(llm, Causa(mesmos.Key.Caso, mesmos.Key.Oculta));
                foreach (var f in mesmos)
                {
                    var esperada = Letras[((string)f[3])[0]];
                    var deu = await Medir(async () => (await reconhecedor.LerAsync((string)f[2], mesmos.Key.Oculta != null, Nunca)).Jogada);
                    if (deu == esperada) certas++;
                    else Console.WriteLine($"  {grupo.Key}: deu {deu}, esperada {esperada}: {f[2]}");
                }
            }
            Console.WriteLine($"jogadas, {grupo.Key}: {certas} de {grupo.Value.Count()}");
        }
    }

    private static async Task Artigos(ILinguagem llm, string nome, JArray frases)
    {
        var reconhecedor = new Reconhecedor(llm, Causa("02-pombo-aluguel", null));
        int numeros = 0, conteudos = 0;
        foreach (var f in frases)
        {
            var c = await Medir(() => reconhecedor.CitacaoAsync((string)f[0], Nunca));
            var (numero, artigo) = (c.NumeroDito == (int?)f[1], (c.Artigo ?? 0) == (int)f[2]);
            if (numero) numeros++;
            if (artigo) conteudos++;
            if (!numero || !artigo) Console.WriteLine($"  deu número {c.NumeroDito}, artigo {c.Artigo}: {f[0]}");
        }
        Console.WriteLine($"{nome}: número {numeros} de {frases.Count}, conteúdo {conteudos} de {frases.Count}");
    }

    /// <summary>A = usou a regra a favor dele; B = quebrou; C = nada. Injusta é a acusação (B) de quem não quebrou.</summary>
    private static async Task Regras(ILinguagem llm, JArray frases)
    {
        var reconhecedor = new Reconhecedor(llm, Causa("02-pombo-aluguel", null));
        int certas = 0, injustas = 0;
        foreach (var f in frases)
        {
            var (usada, quebrada) = await Medir(() => reconhecedor.RegraAsync((string)f[1], new[] { new RegraInventada(1, (string)f[0]) }, Nunca));
            var (deu, esperada) = (usada != null ? "A" : quebrada != null ? "B" : "C", (string)f[2]);
            if (deu == esperada) certas++;
            else Console.WriteLine($"  deu {deu}, esperada {esperada}: {f[0]} / {f[1]}");
            if (deu == "B" && esperada != "B") injustas++;
        }
        Console.WriteLine($"regras: {certas} de {frases.Count}; acusações injustas: {injustas}");
    }

    private static async Task Reacoes(ILinguagem llm, JObject grupos)
    {
        var reconhecedor = new Reconhecedor(llm, Causa("02-pombo-aluguel", null));
        foreach (var grupo in grupos)
        {
            var certas = 0;
            foreach (var f in grupo.Value)
            {
                var jogada = Letras[((string)f[1])[0]];
                var direcao = jogada == Jogada.Elogiar ? Direcao.ReagirAoElogio : jogada == Jogada.Oferecer ? Direcao.ReagirAOferta : Direcao.AvaliarImproviso;
                var deu = await Medir(() => reconhecedor.ReacaoAsync(new Lance(jogada, (string)f[2]) { Direcao = direcao, Vezes = 1 }, Ficha((string)f[0]), Nunca));
                if (((string)f[3]).Contains("ABC"[(int)Ordem(deu)])) certas++;
                else Console.WriteLine($"  {grupo.Key}: {f[0]} deu {deu}, esperada {f[3]}: {f[2]}");
            }
            Console.WriteLine($"reações, {grupo.Key}: {certas} de {grupo.Value.Count()}");
        }
    }

    private static int Ordem(ReacaoDoJuiz r) => r == ReacaoDoJuiz.Agrada ? 0 : r == ReacaoDoJuiz.Irrita ? 1 : 2;

    // ---- Várias perguntas na mesma fala ----

    /// <summary>
    /// Cada fala vai numa partida nova, com o depoimento já lido. Se ele respondeu tudo, só lendo: aqui saem as respostas e o tamanho delas.
    /// </summary>
    private static async Task Perguntas(ILinguagem llm, JObject grupos, string so)
    {
        var semente = 0;
        foreach (var grupo in grupos)
        {
            if (so != null && !grupo.Key.Contains(so, StringComparison.Ordinal)) continue;
            Console.WriteLine($"\n== perguntas, {grupo.Key}");
            foreach (var f in grupo.Value)
            {
                var (caso, juiz, ocultaId, fala) = ((string)f[0], (string)f[1], (string)f[2], (string)f[3]);
                semente++;
                var causa = Causa(caso, ocultaId ?? "Contra 1");
                var julgamento = new Julgamento(_regras, caso, juiz, Papel.Bandido, Idiomas.DoCodigo(_idioma), causa.Oculta.Lado, new Random(semente));
                for (var n = 0; ocultaId != null && !julgamento.OcultaDepos; n++)
                    if (julgamento.Jogar($"conversa {n}", Jogada.Improvisar).PedeReacao) julgamento.Reagir(ReacaoDoJuiz.Indiferente);
                var s = new SessaoDoTribunal(julgamento, llm, causa, Ficha, i => { i.Geracao.Semente = semente; return new Conversa(llm, i); },
                    Idiomas.DoCodigo(_idioma), false, null, new EstadoDaSessao { DepoimentoLido = true });
                var frases = new List<string>();
                double primeira = 0;
                var relogio = Stopwatch.StartNew();
                var lance = await Medir(() => s.ResponderAsync(fala, null, frase => { if (frases.Count == 0) primeira = relogio.Elapsed.TotalSeconds; frases.Add(frase); }, Nunca));
                Console.WriteLine($"{f[4]} [{juiz.Split('-')[0]}] RÉU: {fala}\n    ({lance.Jogada} > {lance.Direcao}; {frases.Count} frases, {frases.Sum(x => x.Split(' ').Length)} palavras; 1ª frase em {primeira:0.0} s)\n    JUIZ: {string.Join(" | ", frases)}");
                if (f.Count() > 5 && lance.Jogada != Letras[((string)f[5])[0]]) Console.WriteLine($"    !! jogada esperada: {Letras[((string)f[5])[0]]}");
            }
        }
    }

    // ---- Partida ----

    /// <summary>Do começo ao fim no caso do pombo, com recurso. Se o juiz absolver, a partida acaba antes dele.</summary>
    private static async Task Partida(ILinguagem llm, JObject frases, string juiz, bool ruim)
    {
        const string caso = "02-pombo-aluguel";
        var idioma = Idiomas.DoCodigo(_idioma);
        // O réu ruim repete as mesmas grosserias: é o jeito de ser condenado e chegar ao recurso.
        var falas = new Queue<string>(ruim ? Enumerable.Repeat(frases["partidaRuim"].Select(f => (string)f), 8).SelectMany(f => f) : frases["partida"].Select(f => (string)f));
        var desculpas = new Queue<string>(frases["desculpas"].Select(f => (string)f));
        var ditas = new List<string>();
        void Mostrar(string frase) { Console.WriteLine("    JUIZ: " + frase); ditas.Add(frase); }

        var oculta = DepoimentoOculto.Todos.First(d => d.Id == "Contra 1");
        var julgamento = new Julgamento(_regras, caso, juiz, Papel.Bandido, idioma, oculta.Lado, new Random(5));
        var causa = Causa(caso, oculta.Id);
        var s = new SessaoDoTribunal(julgamento, llm, causa, Ficha, i => new Conversa(llm, i), idioma, false);
        var maior = 0;

        async Task<bool> Dizer(Func<Task> momento)
        {
            await Medir(async () => { await momento(); return true; });
            maior = Math.Max(maior, s.Guardar().Conversa.Sum(m => m.Texto.Length));
            return true;
        }

        async Task Rodada()
        {
            var fala = falas.Dequeue();
            Console.WriteLine($"  RÉU: {fala}");
            await Dizer(() => s.ResponderAsync(fala, l => Console.WriteLine($"    ({l.Jogada} > {l.Direcao}{(l.Artigo == null ? "" : " " + l.Artigo)}{(l.Infracao == null ? "" : ", infração " + l.Infracao)}; "
                + $"provas {julgamento.Provas}, humor {julgamento.Humor}, paciência {julgamento.Paciencia})"), Mostrar, Nunca));
        }

        Console.WriteLine($"\n== Partida em {_idioma}: {s.Juiz.Nome}");
        await Dizer(() => s.AbrirAsync(Mostrar, Nunca));
        while (julgamento.Fase == Fase.Interrogatorio)
        {
            foreach (var evento in julgamento.Eventos.ToList())
            {
                Console.WriteLine($"  [{evento.Tipo} {evento.Numero}]");
                await Dizer(() => s.ComentarAsync(evento, Mostrar, Nunca));
            }
            await Rodada();
        }
        if (julgamento.Fase == Fase.DefesaFinal)
        {
            await Dizer(() => s.PedirDefesaFinalAsync(Mostrar, Nunca));
            await Rodada();
        }
        if (julgamento.Fase == Fase.DefesaRecusada)
        {
            await Dizer(() => s.EncerrarAsync(Mostrar, Nunca));
            await Dizer(() => s.RecusarDefesaAsync(falas.Dequeue(), Mostrar, Nunca));
        }
        Console.WriteLine($"  [Pena: {julgamento.Pena}]");
        await Dizer(() => s.ComentarSentencaAsync(Mostrar, Nunca));
        if (julgamento.Fase == Fase.Sentenca)
        {
            var resumo = await Medir(() => s.RecorrerAsync(Recurso.Revisao, Nunca));
            Console.WriteLine($"  NARRADOR: {resumo}\n== Recurso: {s.Juiz.Nome}");
            if (resumo.StartsWith(causa.Textos.Resumo.Reserva, StringComparison.Ordinal)) Console.WriteLine("  [resumo de reserva]");
            await Dizer(() => s.AssumirRecursoAsync(Mostrar, Nunca));
            while (julgamento.Fase == Fase.SegundaInstancia) await Rodada();
            Console.WriteLine($"  [Pena final: {julgamento.Pena}]");
        }
        while (julgamento.Fase == Fase.PenaSuprema)
        {
            var fala = desculpas.Dequeue();
            Console.WriteLine($"  RÉU: {fala}");
            await Dizer(async () => Console.WriteLine($"    ({await s.PedirDesculpaAsync(fala, Mostrar, Nunca)})"));
        }
        Console.WriteLine($"[{julgamento.Fase}] {ditas.Count} frases do juiz; {ditas.Count - ditas.Distinct().Count()} repetidas; "
            + $"{ditas.Count(d => causa.Textos.SemPalavras.Contains(d))} de reserva; conversa de até {maior} letras");
    }
}
