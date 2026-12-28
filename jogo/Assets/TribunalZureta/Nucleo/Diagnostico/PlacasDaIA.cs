using System;
using System.Collections.Generic;
using System.Globalization;
using System.Text.RegularExpressions;

namespace TribunalZureta
{
    public sealed class PlacaDaIA
    {
        public PlacaDaIA(string nome, long totalMb, long livreMb)
        {
            Nome = nome;
            TotalMb = totalMb;
            LivreMb = livreMb;
        }

        public string Nome { get; }
        public long TotalMb { get; }
        /// <summary>Memória de vídeo que sobrava antes de a IA carregar.</summary>
        public long LivreMb { get; }
    }

    /// <summary>As placas de vídeo que o llama-server disse poder usar. Sem resposta, nada se conclui: o jogo segue como se não tivesse perguntado.</summary>
    public sealed class PlacasDaIA
    {
        public static readonly PlacasDaIA SemResposta = new PlacasDaIA(false, Array.Empty<PlacaDaIA>());

        private const RegexOptions Modo = RegexOptions.CultureInvariant | RegexOptions.Multiline;
        private static readonly Regex Titulo = new Regex(@"^Available devices:\s*$", Modo);
        private static readonly Regex Nenhuma = new Regex(@"^\s*\(none\)\s*$", Modo);
        // "  Vulkan0: NVIDIA GeForce RTX 5060 (8151 MiB, 1336 MiB free)". O nome pode ter parênteses: "AMD Radeon RX 6600 (RADV NAVI23)".
        private static readonly Regex Placa = new Regex(@"^\s*\w+\d+: (.+) \((\d{1,9}) MiB, (\d{1,9}) MiB free\)\s*$", Modo);

        private PlacasDaIA(bool respondeu, IReadOnlyList<PlacaDaIA> placas)
        {
            Respondeu = respondeu;
            Placas = placas;
        }

        public bool Respondeu { get; }
        public IReadOnlyList<PlacaDaIA> Placas { get; }

        /// <summary>A LLM vai rodar toda no processador.</summary>
        public bool SemVulkan => Respondeu && Placas.Count == 0;

        /// <param name="saida">O que "llama-server --list-devices" escreveu.</param>
        public static PlacasDaIA Ler(string saida)
        {
            var titulo = Titulo.Match(saida ?? "");
            if (!titulo.Success) return SemResposta;
            var lista = saida.Substring(titulo.Index + titulo.Length);
            var placas = new List<PlacaDaIA>();
            foreach (Match placa in Placa.Matches(lista))
                placas.Add(new PlacaDaIA(placa.Groups[1].Value.Trim(), Numero(placa.Groups[2].Value), Numero(placa.Groups[3].Value)));
            // Um formato que mudou não pode virar "sem placa": só vale o que o programa disse com todas as letras.
            return placas.Count > 0 || Nenhuma.IsMatch(lista) ? new PlacasDaIA(true, placas) : SemResposta;
        }

        /// <summary>
        /// Outros programas ocupam a memória de vídeo agora: a placa comporta o modelo, mas não no que está livre, e parte dele vai para o processador.
        /// Só com o peso do modelo, a conta é otimista: verdadeiro é certeza; falso, não.
        /// </summary>
        public bool OcupadaPara(long bytesDoModelo)
        {
            long total = 0, livre = 0;
            foreach (var placa in Placas)
            {
                total += placa.TotalMb;
                livre += placa.LivreMb;
            }
            var modelo = bytesDoModelo / (1024 * 1024);
            return modelo > 0 && livre < modelo && modelo <= total;
        }

        private static long Numero(string texto) => long.Parse(texto, CultureInfo.InvariantCulture);
    }
}
