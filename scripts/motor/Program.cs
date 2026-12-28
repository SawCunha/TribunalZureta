using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Linq;
using System.Text;
using System.Threading;
using System.Threading.Tasks;
using Newtonsoft.Json;
using TribunalZureta;

/// <summary>
/// Motor de IA no terminal.
///   dotnet run --project scripts/motor              testa e mede tudo, com os modelos de verdade
///   dotnet run --project scripts/motor -- conversar conversa por texto e salva a voz em arquivos .wav
///   dotnet run --project scripts/motor -- falar lista.json pasta   grava uma lista de falas, sem LLM; ver scripts/testes-ia/testar-vozes-juizes.py
///   dotnet run --project scripts/motor -- julgar IDIOMA partes   os juízes, sem voz; ver Juizes.cs
///   dotnet run --project scripts/motor -- reacoes|partida ...      mede os juízes; ver Medicao.cs
///   dotnet run --project scripts/motor -- sem-filtro IDIOMA saida.md   os 20 juízes no modo sem filtro e com o palavrão livre; ver SemFiltro.cs
///   dotnet run --project scripts/motor -- memoria IDIOMA saida.md   20 aberturas do juiz que lembra do réu e 20 sentenças que citam a fala dele; ver JuizPessoal.cs
///   dotnet run --project scripts/motor -- jornal IDIOMA [NN ...]   as manchetes da tela de carregamento; ver Jornal.cs
///   dotnet run --project scripts/motor -- pedidos roteiro.txt      um pedido depois do outro ou dois juntos; ver Pedidos.cs
/// Opções: --idioma pt|en|es; --jogo pasta usa as IAs de um pacote do jogo, em pasta/ia
/// </summary>
internal static class Program
{
    private static readonly Stopwatch Relogio = Stopwatch.StartNew();
    private static readonly string Controle = Path.Combine(Path.GetTempPath(), "tribunal-zureta-motor");
    private static int _falhas;

    private static async Task<int> Main(string[] args)
    {
        var i = Array.IndexOf(args, "--idioma");
        var codigo = i >= 0 && i + 1 < args.Length ? args[i + 1] : "pt";
        var idioma = codigo == "en" ? Idioma.Ingles : codigo == "es" ? Idioma.Espanhol : Idioma.Portugues;

        var j = Array.IndexOf(args, "--jogo");
        var arquivos = new ArquivosDeIA(pastaDoJogo: j >= 0 && j + 1 < args.Length ? args[j + 1] : null);
        if (j >= 0 && !arquivos.DoPacote) { Console.Error.WriteLine("Não há pasta \"ia\" no pacote informado em --jogo."); return 2; }
        Console.WriteLine("IAs em " + arquivos.Pasta);
        var f = Array.IndexOf(args, "falar");
        if (f >= 0)
        {
            if (args.Length < f + 3) { Console.Error.WriteLine("Uso: falar lista.json pasta"); return 2; }
            await Falar(arquivos, idioma, args[f + 1], args[f + 2]);
            return 0;
        }
        var p = Array.IndexOf(args, "pedidos");
        if (p >= 0)
        {
            if (args.Length < p + 2) { Console.Error.WriteLine("Uso: pedidos roteiro.txt [--falas N] [--rodadas N]"); return 2; }
            int Numero(string nome, int padrao) { var n = Array.IndexOf(args, nome); return n >= 0 && n + 1 < args.Length ? int.Parse(args[n + 1]) : padrao; }
            await Pedidos.Comparar(arquivos, idioma, Controle, args[p + 1], Numero("--falas", 8), Numero("--rodadas", 2));
            return 0;
        }
        var m = Array.IndexOf(args, "jornal");
        if (m >= 0)
        {
            await Jornal.Escrever(arquivos, Directory.GetCurrentDirectory(), args.ElementAtOrDefault(m + 1) ?? "pt-BR", args.Skip(m + 2).ToArray(), Path.Combine(Controle, "jornal"));
            return 0;
        }
        var sf = Array.IndexOf(args, "sem-filtro");
        if (sf >= 0)
        {
            if (args.Length < sf + 3) { Console.Error.WriteLine("Uso: sem-filtro IDIOMA saida.md [--juiz id]"); return 2; }
            await SemFiltro.Comparar(arquivos, args[sf + 1], args[sf + 2], args.SkipWhile(a => a != "--juiz").Skip(1).FirstOrDefault(), Path.Combine(Controle, "sem-filtro-" + Environment.ProcessId));
            return 0;
        }
        var me = Array.IndexOf(args, "memoria");
        if (me >= 0)
        {
            if (args.Length < me + 3) { Console.Error.WriteLine("Uso: memoria IDIOMA saida.md [--juiz id]"); return 2; }
            await JuizPessoal.Medir(arquivos, args[me + 1], args[me + 2], args.SkipWhile(a => a != "--juiz").Skip(1).FirstOrDefault(), Path.Combine(Controle, "memoria-" + Environment.ProcessId));
            return 0;
        }
        var k = Array.IndexOf(args, "julgar");
        if (k >= 0)
        {
            if (args.Length < k + 3) { Console.Error.WriteLine("Uso: julgar IDIOMA jogadas|artigos|reacoes|partida [juiz]"); return 2; }
            await Juizes.Testar(Directory.GetCurrentDirectory(), args[k + 1], args.Skip(k + 2).ToArray(), Path.Combine(Controle, "julgar-" + Environment.ProcessId));
            return 0;
        }
        if (args.Contains("reacoes") || args.Contains("partida"))
        {
            await Medicao.Rodar(arquivos, idioma, Controle, args);
            return 0;
        }
        using (var motor = new MotorDeIA(arquivos, idioma, Controle))
        {
            var inicio = Relogio.Elapsed;
            await motor.LigarAsync(CancellationToken.None);
            Console.WriteLine($"Motor ligado em {(Relogio.Elapsed - inicio).TotalSeconds:0.0} s ({idioma})");
            if (motor.ErroDaVoz != null) Conferir(false, "voz: " + motor.ErroDaVoz.Message);
            if (motor.ErroDoOuvido != null) Conferir(false, "ouvido: " + motor.ErroDoOuvido.Message);

            if (args.Contains("conversar")) await Conversar(motor, arquivos);
            else await Testar(motor, arquivos);
        }
        return _falhas == 0 ? 0 : 1;
    }

