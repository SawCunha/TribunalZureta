using System;
using System.Collections.Concurrent;
using System.Threading;
using System.Threading.Tasks;
using SherpaOnnx;

namespace TribunalZureta
{
    /// <summary>
    /// Ouvido na CPU: o Nemotron transcreve enquanto o jogador fala, e o Silero percebe se há voz e quando ela acaba.
    /// </summary>
    public sealed class ReconhecimentoSherpa : IReconhecimentoDeVoz, IDisposable
    {
        public const int Taxa = 16000;
        private const int JanelaVad = 512;
        private const float SilencioFinal = 0.9f;
        // Sem ele, o modelo perde a primeira palavra de quem fala assim que aperta o botão (medido: 5 erros em 29 palavras viram 0).
        private const float SilencioInicial = 0.3f;

        private readonly OnlineRecognizer _modelo;
        private readonly VoiceActivityDetector _vad;
        // Protege a memória nativa: ninguém libera o modelo enquanto outra thread o usa.
        private readonly object _trava = new object();
        private bool _descartado;
        private int _ouvindo;

        /// <summary>Carrega cerca de 700 MB: chame fora da thread principal.</summary>
        public ReconhecimentoSherpa(ArquivosDeIA arquivos, int threads = 4)
        {
            // O código nativo derruba o jogo se um arquivo faltar.
            ArquivosDeIA.Conferir(arquivos.DoOuvido());

            var config = new OnlineRecognizerConfig();
            config.FeatConfig.SampleRate = Taxa;
            config.FeatConfig.FeatureDim = 80;
            config.ModelConfig.Transducer.Encoder = arquivos.Ouvido("encoder.int8.onnx");
            config.ModelConfig.Transducer.Decoder = arquivos.Ouvido("decoder.int8.onnx");
            config.ModelConfig.Transducer.Joiner = arquivos.Ouvido("joiner.int8.onnx");
            config.ModelConfig.Tokens = arquivos.Ouvido("tokens.txt");
            config.ModelConfig.NumThreads = threads;
            _modelo = new OnlineRecognizer(config);

            var vad = new VadModelConfig();
            vad.SileroVad.Model = arquivos.Vad;
            vad.SileroVad.MaxSpeechDuration = 60;
            // A espera de verdade é a SilencioFinal; o padrão somaria mais 0,5 s.
            vad.SileroVad.MinSilenceDuration = 0.1f;
            vad.SampleRate = Taxa;
            _vad = new VoiceActivityDetector(vad, 60);
        }

        public IEscuta Escutar(Idioma idioma)
        {
            if (Interlocked.Exchange(ref _ouvindo, 1) == 1) throw new InvalidOperationException("Já existe uma escuta aberta.");
            lock (_trava)
            {
                if (_descartado) throw new ObjectDisposedException(nameof(ReconhecimentoSherpa));
                _vad.Reset();
                var fluxo = _modelo.CreateStream();
                fluxo.SetOption("language", idioma == Idioma.Ingles ? "en-US" : idioma == Idioma.Espanhol ? "es-US" : "pt-BR");
                fluxo.AcceptWaveform(Taxa, new float[(int)(SilencioInicial * Taxa)]);
                return new Escuta(this, fluxo);
            }
        }

        public void Dispose()
        {
            lock (_trava)
            {
                if (_descartado) return;
                _descartado = true;
                _modelo.Dispose();
                _vad.Dispose();
            }
        }

        private sealed class Escuta : IEscuta
        {
            private readonly ReconhecimentoSherpa _dono;
            private readonly OnlineStream _fluxo;
            private readonly BlockingCollection<float[]> _fila = new BlockingCollection<float[]>();
            private readonly Task<string> _trabalho;
            private readonly float[] _janela = new float[JanelaVad];
            private int _naJanela;
            private int _amostrasEmSilencio;
            private volatile bool _abandonada;
            private volatile bool _falou;
            private volatile bool _fimDaFala;
            private volatile string _parcial = "";

            public Escuta(ReconhecimentoSherpa dono, OnlineStream fluxo)
            {
                _dono = dono;
                _fluxo = fluxo;
                _trabalho = Task.Factory.StartNew(Transcrever, CancellationToken.None, TaskCreationOptions.LongRunning, TaskScheduler.Default);
            }

            public string Parcial => _parcial;
            public bool Falou => _falou;
            public bool FimDaFala => _fimDaFala;

            public void Receber(float[] amostras)
            {
                if (!_fila.IsAddingCompleted) _fila.Add((float[])amostras.Clone());
            }

            public async Task<string> TerminarAsync(CancellationToken cancelar)
            {
                _fila.CompleteAdding();
                using (cancelar.Register(() => _abandonada = true))
                {
                    var texto = await _trabalho.ConfigureAwait(false);
                    cancelar.ThrowIfCancellationRequested();
                    return texto;
                }
            }

            public void Dispose()
            {
                _abandonada = true;
                _fila.CompleteAdding();
            }

            private string Transcrever()
            {
                try
                {
                    foreach (var amostras in _fila.GetConsumingEnumerable())
                        if (!Processar(amostras, ultima: false)) return "";
                    // O silêncio empurra as últimas palavras para dentro da janela do modelo.
                    return Processar(new float[Taxa], ultima: true) && _falou ? _parcial : "";
                }
                finally
                {
                    lock (_dono._trava) _fluxo.Dispose();
                    Volatile.Write(ref _dono._ouvindo, 0);
                }
            }

            private bool Processar(float[] amostras, bool ultima)
            {
                lock (_dono._trava)
                {
                    if (_dono._descartado || _abandonada) return false;
                    Vigiar(amostras);
                    _fluxo.AcceptWaveform(Taxa, amostras);
                    if (ultima) _fluxo.InputFinished();
                }
                // Um bloco por vez, para o cancelamento e o fechamento não esperarem a fala toda.
                while (true)
                {
                    lock (_dono._trava)
                    {
                        if (_dono._descartado || _abandonada) return false;
                        if (!_dono._modelo.IsReady(_fluxo)) return true;
                        _dono._modelo.Decode(_fluxo);
                        _parcial = _dono._modelo.GetResult(_fluxo).Text.Trim();
                    }
                }
            }

            private void Vigiar(float[] amostras)
            {
                var vad = _dono._vad;
                foreach (var amostra in amostras)
                {
                    _janela[_naJanela++] = amostra;
                    if (_naJanela < JanelaVad) continue;
                    _naJanela = 0;
                    vad.AcceptWaveform(_janela);
                    while (!vad.IsEmpty()) vad.Pop();
                    if (vad.IsSpeechDetected())
                    {
                        _falou = true;
                        _amostrasEmSilencio = 0;
                    }
                    else _amostrasEmSilencio += JanelaVad;
                    _fimDaFala = _falou && _amostrasEmSilencio >= SilencioFinal * Taxa;
                }
            }
        }
    }
}
