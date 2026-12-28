using System;
using System.ComponentModel;
using System.Diagnostics;
using System.IO;
using System.Threading;
using System.Threading.Tasks;

namespace TribunalZureta
{
    /// <summary>Pergunta ao llama-server que placas ele vê, sem carregar modelo nenhum. Leva uns 0,1 s.</summary>
    public static class PerguntaDasPlacas
    {
        private const int Limite = 3000; // ms; um driver travado não pode segurar a carga da IA

        /// <summary>Não lança erro: se algo falhar ou demorar, devolve <see cref="PlacasDaIA.SemResposta"/>, e a IA liga como sempre.</summary>
        public static async Task<PlacasDaIA> PerguntarAsync(ArquivosDeIA arquivos, CancellationToken cancelar)
        {
            // Abrir um processo pode demorar, e quem chama é a thread do jogo.
            var pergunta = Task.Run(() => Perguntar(arquivos.ServidorLlm, cancelar));
            // Um programa preso no driver pode nem morrer: quem espera segue sem ele.
            var primeira = await Task.WhenAny(pergunta, Task.Delay(Limite + 1000)).ConfigureAwait(false);
            return primeira == pergunta ? await pergunta.ConfigureAwait(false) : PlacasDaIA.SemResposta;
        }

        private static PlacasDaIA Perguntar(string programa, CancellationToken cancelar)
        {
            try
            {
                var inicio = new ProcessStartInfo(programa, "--list-devices")
                {
                    UseShellExecute = false,
                    CreateNoWindow = true,
                    RedirectStandardOutput = true,
                    RedirectStandardError = true,
                    WorkingDirectory = Path.GetDirectoryName(programa) ?? ""
                };
                using var processo = Process.Start(inicio);
                using var desistir = cancelar.Register(() => Matar(processo));
                var saida = processo.StandardOutput.ReadToEndAsync();
                _ = processo.StandardError.ReadToEndAsync(); // sem ninguém lendo, um driver falador enche o cano e trava o programa
                if (processo.WaitForExit(Limite) && saida.Wait(Limite)) return PlacasDaIA.Ler(saida.Result);
                Matar(processo);
            }
            catch (Exception e) when (e is Win32Exception || e is InvalidOperationException || e is IOException || e is AggregateException || e is ArgumentException)
            {
                // Falta o arquivo, a permissão...: quem explica ao jogador é a carga da LLM, logo depois.
            }
            return PlacasDaIA.SemResposta;
        }

        private static void Matar(Process processo)
        {
            try { processo.Kill(); }
            catch (Exception e) when (e is InvalidOperationException || e is Win32Exception) { /* Já tinha fechado. */ }
        }
    }
}
