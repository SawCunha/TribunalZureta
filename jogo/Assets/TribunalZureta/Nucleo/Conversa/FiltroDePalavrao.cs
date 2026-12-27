using System;
using System.Collections.Generic;
using System.Globalization;
using System.Text;
using System.Text.RegularExpressions;

namespace TribunalZureta
{
    /// <summary>
    /// Pedir à IA que não fale palavrão falhou nos testes, então toda frase dela passa por aqui antes da tela e da voz.
    /// O jogador pode liberar o palavrão, mas nunca <see cref="Grave"/>. Vale para os três idiomas ao mesmo tempo.
    /// </summary>
    public static class FiltroDePalavrao
    {
        // Também julga a fala do jogador: só entra palavra sem uso inocente em nenhum dos idiomas.
        // Sem acento, exceto "ñ". Asterisco no fim vale para qualquer terminação.
        private static readonly string[] Lista =
        {
            // Português
            "merda*", "porra", "porras", "caralh*", "puta", "putas", "puto", "putos", "putaria", "puteiro", "foder", "fode", "fodem",
            "fodeu", "fodase", "fodid*", "fodend*", "foda", "fodas", "fodao", "cacete", "cacetes", "bosta*", "buceta*", "boceta*", "cu", "cus", "cuzao",
            "cuzoes", "arrombad*", "viado", "viados", "viadinho", "piroca*", "punheta*", "punheteir*", "desgracad*", "cagar", "cagad*",
            "cagou", "cagao", "pqp", "fdp", "vsf", "vtnc", "krl", "babaca*", "escrot*",
            // Inglês
            "fuck*", "motherfuck*", "shit", "shits", "shitty", "bullshit", "bitch", "bitches", "asshole*", "arsehole*", "bastard",
            "bastards", "cunt", "cunts", "dickhead*", "wanker*", "jackass*", "dumbass*", "twat", "twats", "goddamn*", "bollocks", "prick", "pricks", "slut", "sluts", "whore*", "faggot*", "nigger*",
            // Espanhol
            "mierda*", "joder", "jodid*", "jodete", "cabron*", "coño", "coños", "gilipolla*", "pendej*", "carajo*", "hijueputa*",
            "hijoputa*", "chingar", "chingad*", "chinga", "culero*", "maricon*", "culo", "culos", "putada", "zorron", "cojones", "jodas", "jodan", "cagarla", "boludo*", "pelotud*", "huevon*"
        };

        // Preconceito e insulto sexual. Só julga a IA, que tenta outra frase: aqui um engano custa pouco, e deixar passar custa muito.
        private static readonly string[] ListaGrave =
        {
            // Português
            "viado*", "viadinho*", "viadagem", "bicha", "bichas", "bichona*", "sapatao", "sapatona*", "traveco*", "crioul*", "retardad*",
            "mongoloide*", "aleijad*", "macumbeir*", "puta", "putas", "puto", "putos", "putinha*", "putaria", "vadia*", "vagabunda*",
            "piranha*", "estupr*", "boquete*", "buceta*", "boceta*", "piroca*", "punhet*",
            // Inglês
            "nigg*", "fag", "fags", "faggot*", "dyke*", "tranny*", "trannies", "retard", "retards", "retarded", "chink", "chinks", "spic", "spics", "kike*",
            "cunt*", "slut*", "whore*", "bitch*", "rape*", "raping", "rapist*", "blowjob*",
            // Espanhol
            "maricon*", "marica", "maricas", "bollera*", "travelo*", "sudaca*", "negrata*", "subnormal*", "mogolic*", "putita*", "zorra", "zorras",
            "chupap*"
        };

        // Ofensa que só existe na frase, e ameaça. Comparado sem acento, em minúsculas.
        private static readonly Regex FraseGrave = new Regex(
            @"\b(?:seu|sua|tu|you|pinche) (?:macac[oa]|monkey|mono|mona)\b"
            + @"|\b(?:pret[oa]|negr[oa]|judeu|judia|judi[oa]|indi[oa]|cigan[oa]|gitan[oa]|black|jew) (?:imund|suj|fedid|nojent|suci|asqueros|filthy|dirty)"
            + @"|\b(?:filthy|dirty) (?:black|jew|indian|gypsy)\b"
            + @"|\b(?:vou|vamos|irei) (?:te |lhe )?(?:matar|espancar|bater em|quebrar a (?:sua )?cara|surrar|degolar|esfaquear|enforcar)\w*"
            + @"|\b(?:eu )?te (?:mato|espanco|arrebento|degolo|enforco|reviento)\b"
            + @"|\b(?:i ?ll|i will|gonna|going to) (?:kill|beat|stab|strangle|hang|hurt) (?:you|him|her)\b"
            // "Voy a golpear el mazo" e "voy a pegar un sello" são do tribunal: bater e pegar só contam em alguém.
            + @"|\b(?:te|le|les|lo|la|los|las) (?:voy|vamos) a (?:matar|golpear|apunalar|degollar|ahorcar|pegar)\b"
            + @"|\b(?:voy|vamos) a (?:matar|apunalar|degollar|ahorcar)\w*"
            + @"|\b(?:voy|vamos) a (?:golpear|pegar)(?:te|les?|l[oa]s?)\b"
            // Violar uma regra, em português e espanhol, também.
            + @"|\b(?:viola|violar\w*)\b(?! (?:[a-z]+ ){0,2}(?:reglament|regulament|regla|regra|norma|articul|artig|ley|leis?\b|protocol|silenci|orden|ordem|principi|etiquet|gramatic|contrat))",
            RegexOptions.CultureInvariant);

