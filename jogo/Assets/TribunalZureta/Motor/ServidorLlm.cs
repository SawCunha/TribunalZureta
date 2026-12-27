using System;
using System.Collections.Generic;
using System.IO;
using System.Text;
using System.Threading;
using System.Threading.Tasks;
using Newtonsoft.Json;
using Newtonsoft.Json.Linq;

namespace TribunalZureta
{
    /// <summary>LLM na GPU, pelo llama-server (Vulkan).</summary>
    public sealed class ServidorLlm : ILinguagem, IDisposable
    {
        private readonly ServidorLocal _servidor;

        public ServidorLlm(ArquivosDeIA arquivos, Idioma idioma, string pastaDeControle)
        {
            ArquivosDeIA.Conferir(arquivos.DaLlm(idioma));
            _servidor = new ServidorLocal("LLM", arquivos.ServidorLlm, "health", "LLAMA_API_KEY", pastaDeControle, porta => new[]
            {
                "-m", arquivos.ModeloLlm(idioma),
                // Sem "-ngl": se outro programa ocupar a GPU, o que não couber vai para a CPU. Fica lento, mas o jogo abre.
                "--fit-target", "256",
                // Dois espaços: um guarda a conversa, o outro atende perguntas avulsas sem apagar a memória dela.
                "-c", "8192", "-np", "2", "--kv-unified",
                // O padrão guardaria até 8 GB de conversas antigas na RAM.
                "--cache-ram", "0",
                "--host", "127.0.0.1", "--port", porta.ToString(),
                "--jinja", "--no-ui", "--offline"
            });
        }

        public int Pid => _servidor.Pid;

        public Task LigarAsync(CancellationToken cancelar) => _servidor.LigarAsync(cancelar);

        public Task GerarAsync(IReadOnlyList<Mensagem> mensagens, OpcoesDeGeracao opcoes, Func<string, bool> aoReceber, CancellationToken cancelar)
        {
            var lista = new JArray();
            foreach (var m in mensagens) lista.Add(new JObject { ["role"] = Funcao(m.Autor), ["content"] = m.Texto });
            var corpo = new JObject
            {
                ["messages"] = lista,
                ["stream"] = true,
                ["temperature"] = opcoes.Temperatura,
                ["top_p"] = opcoes.TopP,
                ["max_tokens"] = opcoes.MaxTokens,
                ["id_slot"] = opcoes.Avulsa ? 1 : 0,
                ["cache_prompt"] = true,
                ["chat_template_kwargs"] = new JObject { ["enable_thinking"] = false }
            };
            if (opcoes.Semente.HasValue) corpo["seed"] = opcoes.Semente.Value;
            if (opcoes.Gramatica != null) corpo["grammar"] = opcoes.Gramatica;

            return _servidor.PedirAsync("v1/chat/completions", corpo.ToString(Formatting.None), async (fluxo, chegou) =>
            {
                using (var leitor = new StreamReader(fluxo, Encoding.UTF8))
                {
                    string linha;
                    while ((linha = await leitor.ReadLineAsync().ConfigureAwait(false)) != null)
                    {
                        chegou(true);
                        if (!linha.StartsWith("data: ", StringComparison.Ordinal)) continue;
                        var dados = linha.Substring(6);
                        if (dados == "[DONE]") return;
                        // Sair daqui fecha a conexão, e o servidor para de gerar.
                        var texto = LerPedaco(dados);
                        if (!string.IsNullOrEmpty(texto) && !aoReceber(texto)) return;
                    }
                }
                cancelar.ThrowIfCancellationRequested();
                throw new FalhaDeMotorException("A resposta da LLM foi cortada.");
            }, cancelar);
        }

        public void Dispose() => _servidor.Dispose();

        private static string LerPedaco(string dados)
        {
            JObject json;
            try { json = JObject.Parse(dados); }
            catch (JsonException e) { throw new FalhaDeMotorException("A LLM enviou um JSON inválido.", e); }
            if (json["error"] != null) throw new FalhaDeMotorException("A LLM devolveu erro: " + json["error"]);
            return (string)json.SelectToken("choices[0].delta.content");
        }

        private static string Funcao(Autor autor) =>
            autor == Autor.Sistema ? "system" : autor == Autor.Ia ? "assistant" : "user";
    }
}
