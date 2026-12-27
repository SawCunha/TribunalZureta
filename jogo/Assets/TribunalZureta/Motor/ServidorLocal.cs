using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Globalization;
using System.IO;
using System.Net;
using System.Net.Http;
using System.Net.Http.Headers;
using System.Net.Sockets;
using System.Security.Cryptography;
using System.Text;
using System.Threading;
using System.Threading.Tasks;

namespace TribunalZureta
{
    /// <summary>
    /// Um servidor de IA em processo separado, só neste PC e com chave sorteada.
    /// Sobe no primeiro uso e, se cair, sobe de novo no pedido seguinte.
    /// </summary>
    internal sealed class ServidorLocal : IDisposable
    {
        private static readonly TimeSpan TempoParaLigar = TimeSpan.FromSeconds(180);
        private static readonly TimeSpan TempoSemResposta = TimeSpan.FromSeconds(30);
        private const int LinhasDeLog = 30;

        // Um só para todos: criar um por pedido esgota as portas. Sem proxy: o endereço é sempre este PC.
        private static readonly HttpClient Http = new HttpClient(new HttpClientHandler { UseProxy = false }) { Timeout = Timeout.InfiniteTimeSpan };

        private readonly string _nome;
        private readonly string _programa;
        private readonly string _caminhoSaude;
        private readonly string _variavelDaChave;
        private readonly string _pastaDeControle;
        private readonly Func<int, IEnumerable<string>> _argumentos;
        private readonly SemaphoreSlim _ligando = new SemaphoreSlim(1, 1);
        private readonly CancellationTokenSource _fechado = new CancellationTokenSource();
        private readonly object _trava = new object();
        private readonly Queue<string> _log = new Queue<string>();

        private Process _processo;
        private string _arquivoDeControle;
        private Uri _endereco;
        private string _chave;

        /// <param name="pastaDeControle">Guarda quais processos são nossos, para encerrar os que sobrarem se o jogo travar.</param>
        public ServidorLocal(string nome, string programa, string caminhoSaude, string variavelDaChave, string pastaDeControle,
            Func<int, IEnumerable<string>> argumentos)
        {
            _nome = nome;
            _programa = programa;
            _caminhoSaude = caminhoSaude;
            _variavelDaChave = variavelDaChave;
            _pastaDeControle = pastaDeControle;
            _argumentos = argumentos;
        }

        /// <summary>Id do processo, ou 0 se estiver desligado. Para medir memória e para testes.</summary>
        public int Pid
        {
            get { lock (_trava) return _processo == null || _processo.HasExited ? 0 : _processo.Id; }
        }

        public async Task LigarAsync(CancellationToken cancelar)
        {
            await _ligando.WaitAsync(cancelar).ConfigureAwait(false);
            try
            {
                if (_endereco != null && Pid != 0) return;
                Desligar();
                using (var limite = CancellationTokenSource.CreateLinkedTokenSource(cancelar, _fechado.Token))
                {
                    limite.CancelAfter(TempoParaLigar);
                    try
                    {
                        await Task.Run(Iniciar, limite.Token).ConfigureAwait(false);
                        await EsperarProntoAsync(limite.Token).ConfigureAwait(false);
                    }
                    catch (Exception e)
                    {
                        Desligar();
                        if (!(e is OperationCanceledException)) throw;
                        cancelar.ThrowIfCancellationRequested();
                        if (_fechado.IsCancellationRequested) throw new ObjectDisposedException(_nome);
                        throw new FalhaDeMotorException($"{_nome} não ficou pronto em {TempoParaLigar.TotalSeconds:0} s.\n{UltimasLinhas()}");
                    }
                }
            }
            finally
            {
                _ligando.Release();
            }
        }

