using System;
using System.Threading.Tasks;

namespace TribunalZureta
{
    /// <summary>
    /// Carrega e solta uma parte da IA conforme as opções do jogador: o ouvido de quem fala, a voz de quem ouve. Um pedido por vez:
    /// quem muda de ideia no meio do carregamento nunca fica com duas na memória, e vale o último pedido.
    /// </summary>
    public sealed class SobDemanda<T> : IDisposable where T : class
    {
        private readonly Func<T> _abrir;
        private readonly Func<Exception, bool> _falhaEsperada;
        private readonly object _trava = new object();
        private volatile T _parte;
        private Task _acertando = Task.CompletedTask;
        private bool _rodando, _pedido, _descartado;

        /// <param name="abrir">Demora: roda fora da thread principal.</param>
        /// <param name="falhaEsperada">As falhas que deixam o jogo seguir sem esta parte, em <see cref="Erro"/>. As outras sobem para quem pediu.</param>
        public SobDemanda(Func<T> abrir, Func<Exception, bool> falhaEsperada)
        {
            _abrir = abrir ?? throw new ArgumentNullException(nameof(abrir));
            _falhaEsperada = falhaEsperada ?? throw new ArgumentNullException(nameof(falhaEsperada));
        }

        /// <summary>Null enquanto não carrega, se ninguém pediu ou se falhou.</summary>
        public T Parte => _parte;

        /// <summary>Por que o último carregamento falhou, ou null. Pedir de novo tenta outra vez.</summary>
        public Exception Erro { get; private set; }

        /// <returns>Termina quando o último pedido foi atendido, mesmo que outro tenha chegado no meio.</returns>
        public Task PedirAsync(bool ligado)
        {
            lock (_trava)
            {
                _pedido = ligado;
                if (_rodando) return _acertando;
                if (_descartado || ligado == (_parte != null) && Erro == null) return Task.CompletedTask;
                _rodando = true;
                return _acertando = Task.Run(Acertar);
            }
        }

        public void Dispose()
        {
            T sobra;
            lock (_trava)
            {
                _descartado = true;
                sobra = _parte;
                _parte = null;
            }
            Soltar(sobra);
        }

        private void Acertar()
        {
            try
            {
                while (true)
                {
                    T sobra = null;
                    lock (_trava)
                    {
                        Erro = null;
                        if (_descartado || _pedido == (_parte != null))
                        {
                            _rodando = false;
                            return;
                        }
                        if (!_pedido)
                        {
                            sobra = _parte;
                            _parte = null;
                        }
                    }
                    if (sobra != null)
                    {
                        Soltar(sobra);
                        continue;
                    }

                    var novo = _abrir();
                    lock (_trava)
                    {
                        if (!_descartado)
                        {
                            _parte = novo;
                            continue;
                        }
                    }
                    Soltar(novo);
                }
            }
            catch (Exception e)
            {
                lock (_trava)
                {
                    _rodando = false;
                    if (_pedido) Erro = e; // quem já desistiu dela não precisa saber
                    if (_descartado) return; // fechar o jogo derruba o que estava abrindo
                }
                if (!_falhaEsperada(e)) throw;
            }
        }

        private static void Soltar(T parte) => (parte as IDisposable)?.Dispose();
    }
}
