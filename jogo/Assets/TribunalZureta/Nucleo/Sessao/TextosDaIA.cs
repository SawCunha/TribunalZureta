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
        public string Depoimento { get; set; }
        public string Oculta { get; set; }
        public string SegundaInstancia { get; set; }
        public Dictionary<Recurso, string> Recursos { get; set; }
        public string Prova { get; set; }
        public DasJogadas Jogadas { get; set; }
        public DoArtigo Artigo { get; set; }
        public DaReacao Reacao { get; set; }
        /// <summary>Uma por <see cref="Direcao"/>; as que dependem da reação têm ".Agrada", ".Irrita" e ".Indiferente" no fim.</summary>
        public Dictionary<string, string> Direcoes { get; set; }
        public Dictionary<string, string> Complementos { get; set; }
        public Dictionary<string, string> Momentos { get; set; }
        public Dictionary<Pena, string> Penas { get; set; }
        public DoResumo Resumo { get; set; }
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
            if (t.SemPalavras == null || t.SemPalavras.Count == 0) throw new FormatException("Faltam as falas de reserva.");
            return t;
        }

        /// <summary>Troca cada {nome} pelo valor. Um nome sem valor é erro de quem escreveu o texto.</summary>
        public static string Preencher(string modelo, IReadOnlyDictionary<string, string> valores) =>
            Regex.Replace(modelo, @"\{(\w+)\}", m => valores.TryGetValue(m.Groups[1].Value, out var v) && v != null ? v : throw new FormatException($"Sem valor para {m.Value}."));
    }

    /// <summary>Falas do juiz que não respondem a uma jogada.</summary>
    public enum Momento
    {
        Abertura, Prova, Assunto, Depoimento, Oculta, DefesaFinal, Encerrar, Sentenca, AssumirRecurso,
        RecusarDesculpa, RecusarDesculpaCurta, RecusarDesculpaComOfensa, AceitarDesculpa
    }
}
