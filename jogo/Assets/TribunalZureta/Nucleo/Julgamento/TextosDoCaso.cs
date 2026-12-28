using System;
using System.Collections.Generic;
using System.Linq;
using Newtonsoft.Json;

namespace TribunalZureta
{
    public sealed class Prova
    {
        public string Nome { get; set; }
        /// <summary>O que a acusação diz que ela mostra.</summary>
        public string Acusacao { get; set; }
        /// <summary>Só o jogo sabe, assim como a <see cref="Brecha"/>: nem o jogador nem o juiz recebem.</summary>
        public bool Falsa { get; set; }
        public string Brecha { get; set; }
    }

    public sealed class VersaoDaOculta
    {
        /// <summary>Um item por parágrafo falado.</summary>
        public List<string> Texto { get; set; }
        /// <summary>A contradição, a ajuda ou a dúvida: serve para a LLM reconhecer a jogada. O jogador não vê.</summary>
        public string Chave { get; set; }
    }

    /// <summary>Uma notícia do jornal da tela de carregamento.</summary>
    public sealed class Manchete
    {
        public string Titulo { get; set; }
        public string Linha { get; set; }
    }

    public sealed class TestemunhaOculta
    {
        /// <summary>Quem ela é. Ninguém fica sabendo, nem o juiz.</summary>
        public string Quem { get; set; }
        /// <summary>O que o narrador diz quando ela chega.</summary>
        public string Entrada { get; set; }
        public Dictionary<LadoDaTestemunha, VersaoDaOculta> Versoes { get; set; }
    }

    /// <summary>
    /// Textos de um caso num idioma. Gerados de docs/casos/ por scripts/gerar-casos.py: edite lá, não o JSON.
    /// Quem pode saber cada parte está em "Quem sabe o quê", em docs/casos/modelo.md.
    /// </summary>
    public sealed class TextosDoCaso
    {
        public string Crime { get; set; }
        public string PenaMinima { get; set; }
        public string PenaMaxima { get; set; }
        public bool PenaSuprema { get; set; }

        /// <summary>Um item por parágrafo, como em <see cref="Depoimento"/>.</summary>
        public List<string> Narracao { get; set; }

        /// <summary>Quem mandou o depoimento que o narrador lê, com artigo: "o cone".</summary>
        public string Testemunha { get; set; }
        public List<string> Depoimento { get; set; }
        /// <summary>A mentira do depoimento. Só o jogo sabe.</summary>
        public string Brecha { get; set; }

        public List<TestemunhaOculta> Ocultas { get; set; }

        /// <summary>A verdade do caso. O juiz só recebe o que o jogo liberar.</summary>
        public List<string> Fatos { get; set; }
        public List<Prova> Provas { get; set; }

        /// <summary>O jogador sabe; o juiz, só se ele contar.</summary>
        public string Segredo { get; set; }
        /// <summary>O que cada linha de defesa ajuda e piora. Só o jogo sabe.</summary>
        public List<string> Defesas { get; set; }

        /// <summary>Os assuntos que o juiz puxa no interrogatório.</summary>
        public List<string> Perguntas { get; set; }
        /// <summary>Id do juiz → o que interessa a ele neste caso.</summary>
        public Dictionary<string, string> Ganchos { get; set; }

        /// <summary>O que o narrador conta em cada desfecho, com os nomes de <see cref="CenaDoCaso"/>.</summary>
        public Dictionary<string, string> Desfechos { get; set; }
        /// <summary>Notícias da tela de carregamento, para quando a LLM ainda não pode escrever. Null na tradução que ainda não as tem.</summary>
        public List<Manchete> Jornal { get; set; }
        /// <summary>A frase da abertura da segunda instância.</summary>
        [JsonIgnore] public string AberturaDoRecurso => Desfechos["recurso"];

        /// <summary>Caminho em Resources. Nas opções do jogo, "es" é o espanhol da América Latina.</summary>
        public static string Caminho(string casoId, string idioma) => $"Casos/{casoId}/texto-{(idioma == "es" ? "es-419" : idioma)}";

        public VersaoDaOculta Oculta(DepoimentoOculto d) => Ocultas[d.Testemunha - 1].Versoes[d.Lado];

        /// <summary>O <see cref="EventoDoRoteiro.Numero"/> da prova falsa.</summary>
        [JsonIgnore] public int NumeroDaFalsa => Provas.FindIndex(p => p.Falsa) + 1;

        /// <summary>A prova ou a pergunta de um evento do interrogatório.</summary>
        public Prova ProvaDe(EventoDoRoteiro evento) =>
            evento.Tipo == TipoDeEvento.Prova ? Provas[evento.Numero - 1] : throw new ArgumentException("O evento não é uma prova.", nameof(evento));
        public string PerguntaDe(EventoDoRoteiro evento) =>
            evento.Tipo == TipoDeEvento.Assunto ? Perguntas[evento.Numero - 1] : throw new ArgumentException("O evento não é um assunto.", nameof(evento));

        /// <summary>Recusa caso incompleto ao abrir, e não no meio do julgamento.</summary>
        public static TextosDoCaso Ler(string json, RegrasDoTribunal regras)
        {
            var c = Json.Ler<TextosDoCaso>(json) ?? throw new FormatException("Caso vazio.");
            foreach (var texto in new[] { c.Crime, c.PenaMinima, c.PenaMaxima, c.Testemunha, c.Brecha, c.Segredo }) Exigir(Tem(texto), "texto");
            foreach (var lista in new[] { c.Narracao, c.Depoimento, c.Fatos, c.Defesas, c.Perguntas }) Exigir(Tem(lista), "lista");
            Exigir(c.Provas?.Count == regras.Roteiro.Provas && c.Provas.All(p => Tem(p.Nome) && Tem(p.Acusacao) && Tem(p.Brecha)) && c.Provas.Count(p => p.Falsa) == 1, "provas");
            Exigir(c.Perguntas.Count == regras.Roteiro.Assuntos, "perguntas");
            Exigir(c.Ganchos != null && regras.Juizes.All(j => c.Ganchos.TryGetValue(j.Id, out var g) && Tem(g)), "ganchos");
            Exigir(c.Ocultas != null && DepoimentoOculto.Todos.All(d => d.Testemunha <= c.Ocultas.Count && Tem(c.Ocultas[d.Testemunha - 1].Entrada)
                && c.Ocultas[d.Testemunha - 1].Versoes?.TryGetValue(d.Lado, out var v) == true && Tem(v.Texto) && Tem(v.Chave)), "testemunhas ocultas");
            return c;
        }

        private static bool Tem(string texto) => !string.IsNullOrWhiteSpace(texto);
        private static bool Tem(List<string> lista) => lista?.Count > 0 && lista.All(Tem);

        private static void Exigir(bool ok, string parte)
        {
            if (!ok) throw new FormatException($"Caso incompleto: {parte}.");
        }
    }
}
