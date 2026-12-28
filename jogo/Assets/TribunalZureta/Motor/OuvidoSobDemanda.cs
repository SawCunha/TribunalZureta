using System;
using System.Threading.Tasks;

namespace TribunalZureta
{
    /// <summary>
    /// Carrega e solta o ouvido conforme o jogador responde por voz ou por texto. Um pedido por vez: quem muda de ideia
    /// no meio do carregamento nunca fica com dois na memória, e vale o último pedido.
    /// </summary>
    public sealed class OuvidoSobDemanda : IDisposable
    {
        private readonly Func<IReconhecimentoDeVoz> _abrir;
        private readonly Func<Exception, bool> _falhaEsperada;
        private readonly object _trava = new object();
        private volatile IReconhecimentoDeVoz _ouvido;
        private Task _acertando = Task.CompletedTask;
        private bool _rodando, _pedido, _descartado;

        /// <param name="abrir">Demora: roda fora da thread principal.</param>
        /// <param name="falhaEsperada">As falhas que deixam o jogo seguir por texto, em <see cref="Erro"/>. As outras sobem para quem pediu.</param>
        public OuvidoSobDemanda(Func<IReconhecimentoDeVoz> abrir, Func<Exception, bool> falhaEsperada)
        {
            _abrir = abrir ?? throw new ArgumentNullException(nameof(abrir));
            _falhaEsperada = falhaEsperada ?? throw new ArgumentNullException(nameof(falhaEsperada));
        }

        /// <summary>Null enquanto não carrega, se ninguém pediu ou se falhou.</summary>
        public IReconhecimentoDeVoz Ouvido => _ouvido;

        /// <summary>Por que o último carregamento falhou, ou null. Pedir de novo tenta outra vez.</summary>
        public Exception Erro { get; private set; }

        /// <returns>Termina quando o último pedido foi atendido, mesmo que outro tenha chegado no meio.</returns>
        public Task PedirAsync(bool ligado)
        {
            lock (_trava)
            {
                _pedido = ligado;
                if (_rodando) return _acertando;
                if (_descartado || ligado == (_ouvido != null) && Erro == null) return Task.CompletedTask;
                _rodando = true;
                return _acertando = Task.Run(Acertar);
            }
        }

        public void Dispose()
        {
            IReconhecimentoDeVoz sobra;
            lock (_trava)
            {
                _descartado = true;
                sobra = _ouvido;
                _ouvido = null;
            }
            Soltar(sobra);
        }

        private void Acertar()
        {
            try
            {
                while (true)
                {
                    IReconhecimentoDeVoz sobra = null;
                    lock (_trava)
                    {
                        Erro = null;
                        if (_descartado || _pedido == (_ouvido != null))
                        {
                            _rodando = false;
                            return;
                        }
                        if (!_pedido)
                        {
                            sobra = _ouvido;
                            _ouvido = null;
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
                            _ouvido = novo;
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
                    if (_pedido) Erro = e; // quem já desistiu da voz não precisa saber
                }
                if (!_falhaEsperada(e)) throw;
            }
        }

        private static void Soltar(IReconhecimentoDeVoz ouvido) => (ouvido as IDisposable)?.Dispose();
    }
}
