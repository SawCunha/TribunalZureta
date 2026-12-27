using System;
using System.Threading;

namespace TribunalZureta
{
    /// <summary>
    /// Fila circular entre quem gera a voz e a thread de áudio. Sem trava e sem alocação, para o som nunca engasgar.
    /// Vale para uma thread escrevendo e uma lendo.
    /// </summary>
    public sealed class BufferDeAudio
    {
        private readonly float[] _dados;
        private long _escrito;
        private long _lido;
        private long _descartarAte;

        public BufferDeAudio(int capacidade) => _dados = new float[capacidade];

        public long Escrito => Volatile.Read(ref _escrito);
        public long Lido => Volatile.Read(ref _lido);

        /// <summary>Copia o que couber e devolve quantas amostras entraram.</summary>
        public int Escrever(float[] origem, int inicio, int quantidade)
        {
            var escrito = _escrito;
            var livre = _dados.Length - (int)(escrito - Volatile.Read(ref _lido));
            var n = Math.Min(quantidade, livre);
            var posicao = (int)(escrito % _dados.Length);
            var ateOFim = Math.Min(n, _dados.Length - posicao);
            Array.Copy(origem, inicio, _dados, posicao, ateOFim);
            Array.Copy(origem, inicio + ateOFim, _dados, 0, n - ateOFim);
            Volatile.Write(ref _escrito, escrito + n);
            return n;
        }

        /// <summary>Preenche todo o destino; onde faltar áudio, entra silêncio.</summary>
        public int Ler(float[] destino)
        {
            var lido = Math.Max(_lido, Volatile.Read(ref _descartarAte));
            var n = (int)Math.Min(destino.Length, Volatile.Read(ref _escrito) - lido);
            var posicao = (int)(lido % _dados.Length);
            var ateOFim = Math.Min(n, _dados.Length - posicao);
            Array.Copy(_dados, posicao, destino, 0, ateOFim);
            Array.Copy(_dados, 0, destino, ateOFim, n - ateOFim);
            Array.Clear(destino, n, destino.Length - n);
            Volatile.Write(ref _lido, lido + n);
            return n;
        }

        /// <summary>Joga fora o que ainda não tocou. O espaço é liberado na próxima leitura.</summary>
        public void Limpar() => Volatile.Write(ref _descartarAte, Volatile.Read(ref _escrito));
    }
}
