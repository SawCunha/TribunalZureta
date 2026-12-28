using System;
using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;

namespace TribunalZureta
{
    public readonly struct MedidaDaIA
    {
        public MedidaDaIA(double segundos, double partesPorSegundo)
        {
            Segundos = segundos;
            PartesPorSegundo = partesPorSegundo;
        }

        /// <summary>Quanto leva uma resposta do tamanho de <see cref="LimitesDoPc.PartesPorResposta"/>.</summary>
        public double Segundos { get; }
        /// <summary>Zero se nada chegou antes do corte.</summary>
        public double PartesPorSegundo { get; }
    }

    /// <summary>Mede a velocidade da LLM já ligada. O tempo de carregar o modelo não entra.</summary>
    public static class MedidorDaIA
    {
        private const int PartesMinimas = 8; // com menos, a velocidade seria um chute

        /// <param name="relogio">Segundos, contados de qualquer ponto. Precisa andar fora da thread do jogo.</param>
        /// <returns>A mediana das rodadas. A primeira resposta é descartada: nela, o driver da placa ainda pode estar se preparando.</returns>
        public static async Task<MedidaDaIA> MedirAsync(ILinguagem llm, LimitesDoPc limites, Func<double> relogio, CancellationToken cancelar)
        {
            await ResponderAsync(llm, limites, 0, relogio, cancelar).ConfigureAwait(false);
            var medidas = new List<MedidaDaIA>();
            for (var rodada = 1; rodada <= limites.Rodadas; rodada++)
            {
                var medida = await ResponderAsync(llm, limites, rodada, relogio, cancelar).ConfigureAwait(false);
                medidas.Add(medida);
                if (medida.Segundos >= limites.SegundosDeCorte) return medida; // já se sabe: repetir só faria o PC sofrer
            }
            medidas.Sort((a, b) => a.Segundos.CompareTo(b.Segundos));
            return medidas[medidas.Count / 2];
        }

        private static async Task<MedidaDaIA> ResponderAsync(ILinguagem llm, LimitesDoPc limites, int rodada, Func<double> relogio, CancellationToken cancelar)
        {
            // O número na frente impede que a LLM reaproveite a leitura da rodada anterior.
            var pergunta = new[] { new Mensagem(Autor.Jogador, $"({rodada + 1}) {limites.Pergunta}") };
            var opcoes = new OpcoesDeGeracao { Temperatura = 0, MaxTokens = limites.PartesPorResposta, Avulsa = true };
            var partes = 0;
            double comeco = relogio(), primeira = 0, ultima = 0;
            var cortada = false;
            using (var corte = CancellationTokenSource.CreateLinkedTokenSource(cancelar))
            {
                corte.CancelAfter(TimeSpan.FromSeconds(limites.SegundosDeCorte));
                try
                {
                    await llm.GerarAsync(pergunta, opcoes, _ =>
                    {
                        ultima = relogio();
                        if (partes++ == 0) primeira = ultima;
                        cortada = ultima - comeco >= limites.SegundosDeCorte;
                        return !cortada;
                    }, corte.Token).ConfigureAwait(false);
                }
                catch (OperationCanceledException) when (corte.IsCancellationRequested && !cancelar.IsCancellationRequested)
                {
                    cortada = true;
                }
            }
            cancelar.ThrowIfCancellationRequested();

            var velocidade = partes > 1 && ultima > primeira ? (partes - 1) / (ultima - primeira) : 0;
            if (cortada) return new MedidaDaIA(limites.SegundosDeCorte, velocidade);
            if (partes < PartesMinimas || velocidade <= 0) throw new FalhaDeMotorException("A resposta de medida veio curta demais.");
            // Conta feita para um tamanho fixo: um modelo que responde menos não parece mais rápido.
            return new MedidaDaIA(primeira - comeco + (limites.PartesPorResposta - 1) / velocidade, velocidade);
        }
    }
}
