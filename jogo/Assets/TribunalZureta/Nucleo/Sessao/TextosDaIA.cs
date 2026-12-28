using System;
using System.Collections.Generic;
using System.Linq;
using System.Text.RegularExpressions;

namespace TribunalZureta
{
    /// <summary>O que a LLM lê para interpretar um juiz. Gerado de docs/personagens/ por scripts/gerar-juizes.py.</summary>
    public sealed class FichaDoJuiz
    {
        public string Nome { get; set; }
        /// <summary>"juiz" ou "juíza".</summary>
        public string Cargo { get; set; }
        /// <summary>Bordões: o jogo os diz prontos, a LLM não.</summary>
        public string Abertura { get; set; }
        public string Sentenca { get; set; }
        public string Ficha { get; set; }

        public static string Caminho(string juizId, string idioma) => $"Personagens/{juizId}/ficha-{idioma}";

        public static FichaDoJuiz Ler(string json)
        {
            var f = Json.Ler<FichaDoJuiz>(json);
            if (f == null || new[] { f.Nome, f.Cargo, f.Abertura, f.Sentenca, f.Ficha }.Any(string.IsNullOrWhiteSpace)) throw new FormatException("Ficha de juiz incompleta.");
            return f;
        }

        /// <summary>Só as linhas da ficha que decidem uma reação: um modelo pequeno se perde na ficha inteira.</summary>
        /// <param name="rotulos">Expressão regular do que vem antes dos dois-pontos, como "Bajulação".</param>
        public string Linhas(string rotulos) =>
            string.Join("\n", Regex.Matches(Ficha, $@"^ *- (?:{rotulos}):.*$", RegexOptions.Multiline).Cast<Match>().Select(m => m.Value.Trim()));
    }

    /// <summary>
    /// Tudo o que o jogo pede à LLM, num idioma: instruções, perguntas e direções. Fica em Resources/Dados/direcao-(idioma).json.
    /// Os trechos entre chaves são trocados por <see cref="Preencher"/>.
    /// </summary>
    public sealed class TextosDaIA
    {
        public sealed class DasJogadas
        {
            public string Instrucoes { get; set; }
            /// <summary>Segunda leitura de uma boa jogada em forma de pergunta: o réu aponta algo ou só pede a resposta?</summary>
            public string SoPergunta { get; set; }
            /// <summary>Segunda leitura de um elogio, de uma ofensa ou de "qualquer outra coisa".</summary>
            public string ElogioOuOfensa { get; set; }
            public string HaOculta { get; set; }
            public string RegraDaOculta { get; set; }
            public string ProvaComBrecha { get; set; }
            public Dictionary<Jogada, string> Opcoes { get; set; }
            public Dictionary<LadoDaTestemunha, Dictionary<Jogada, string>> Ocultas { get; set; }
        }

        public sealed class DoArtigo
        {
            public string Qual { get; set; }
            public string Serve { get; set; }
            public string Fala { get; set; }
            public string Sim { get; set; }
            public string Nao { get; set; }
        }

        public sealed class DaReacao
        {
            public string Instrucoes { get; set; }
            public Dictionary<Direcao, Dictionary<string, string>> Situacoes { get; set; }
        }

        /// <summary>As regras que o juiz inventa: criar, lembrar e reconhecer na fala do réu.</summary>
        public sealed class DaRegra
        {
            public string Inventar { get; set; }
            public string JaInventadas { get; set; }
            public string Pedido { get; set; }
            public string AindaNaoFalou { get; set; }
            /// <summary>Expressão regular do que uma regra não pode dizer: a pena é do jogo, e nada é grave.</summary>
            public string Proibido { get; set; }
            /// <summary>Vai nas instruções do juiz.</summary>
            public string Lembrar { get; set; }
            /// <summary>A = o réu usa a regra a seu favor, B = quebra, C = nenhuma das duas.</summary>
            public string Conferir { get; set; }
            /// <summary>Uma regra e uma fala do réu, para conferir uma contra a outra.</summary>
            public string Fala { get; set; }
        }