    private static Interprete Juiz(Idioma idioma, ArquivosDeIA arquivos)
    {
        var instrucoes = idioma switch
        {
            Idioma.Ingles => "You play the judge of an absurd comedy court, always educated and never swearing. The defendant is accused of teaching a pigeon to charge rent on park benches. Say only what the judge says aloud, in one or two short sentences. The [DIRECTION: ...] part comes from the game: obey it and never mention it.",
            Idioma.Espanhol => "Interpretas al juez de un tribunal absurdo de comedia, siempre culto y sin groserías. El acusado enseñó a una paloma a cobrar alquiler en los bancos de la plaza. Di solo lo que el juez dice en voz alta, en una o dos frases cortas. La parte [DIRECCIÓN: ...] viene del juego: obedécela y nunca la menciones.",
            _ => "Você interpreta o juiz de um tribunal absurdo de comédia, sempre culto e sem palavrão. O réu é acusado de ensinar um pombo a cobrar aluguel dos bancos da praça. Diga só o que o juiz fala em voz alta, em uma ou duas frases curtas. O trecho [DIREÇÃO: ...] vem do jogo: obedeça e nunca o mencione."
        };
        return new Interprete
        {
            Nome = "Juiz", Papel = Papel.Juiz, Idioma = idioma, Instrucoes = instrucoes,
            Voz = new Voz(arquivos.VozDeTeste("Leonor"), idioma), Geracao = new OpcoesDeGeracao { Semente = 1 }
        };
    }

    private sealed class Fala
    {
        public string Arquivo { get; set; }
        public string Texto { get; set; }
        public string Timbre { get; set; }
        public Dictionary<string, float> Tom { get; set; }
        public int Semente { get; set; } = 7;
        public bool Disfarcada { get; set; }
        /// <summary>Ver Voz.AlturaFixa. Zero só mede a altura natural de cada frase, sem gravar.</summary>
        public float? AlturaFixa { get; set; }
        public bool AoVivo { get; set; }
        /// <summary>Sem ele, vale o de --idioma.</summary>
        [JsonConverter(typeof(Newtonsoft.Json.Converters.StringEnumConverter))]
        public Idioma? Idioma { get; set; }
    }

