using System;
using System.Collections.Generic;
using System.Text.RegularExpressions;

namespace TribunalZureta
{
    /// <summary>
    /// Transforma uma mensagem de erro num resumo que pode sair do PC. Nada é copiado da mensagem: ela pode trazer falas, nomes e pastas.
    /// O resumo só tem frases desta classe, os números delas, o tipo da exceção e o nome dos métodos do jogo.
    /// </summary>
    public static class ErroSemConversa
    {
        public const string Cortado = "mensagem cortada, para não expor falas nem pastas";

        private const int MetodosNaPilha = 3;
        private const RegexOptions Modo = RegexOptions.CultureInvariant;

        // Começos de Debug.Log do jogo. Um que falte aqui não vaza nada: só sai como cortado, com o método que avisou.
        private static readonly string[] Avisos =
        {
            "A IA não ligou no menu", "A IA não ligou", "A IA falhou", "A voz da IA parou", "Sem voz da IA", "Sem reconhecimento de voz",
            "O ouvido da IA falhou", "O teste seguiu sem transcrição", "O teste ficou sem transcrição", "A medida da IA parou",
            "Abertura não tocou", "A pasta não pôde ser criada", "A ata não coube na folha", "A ata não pôde ser desenhada", "A ata não foi guardada", "O registro da partida não foi gravado",
            "O julgamento guardado foi descartado", "O artigo", "O resultado não foi salvo", "O progresso não foi salvo", "Save do slot", "Falta o desenho"
        };

        private static readonly string[] Arquivos =
        {
            "llama-server", "zonos3-server", "S5-nano-Q8_0.gguf", "Qwen3.5-9B-Q4_K_M.gguf", "backbone-ptq.gguf", "zac-keep2.gguf", "steer.gguf",
            "silero_vad.onnx", "encoder.int8.onnx", "decoder.int8.onnx", "joiner.int8.onnx", "tokens.txt", ".embedding.npy", "sherpa-onnx", "libgomp", "libvulkan"
        };

        // "$1" só pode apontar para grupos com números.
        private static readonly (Regex Marca, string Frase, bool FaltouMemoria)[] Sinais =
        {
            Sinal(@"\bLLM (?:não ficou|fechou|recusou|parou|caiu|foi)", "na LLM"),
            Sinal(@"\bVoz (?:não ficou|fechou|recusou|parou|caiu|foi)", "na voz"),
            Sinal(@"não ficou pront[oa] em (\d{1,4}) s", "não ficou pronta em $1 s"),
            Sinal(@"fechou ao iniciar", "fechou ao iniciar"),
            Sinal(@"recusou o pedido \((\d{3})\)", "recusou o pedido (HTTP $1)"),
            Sinal(@"parou de responder", "parou de responder"),
            Sinal(@"caiu durante o pedido", "caiu no meio de uma resposta"),
            Sinal(@"Não foi possível abrir", "o programa não abriu"),
            Sinal(@"Não foi possível ler a voz", "o arquivo da voz não foi lido"),
            Sinal(@"Falta o arquivo", "falta um arquivo"),
            Sinal(@"A resposta da LLM foi cortada", "a resposta foi cortada"),
            Sinal(@"A LLM enviou um JSON inválido", "a resposta veio ilegível"),
            Sinal(@"A LLM devolveu erro", "a LLM devolveu erro"),
            Sinal(@"A voz não gerou som", "a voz não gerou som"),
            Sinal(@"(?:Classificação|Jogada|Contagem|Artigo|Reação|Regra) inválid[oa]", "a IA respondeu fora do formato"),
            Sinal(@"A resposta de medida veio curta demais", "a resposta de medida veio curta demais"),
            Sinal(@"(?:Out ?Of ?Device ?Memory|Out ?Of ?Host ?Memory|out of memory|(?:failed|unable|cannot|can't) to allocate|insufficient memory|not enough (?:free )?(?:device )?memory|failed to fit)", "faltou memória", true),
            Sinal(@"allocat\w* (?:\w+ )?(?:buffer )?(?:of size |of )?(\d{1,15}(?:\.\d{1,3})?) ?(?:bytes)?", "pedido de memória: $1"),
            Sinal(@"(?:no (?:usable )?GPU found|no devices? found|vk::Instance|Incompatible ?Driver|failed to initialize Vulkan|libvulkan)", "nenhuma placa com Vulkan foi achada"),
            Sinal(@"device ?(?:was )?lost", "a placa de vídeo parou de responder ao driver"),
            Sinal(@"offloaded (\d{1,3})/(\d{1,3}) layers", "$1 de $2 camadas na placa"),
            Sinal(@"(?:failed to load model|error loading model|invalid magic|model is corrupted|tensor .{0,80}not within the file bounds)", "o modelo não foi lido: arquivo incompleto ou estragado"),
            Sinal(@"(?:error while loading shared libraries|cannot open shared object|DllNotFoundException)", "falta uma biblioteca do sistema"),
            Sinal(@"\b(?:GLIBC|GLIBCXX)_(\d[\d.]{0,7})", "o sistema é antigo: falta glibc $1"),
            Sinal(@"(?:illegal instruction|SIGILL)", "o processador não tem uma instrução necessária"),
            Sinal(@"(?:permission denied|access (?:to the path .* )?is denied|acesso negado|permissão negada)", "sem permissão"),
            Sinal(@"(?:no space left|not enough space|disk full|disco cheio)", "disco cheio"),
            Sinal(@"address already in use", "porta de rede ocupada"),
            Sinal(@"(?:no such file|could not find (?:file|a part)|cannot find the file)", "arquivo não achado")
        };