        /// <summary>Contar as perguntas de uma fala sem pontuação.</summary>
        public sealed class DasPerguntas
        {
            public string Contar { get; set; }
            /// <summary>Um trecho da fala pede o que o jogador tem de descobrir sozinho? Responde com o número de um <see cref="Pesca"/>.</summary>
            public string Alvo { get; set; }
            /// <summary>O trecho já diz um fato que o jogador descobriu? Então ele acusa, e não pesca.</summary>
            public string CitaFato { get; set; }
            /// <summary>Se outra pergunta da mesma fala continua a que foi recusada: "quem é essa voz? Ela gosta de mim?".</summary>
            public string Continua { get; set; }
            /// <summary>Como as duas vão escritas para a LLM: em espanhol, com o "¿", sem o qual ela erra mais.</summary>
            public string DuasPerguntas { get; set; }
            /// <summary>Entra nos fatos depois que a testemunha oculta depõe.</summary>
            public string FatoDaOculta { get; set; }
            /// <summary>Frases prontas para recusar. O juiz nem lê o pedido: assim, não confirma, não nega e não palpita.</summary>
            public Dictionary<Pesca, List<string>> Recusas { get; set; }
            /// <summary>Frase do juiz depois da recusa, escrita sem saber do caso nem do que o réu pediu.</summary>
            public string DepoisDaRecusa { get; set; }
            public string PedidoDepoisDaRecusa { get; set; }
            /// <summary>De que ele reclama nessa frase, uma por vez: sem isso, todos reclamavam da cadeira.</summary>
            public List<string> CoisasDaSala { get; set; }
        }

        /// <summary>As manchetes da tela de carregamento.</summary>
        public sealed class DoJornal
        {
            public string Instrucoes { get; set; }
            public string Pedido { get; set; }
        }

        public sealed class DoResumo
        {
            public string Instrucoes { get; set; }
            public string NaoConfessou { get; set; }
            public string Pedido { get; set; }
            public string FatoComFala { get; set; }
            public string FatoComArtigo { get; set; }
            public string FatoOfensa { get; set; }
            public Dictionary<Jogada, string> Feitos { get; set; }
            /// <summary>Expressão regular do que o narrador não pode inventar.</summary>
            public string Proibido { get; set; }
            public string Reserva { get; set; }
            public string Fim { get; set; }
            public Dictionary<Pena, string> Penas { get; set; }
        }

        public string Instrucoes { get; set; }
        public string PalavraoBloqueado { get; set; }
        public string PalavraoLivre { get; set; }
        /// <summary>Entra no lugar dos dois, no modo sem filtro.</summary>
        public string SemFiltro { get; set; }
        public string Depoimento { get; set; }
        public string Oculta { get; set; }
        public string SegundaInstancia { get; set; }
        public Dictionary<Recurso, string> Recursos { get; set; }
        public string Prova { get; set; }
        public DasJogadas Jogadas { get; set; }
        public DasPerguntas Perguntas { get; set; }
        public DoArtigo Artigo { get; set; }
        public DaReacao Reacao { get; set; }
        public DaRegra Regra { get; set; }
        /// <summary>Uma por <see cref="Direcao"/>; as que dependem da reação têm ".Agrada", ".Irrita" e ".Indiferente" no fim.</summary>
        public Dictionary<string, string> Direcoes { get; set; }
        public Dictionary<string, string> Complementos { get; set; }
        public Dictionary<string, string> Momentos { get; set; }
        public Dictionary<Pena, string> Penas { get; set; }
        public DoResumo Resumo { get; set; }
        public DoJornal Jornal { get; set; }
        /// <summary>O que o juiz diz se nada da LLM passar no filtro.</summary>
        public List<string> SemPalavras { get; set; }

        public static string Caminho(string idioma) => $"Dados/direcao-{idioma}";

