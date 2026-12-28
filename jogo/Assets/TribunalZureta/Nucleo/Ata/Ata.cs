using System.Collections.Generic;
using System.Text.RegularExpressions;

namespace TribunalZureta
{
    /// <summary>As duas falas que vão para a ata do julgamento. Os outros dados dela já são públicos e saem direto da partida.</summary>
    public sealed class Ata
    {
        /// <summary>O que cabe na folha com letras que ainda se leem.</summary>
        public const int LetrasDoReu = 280, LetrasDoJuiz = 360;

        private static readonly Regex Invisiveis = new Regex(@"\p{Cf}", RegexOptions.CultureInvariant);
        private static readonly Regex Espacos = new Regex(@"[\s\p{Cc}\p{Zl}\p{Zp}]+", RegexOptions.CultureInvariant);

        private Ata() { }

        /// <summary>Null se nada do que o réu disse pode constar.</summary>
        public string FalaDoReu { get; private set; }

        /// <summary>Null se não há resposta anotada ou se ela não pode constar.</summary>
        public string RespostaDoJuiz { get; private set; }

        /// <summary>Quem ouviu a fala, ou null se não há fala.</summary>
        public string JuizId { get; private set; }

        /// <summary>A melhor fala que pode ser mostrada a quem não jogou, de preferência com a resposta e sem cortes.</summary>
        public static Ata Escolher(IReadOnlyList<FalaMarcante> falas, SigiloDoCaso sigilo)
        {
            bool ComResposta(FalaMarcante f) => sigilo.PodeSair(f) && sigilo.PodeSairAResposta(f);
            var melhor = FalasMarcantes.Melhor(falas, f => ComResposta(f) && Limpar(f.Texto).Length <= LetrasDoReu && Limpar(f.Resposta).Length <= LetrasDoJuiz)
                ?? FalasMarcantes.Melhor(falas, ComResposta) ?? FalasMarcantes.Melhor(falas, sigilo.PodeSair);
            if (melhor == null) return new Ata();
            return new Ata
            {
                FalaDoReu = Encurtar(Limpar(melhor.Texto), LetrasDoReu), JuizId = melhor.JuizId,
                RespostaDoJuiz = sigilo.PodeSairAResposta(melhor) ? Encurtar(Limpar(melhor.Resposta), LetrasDoJuiz) : null
            };
        }

        /// <summary>Uma linha só, sem letras invisíveis, que poderiam esconder um palavrão ou inverter o texto.</summary>
        internal static string Limpar(string texto) => Espacos.Replace(Invisiveis.Replace(texto ?? "", ""), " ").Trim();

        internal static string Encurtar(string texto, int letras)
        {
            if (texto.Length <= letras) return texto;
            var fim = texto.LastIndexOf(' ', letras - 1);
            if (fim < letras / 2) fim = char.IsHighSurrogate(texto[letras - 2]) ? letras - 2 : letras - 1; // uma palavra sem fim
            return texto.Substring(0, fim).TrimEnd(' ', ',', ';', ':', '.') + "…";
        }
    }
}
