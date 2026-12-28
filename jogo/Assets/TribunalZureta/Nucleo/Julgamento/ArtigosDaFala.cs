using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Text.RegularExpressions;

namespace TribunalZureta
{
    /// <summary>Os números de artigo que o réu diz, digitados ou transcritos: "artigo 80", "artigo oitenta", "article two hundred".</summary>
    public static class ArtigosDaFala
    {
        private const RegexOptions Opcoes = RegexOptions.CultureInvariant | RegexOptions.IgnoreCase;

        // "1.200" é um número só. Por extenso, até cinco palavras: "cento e vinte e cinco".
        private const string Numero = @"(?:(?<algarismo>\d{1,3}(?:[.,]\d{3})+(?!\d)|\d+)|(?<extenso>[a-z]+(?:[\s-]+[a-z]+){0,5}))";

        // "Regra doze" é jeito comum de citar em inglês e espanhol. A palavra diz o idioma, e com ele o que é número: "once" é onze só em espanhol.
        private static readonly Regex Artigo = new Regex(
            @"\b(?:(?<pt>artigos?)|(?<es>articulos?|regla|norma)|(?<en>articles?|rule)|art\b\.?)\s+(?:(?:de )?(?:numero|number|n[.oº°]*)\s+)?(?=" + Numero + ")", Opcoes);

        // "Artigo oitenta... não, o doze": quem se corrige não repete a palavra "artigo".
        private static readonly Regex Correcao = new Regex(
            @"\G\W+(?:(?:e|y|and|ou|or|o|mas|pero|but)\W+)?(?:digo|quer dizer|quero dizer|ou melhor|melhor dizendo|alias|perdao|desculpe?|quiero decir|mejor dicho|o sea|perdon|i mean|sorry|rather|wait"
            // "Article eighty: no one..." não se corrige: o "não" pede uma pausa ou "o doze".
            + @"|(?:nao|no)(?=\s*[,.;:!…–—-]|\s+(?:(?:e|es) )?(?:o|el|la|the)\s))\W+"
            + @"(?:(?:digo|desculpe?|perdao|perdon|sorry|i mean|e|es|era|it s|it is|o|el|la|the|numero|number)\W+)*(?=" + Numero + ")", Opcoes);

        // "Artigos oitenta e doze": só no plural, para "artigo oitenta e três pombos" não virar dois.
        private static readonly Regex Lista = new Regex(@"\G(?:\s*,\s*|\s+)(?:(?:e|y|and|ou|or|o)\s+)?(?:(?:o|el|the)\s+)?(?=" + Numero + ")", Opcoes);

        // "Li o artigo oitenta vezes" conta outra coisa.
        private static readonly Regex Quantidade = new Regex(@"\G\s*(?:%|(?:vezes|veces|times|dias|days|anos|years|horas|hours|minutos|minutes|por ?cento|por ?ciento|percent)\b)", Opcoes);

        // O artigo 69 cita um que não existe: "em caso de dúvida, vale o artigo setenta".
        private static readonly Regex Duvida = new Regex(@"\b(?:duvidas?|dudas?|doubts?)\b", Opcoes);

        private const int Mil = 1000;

        private static readonly Dictionary<string, int> EmPortugues = Numerar(
            (1, "zero um dois tres quatro cinco seis sete oito nove dez onze doze treze quatorze quinze dezesseis dezessete dezoito dezenove"),
            (1, "- uma - - - - - - - - - - - - catorze"),
            (1, "- primeiro segundo terceiro quarto quinto sexto setimo oitavo nono decimo"),
            (10, "- - vinte trinta quarenta cinquenta sessenta setenta oitenta noventa cem"),
            (10, "- - vigesimo trigesimo quadragesimo quinquagesimo sexagesimo septuagesimo octogesimo nonagesimo centesimo"),
            (100, "- cento duzentos trezentos quatrocentos quinhentos seiscentos setecentos oitocentos novecentos mil"));

        private static readonly Dictionary<string, int> EmEspanhol = Numerar(
            (1, "cero uno dos tres cuatro cinco seis siete ocho nueve diez once doce trece catorce quince dieciseis diecisiete dieciocho diecinueve veinte veintiuno veintidos veintitres veinticuatro veinticinco veintiseis veintisiete veintiocho veintinueve"),
            (1, "- primero segundo tercero cuarto quinto sexto septimo octavo noveno decimo undecimo duodecimo"),
            (1, "- primer - tercer"),
            (10, "- - veinte treinta cuarenta cincuenta sesenta setenta ochenta noventa cien"),
            (10, "- - vigesimo trigesimo cuadragesimo quincuagesimo sexagesimo septuagesimo octogesimo nonagesimo centesimo"),
            (100, "- ciento doscientos trescientos cuatrocientos quinientos seiscientos setecientos ochocientos novecientos mil"));

        private static readonly Dictionary<string, int> EmIngles = Numerar(
            (1, "zero one two three four five six seven eight nine ten eleven twelve thirteen fourteen fifteen sixteen seventeen eighteen nineteen"),
            (1, "- first second third fourth fifth sixth seventh eighth ninth tenth eleventh twelfth thirteenth fourteenth fifteenth sixteenth seventeenth eighteenth nineteenth"),
            (10, "- - twenty thirty forty fifty sixty seventy eighty ninety hundred"),
            (10, "- - twentieth thirtieth fortieth fiftieth sixtieth seventieth eightieth ninetieth hundredth"),
            (1000, "- thousand"));