        /// <summary>Recusa arquivo a que falte alguma direção, para o erro não aparecer no meio do julgamento.</summary>
        public static TextosDaIA Ler(string json)
        {
            var t = Json.Ler<TextosDaIA>(json) ?? throw new FormatException("Direção vazia.");
            foreach (var d in (Direcao[])Enum.GetValues(typeof(Direcao)))
            {
                var chaves = t.Reacao.Situacoes.ContainsKey(d) ? ((ReacaoDoJuiz[])Enum.GetValues(typeof(ReacaoDoJuiz))).Select(r => $"{d}.{r}") : new[] { d.ToString() };
                foreach (var chave in chaves)
                    if (!t.Direcoes.TryGetValue(chave, out var texto) || string.IsNullOrWhiteSpace(texto)) throw new FormatException($"Falta a direção '{chave}'.");
            }
            foreach (var m in (Momento[])Enum.GetValues(typeof(Momento)))
                if (!t.Momentos.ContainsKey(m.ToString())) throw new FormatException($"Falta o momento '{m}'.");
            var r = t.Regra;
            if (r == null || new[] { r.Inventar, r.JaInventadas, r.Pedido, r.AindaNaoFalou, r.Proibido, r.Lembrar, r.Conferir, r.Fala }.Any(string.IsNullOrWhiteSpace))
                throw new FormatException("Faltam textos das regras inventadas.");
            if (string.IsNullOrWhiteSpace(t.Jogadas?.SoPergunta) || string.IsNullOrWhiteSpace(t.Jogadas.ElogioOuOfensa)) throw new FormatException("Falta a segunda leitura das jogadas.");
            if (string.IsNullOrWhiteSpace(t.Perguntas?.Contar) || string.IsNullOrWhiteSpace(t.Perguntas.Alvo)
                || string.IsNullOrWhiteSpace(t.Perguntas.CitaFato) || string.IsNullOrWhiteSpace(t.Perguntas.Continua) || string.IsNullOrWhiteSpace(t.Perguntas.DuasPerguntas) || string.IsNullOrWhiteSpace(t.Perguntas.FatoDaOculta)
                || string.IsNullOrWhiteSpace(t.Perguntas.DepoisDaRecusa) || string.IsNullOrWhiteSpace(t.Perguntas.PedidoDepoisDaRecusa)
                || t.Perguntas.CoisasDaSala == null || t.Perguntas.CoisasDaSala.Count == 0) throw new FormatException("Faltam os textos que leem as perguntas.");
            foreach (var p in (Pesca[])Enum.GetValues(typeof(Pesca)))
                if (t.Perguntas.Recusas == null || !t.Perguntas.Recusas.TryGetValue(p, out var recusas) || recusas.Count == 0 || recusas.Any(string.IsNullOrWhiteSpace)) throw new FormatException($"Faltam recusas para '{p}'.");
            foreach (var chave in new[] { "fim", "variasPerguntas", "muitasPerguntas", "umaPergunta", "recusou", "outroPonto" })
                if (!t.Complementos.TryGetValue(chave, out var texto) || string.IsNullOrWhiteSpace(texto)) throw new FormatException($"Falta o complemento '{chave}'.");
            if (string.IsNullOrWhiteSpace(t.Jornal?.Instrucoes) || string.IsNullOrWhiteSpace(t.Jornal.Pedido)) throw new FormatException("Faltam os textos do jornal.");
            if (new[] { t.PalavraoBloqueado, t.PalavraoLivre, t.SemFiltro }.Any(string.IsNullOrWhiteSpace)) throw new FormatException("Faltam os textos do palavrão.");
            if (t.SemPalavras == null || t.SemPalavras.Count == 0) throw new FormatException("Faltam as falas de reserva.");
            return t;
        }

        /// <summary>Troca cada {nome} pelo valor. Um nome sem valor é erro de quem escreveu o texto.</summary>
        public static string Preencher(string modelo, IReadOnlyDictionary<string, string> valores) =>
            Regex.Replace(modelo, @"\{(\w+)\}", m => valores.TryGetValue(m.Groups[1].Value, out var v) && v != null ? v : throw new FormatException($"Sem valor para {m.Value}."));
    }

    /// <summary>O que o réu tenta fazer o juiz contar, e só o jogador pode descobrir. Os números são os da pergunta à LLM.</summary>
    public enum Pesca { ProvaFalsa = 1, Depoimento, Segredo, Oculta, Geral }

    /// <summary>Falas do juiz que não respondem a uma jogada.</summary>
    public enum Momento
    {
        Abertura, Prova, Assunto, Depoimento, Oculta, DefesaFinal, Encerrar, Sentenca, AssumirRecurso,
        RecusarDesculpa, RecusarDesculpaCurta, RecusarDesculpaComOfensa, AceitarDesculpa,
        DefesaPrimeiro, PerguntasDepois, CortarPerguntas, PularDefesa, DefesaJaOuvida, RegraNova
    }
}
