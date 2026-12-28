using System;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;

namespace TribunalZureta
{
    /// <summary>
    /// Liga e desliga juntos a LLM, a voz e o ouvido de um idioma. Trocar de idioma exige outro motor.
    /// A voz e o ouvido também entram e saem sozinhos, sem mexer na LLM.
    /// Sem a LLM não há jogo; sem voz ou ouvido, joga-se por texto.
    /// </summary>
    public sealed class MotorDeIA : IDisposable
    {
        private readonly ArquivosDeIA _arquivos;
        private readonly string _pastaDeControle;
        private readonly object _trava = new object();
        private ServidorLlm _llm;
        private readonly SobDemanda<ServidorVoz> _voz;
        private readonly SobDemanda<IReconhecimentoDeVoz> _ouvido;
        private readonly CancellationTokenSource _fim = new CancellationTokenSource();
        private bool _descartado;

        /// <param name="pastaDeControle">Pasta gravável do jogo; ver <see cref="ServidorLocal"/>.</param>
        public MotorDeIA(ArquivosDeIA arquivos, Idioma idioma, string pastaDeControle)
        {
            _arquivos = arquivos ?? throw new ArgumentNullException(nameof(arquivos));
            _pastaDeControle = pastaDeControle ?? throw new ArgumentNullException(nameof(pastaDeControle));
            Idioma = idioma;
            _ouvido = new SobDemanda<IReconhecimentoDeVoz>(() => new ReconhecimentoSherpa(_arquivos), FalhaEsperada);
            _voz = new SobDemanda<ServidorVoz>(AbrirVoz, FalhaEsperada);
        }

        public Idioma Idioma { get; }

        public ILinguagem Llm => _llm;
        /// <summary>Null para quem joga com o volume da voz no zero ou se ela falhou; ver <see cref="ErroDaVoz"/>.</summary>
        public ISinteseDeVoz Voz => _voz.Parte;
        /// <summary>Null para quem joga por texto ou se o ouvido falhou; ver <see cref="ErroDoOuvido"/>.</summary>
        public IReconhecimentoDeVoz Ouvido => _ouvido.Parte;

        public Exception ErroDaVoz => _voz.Erro;
        public Exception ErroDoOuvido => _ouvido.Erro;

        /// <summary>Ids dos processos ligados, para medir memória.</summary>
        public int PidDaLlm => _llm?.Pid ?? 0;
        public int PidDaVoz => _voz.Parte?.Pid ?? 0;

        /// <summary>Carrega tudo ao mesmo tempo e aquece os modelos, para a primeira resposta não demorar.</summary>
        /// <param name="comOuvido">Falso para quem joga por texto: poupa cerca de 1 GB de RAM.</param>
        /// <param name="comVoz">Falso para quem deixou o volume da voz no zero: poupa cerca de 1,5 GB de RAM.</param>
        public async Task LigarAsync(CancellationToken cancelar, bool comOuvido = true, bool comVoz = true)
        {
            try
            {
                using (cancelar.Register(_fim.Cancel))
                    await Task.WhenAll(LigarLlmAsync(cancelar), PedirVozAsync(comVoz), PedirOuvidoAsync(comOuvido)).ConfigureAwait(false);
            }
            catch
            {
                Dispose();
                throw;
            }
        }

        /// <summary>Carrega ou solta só o ouvido, sem mexer na LLM nem na voz. Se ele falhar, o motivo fica em <see cref="ErroDoOuvido"/>.</summary>
        public Task PedirOuvidoAsync(bool ligado) => _ouvido.PedirAsync(ligado);

        /// <summary>
        /// Carrega ou solta só a voz. Se ela falhar, o motivo fica em <see cref="ErroDaVoz"/>. Não solte no meio de uma fala: ela seria cortada.
        /// </summary>
        public Task PedirVozAsync(bool ligada) => _voz.PedirAsync(ligada);

        public void Dispose()
        {
            lock (_trava)
            {
                _descartado = true;
                _llm?.Dispose();
            }
            _fim.Cancel(); // a voz que ainda está abrindo
            _voz.Dispose();
            _ouvido.Dispose();
        }

        private async Task LigarLlmAsync(CancellationToken cancelar)
        {
            var llm = Guardar(new ServidorLlm(_arquivos, Idioma, _pastaDeControle), s => _llm = s);
            await llm.LigarAsync(cancelar).ConfigureAwait(false);
            // Na primeira vez no PC, o driver da GPU compila os shaders em uso, o que custa alguns segundos. Melhor na tela de carregamento.
            var instrucoes = new Mensagem(Autor.Sistema, string.Join(" ", Enumerable.Repeat("Este tribunal julga crimes absurdos.", 150)));
            foreach (var avulsa in new[] { false, true, false })
            {
                await llm.GerarAsync(new[] { instrucoes, new Mensagem(Autor.Jogador, "Está aberta a sessão?") },
                    new OpcoesDeGeracao { MaxTokens = 8, Avulsa = avulsa }, _ => true, cancelar).ConfigureAwait(false);
            }
        }

        // Bloqueia, mas fora da thread principal: ver SobDemanda.
        private ServidorVoz AbrirVoz()
        {
            var voz = new ServidorVoz(_arquivos, _pastaDeControle);
            try
            {
                voz.LigarAsync(_fim.Token).GetAwaiter().GetResult();
                return voz;
            }
            catch
            {
                voz.Dispose();
                throw;
            }
        }

        private T Guardar<T>(T parte, Action<T> guardar) where T : IDisposable
        {
            lock (_trava)
            {
                if (!_descartado)
                {
                    guardar(parte);
                    return parte;
                }
            }
            parte.Dispose();
            throw new ObjectDisposedException(nameof(MotorDeIA));
        }

        // DllNotFoundException: a biblioteca do ouvido não existe para este sistema.
        private static bool FalhaEsperada(Exception e) => e is FalhaDeMotorException || e is DllNotFoundException || e is BadImageFormatException;
    }
}