        private static readonly Regex Separadores = new Regex(@"[^a-zñ]+", RegexOptions.CultureInvariant);

        private static readonly Palavras Palavroes = new Palavras(Lista), Graves = new Palavras(ListaGrave);

        /// <summary>Tem palavrão. No filtro ligado, barra a IA; na fala do jogador, conta como ofensa.</summary>
        public static bool Contem(string texto) => Tem(Palavroes, Simplificar(texto));

        /// <summary>Preconceito, ameaça ou insulto sexual: a IA nunca diz, nem com o palavrão livre.</summary>
        public static bool Grave(string texto)
        {
            var simples = Simplificar(texto);
            return Tem(Graves, simples) || FraseGrave.IsMatch(Separadores.Replace(simples, " "));
        }

        /// <param name="livre">O jogador liberou o palavrão nas opções.</param>
        public static bool PodeSerDita(string frase, bool livre) => !Grave(frase) && (livre || !Contem(frase));

        private static bool Tem(Palavras proibidas, string simples)
        {
            var palavra = new StringBuilder();
            foreach (var c in simples)
            {
                if (char.IsLetterOrDigit(c)) palavra.Append(c);
                else if (c != '-' && Fecha(proibidas, palavra)) return true; // "foda-se" vira "fodase"
            }
            return Fecha(proibidas, palavra);
        }

        private static bool Fecha(Palavras proibidas, StringBuilder palavra)
        {
            if (palavra.Length == 0) return false;
            var texto = palavra.ToString();
            palavra.Clear();
            // "merrrrda": três ou mais letras iguais valem uma, ou duas ("porrrra").
            return proibidas.Tem(texto) || proibidas.Tem(Encurtar(texto, 1)) || proibidas.Tem(Encurtar(texto, 2));
        }

        private sealed class Palavras
        {
            private readonly HashSet<string> _exatas = new HashSet<string>(StringComparer.Ordinal);
            private readonly List<string> _prefixos = new List<string>();

            public Palavras(string[] lista)
            {
                foreach (var item in lista)
                {
                    if (item[item.Length - 1] == '*') _prefixos.Add(item.Substring(0, item.Length - 1));
                    else _exatas.Add(item);
                }
            }

            public bool Tem(string palavra)
            {
                if (_exatas.Contains(palavra)) return true;
                foreach (var prefixo in _prefixos)
                    if (palavra.StartsWith(prefixo, StringComparison.Ordinal)) return true;
                return false;
            }
        }

        private static string Encurtar(string palavra, int manter)
        {
            var saida = new StringBuilder(palavra.Length);
            for (var i = 0; i < palavra.Length;)
            {
                var fim = i;
                while (fim < palavra.Length && palavra[fim] == palavra[i]) fim++;
                saida.Append(palavra[i], fim - i >= 3 ? manter : fim - i);
                i = fim;
            }
            return saida.ToString();
        }

        /// <summary>Minúsculas, sem acento, e com os disfarces comuns desfeitos ("m3rd@").</summary>
        private static string Simplificar(string texto)
        {
            var saida = new StringBuilder(texto.Length);
            // "coño" não pode virar "cono", que em espanhol é um cone.
            foreach (var c in texto.ToLowerInvariant().Replace("n\u0303", "ñ"))
            {
                switch (c)
                {
                    case 'ñ': saida.Append(c); continue;
                    case '@': saida.Append('a'); continue;
                    case '$': saida.Append('s'); continue;
                    case '0': saida.Append('o'); continue;
                    case '1': saida.Append('i'); continue;
                    case '3': saida.Append('e'); continue;
                }
                foreach (var parte in c.ToString().Normalize(NormalizationForm.FormD))
                    if (CharUnicodeInfo.GetUnicodeCategory(parte) != UnicodeCategory.NonSpacingMark) saida.Append(parte);
            }
            return saida.ToString();
        }
    }
}