        /// <summary>Envia um pedido e entrega a resposta enquanto ela chega. Cancelar fecha a conexão, e o servidor para de gerar.</summary>
        /// <param name="ler">Lê o fluxo. A ação recebida controla o limite de espera: true recomeça a contagem, false para.</param>
        public async Task PedirAsync(string caminho, string json, Func<Stream, Action<bool>, Task> ler, CancellationToken cancelar)
        {
            await LigarAsync(cancelar).ConfigureAwait(false);
            var endereco = _endereco ?? throw new OperationCanceledException($"{_nome} foi desligado.");

            using (var vivo = CancellationTokenSource.CreateLinkedTokenSource(cancelar, _fechado.Token))
            using (var pedido = new HttpRequestMessage(HttpMethod.Post, new Uri(endereco, caminho)))
            {
                vivo.CancelAfter(TempoSemResposta);
                pedido.Headers.Authorization = new AuthenticationHeaderValue("Bearer", _chave);
                pedido.Content = new StringContent(json, Encoding.UTF8, "application/json");
                try
                {
                    using (var resposta = await Http.SendAsync(pedido, HttpCompletionOption.ResponseHeadersRead, vivo.Token).ConfigureAwait(false))
                    // O Mono nem sempre obedece ao cancelamento no meio da leitura; fechar a resposta sempre funciona.
                    using (vivo.Token.Register(resposta.Dispose))
                    {
                        if (!resposta.IsSuccessStatusCode)
                        {
                            var erro = await resposta.Content.ReadAsStringAsync().ConfigureAwait(false);
                            throw new FalhaDeMotorException($"{_nome} recusou o pedido ({(int)resposta.StatusCode}): {erro}");
                        }
                        using (var fluxo = await resposta.Content.ReadAsStreamAsync().ConfigureAwait(false))
                            await ler(fluxo, contar => vivo.CancelAfter(contar ? TempoSemResposta : Timeout.InfiniteTimeSpan)).ConfigureAwait(false);
                    }
                    // Fechar a resposta pode parecer fim normal do fluxo.
                    vivo.Token.ThrowIfCancellationRequested();
                }
                catch (Exception e) when (vivo.IsCancellationRequested)
                {
                    cancelar.ThrowIfCancellationRequested();
                    if (_fechado.IsCancellationRequested) throw new OperationCanceledException($"{_nome} foi desligado.");
                    throw new FalhaDeMotorException($"{_nome} parou de responder.", e);
                }
                catch (Exception e) when (e is HttpRequestException || e is IOException || e is SocketException || e is WebException)
                {
                    throw new FalhaDeMotorException($"{_nome} caiu durante o pedido.\n{UltimasLinhas()}", e);
                }
            }
        }

        public void Dispose()
        {
            if (!_fechado.IsCancellationRequested) _fechado.Cancel();
            Desligar();
        }

        private void Iniciar()
        {
            EncerrarOrfaos();
            var porta = PortaLivre();
            _chave = Sortear();
            var info = new ProcessStartInfo(_programa)
            {
                UseShellExecute = false,
                CreateNoWindow = true,
                RedirectStandardOutput = true,
                RedirectStandardError = true,
                WorkingDirectory = Path.GetDirectoryName(_programa)
            };
            foreach (var argumento in _argumentos(porta)) info.ArgumentList.Add(argumento);
            // Pelo ambiente, e não por argumento, a chave não aparece na lista de processos.
            info.EnvironmentVariables[_variavelDaChave] = _chave;

            var processo = new Process { StartInfo = info };
            // Alguém precisa ler a saída, senão o servidor trava quando ela enche.
            processo.OutputDataReceived += Anotar;
            processo.ErrorDataReceived += Anotar;
            lock (_trava)
            {
                if (_fechado.IsCancellationRequested) throw new OperationCanceledException();
                _log.Clear();
                try
                {
                    processo.Start();
                }
                catch (Exception e) when (e is System.ComponentModel.Win32Exception || e is InvalidOperationException)
                {
                    processo.Dispose();
                    throw new FalhaDeMotorException($"Não foi possível abrir {_programa}.", e);
                }
                _processo = processo;
            }
            processo.BeginOutputReadLine();
            processo.BeginErrorReadLine();
            AnotarControle(processo);
            _endereco = new Uri($"http://127.0.0.1:{porta}");
        }

        private async Task EsperarProntoAsync(CancellationToken cancelar)
        {
            while (true)
            {
                if (Pid == 0) throw new FalhaDeMotorException($"{_nome} fechou ao iniciar.\n{UltimasLinhas()}");
                try
                {
                    using (var pedido = new HttpRequestMessage(HttpMethod.Get, new Uri(_endereco, _caminhoSaude)))
                    {
                        pedido.Headers.Authorization = new AuthenticationHeaderValue("Bearer", _chave);
                        using (var resposta = await Http.SendAsync(pedido, cancelar).ConfigureAwait(false))
                            if (resposta.IsSuccessStatusCode) return;
                    }
                }
                catch (Exception e) when (e is HttpRequestException || e is IOException || e is WebException)
                {
                    // Ainda não abriu a porta.
                }
                await Task.Delay(100, cancelar).ConfigureAwait(false);
            }
        }

