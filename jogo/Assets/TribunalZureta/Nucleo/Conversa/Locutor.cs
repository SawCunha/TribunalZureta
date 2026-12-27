using System;
using System.Threading;
using System.Threading.Tasks;

namespace TribunalZureta
{
    /// <summary>Fala frase a frase e insere as pausas da pontuação, que o modelo de voz não respeita sozinho.</summary>
    public sealed class Locutor
    {
        // Valores ouvidos nos testes do narrador; ver docs/tecnico/testes-ia.md.
        public const float PausaEntreFrases = 0.45f;
        public const float PausaEntreParagrafos = 0.95f;
        private const float Folga = 0.04f;
        // Em frase curta, a voz às vezes para e depois solta sílabas sem sentido. A fala normal gasta uns 0,07 s por letra.
        private const float PausaDeFim = 0.4f;
        private const float MinimoPorLetra = 0.045f;
        private static readonly char[] PausasDaFrase = { ',', ';', ':', '…', '—', '–' };

        private readonly ISinteseDeVoz _sintese;
        private readonly ISaidaDeAudio _saida;

        public Locutor(ISinteseDeVoz sintese, ISaidaDeAudio saida)
        {
            _sintese = sintese ?? throw new ArgumentNullException(nameof(sintese));
            _saida = saida ?? throw new ArgumentNullException(nameof(saida));
        }

        /// <summary>Lê um texto pronto. Linha nova separa parágrafos.</summary>
        /// <param name="aoFalar">Recebe cada frase no momento em que ela começa a ser ouvida.</param>
        public async Task NarrarAsync(string texto, Voz voz, Action<string> aoFalar, CancellationToken cancelar)
        {
            try
            {
                var pausa = 0f;
                foreach (var paragrafo in texto.Split('\n'))
                {
                    foreach (var frase in SeparadorDeFrases.Dividir(paragrafo))
                    {
                        await DizerAsync(frase, voz, pausa, () => aoFalar?.Invoke(frase), cancelar).ConfigureAwait(false);
                        pausa = PausaEntreFrases;
                    }
                    if (pausa > 0) pausa = PausaEntreParagrafos;
                }
                await EsperarFimAsync(cancelar).ConfigureAwait(false);
            }
            catch
            {
                Calar();
                throw;
            }
        }

        /// <summary>Põe uma frase na fila. Termina quando ela foi gerada, não quando foi ouvida.</summary>
        public async Task DizerAsync(string frase, Voz voz, float pausaAntes, Action aoComecar, CancellationToken cancelar)
        {
            var taxa = _sintese.TaxaDeAmostragem;
            var aparador = new AparadorDeSilencio(Amostras(Folga, taxa));
            // Com vírgula ou reticências, a pausa longa pode ser de verdade.
            if (frase.IndexOfAny(PausasDaFrase) < 0 && frase.IndexOf("..", StringComparison.Ordinal) < 0)
                aparador.EncerrarNaPausa(Amostras(PausaDeFim, taxa), Amostras(MinimoPorLetra * frase.Length, taxa));
            var disfarce = voz.Disfarcada ? new DisfarceDeVoz(taxa) : null;
            var comecou = false;

            async Task Enviar()
            {
                if (aparador.Prontas == 0) return;
                if (!comecou)
                {
                    comecou = true;
                    var silencio = new float[Amostras(pausaAntes, taxa)];
                    await _saida.EscreverAsync(silencio, 0, silencio.Length, cancelar).ConfigureAwait(false);
                    if (aoComecar != null) _saida.Marcar(aoComecar);
                }
                await _saida.EscreverAsync(aparador.Amostras, aparador.Inicio, aparador.Prontas, cancelar).ConfigureAwait(false);
            }

            await _sintese.SintetizarAsync(frase, voz, (amostras, quantidade) =>
            {
                disfarce?.Aplicar(amostras, quantidade);
                aparador.Juntar(amostras, quantidade);
                return Enviar();
            }, cancelar).ConfigureAwait(false);
            if (disfarce != null)
            {
                var sobra = new float[disfarce.Sobra];
                disfarce.Aplicar(sobra, sobra.Length);
                aparador.Juntar(sobra, sobra.Length);
                await Enviar().ConfigureAwait(false);
            }
            aparador.Terminar();
            await Enviar().ConfigureAwait(false);
            if (!comecou) throw new FalhaDeMotorException($"A voz não gerou som para: {frase}");
        }

        // Arredonda: o Mono e o .NET cortam 0,45 × 1000 de formas diferentes.
        private static int Amostras(float segundos, int taxa) => (int)Math.Round(segundos * taxa);

        public Task EsperarFimAsync(CancellationToken cancelar) => _saida.EsperarFimAsync(cancelar);

        public void Calar() => _saida.Limpar();
    }
}
