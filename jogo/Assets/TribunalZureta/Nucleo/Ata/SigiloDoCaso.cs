using System;
using System.Collections.Generic;
using System.Linq;
using System.Text.RegularExpressions;

namespace TribunalZureta
{
    /// <summary>
    /// Decide o que pode sair na ata, que vai para quem ainda não jogou o caso. Na dúvida, barra: sempre há outra fala para citar.
    /// Barra palavrão, a jogada que é a própria resposta do caso e a fala que usa palavras do segredo, das brechas ou da testemunha oculta.
    /// </summary>
    public sealed class SigiloDoCaso
    {
        private const int MenorPalavra = 4;
        // Em quantos textos uma palavra aparece para ser do dia a dia. Em menos, pode ser a piada de um artigo ou a pista de um caso.
        private const int TextosComAPalavra = 3, CasosComAPalavra = 4;

        // Quem lê "usou a testemunha oculta e deu certo" descobre o lado dela; as outras são a solução do caso.
        private static readonly HashSet<Jogada> Reveladoras = new HashSet<Jogada>
        {
            Jogada.ContestarProvaFalsa, Jogada.ApontarContradicao, Jogada.UsarProvaVerdadeira, Jogada.ContarSegredo, Jogada.DesmentirOculta, Jogada.UsarOculta
        };

        // Sem acento, nos três idiomas. O juiz pode lembrar, falas depois, que uma prova era falsa.
        private static readonly Regex Solucao = new Regex(@"\b(?:fals|falc|forjad|montag|montaj|trucad|fake|forge|phon(?:y|ies)|descart|discard|desestim|contradi)",
            RegexOptions.CultureInvariant);
        private static readonly Regex DaOculta = new Regex(@"\b(?:testemunh|testig|witness|ocult|hidden|biombo|disfarc|disfraz|disguis)", RegexOptions.CultureInvariant);

        private readonly HashSet<string> _proibidas = new HashSet<string>();
        private readonly List<HashSet<string>> _combinacoes = new List<HashSet<string>>();

        /// <param name="textos">Os da interface, no idioma do caso. Com <paramref name="casos"/>, mostram quais palavras são do dia a dia.</param>
        /// <param name="casos">O texto inteiro de cada caso do jogo, nesse idioma.</param>
        public SigiloDoCaso(TextosDoCaso caso, IEnumerable<string> textos, IEnumerable<string> casos)
        {
            if (caso == null) throw new ArgumentNullException(nameof(caso));
            var livres = new HashSet<string>(Repetidas(textos, TextosComAPalavra).Concat(Repetidas(casos, CasosComAPalavra)));
            var publicas = new HashSet<string>(caso.Narracao.Concat(caso.Provas.Select(p => p.Nome + " " + p.Acusacao))
                .Concat(new[] { caso.Crime, caso.PenaMinima, caso.PenaMaxima, caso.Testemunha }).SelectMany(Radicais));

            var segredos = new[] { caso.Segredo, caso.Brecha }.Concat(caso.Provas.Select(p => p.Brecha))
                .Concat(caso.Ocultas.Select(o => o.Quem)).Concat(caso.Ocultas.SelectMany(o => o.Versoes.Values).Select(v => v.Chave));
            foreach (var segredo in segredos.Where(s => s != null))
            {
                var todas = new HashSet<string>(Radicais(segredo));
                var palavras = new HashSet<string>(todas.Where(p => !livres.Contains(p)));
                _proibidas.UnionWith(palavras.Where(p => !publicas.Contains(p)));
                // "Só tem a assinatura do pombo e a da senhora": cada palavra é pública, mas juntas contam a brecha.
                if (palavras.Count < 2) palavras = todas;
                if (palavras.Count > 1) _combinacoes.Add(palavras);
            }
        }

        /// <summary>A fala do réu pode ser citada. A resposta é conferida à parte, com <see cref="PodeSairAResposta"/>.</summary>
        public bool PodeSair(FalaMarcante fala) => !Reveladoras.Contains(fala.Jogada) && Limpa(fala.Texto, fala.DepoisDaOculta);

        public bool PodeSairAResposta(FalaMarcante fala) => fala.Resposta != null && Limpa(fala.Resposta, fala.DepoisDaOculta);

        private bool Limpa(string texto, bool depoisDaOculta)
        {
            texto = Ata.Limpar(texto);
            // Vale também para quem joga com o palavrão livre: a imagem circula fora do jogo.
            if (texto.Length == 0 || !FiltroDePalavrao.PodeSerDita(texto, false)) return false;
            var simples = string.Join(" ", LeituraDaFala.Palavras(texto));
            if (Solucao.IsMatch(simples) || depoisDaOculta && DaOculta.IsMatch(simples)) return false;
            var palavras = new HashSet<string>(Radicais(texto));
            return !palavras.Overlaps(_proibidas) && !_combinacoes.Any(c => c.IsSubsetOf(palavras));
        }

        private static IEnumerable<string> Repetidas(IEnumerable<string> textos, int vezes) =>
            textos.SelectMany(t => Radicais(t).Distinct()).GroupBy(p => p).Where(g => g.Count() >= vezes).Select(g => g.Key);

        /// <summary>Sem o plural e a última vogal: "sacolas" e "sacola" são a mesma palavra.</summary>
        private static IEnumerable<string> Radicais(string texto) =>
            LeituraDaFala.Palavras(texto).Where(p => p.Length >= MenorPalavra).Select(p => p.TrimEnd('s').TrimEnd('a', 'e', 'o')).Where(p => p.Length > 1);
    }
}