        private void Desligar()
        {
            lock (_trava)
            {
                _endereco = null;
                if (_processo != null)
                {
                    Matar(_processo);
                    _processo.Dispose();
                    _processo = null;
                }
                if (_arquivoDeControle != null) File.Delete(_arquivoDeControle);
                _arquivoDeControle = null;
            }
        }

        private static void Matar(Process processo)
        {
            try
            {
                if (processo.HasExited) return;
                processo.Kill();
                processo.WaitForExit(5000);
            }
            catch (Exception e) when (e is InvalidOperationException || e is System.ComponentModel.Win32Exception)
            {
                // Fechou sozinho nesse meio tempo.
            }
        }

        // ---- Servidores que sobraram de um jogo que travou ----

        private void AnotarControle(Process processo)
        {
            Directory.CreateDirectory(_pastaDeControle);
            using (var jogo = Process.GetCurrentProcess())
            {
                var caminho = Path.Combine(_pastaDeControle, $"servidor-{processo.Id}.pid");
                File.WriteAllLines(caminho, new[] { Identidade(processo), Identidade(jogo) });
                lock (_trava) _arquivoDeControle = caminho;
            }
        }

        private void EncerrarOrfaos()
        {
            if (!Directory.Exists(_pastaDeControle)) return;
            foreach (var caminho in Directory.GetFiles(_pastaDeControle, "servidor-*.pid"))
            {
                try
                {
                    var linhas = File.ReadAllLines(caminho);
                    if (linhas.Length < 2) { File.Delete(caminho); continue; }
                    // Se o jogo dono ainda está aberto, o servidor é dele.
                    using (var dono = Encontrar(linhas[1]))
                        if (dono != null) continue;
                    using (var servidor = Encontrar(linhas[0]))
                        if (servidor != null) Matar(servidor);
                    File.Delete(caminho);
                }
                catch (Exception e) when (e is IOException || e is UnauthorizedAccessException)
                {
                    // Outra cópia do jogo está cuidando deste arquivo.
                }
            }
        }

        // O sistema reaproveita ids de processo; a hora de início garante que é o mesmo.
        private static string Identidade(Process p) =>
            p.Id.ToString(CultureInfo.InvariantCulture) + " " + p.StartTime.ToUniversalTime().Ticks.ToString(CultureInfo.InvariantCulture);

        private static Process Encontrar(string identidade)
        {
            var partes = identidade.Split(' ');
            if (partes.Length != 2 || !int.TryParse(partes[0], out var id) || !long.TryParse(partes[1], out var inicio)) return null;
            Process processo = null;
            try
            {
                processo = Process.GetProcessById(id);
                var diferenca = Math.Abs(processo.StartTime.ToUniversalTime().Ticks - inicio);
                if (diferenca < TimeSpan.TicksPerSecond * 2 && !processo.HasExited) return processo;
            }
            catch (Exception e) when (e is ArgumentException || e is InvalidOperationException || e is System.ComponentModel.Win32Exception)
            {
                // Não existe mais, ou é de outro usuário.
            }
            processo?.Dispose();
            return null;
        }

        // ---- Apoio ----

        private void Anotar(object origem, DataReceivedEventArgs e)
        {
            if (e.Data == null) return;
            lock (_log)
            {
                _log.Enqueue(e.Data);
                if (_log.Count > LinhasDeLog) _log.Dequeue();
            }
        }

        private string UltimasLinhas()
        {
            lock (_log) return string.Join("\n", _log);
        }

        private static int PortaLivre()
        {
            var ouvinte = new TcpListener(IPAddress.Loopback, 0);
            ouvinte.Start();
            try { return ((IPEndPoint)ouvinte.LocalEndpoint).Port; }
            finally { ouvinte.Stop(); }
        }

        private static string Sortear()
        {
            var bytes = new byte[24];
            using (var sorteio = RandomNumberGenerator.Create()) sorteio.GetBytes(bytes);
            return BitConverter.ToString(bytes).Replace("-", "");
        }
    }
}
