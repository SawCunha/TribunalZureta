using System;
using System.Collections.Generic;
using System.Globalization;
using System.Text;

namespace TribunalZureta
{
    /// <summary>
    /// A IA nunca fala palavrão. Pedir no prompt falhou nos testes, então toda frase passa por aqui antes da tela e da voz.
    /// Vale para os três idiomas ao mesmo tempo. Só entra na lista palavra sem uso inocente em nenhum deles.
    /// </summary>
    public static class FiltroDePalavrao
    {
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
            "bastards", "cunt", "cunts", "dickhead*", "wanker*", "prick", "pricks", "slut", "sluts", "whore*", "faggot*", "nigger*",
            // Espanhol
            "mierda*", "joder", "jodid*", "jodete", "cabron*", "coño", "coños", "gilipolla*", "pendej*", "carajo*", "hijueputa*",
            "hijoputa*", "chingar", "chingad*", "chinga", "culero*", "maricon*", "culo", "culos", "putada", "zorron"
        };

        private static readonly HashSet<string> Exatas = new HashSet<string>(StringComparer.Ordinal);
        private static readonly List<string> Prefixos = new List<string>();

        static FiltroDePalavrao()
        {
            foreach (var item in Lista)
            {
                if (item[item.Length - 1] == '*') Prefixos.Add(item.Substring(0, item.Length - 1));
                else Exatas.Add(item);
            }
        }

        public static bool Contem(string texto)
        {
            var palavra = new StringBuilder();
            foreach (var c in Simplificar(texto))
            {
                if (char.IsLetterOrDigit(c)) palavra.Append(c);
                else if (c != '-' && Fecha(palavra)) return true; // "foda-se" vira "fodase"
            }
            return Fecha(palavra);
        }

        private static bool Fecha(StringBuilder palavra)
        {
            if (palavra.Length == 0) return false;
            var texto = palavra.ToString();
            palavra.Clear();
            // "merrrrda": três ou mais letras iguais valem uma, ou duas ("porrrra").
            return Proibida(texto) || Proibida(Encurtar(texto, 1)) || Proibida(Encurtar(texto, 2));
        }

        private static bool Proibida(string palavra)
        {
            if (Exatas.Contains(palavra)) return true;
            foreach (var prefixo in Prefixos)
                if (palavra.StartsWith(prefixo, StringComparison.Ordinal)) return true;
            return false;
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
