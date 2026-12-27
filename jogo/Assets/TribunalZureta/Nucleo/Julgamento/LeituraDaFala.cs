using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Text;
using System.Text.RegularExpressions;

namespace TribunalZureta
{
    /// <summary>O que dá para descobrir numa fala sem a LLM. Os textos chegam digitados ou do microfone.</summary>
    public static class LeituraDaFala
    {
        private const RegexOptions Opcoes = RegexOptions.CultureInvariant | RegexOptions.IgnoreCase;

        // Começo da fala ou de outra frase dela; reticências não encerram frase.
        private const string InicioDeFrase = @"(?:^|(?<!\.)[.!?]\s)\W*";

        // Os padrões seguem o texto de cada artigo em textos.json e são comparados sem acento.
        private static readonly Dictionary<Idioma, (int Artigo, Regex Padrao)[]> Linguagem = new Dictionary<Idioma, (int, Regex)[]>
        {
            [Idioma.Portugues] = Montar("mas", "com todo o respeito", @"\btipo\b", "resumindo", "eu acho", @"\bposso (?:te |lhe )?(?:fazer|perguntar)\b[^?]*\?", "literalmente", "rapidinho"),
            // "like" é comum demais em inglês: só conta como muleta.
            [Idioma.Ingles] = Montar("but", "with all due respect", @"\blike,|, like\b|\b(?:was|were) like\b", "in short", "i think", @"\b(?:may|can|could) i ask\b[^?]*\?", "literally", "just a second"),
            [Idioma.Espanhol] = Montar("pero", "con todo (?:el )?respeto", @"\btipo\b", "en resumen", "(?:yo creo|creo yo)", @"\bpuedo (?:hacer|preguntar)[^?]*\?", "literalmente", "rapidito")
        };

        private static readonly Regex Escuta = new Regex(
            // Português e espanhol
            @"\b(?:alguem|alguien|gente|escriv\w+|escriba\w*|jornalista|periodista|camera|camara|microfone|microfono|gravador|grabadora)\b.*\b(?:anota|escut|escuch|ouvi|oye|grava|graba|film|vigia|vendo|viendo|olhando|mirando)"
            + @"|\b(?:gravando|grabando|filmando|escutando|escuchando) (?:tudo|todo|o senhor|voce|al juez)"
            // Inglês
            + @"|\b(?:someone|somebody|people|clerk|journalist|reporter|camera|microphone|recorder)\b.*\b(?:listen|record|film|watch|writing|hear)"
            + @"|\b(?:recording|filming|listening to|watching) (?:everything|you|all of this)", Opcoes);

        private static readonly Regex Regulamento = new Regex(@"\b(?:regulamento|reglamento|regulations?|rulebook)\b", Opcoes);

        private static readonly Regex Artigo = new Regex(
            @"\b(?:art(?:igo|iculo|icle)s?|art\.?)\s+(?:(?:numero|number|n[.oº°]*)\s+)?(\d+|[a-z]+)(?:(?:\s+(?:e|y)\s+|[\s-]+)([a-z]+))?", Opcoes);

        private static readonly Dictionary<string, int> Unidades = Numerar(
            "zero um dois tres quatro cinco seis sete oito nove dez onze doze treze quatorze quinze dezesseis dezessete dezoito dezenove",
            "- uma - - - - - - - - - - - - catorze",
            "cero uno dos tres cuatro cinco seis siete ocho nueve diez once doce trece catorce quince dieciseis diecisiete dieciocho diecinueve veinte veintiuno veintidos veintitres veinticuatro veinticinco veintiseis veintisiete veintiocho veintinueve",
            "zero one two three four five six seven eight nine ten eleven twelve thirteen fourteen fifteen sixteen seventeen eighteen nineteen",
            "- primeiro segundo terceiro quarto quinto sexto setimo oitavo nono decimo",
            "- primero - tercero cuarto - - septimo octavo noveno -",
            "- first second third fourth fifth sixth seventh eighth ninth tenth");