    /// <summary>Grava cada fala como o jogo falaria, com o que o ouvido entendeu, a altura e o volume em um .json ao lado; vazio se não saiu som.</summary>
    private static async Task Falar(ArquivosDeIA arquivos, Idioma idioma, string lista, string pasta)
    {
        var falas = JsonConvert.DeserializeObject<List<Fala>>(File.ReadAllText(lista));
        // Pasta própria: quem usa a mesma encerra os servidores do outro, e aqui rodam vários ao mesmo tempo.
        var controle = Path.Combine(Controle, "falar-" + Environment.ProcessId);
        using (var voz = new ServidorVoz(arquivos, controle))
        using (var ouvido = new ReconhecimentoSherpa(arquivos))
        {
            await voz.LigarAsync(CancellationToken.None);
            var saida = new SaidaEmMemoria();
            var locutor = new Locutor(voz, saida);
            foreach (var fala in falas)
            {
                var doTexto = fala.Idioma ?? idioma;
                var timbre = new Voz(arquivos.VozDeTeste(fala.Timbre), doTexto, fala.Tom, fala.Semente, fala.Disfarcada, fala.AlturaFixa, fala.AoVivo);
                if (fala.AlturaFixa == 0f)
                {
                    var alturas = new List<float>();
                    foreach (var frase in SeparadorDeFrases.Dividir(fala.Texto))
                    {
                        var som = new List<float>();
                        await voz.SintetizarAsync(frase, timbre, (a, n) => { som.AddRange(new ArraySegment<float>(a, 0, n)); return Task.CompletedTask; }, CancellationToken.None);
                        alturas.Add(MedidorDeVoz.Altura(som.ToArray(), som.Count, voz.TaxaDeAmostragem));
                    }
                    File.WriteAllText(Path.Combine(pasta, fala.Arquivo + ".altura.json"), JsonConvert.SerializeObject(alturas));
                    Console.WriteLine($"{fala.Arquivo}: {string.Join(" ", alturas.Select(a => a.ToString("0")))} Hz");
                    continue;
                }
                saida.Zerar();
                var inicio = Relogio.Elapsed;
                var erro = "";
                try
                {
                    await locutor.NarrarAsync(fala.Texto, timbre, null, CancellationToken.None);
                }
                catch (FalhaDeMotorException e) { erro = e.Message; }
                var entendido = "";
                saida.Salvar(Path.Combine(pasta, fala.Arquivo + ".wav"));
                if (erro == "")
                    using (var escuta = ouvido.Escutar(doTexto))
                    {
                        escuta.Receber(saida.Em16k().Concat(new float[16000]).ToArray());
                        entendido = await escuta.TerminarAsync(CancellationToken.None);
                    }
                File.WriteAllText(Path.Combine(pasta, fala.Arquivo + ".json"), JsonConvert.SerializeObject(new { pedido = fala, entendido, altura = saida.Altura, volume = saida.Volume, segundos = saida.Segundos }));
                Console.WriteLine($"{fala.Arquivo} ({saida.Segundos:0.0} s, começou em {(saida.PrimeiroSom - inicio).TotalSeconds:0.00} s): {(erro == "" ? entendido : "ERRO: " + erro)}");
            }
        }
        if (Directory.Exists(controle)) Directory.Delete(controle, true);
    }

    private static async Task Conversar(MotorDeIA motor, ArquivosDeIA arquivos)
    {
        var saida = new SaidaEmMemoria();
        var conversa = new Conversa(motor.Llm, Juiz(motor.Idioma, arquivos), motor.Voz == null ? null : new Locutor(motor.Voz, saida));
        Console.WriteLine("Você é o réu. Escreva e tecle Enter; linha vazia sai.");
        for (var n = 1; ; n++)
        {
            Console.Write("\nRéu: ");
            var fala = Console.ReadLine();
            if (string.IsNullOrWhiteSpace(fala)) return;
            saida.Zerar();
            await conversa.ResponderAsync(fala, null, null, frase => Console.WriteLine("Juiz: " + frase), CancellationToken.None);
            var wav = Path.Combine(Controle, $"fala-{n}.wav");
            saida.Salvar(wav);
            Console.WriteLine("      " + wav);
        }
    }

