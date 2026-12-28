using Newtonsoft.Json;

namespace TribunalZureta
{
    /// <summary>O que a última conferência achou. Guardada nas opções, fora do save.</summary>
    public sealed class ConferenciaDoPc
    {
        /// <summary>Placa e modelo medidos. Se um deles muda, a medida não vale mais.</summary>
        public string Chave { get; set; }
        public ResultadoDoPc Resultado { get; set; }
        /// <summary>Tempo de uma resposta curta, com a IA já aquecida. Zero se ela não ligou.</summary>
        public double Segundos { get; set; }
        public double PartesPorSegundo { get; set; }

        public static string CriarChave(string placa, string modelo) => placa + " | " + modelo;

        /// <summary>Se é preciso medir de novo. Só vale guardada a medida feita com a IA ligada, na mesma placa e no mesmo modelo.</summary>
        public static bool Falta(ConferenciaDoPc guardada, string chave) =>
            guardada == null || guardada.Resultado == ResultadoDoPc.NaoLigou || guardada.Segundos <= 0 || guardada.Chave != chave;

        public string Escrever() => Json.EscreverLinha(this);

        /// <returns>Null se não há nada guardado ou se não dá para ler: mede-se de novo.</returns>
        public static ConferenciaDoPc Ler(string texto)
        {
            if (string.IsNullOrEmpty(texto)) return null;
            try { return Json.Ler<ConferenciaDoPc>(texto); }
            catch (JsonException) { return null; }
        }
    }
}
