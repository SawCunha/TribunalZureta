using System;
using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;
using UnityEngine;

namespace TribunalZureta
{
    /// <summary>
    /// Toca a voz da IA enquanto ela é gerada. Volume e mixer são os do AudioSource.
    /// O objeto não pode ter outro AudioSource nem o AudioListener.
    /// </summary>
    // Usa OnAudioFilterRead, e não um AudioClip em stream, porque o clipe lê adiantado e a legenda sairia antes da voz.
    [RequireComponent(typeof(AudioSource))]
    public sealed class SaidaDeVoz : MonoBehaviour, ISaidaDeAudio
    {
        private const int Taxa = 44100;
        private const int SegundosNaFila = 20;
        private const int EsperaMs = 15;

        private struct Marca
        {
            public long Posicao;
            public Action Acao;
        }

        private readonly BufferDeAudio _fila = new BufferDeAudio(Taxa * SegundosNaFila);
        private readonly Queue<Marca> _marcas = new Queue<Marca>();

        // Só da thread de áudio.
        private float[] _bloco = new float[0];
        private double _passo;
        private double _posicao;
        private float _anterior;
        private float _atual;
        private volatile float _nivel;

        /// <summary>Volume do que está tocando, de 0 a 1: move a boca do personagem.</summary>
        public float Nivel => _nivel;

        /// <summary>Cala a voz sem perder nada: a fila para onde está, e com ela as legendas e quem espera o fim da fala.</summary>
        public bool Pausada { get => _pausada; set => _pausada = value; }

        private volatile bool _pausada;

        public bool Falando => _fila.Lido < _fila.Escrito;

        public async Task EscreverAsync(float[] amostras, int inicio, int quantidade, CancellationToken cancelar)
        {
            while (true)
            {
                cancelar.ThrowIfCancellationRequested();
                var n = _fila.Escrever(amostras, inicio, quantidade);
                inicio += n;
                quantidade -= n;
                if (quantidade == 0) return;
                await Task.Delay(EsperaMs, cancelar).ConfigureAwait(false);
            }
        }

        public void Marcar(Action acao)
        {
            lock (_marcas) _marcas.Enqueue(new Marca { Posicao = _fila.Escrito, Acao = acao });
        }

        public async Task EsperarFimAsync(CancellationToken cancelar)
        {
            while (true)
            {
                cancelar.ThrowIfCancellationRequested();
                bool semMarcas;
                lock (_marcas) semMarcas = _marcas.Count == 0;
                if (semMarcas && !Falando) return;
                await Task.Delay(EsperaMs, cancelar).ConfigureAwait(false);
            }
        }

        public void Limpar()
        {
            lock (_marcas) _marcas.Clear();
            _fila.Limpar();
        }

        private void Awake()
        {
            _passo = Taxa / (double)AudioSettings.outputSampleRate;
            AudioSettings.OnAudioConfigurationChanged += TrocouDeSaida;
            GetComponent<AudioSource>().Play();
        }

        private void OnDestroy() => AudioSettings.OnAudioConfigurationChanged -= TrocouDeSaida;

        // Trocar de fone para caixa de som pode mudar a taxa e para os AudioSource.
        private void TrocouDeSaida(bool dispositivoMudou)
        {
            _passo = Taxa / (double)AudioSettings.outputSampleRate;
            GetComponent<AudioSource>().Play();
        }

        private void Update()
        {
            while (true)
            {
                Action acao;
                lock (_marcas)
                {
                    if (_marcas.Count == 0 || _marcas.Peek().Posicao > _fila.Lido) return;
                    acao = _marcas.Dequeue().Acao;
                }
                acao();
            }
        }

        private void OnAudioFilterRead(float[] dados, int canais)
        {
            var passo = _passo;
            if (passo <= 0) return;
            if (_pausada)
            {
                Array.Clear(dados, 0, dados.Length);
                _nivel = 0f;
                return;
            }
            var quadros = dados.Length / canais;
            // Quantas amostras de 44,1 kHz cabem neste bloco da placa de som.
            var necessarias = (int)(_posicao + quadros * passo);
            // Só aloca quando o tamanho do bloco muda; na prática, alterna entre dois tamanhos vizinhos.
            if (_bloco.Length != necessarias) _bloco = Bloco(necessarias);
            _fila.Ler(_bloco);

            var lidas = 0;
            var energia = 0f;
            for (var q = 0; q < quadros; q++)
            {
                var valor = _anterior + (_atual - _anterior) * (float)_posicao;
                energia += valor * valor;
                for (var c = 0; c < canais; c++) dados[q * canais + c] = valor;
                _posicao += passo;
                while (_posicao >= 1)
                {
                    _posicao -= 1;
                    _anterior = _atual;
                    _atual = lidas < _bloco.Length ? _bloco[lidas++] : 0;
                }
            }
            _nivel = Mathf.Sqrt(energia / quadros);
        }

        private readonly Dictionary<int, float[]> _blocos = new Dictionary<int, float[]>();

        private float[] Bloco(int tamanho)
        {
            if (!_blocos.TryGetValue(tamanho, out var bloco)) _blocos[tamanho] = bloco = new float[tamanho];
            return bloco;
        }
    }
}