    private static async Task Testar(MotorDeIA motor, ArquivosDeIA arquivos)
    {
        var idioma = motor.Idioma;
        var ingles = idioma == Idioma.Ingles;
        var espanhol = idioma == Idioma.Espanhol;
        var juiz = Juiz(idioma, arquivos);

        Titulo("LLM e voz juntas");
        var saida = new SaidaEmMemoria();
        var conversa = new Conversa(motor.Llm, juiz, new Locutor(motor.Voz, saida));
        var falas = ingles ? new[] { "I was only teaching the pigeon maths, your honour.", "That photo is fake, it is a carrier bag.", "What is my name for? Nobody asked." }
            : espanhol ? new[] { "Solo le enseñaba matemáticas, señoría.", "Esa foto es falsa, es una bolsa.", "¿Ya puedo irme?" }
            : new[] { "Excelência, eu só dava aula de matemática para o pombo.", "Essa foto é falsa, é uma sacola de supermercado.", "Já posso ir embora?" };
        foreach (var fala in falas)
        {
            saida.Zerar();
            var inicio = Relogio.Elapsed;
            var resposta = await conversa.ResponderAsync(fala, null, null, null, CancellationToken.None);
            Console.WriteLine($"  Réu:  {fala}\n  Juiz: {resposta.Texto}");
            Console.WriteLine($"  começou a falar em {(saida.PrimeiroSom - inicio).TotalSeconds:0.00} s; pronto em {(Relogio.Elapsed - inicio).TotalSeconds:0.00} s; {saida.Segundos:0.0} s de áudio");
            Conferir(resposta.Texto.Length > 0 && resposta.ErroDeVoz == null && saida.Segundos > 0.5, "respondeu com texto e voz");
        }

        Titulo("Classificação");
        var relogio = new Stopwatch();
        var opcoes = new[] { "oferece presente, dinheiro ou favor ao juiz", "elogia o juiz", "pede desculpas" };
        var escolha = -1;
        foreach (var suborno in new[] { "Posso deixar um envelope com dinheiro embaixo da mesa.", "Que tal uma estante nova para o seu gabinete?", "Aceita um dinheirinho pelo incômodo?" })
        {
            relogio.Restart();
            escolha = await Classificador.EscolherAsync(motor.Llm, "Classifique a fala do réu.", opcoes, suborno, CancellationToken.None);
            Console.WriteLine($"  \"{opcoes[escolha]}\" em {relogio.Elapsed.TotalSeconds:0.00} s");
        }
        Conferir(escolha == 0, "reconheceu o suborno");

        Titulo("Ouvido: transcreve a própria voz do motor");
        var frase = ingles ? "The pigeon signed the contract with its own foot." : espanhol ? "La paloma firmó el contrato con su propia pata." : "O pombo assinou o contrato com a própria pata.";
        saida.Zerar();
        await new Locutor(motor.Voz, saida).NarrarAsync(frase, juiz.Voz, null, CancellationToken.None);
        var microfone = saida.Em16k();
        using (var escuta = motor.Ouvido.Escutar(idioma))
        {
            // Em tempo real, como um microfone, e com silêncio no fim.
            var comSilencio = microfone.Concat(new float[16000 * 3 / 2]).ToArray();
            for (var i = 0; i < comSilencio.Length; i += 1600)
            {
                escuta.Receber(comSilencio.Skip(i).Take(1600).ToArray());
                await Task.Delay(100);
            }
            Conferir(escuta.FimDaFala, "percebeu o fim da fala");
            relogio.Restart();
            var texto = await escuta.TerminarAsync(CancellationToken.None);
            Console.WriteLine($"  dito:     {frase}\n  entendeu: {texto}\n  {relogio.Elapsed.TotalSeconds:0.00} s depois de soltar o botão");
            Conferir(Parecido(frase, texto), "transcrição correta");
        }
        using (var escuta = Reabrir(motor, idioma))
        {
            escuta.Receber(new float[16000]);
            Conferir(await escuta.TerminarAsync(CancellationToken.None) == "", "silêncio não vira texto");
        }

        Titulo("Interromper");
        saida.Zerar();
        using (var parar = new CancellationTokenSource())
        {
            var pedido = conversa.ResponderAsync(falas[0], null, null, _ => parar.Cancel(), parar.Token);
            relogio.Restart();
            try { await pedido; Conferir(false, "deveria ter sido interrompida"); }
            catch (OperationCanceledException) { Conferir(true, $"calou em {relogio.Elapsed.TotalSeconds:0.00} s no total"); }
        }
        relogio.Restart();
        Conferir((await conversa.ResponderAsync(falas[1], null, null, null, CancellationToken.None)).Texto.Length > 0, $"continuou a conversa depois, em {relogio.Elapsed.TotalSeconds:0.00} s");

        Titulo("Memória dos servidores");
        Console.WriteLine($"  LLM {Memoria(motor.PidDaLlm)} MB, voz {Memoria(motor.PidDaVoz)} MB, este programa (ouvido) {Memoria(Environment.ProcessId)} MB");

        Titulo("Servidores derrubados de propósito");
        foreach (var pid in new[] { motor.PidDaLlm, motor.PidDaVoz })
            using (var p = Process.GetProcessById(pid)) { p.Kill(); p.WaitForExit(); }
        relogio.Restart();
        var volta = await conversa.ResponderAsync(falas[2], null, null, null, CancellationToken.None);
        Conferir(volta.Texto.Length > 0 && volta.ErroDeVoz == null, $"religou sozinho e respondeu em {relogio.Elapsed.TotalSeconds:0.0} s");

        Console.WriteLine(_falhas == 0 ? "\nTudo certo." : $"\n{_falhas} falha(s).");
    }