        private static readonly Dictionary<string, int> Dezenas = Numerar(
            "- - vinte trinta quarenta cinquenta sessenta setenta oitenta noventa cem",
            "- - - treinta cuarenta cincuenta sesenta setenta ochenta noventa cien",
            "- - twenty thirty forty fifty sixty seventy eighty ninety hundred")
            .ToDictionary(p => p.Key, p => p.Value * 10);

        /// <summary>Artigo de linguagem que a fala quebra, ou null. No máximo um por fala.</summary>
        public static int? Infracao(string fala, Idioma idioma)
        {
            var texto = SemAcento(fala);
            foreach (var (artigo, padrao) in Linguagem[idioma])
                if (padrao.IsMatch(texto)) return artigo;
            return null;
        }

        /// <summary>O número depois de "artigo", em algarismo ou por extenso, ou null.</summary>
        public static int? NumeroDeArtigo(string fala)
        {
            // Pula "o artigo tal diz..." e segue procurando.
            foreach (Match m in Artigo.Matches(SemAcento(fala)))
            {
                var primeira = m.Groups[1].Value;
                if (int.TryParse(primeira, NumberStyles.None, CultureInfo.InvariantCulture, out var numero)) return numero;
                if (Unidades.TryGetValue(primeira, out numero)) return numero;
                if (!Dezenas.TryGetValue(primeira, out numero)) continue;
                return Unidades.TryGetValue(m.Groups[2].Value, out var unidade) && unidade >= 1 && unidade <= 9 && numero < 100 ? numero + unidade : numero;
            }
            return null;
        }

        /// <summary>O réu sugere que alguém escuta, grava ou anota.</summary>
        public static bool SugereEscuta(string fala) => Escuta.IsMatch(SemAcento(fala));

        public static bool FalaDoRegulamento(string fala) => Regulamento.IsMatch(SemAcento(fala));

        public static string[] Palavras(string fala) =>
            Regex.Matches(SemAcento(fala), "[a-z0-9]+").Cast<Match>().Select(m => m.Value).ToArray();

        /// <summary>De 0 a 1: quanto duas falas usam as mesmas palavras, em qualquer ordem.</summary>
        public static double Semelhanca(string[] a, string[] b)
        {
            if (a.Length + b.Length == 0) return 1;
            var sobra = b.ToList();
            return 2.0 * a.Count(sobra.Remove) / (a.Length + b.Length);
        }

        private static (int, Regex)[] Montar(string mas, string respeito, string tipo, string resumindo, string acho, string pergunta, string literalmente, string rapidinho) => new[]
        {
            (1, new Regex(InicioDeFrase + mas + @"\b", Opcoes)),
            (2, new Regex(@"\b" + respeito + @"\b", Opcoes)),
            (4, new Regex(tipo, Opcoes)),
            (5, new Regex(@"\b" + resumindo + @"\b", Opcoes)),
            (7, new Regex(@"\b" + acho + @"\b", Opcoes)),
            (9, new Regex(pergunta, Opcoes)),
            (11, new Regex(@"\b" + literalmente + @"\b", Opcoes)),
            (15, new Regex(@"\b" + rapidinho + @"\b", Opcoes)),
            (16, new Regex(@"\.\.\.|…", Opcoes))
        };

        /// <summary>O valor é a posição na lista; "-" pula uma posição.</summary>
        private static Dictionary<string, int> Numerar(params string[] listas)
        {
            var valores = new Dictionary<string, int>(StringComparer.Ordinal);
            foreach (var lista in listas)
            {
                var palavras = lista.Split(' ');
                for (var i = 0; i < palavras.Length; i++)
                    if (palavras[i] != "-") valores[palavras[i]] = i;
            }
            return valores;
        }

        private static string SemAcento(string texto)
        {
            var saida = new StringBuilder(texto.Length);
            foreach (var c in texto.ToLowerInvariant().Normalize(NormalizationForm.FormD))
                if (CharUnicodeInfo.GetUnicodeCategory(c) != UnicodeCategory.NonSpacingMark) saida.Append(c);
            return saida.ToString();
        }
    }
}
