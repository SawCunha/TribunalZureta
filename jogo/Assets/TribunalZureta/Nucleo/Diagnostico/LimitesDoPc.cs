using System;

namespace TribunalZureta
{
    public enum ResultadoDoPc
    {
        Bom,
        Lento,
        /// <summary>A LLM não coube na placa de vídeo, ou responde como se não tivesse cabido.</summary>
        NaoCabe,
        /// <summary>A LLM não abriu, por outro motivo: arquivo que falta, permissão, biblioteca...</summary>
        NaoLigou,
        /// <summary>Nenhuma placa com Vulkan: a LLM roda toda no processador, devagar demais.</summary>
        SemVulkan
    }

    /// <summary>A pergunta de medida e os limites de tempo. Ficam em Resources/Dados/conferir-pc.json, com a origem de cada número.</summary>
    public sealed class LimitesDoPc
    {
        /// <summary>Os números ainda não saíram das medições do PC mínimo.</summary>
        public bool Provisorio { get; set; }
        public string Pergunta { get; set; }
        /// <summary>Tamanho da resposta de comparação. Uma parte é o que a LLM entrega por vez, quase sempre um token.</summary>
        public int PartesPorResposta { get; set; }
        /// <summary>Quantas respostas valem, depois da primeira, que é jogada fora.</summary>
        public int Rodadas { get; set; }
        public double SegundosBom { get; set; }
        public double SegundosLento { get; set; }
        /// <summary>Uma resposta que passa disto é interrompida.</summary>
        public double SegundosDeCorte { get; set; }

        public static LimitesDoPc Ler(string json)
        {
            var limites = Json.Ler<LimitesDoPc>(json);
            if (limites == null || string.IsNullOrWhiteSpace(limites.Pergunta) || limites.PartesPorResposta < 2 || limites.Rodadas < 1 ||
                !(0 < limites.SegundosBom && limites.SegundosBom < limites.SegundosLento && limites.SegundosLento < limites.SegundosDeCorte))
                throw new FormatException("Os limites da conferência do PC estão incompletos ou fora de ordem.");
            return limites;
        }

        public ResultadoDoPc Classificar(double segundos) =>
            segundos <= SegundosBom ? ResultadoDoPc.Bom : segundos <= SegundosLento ? ResultadoDoPc.Lento : ResultadoDoPc.NaoCabe;
    }
}