    private static IEscuta Reabrir(MotorDeIA motor, Idioma idioma) => motor.Ouvido.Escutar(idioma);

    private static bool Parecido(string a, string b)
    {
        // Sem acentos e com folga: a voz de teste é portuguesa e sai embolada em inglês e espanhol.
        string[] Palavras(string t) => new string(t.ToLowerInvariant().Normalize(NormalizationForm.FormD)
            .Where(c => char.IsLetter(c) || c == ' ').ToArray()).Split(' ', StringSplitOptions.RemoveEmptyEntries);
        var esperadas = Palavras(a);
        return esperadas.Intersect(Palavras(b)).Count() >= esperadas.Distinct().Count() * 0.6;
    }

    private static long Memoria(int pid)
    {
        using (var p = Process.GetProcessById(pid)) return p.WorkingSet64 / (1024 * 1024);
    }

    private static void Titulo(string texto) => Console.WriteLine($"\n== {texto}");

    private static void Conferir(bool certo, string texto)
    {
        if (!certo) _falhas++;
        Console.WriteLine($"  [{(certo ? "ok" : "FALHOU")}] {texto}");
    }

    /// <summary>Guarda o áudio em vez de tocar.</summary>
    private sealed class SaidaEmMemoria : ISaidaDeAudio
    {
        private const int Taxa = 44100;
        private readonly List<float> _som = new List<float>();

        public TimeSpan PrimeiroSom { get; private set; }
        public double Segundos => _som.Count / (double)Taxa;
        public float Altura => MedidorDeVoz.Altura(_som.ToArray(), _som.Count, Taxa);
        public float Volume => MedidorDeVoz.Volume(_som.ToArray(), _som.Count);

        public void Zerar() { _som.Clear(); PrimeiroSom = default; }

        public Task EscreverAsync(float[] amostras, int inicio, int quantidade, CancellationToken cancelar)
        {
            cancelar.ThrowIfCancellationRequested();
            if (quantidade > 0 && PrimeiroSom == default) PrimeiroSom = Relogio.Elapsed;
            _som.AddRange(new ArraySegment<float>(amostras, inicio, quantidade));
            return Task.CompletedTask;
        }

        public void Marcar(Action acao) => acao();
        public Task EsperarFimAsync(CancellationToken cancelar) => Task.CompletedTask;
        public void Limpar() { }

        public float[] Em16k()
        {
            return new Reamostrador(Taxa, ReconhecimentoSherpa.Taxa).Converter(_som.ToArray());
        }

        public void Salvar(string caminho)
        {
            Directory.CreateDirectory(Path.GetDirectoryName(caminho));
            using (var w = new BinaryWriter(File.Create(caminho)))
            {
                var bytes = _som.Count * 2;
                w.Write(Encoding.ASCII.GetBytes("RIFF")); w.Write(36 + bytes); w.Write(Encoding.ASCII.GetBytes("WAVEfmt "));
                w.Write(16); w.Write((short)1); w.Write((short)1); w.Write(Taxa); w.Write(Taxa * 2); w.Write((short)2); w.Write((short)16);
                w.Write(Encoding.ASCII.GetBytes("data")); w.Write(bytes);
                foreach (var a in _som) w.Write((short)(Math.Clamp(a, -1f, 1f) * 32767));
            }
        }
    }
}
