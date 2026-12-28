using System;
using System.Collections.Generic;
using System.Linq;

namespace TribunalZureta
{
    /// <summary>O caso em julgamento, com tudo o que os textos da IA podem citar dele.</summary>
    public sealed class Causa
    {
        private readonly Func<int, string> _artigo;

        /// <param name="artigo">Texto do artigo do regulamento, pelo número.</param>
        /// <param name="oculta">A versão sorteada da testemunha oculta, ou null se o caso não tem.</param>
        public Causa(TextosDaIA textos, TextosDoCaso caso, Func<int, string> artigo, DepoimentoOculto oculta)
        {
            Textos = textos ?? throw new ArgumentNullException(nameof(textos));
            Caso = caso ?? throw new ArgumentNullException(nameof(caso));
            _artigo = artigo ?? throw new ArgumentNullException(nameof(artigo));
            Oculta = oculta;

            var falsa = caso.Provas.Single(p => p.Falsa);
            Valores = new Dictionary<string, string>
            {
                ["crime"] = caso.Crime,
                ["testemunha"] = caso.Testemunha,
                ["brecha"] = caso.Brecha,
                ["segredo"] = caso.Segredo,
                ["falsa"] = falsa.Nome,
                ["brechaDaFalsa"] = falsa.Brecha,
                ["verdadeiras"] = string.Join("; ", caso.Provas.Where(p => !p.Falsa).Select(p => TextosDaIA.Preencher(textos.Jogadas.ProvaComBrecha, new Dictionary<string, string> { ["nome"] = p.Nome, ["brecha"] = p.Brecha }))),
                ["penaMinima"] = caso.PenaMinima,
                ["penaMaxima"] = caso.PenaMaxima
            };
            if (oculta != null) Valores["chave"] = caso.Oculta(oculta).Chave;
        }

        public TextosDaIA Textos { get; }
        public TextosDoCaso Caso { get; }
        public DepoimentoOculto Oculta { get; }
        private Dictionary<string, string> Valores { get; }

        /// <summary>Textos que mostram as palavras comuns da língua e as do assunto; ver <see cref="PalavrasGastas"/>.</summary>
        public IEnumerable<string> Assunto => Enumerable.Range(1, Regulamento.Artigos).Select(_artigo)
            .Concat(Caso.Narracao).Concat(Caso.Depoimento).Concat(Caso.Perguntas).Concat(Caso.Provas.Select(p => p.Nome + " " + p.Acusacao))
            .Concat(new[] { Caso.Crime, Textos.Instrucoes });

        public string Artigo(int numero) => _artigo(numero);

        public string Preencher(string modelo, params (string nome, string valor)[] extras)
        {
            if (extras.Length == 0) return TextosDaIA.Preencher(modelo, Valores);
            var tudo = new Dictionary<string, string>(Valores);
            foreach (var (nome, valor) in extras) tudo[nome] = valor;
            return TextosDaIA.Preencher(modelo, tudo);
        }

        /// <summary>O que o juiz sabe. Brechas, prova falsa, segredo e lado da testemunha ficam de fora: ele só sabe quando o jogo conta.</summary>
        /// <param name="depoimentoLido">O narrador já leu o depoimento por escrito.</param>
        /// <param name="ocultaDepos">A testemunha oculta já falou.</param>
        /// <param name="regras">As que ele inventou nesta partida.</param>
        /// <param name="recurso">Texto da segunda instância, ou null na primeira.</param>
        /// <param name="semFiltro">Troca o trecho do palavrão pelo do modo sem filtro. Só aqui: as perguntas do <see cref="Reconhecedor"/> são as mesmas nos dois modos.</param>
        public string Instrucoes(FichaDoJuiz juiz, string juizId, bool palavraoLivre, bool depoimentoLido, bool ocultaDepos, string recurso = null, IReadOnlyList<RegraInventada> regras = null, bool semFiltro = false)
        {
            var partes = new List<string>
            {
                Preencher(Textos.Instrucoes,
                    ("juiz", juiz.Nome), ("cargo", juiz.Cargo), ("ficha", juiz.Ficha), ("narracao", string.Join("\n", Caso.Narracao)),
                    ("provas", string.Join("\n", Caso.Provas.Select(p => Preencher(Textos.Prova, ("nome", p.Nome), ("acusacao", p.Acusacao))))),
                    ("gancho", Caso.Ganchos[juizId]), ("palavrao", semFiltro ? Textos.SemFiltro : palavraoLivre ? Textos.PalavraoLivre : Textos.PalavraoBloqueado))
            };
            if (depoimentoLido) partes.Add(Preencher(Textos.Depoimento, ("texto", string.Join("\n", Caso.Depoimento))));
            if (ocultaDepos && Oculta != null) partes.Add(Preencher(Textos.Oculta, ("texto", string.Join("\n", Caso.Oculta(Oculta).Texto))));
            if (recurso != null) partes.Add(recurso);
            if (regras?.Count > 0) partes.Add(Preencher(Textos.Regra.Lembrar, ("regras", string.Join("\n", regras.Select(r => "- " + r.Texto)))));
            return string.Join("\n\n", partes);
        }
    }
}
