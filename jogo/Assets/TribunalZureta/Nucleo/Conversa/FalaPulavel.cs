using System;
using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;

namespace TribunalZureta
{
    /// <summary>
    /// A voz de uma resposta, que o jogador pode calar sem perder o texto: o que já estava pronto aparece de uma vez, e o que a LLM ainda
    /// escrever vai direto para a tela. Nada aqui para a LLM.
    /// </summary>
    internal sealed class FalaPulavel : IDisposable
    {
        private readonly object _trava = new object();
        private readonly CancellationTokenSource _voz = new CancellationTokenSource();
        private readonly List<Action> _mostrar = new List<Action>();
        private readonly Locutor _locutor;
        private bool _pulada, _acabou;

        /// <param name="locutor">Null quando se joga lendo: aí não há o que calar.</param>
        public FalaPulavel(Locutor locutor) => _locutor = locutor;

        /// <param name="mostrar">Põe a frase na tela. Pode ser chamado mais de uma vez; só a primeira pode valer.</param>
        public async Task DizerAsync(string frase, Voz voz, float pausa, Action mostrar, CancellationToken parar)
        {
            parar.ThrowIfCancellationRequested();
            lock (_trava)
            {
                if (_pulada)
                {
                    mostrar();
                    return;
                }
                _mostrar.Add(mostrar);
            }
            using (var sinal = CancellationTokenSource.CreateLinkedTokenSource(parar, _voz.Token))
            {
                try { await _locutor.DizerAsync(frase, voz, pausa, mostrar, sinal.Token).ConfigureAwait(false); }
                // A voz foi calada de propósito: o que ela disser depois disso não é defeito.
                catch (Exception) when (Pulada && !parar.IsCancellationRequested) { }
            }
            if (Pulada) _locutor.Calar(); // ela podia estar escrevendo quando o jogador pulou
        }

        public void Pular()
        {
            if (_locutor == null) return;
            // Dentro da trava, para a frase seguinte não passar na frente das que esperavam a voz.
            lock (_trava)
            {
                if (_pulada || _acabou) return;
                _pulada = true;
                _locutor.Calar();
                foreach (var mostrar in _mostrar) mostrar();
                _voz.Cancel();
            }
        }

        public void Dispose()
        {
            // O sinal da voz fica com o coletor: sem relógio, ele não prende nada, e soltá-lo aqui poderia cair no meio de um Pular.
            lock (_trava) _acabou = true;
        }

        private bool Pulada { get { lock (_trava) return _pulada; } }
    }
}
