using System;
using System.Collections.Concurrent;
using System.IO;
using System.Threading;
using System.Threading.Tasks;
using Newtonsoft.Json;
using Newtonsoft.Json.Linq;

namespace TribunalZureta
{
    /// <summary>Voz da IA na CPU, pelo ZONOS3-Mini.</summary>
    public sealed class ServidorVoz : ISinteseDeVoz, IDisposable
    {
        private readonly ServidorLocal _servidor;
        private readonly ConcurrentDictionary<string, string> _timbres = new ConcurrentDictionary<string, string>(StringComparer.Ordinal);

        public ServidorVoz(ArquivosDeIA arquivos, string pastaDeControle)
        {
            ArquivosDeIA.Conferir(arquivos.DaVoz());
            _servidor = new ServidorLocal("Voz", arquivos.ServidorVoz, "v2/health", "ZONOS3_ACCESS_TOKEN", pastaDeControle, porta => new[]
            {
                arquivos.ModeloVoz,
                "--host", "127.0.0.1", "--port", porta.ToString(),
                // Uma fala por vez, com o menor uso de RAM medido; ver docs/tecnico/requisitos.md.
                "--cpu", "--batch", "1", "--zac-threads", "1"
            });
        }

        internal const int Taxa = 44100;

        public int TaxaDeAmostragem => Taxa;

        public int Pid => _servidor.Pid;

        public Task LigarAsync(CancellationToken cancelar) => _servidor.LigarAsync(cancelar);

        public Task SintetizarAsync(string texto, Voz voz, Func<float[], int, Task> aoReceber, CancellationToken cancelar)
        {
            var corpo = new JObject
            {
                ["text"] = texto,
                ["language"] = Codigo(voz.Idioma),
                ["stream"] = true,
                ["seed"] = voz.Semente,
                ["speaker_mode"] = "embedding",
                ["speaker_embedding_base64"] = _timbres.GetOrAdd(voz.Arquivo, LerTimbre)
            };
            if (voz.AlturaFixa != null)
            {
                // Medido na narração do caso 1: sem isto, o volume variava 11 dB de uma frase para outra.
                corpo["temperature"] = 0.45;
                corpo["condition_values"] = new JObject { ["loudness"] = -20.0, ["speaking_rate"] = 12.0 };
            }
            if (voz.Tom != null && voz.Tom.Count > 0) corpo["controls"] = JObject.FromObject(voz.Tom);

            return _servidor.PedirAsync("v2/generate", corpo.ToString(Formatting.None), async (fluxo, chegou) =>
            {
                var bytes = new byte[32768];
                var amostras = new float[bytes.Length / sizeof(float)];
                var sobra = 0;
                int lidos;
                while ((lidos = await fluxo.ReadAsync(bytes, sobra, bytes.Length - sobra, cancelar).ConfigureAwait(false)) > 0)
                {
                    // Um pedaço da rede pode acabar no meio de uma amostra.
                    var total = sobra + lidos;
                    var inteiros = total - total % sizeof(float);
                    Buffer.BlockCopy(bytes, 0, amostras, 0, inteiros);
                    sobra = total - inteiros;
                    Buffer.BlockCopy(bytes, inteiros, bytes, 0, sobra);

                    // Esperar a fila de áudio esvaziar não é demora do servidor.
                    chegou(false);
                    await aoReceber(amostras, inteiros / sizeof(float)).ConfigureAwait(false);
                    chegou(true);
                }
            }, cancelar);
        }

        public void Dispose() => _servidor.Dispose();

        private static string LerTimbre(string caminho)
        {
            try { return Convert.ToBase64String(File.ReadAllBytes(caminho)); }
            catch (Exception e) when (e is IOException || e is UnauthorizedAccessException)
            {
                throw new FalhaDeMotorException($"Não foi possível ler a voz {caminho}.", e);
            }
        }

        private static string Codigo(Idioma idioma) =>
            idioma == Idioma.Ingles ? "en_us" : idioma == Idioma.Espanhol ? "es" : "pt_br";
    }
}
