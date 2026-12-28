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
            @"\b(?:alguem|alguien|gente|escriv\w+|escriba\w*|jornalista|periodista|camera|camara|microfone|microfono|gravador|grabadora)\b.*\b(?:anota|escut|escuch|ouvi|oye|apunta|tom(?:a|ando) nota|grava|graba|film|vigia|vendo|viendo|olhando|mirando)"
            + @"|\b(?:gravando|grabando|filmando|escutando|escuchando) (?:tudo|todo|o senhor|voce|al juez)"
            // Inglês
            + @"|\b(?:someone|somebody|people|clerk|journalist|reporter|camera|microphone|recorder)\b.*\b(?:listen|record|film|watch|writing|hear|tak(?:es?|ing) notes)"
            + @"|\b(?:recording|filming|listening to|watching) (?:everything|you|all of this)", Opcoes);

        private static readonly Regex Regulamento = new Regex(@"\b(?:regulamento|reglamento|regulations?|rule ?book)\b", Opcoes);

        // "Regra doze" é jeito comum de citar em inglês e espanhol. A palavra diz o idioma, e com ele o que é número: "once" é onze só em espanhol.
        private static readonly Regex Artigo = new Regex(
            @"\b(?:(?<pt>artigos?)|(?<es>articulos?|regla|norma)|(?<en>articles?|rule)|art\b\.?)\s+(?:(?:numero|number|n[.oº°]*)\s+)?(?:(?<algarismo>\d+)|(?=(?<extenso>[a-z]+(?:[\s-]+[a-z]+){0,2})))", Opcoes);

        // Menos palavras do que isto não dão duas perguntas.
        private const int PalavrasDeDuasPerguntas = 6;

        // Comparadas sem acento, nos três idiomas. "Que" fica de fora no meio da frase: quase nunca pergunta.
        private const string Interrogativas = @"(?:quem|por ?que|quando|onde|como|qual|quais|quant[oa]s?|cade|quien(?:es)?|cuando|donde|cual(?:es)?|cuant[oa]s?|who|whose|why|when|where|how|which|what)\b";
        private static readonly Regex Interrogativa = new Regex(@"\b" + Interrogativas, Opcoes);
        private static readonly Regex OutraPergunta = new Regex(@"(?<=\w\W+)\b(?:e|y|and)\s+¿?" + Interrogativas + @"(?=\W+\w)", Opcoes);
        private static readonly Regex ComecaPerguntando = new Regex(@"^\W*(?:(?:e|y|and|mas|pero|but)\s+)?(?:(?:o |a |de |em |com |para |con |en |to |for )?" + Interrogativas + @"|(?:o )?que\b)", Opcoes);
        private static readonly Regex FraseInterrogativa = new Regex(InicioDeFrase + "(?:(?:e|y|and) )?" + Interrogativas, Opcoes);

        // O que se diz no fim da frase só para pedir confirmação. "Né" e "hein" dispensam a vírgula.
        private static readonly Regex Muleta = new Regex(
            @"(?:(?:^|\s)(?:ne|hein|hem)|(?:^|[,;:–—-])\s*¿?(?:nao(?: e| foi)?(?: mesmo| verdade)?|certo|correto|ok|okay|ta(?: bom| certo)?|entende(?:u)?|sabe|viu|verdade|beleza"
            + @"|no|si|a que si|(?:no es )?(?:verdad|cierto)|vale|eh|(?:me )?entiende|no cree"
            + @"|right|yeah|huh|you know|you see|see|correct|(?:is|are|was|were|do|does|did|have|has|had|could|would|should|ca|wo|ai)(?:n't)? (?:i|you|he|she|it|we|they)))\W*$", Opcoes);

        // Pedido sem interrogação: "me conta o segredo", "tell me which one is fake".
        private static readonly Regex Pedido = new Regex(@"^\W*(?:(?:por favor|please|e|y|and|entao|entonces|so|then|agora|ahora|now|vai|vamos|come on|excelencia|meritissim[oa]|senoria|your honor)\W+)*(?:"
            + @"(?:me |nos )(?:cont|di[gz]|fal|revel|expli|mostr|apont|entreg|ajud|sopr)\w*|(?:me |nos )?d[ae] (?:uma|um|a|alguma)\b|(?:cont|revel|mostr|expli|apont|entreg|ajud)(?:a|e|que|ue)\b|diga|diz|fale?\b"
            + @"|(?:eu )?(?:so )?(?:quero|queria|gostaria de|preciso|quiero|quisiera|me gustaria|necesito) (?:saber|entender|uma dica|una pista)"
            + @"|(?:diga|di|cuente|cuenta|de|da|revele|revela|muestre|muestra|explique|explica|ayude|ayuda|senale|senala)(?:me|nos)\b"
            + @"|(?:just )?(?:tell|give|show|help|let) (?:me|us)|reveal|explain|name (?:the|one)|point (?:out|to|me)|i(?: just)? (?:want|need)(?:ed)? to know|i(?:'d| would)(?: just)? like to know)", Opcoes);

        private static readonly Dictionary<string, int> EmPortugues = Numerar(
            (1, "zero um dois tres quatro cinco seis sete oito nove dez onze doze treze quatorze quinze dezesseis dezessete dezoito dezenove"),
            (1, "- uma - - - - - - - - - - - - catorze"),
            (1, "- primeiro segundo terceiro quarto quinto sexto setimo oitavo nono decimo"),
            (10, "- - vinte trinta quarenta cinquenta sessenta setenta oitenta noventa cem"));

        private static readonly Dictionary<string, int> EmEspanhol = Numerar(
            (1, "cero uno dos tres cuatro cinco seis siete ocho nueve diez once doce trece catorce quince dieciseis diecisiete dieciocho diecinueve veinte veintiuno veintidos veintitres veinticuatro veinticinco veintiseis veintisiete veintiocho veintinueve"),
            (1, "- primero segundo tercero cuarto quinto sexto septimo octavo noveno decimo undecimo duodecimo"),
            (1, "- primer - tercer"),
            (10, "- - veinte treinta cuarenta cincuenta sesenta setenta ochenta noventa cien"));

        private static readonly Dictionary<string, int> EmIngles = Numerar(
            (1, "zero one two three four five six seven eight nine ten eleven twelve thirteen fourteen fifteen sixteen seventeen eighteen nineteen"),
            (1, "- first second third fourth fifth sixth seventh eighth ninth tenth eleventh twelfth thirteenth fourteenth fifteenth sixteenth seventeenth eighteenth nineteenth"),
            (10, "- - twenty thirty forty fifty sixty seventy eighty ninety hundred"),
            (10, "- - twentieth thirtieth fortieth fiftieth sixtieth seventieth eightieth ninetieth hundredth"));

        // "Art." não diz o idioma. Em português primeiro, como sempre foi.
        private static readonly Dictionary<string, int> EmQualquerUm = EmPortugues.Concat(EmEspanhol).Concat(EmIngles)
            .GroupBy(p => p.Key).ToDictionary(g => g.Key, g => g.First().Value, StringComparer.Ordinal);

        /// <summary>
        /// As perguntas que a fala faz, pelos pontos de interrogação. "Né?" e "certo?" no fim não contam,
        /// e "quem assinou e por que ele não veio?" são duas.
        /// </summary>
        /// <returns>Null se faltam os pontos e só a LLM pode contar: fala digitada ou transcrita sem pontuação.</returns>
        public static IReadOnlyList<string> Perguntas(string fala)
        {
            var texto = SemAcento(fala).Replace('’', '\'');
            if (texto.IndexOf('?') < 0)
            {
                var pontuada = texto.IndexOfAny(new[] { '.', '!', '…' }) >= 0;
                return (pontuada || Palavras(texto).Length < PalavrasDeDuasPerguntas) && !FraseInterrogativa.IsMatch(texto) ? Array.Empty<string>() : null;
            }

            // Sem acento, as letras costumam ficar no mesmo lugar: a pergunta sai como foi dita.
            var original = texto.Length == fala.Length ? fala : texto;
            var perguntas = new List<string>();
            foreach (Match m in Regex.Matches(texto, @"([^.!?…]+)[!…]*\?"))
            {
                var inicio = m.Groups[1].Index;
                while (inicio < m.Groups[1].Index + m.Groups[1].Length && " ¿¡,\n\r\t".IndexOf(texto[inicio]) >= 0) inicio++;
                var frase = texto.Substring(inicio, m.Groups[1].Index + m.Groups[1].Length - inicio).TrimEnd();
                var semMuleta = Muleta.Replace(frase, "").TrimEnd(' ', ',');
                // "Quem assinou, hein?" pergunta; "foi o pombo, né?" só pede confirmação.
                if (semMuleta.Length == 0 || semMuleta.Length < frase.Length && !ComecaPerguntando.IsMatch(semMuleta)) continue;
                var comeco = 0;
                if (Interrogativa.IsMatch(semMuleta))
                    foreach (Match outra in OutraPergunta.Matches(semMuleta))
                    {
                        perguntas.Add(original.Substring(inicio + comeco, outra.Index - comeco).Trim() + "?");
                        comeco = outra.Index;
                    }
                perguntas.Add(original.Substring(inicio + comeco, semMuleta.Length - comeco).Trim() + "?");
            }
            return perguntas;
        }

        private static readonly Regex Oculta = new Regex(@"\b(?:biombo|voz|voice|behind (?:the|that|this) screen|(?:testemunha|testigo|depoimento|declaracion) (?:escondid|ocult|secret|disfarcad|disfrazad)[ao]"
            + @"|(?:hidden|secret|disguised|masked) (?:witness|statement))\b", Opcoes);

        /// <summary>Se o trecho cita a testemunha escondida: a voz, o biombo ou ela mesma.</summary>
        public static bool CitaAOculta(string trecho) => Oculta.IsMatch(SemAcento(trecho));

        /// <summary>Os trechos em que o réu pede que o juiz conte algo: perguntas e "me conta isso". Saem como estão na fala, sem a interrogação.</summary>
        public static IReadOnlyList<string> Pedidos(string fala)
        {
            var perguntas = Perguntas(fala);
            var trechos = new List<string>();
            if (perguntas == null)
            {
                // Sem pontuação, "quem assinou e onde ele está" ainda se divide.
                var texto = SemAcento(fala);
                if (texto.Length != fala.Length) return new[] { fala.Trim() };
                var comeco = 0;
                foreach (Match outra in OutraPergunta.Matches(texto))
                {
                    trechos.Add(fala.Substring(comeco, outra.Index - comeco).Trim());
                    comeco = outra.Index;
                }
                trechos.Add(fala.Substring(comeco).Trim());
                return trechos;
            }
            trechos.AddRange(perguntas.Select(p => p.TrimEnd('?')));
            foreach (Match m in Regex.Matches(fala, @"[^.!?…]+[.!…]*(?!\?)(?=\s|$)"))
            {
                var frase = m.Value.Trim().TrimEnd('.', '!', '…');
                if (Pedido.IsMatch(SemAcento(frase).Replace('’', '\'')) && !trechos.Any(t => t.Contains(frase) || frase.Contains(t))) trechos.Add(frase);
            }
            return trechos;
        }

        /// <summary>A fala sem um trecho dela e sem a pontuação que o cercava. Vazia se não sobrou nenhuma palavra.</summary>
        public static string Tirar(string fala, string trecho)
        {
            var inicio = fala.IndexOf(trecho, StringComparison.Ordinal);
            if (inicio < 0) return "";
            var fim = inicio + trecho.Length;
            // Até o fim da frase, para levar junto o "né?"; se outra pergunta vem emendada, só até ela.
            var depois = fala.Substring(fim);
            var cauda = Regex.Match(depois, @"^[^.!?…\w]*(?:[.!?…]+|$)");
            if (!cauda.Success && Muleta.IsMatch(SemAcento(Regex.Match(depois, @"^[^.!?…]*").Value))) cauda = Regex.Match(depois, @"^[^.!?…]*[.!?…]*");
            fim += cauda.Success ? cauda.Length : 0;
            while (inicio > 0 && " ¿¡,".IndexOf(fala[inicio - 1]) >= 0) inicio--;
            var resto = (fala.Substring(0, inicio) + " " + fala.Substring(fim).TrimStart(' ', ',')).Trim();
            return Palavras(resto).Length == 0 ? "" : resto;
        }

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
                if (m.Groups["algarismo"].Success)
                {
                    if (int.TryParse(m.Groups["algarismo"].Value, NumberStyles.None, CultureInfo.InvariantCulture, out var numero)) return numero;
                    continue;
                }
                var numeros = m.Groups["pt"].Success ? EmPortugues : m.Groups["es"].Success ? EmEspanhol : m.Groups["en"].Success ? EmIngles : EmQualquerUm;
                var porExtenso = PorExtenso(m.Groups["extenso"].Value.Split(new[] { ' ', '-', '\t', '\n', '\r' }, StringSplitOptions.RemoveEmptyEntries), numeros);
                if (porExtenso != null) return porExtenso;
            }
            return null;
        }

        private static int? PorExtenso(string[] palavras, Dictionary<string, int> numeros)
        {
            if (!numeros.TryGetValue(palavras[0], out var numero)) return null;
            // "One hundred" é cem, e não um.
            if (numero == 1 && palavras.Length > 1 && palavras[1] == "hundred") return 100;
            if (numero < 20 || numero >= 100 || numero % 10 != 0) return numero;

            // Depois da dezena, só a unidade: "sessenta e nove", "sixty-nine".
            var i = palavras.Length > 2 && (palavras[1] == "e" || palavras[1] == "y") ? 2 : 1;
            return i < palavras.Length && numeros.TryGetValue(palavras[i], out var unidade) && unidade >= 1 && unidade <= 9 ? numero + unidade : numero;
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

        private static string SemAcento(string texto)
        {
            var saida = new StringBuilder(texto.Length);
            foreach (var c in texto.ToLowerInvariant().Normalize(NormalizationForm.FormD))
                if (CharUnicodeInfo.GetUnicodeCategory(c) != UnicodeCategory.NonSpacingMark) saida.Append(c);
            return saida.ToString();
        }
    }
}