        // "Art." não diz o idioma. Em português primeiro, como sempre foi.
        private static readonly Dictionary<string, int> EmQualquerUm = EmPortugues.Concat(EmEspanhol).Concat(EmIngles)
            .GroupBy(p => p.Key).ToDictionary(g => g.Key, g => g.First().Value, StringComparer.Ordinal);

        /// <summary>Todos os números ditos, na ordem, inclusive os que o regulamento não tem.</summary>
        public static IReadOnlyList<int> Numeros(string fala)
        {
            var texto = LeituraDaFala.SemAcento(fala);
            var numeros = new List<int>();
            // Pula "o artigo tal diz..." e segue procurando.
            foreach (Match m in Artigo.Matches(texto))
            {
                var mapa = m.Groups["pt"].Success ? EmPortugues : m.Groups["es"].Success ? EmEspanhol : m.Groups["en"].Success ? EmIngles : EmQualquerUm;
                var plural = m.Value.TrimStart().Split(' ')[0].EndsWith("s", StringComparison.OrdinalIgnoreCase);
                for (var proximo = m; proximo.Success;)
                {
                    var fim = proximo.Index + proximo.Length;
                    if (!(Ler(proximo, mapa, ref fim) is int numero) || Quantidade.IsMatch(texto, fim)) break;
                    numeros.Add(numero);
                    proximo = Correcao.Match(texto, fim);
                    if (!proximo.Success && plural) proximo = Lista.Match(texto, fim);
                }
            }
            return numeros;
        }

        /// <summary>
        /// O réu só citou artigos que o regulamento não tem: a citação não vale, por mais que um artigo de verdade diga algo parecido.
        /// Sem número, ou com um que existe no meio, quem decide é a LLM.
        /// </summary>
        public static bool SoInexistentes(IReadOnlyList<int> numeros) => numeros.Count > 0 && !numeros.Any(Regulamento.Existe);

        /// <summary>"Na dúvida, vale o artigo setenta" é o texto do artigo 69, que existe.</summary>
        public static bool PodeSerOUltimo(string fala, IReadOnlyList<int> numeros) => numeros.Contains(Regulamento.Artigos + 1) && Duvida.IsMatch(LeituraDaFala.SemAcento(fala));

        /// <param name="fim">Passa para o fim do número lido.</param>
        private static int? Ler(Match m, Dictionary<string, int> mapa, ref int fim)
        {
            var algarismo = m.Groups["algarismo"];
            if (algarismo.Success)
            {
                fim = algarismo.Index + algarismo.Length;
                return int.TryParse(Regex.Replace(algarismo.Value, "[.,]", ""), NumberStyles.None, CultureInfo.InvariantCulture, out var numero) ? numero : (int?)null;
            }
            var extenso = m.Groups["extenso"];
            var palavras = Regex.Matches(extenso.Value, "[a-z]+", Opcoes).Cast<Match>().ToList();
            if (!(PorExtenso(palavras.Select(p => p.Value).ToList(), mapa, out var lidas) is int valor)) return null;
            var ultima = palavras[lidas - 1];
            fim = extenso.Index + ultima.Index + ultima.Length;
            return valor;
        }

        /// <summary>Soma as partes enquanto cada uma cabe na anterior: depois de "oitenta", só a unidade; depois de "cento", o que for menor que cem.</summary>
        private static int? PorExtenso(IReadOnlyList<string> palavras, Dictionary<string, int> mapa, out int lidas)
        {
            string Palavra(int i) => i < palavras.Count ? palavras[i] : "";
            var total = 0;
            lidas = 0;
            // "A hundred" é cem.
            if (palavras[0] == "a" && ReferenceEquals(mapa, EmIngles) && (Palavra(1) == "hundred" || Palavra(1) == "thousand")) lidas = 1;
            for (var cabe = int.MaxValue; cabe > 1;)
            {
                var i = lidas;
                // "Eighty and" não continua o número; "one hundred and" continua.
                if (total > 0 && (Palavra(i) == "e" || Palavra(i) == "y" || Palavra(i) == "and" && cabe >= 100)) i++;
                if (!mapa.TryGetValue(Palavra(i), out var valor)) break;
                i++;
                if (valor >= 1 && valor < 20 && Palavra(i) == "hundred") (valor, i) = (valor * 100, i + 1);
                if (total > 0 && (valor < 1 || valor >= cabe)) break;
                total += valor;
                lidas = i;
                cabe = valor >= Mil ? Mil : valor >= 100 ? 100 : valor >= 20 && valor % 10 == 0 ? 10 : 1;
            }
            if (lidas == 0) return null;
            if (total > 0 && total < Mil && (Palavra(lidas) == "mil" || Palavra(lidas) == "thousand")) (total, lidas) = (total * Mil, lidas + 1);
            return total;
        }

        /// <summary>O valor é a posição na lista, vezes o peso dela; "-" pula uma posição.</summary>
        private static Dictionary<string, int> Numerar(params (int Peso, string Palavras)[] listas)
        {
            var valores = new Dictionary<string, int>(StringComparer.Ordinal);
            foreach (var (peso, lista) in listas)
            {
                var palavras = lista.Split(' ');
                for (var i = 0; i < palavras.Length; i++)
                    if (palavras[i] != "-") valores[palavras[i]] = i * peso;
            }
            return valores;
        }
    }
}