        private static readonly Regex Excecao = new Regex(@"^\s*((?:[A-Za-z_]\w*\.)*[A-Z]\w*Exception)(?=:|\s*$)", Modo | RegexOptions.Multiline);
        // Jogador.<Falar>d__3:MoveNext e Jogador+<Falar>d__3.MoveNext são a mesma coisa: Jogador.Falar.
        private static readonly Regex Metodo = new Regex(@"^\s*(?:at |em )?TribunalZureta\.(?:Testes\.)?([A-Za-z_]\w*)(?:`\d+)?(?:[.+/]<>c\w*)?(?:[.+/:]<(\w+)>[^\s(]*|(?:[.+/]\w+)*[.:](\w+))\s*(?:\[[^\]]*\]\s*)?\(", Modo);
        private static readonly Regex LinhaDoFonte = new Regex(@"[/\\](\w+)\.cs:(\d{1,5})\)?\s*$", Modo);

        /// <param name="excecao">Verdadeiro só quando foi a Unity que pôs o tipo da exceção no começo da mensagem.</param>
        public static string Resumir(string mensagem, string pilha, bool excecao)
        {
            mensagem ??= "";
            var partes = new List<string>();
            foreach (var aviso in Avisos)
            {
                if (!mensagem.StartsWith(aviso, StringComparison.Ordinal)) continue;
                partes.Add(aviso);
                break;
            }
            if (excecao)
            {
                var tipo = Excecao.Match(mensagem);
                if (tipo.Success && tipo.Index == 0) partes.Add(tipo.Groups[1].Value);
            }
            partes.AddRange(Achados(mensagem));
            foreach (var arquivo in Arquivos)
                if (mensagem.IndexOf(arquivo, StringComparison.Ordinal) >= 0) partes.Add("arquivo " + arquivo);
            if (partes.Count == 0) partes.Add(Cortado);

            var onde = Onde(pilha);
            return string.Join("; ", partes) + (onde.Length == 0 ? "" : " [em " + onde + "]");
        }

        /// <summary>A mensagem diz que faltou memória: a IA não coube neste PC.</summary>
        public static bool FaltouMemoria(string mensagem)
        {
            foreach (var (marca, _, memoria) in Sinais)
                if (memoria && marca.IsMatch(mensagem ?? "")) return true;
            return false;
        }

        private static IEnumerable<string> Achados(string mensagem)
        {
            foreach (var (marca, frase, _) in Sinais)
            {
                var achado = marca.Match(mensagem);
                if (achado.Success) yield return frase.Replace("$1", achado.Groups[1].Value).Replace("$2", achado.Groups[2].Value);
            }
        }

        private static string Onde(string pilha)
        {
            var metodos = new List<string>();
            foreach (var linha in (pilha ?? "").Split('\n'))
            {
                var metodo = Metodo.Match(linha);
                if (!metodo.Success) continue;
                var nome = metodo.Groups[1].Value + "." + (metodo.Groups[2].Success ? metodo.Groups[2].Value : metodo.Groups[3].Value);
                var fonte = LinhaDoFonte.Match(linha.TrimEnd());
                if (fonte.Success) nome += ":" + fonte.Groups[2].Value;
                if (metodos.Contains(nome)) continue;
                metodos.Add(nome);
                if (metodos.Count == MetodosNaPilha) break;
            }
            return string.Join(" < ", metodos);
        }

        private static (Regex, string, bool) Sinal(string marca, string frase, bool faltouMemoria = false) =>
            (new Regex(marca, Modo | RegexOptions.IgnoreCase), frase, faltouMemoria);
    }
}
