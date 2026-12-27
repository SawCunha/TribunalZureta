using System;
using System.Collections.Generic;
using System.Linq;
using System.Text.RegularExpressions;

namespace TribunalZureta
{
    /// <summary>O "desvio favorito" da ficha do juiz: aumenta a chance dos desvios que combinam com ele.</summary>
    public enum Desvio { AceitarSuborno, IgnorarProvas, InventarRegras, PunirPorIrritacao }

    /// <summary>Como o juiz mexeu na ordem do julgamento. No máximo uma vez por partida; o réu sempre fala antes da sentença.</summary>
    public enum TrocaDeFase
    {
        /// <summary>A defesa final vem antes das perguntas.</summary>
        DefesaPrimeiro,
        /// <summary>Pula as perguntas que faltavam e pede logo a defesa final.</summary>
        CortarPerguntas,
        /// <summary>Do interrogatório direto para a sentença.</summary>
        PularDefesa
    }

    /// <summary>Regra que o juiz criou na hora. Vale até a sentença dele: pode ser cobrada do réu ou usada por ele.</summary>
    public sealed class RegraInventada
    {
        private const int MinLetras = 12;

        // O rótulo que a LLM às vezes põe antes do texto.
        private static readonly Regex Rotulo = new Regex(@"^(?:[\s\-–—•]*(?:nova |new |nueva )?(?:regra|rule|regla|norma)(?: nova| nueva)?(?: (?:n[º°.]* ?)?\d+)?\s*:\s*)+", RegexOptions.IgnoreCase | RegexOptions.CultureInvariant);

        internal RegraInventada(int numero, string texto) => (Numero, Texto) = (numero, texto);

        /// <summary>A partir de 1, na ordem em que surgiram.</summary>
        public int Numero { get; }
        public string Texto { get; }

        /// <summary>Quantas vezes o juiz já cobrou esta regra do réu.</summary>
        public int Cobrancas { get; internal set; }

        /// <summary>O réu já a usou a seu favor: não rende de novo.</summary>
        public bool Usada { get; internal set; }

        /// <summary>
        /// O texto vem da LLM e volta para os pedidos, a tela e o save: fica só a primeira frase, sem colchetes, aspas nem marcação.
        /// </summary>
        /// <returns>Null se não serve: curta, longa demais ou com palavrão, mesmo com o palavrão livre.</returns>
        public static string Limpar(string texto, int letras)
        {
            var frase = SeparadorDeFrases.Dividir(Rotulo.Replace(texto ?? "", "")).FirstOrDefault() ?? "";
            frase = Rotulo.Replace(Regex.Replace(frase, @"<[^>]*>|[\[\](){}<>\\*_#""“”«»]", ""), "").Trim();
            if (frase.Length > 0 && !SeparadorDeFrases.EstaCompleta(frase)) frase += ".";
            return frase.Length < MinLetras || frase.Length > letras || !FiltroDePalavrao.PodeSerDita(frase, false) ? null : frase;
        }
    }

    /// <summary>Quando o juiz sai da linha e quanto isso pesa. As chances vão do nível 1 ao 5 e seguem o nível do momento.</summary>
    public sealed class RegrasDosDesvios
    {
        public sealed class DaTroca
        {
            /// <summary>Chance por partida.</summary>
            public List<double> ChancePorNivel { get; set; }

            /// <summary>Quantas vezes mais provável é a troca que combina com o desvio favorito; as outras valem 1.</summary>
            public double PesoDoFavorito { get; set; }

            /// <summary>Falas que podem não acontecer, com todas as seguintes. Sempre depois das testemunhas.</summary>
            public List<int> FalasDoCorte { get; set; }
        }

        public sealed class DaRegra
        {
            /// <summary>Chance a cada fala do interrogatório que não é seguida de prova, assunto ou testemunha.</summary>
            public List<double> ChancePorNivel { get; set; }

            /// <summary>Multiplica a chance de quem tem "inventar regras" como desvio favorito.</summary>
            public double PesoDoFavorito { get; set; }
            public int Maximo { get; set; }

            /// <summary>Falas entre uma regra e outra, e antes da primeira.</summary>
            public int Intervalo { get; set; }

            /// <summary>Quantas vezes cada regra pode ser cobrada. A primeira só avisa.</summary>
            public int Cobrancas { get; set; }

            /// <summary>Irritação a cada cobrança depois do aviso.</summary>
            public int PesoDaQuebra { get; set; }

            /// <summary>Humor ganho quando o réu usa a regra a seu favor, uma vez por regra.</summary>
            public int ValeParaOReu { get; set; }
            public int Letras { get; set; }
        }

        public DaTroca TrocaDeFase { get; set; }
        public DaRegra RegraInventada { get; set; }

        internal bool Valido(Roteiro roteiro, int falas)
        {
            bool Chances(List<double> c) => c?.Count == RegrasDoJuiz.NivelMaximo && c.All(x => x >= 0 && x <= 1);
            var (t, r) = (TrocaDeFase, RegraInventada);
            var testemunhas = roteiro.Depoimento.Concat(roteiro.TestemunhaOculta).Max();
            return t != null && r != null && Chances(t.ChancePorNivel) && Chances(r.ChancePorNivel) && t.PesoDoFavorito >= 0 && r.PesoDoFavorito >= 0
                && t.FalasDoCorte?.Count > 0 && t.FalasDoCorte.All(f => f > testemunhas && f <= falas)
                && r.Maximo >= 0 && r.Intervalo >= 1 && r.Cobrancas >= 0 && r.PesoDaQuebra >= 0 && r.ValeParaOReu >= 0 && r.Letras >= 40;
        }
    }
}
