using System;
using System.Collections.Generic;
using System.Linq;

namespace TribunalZureta
{
    /// <summary>Número do perfil que uma conquista observa, sempre dentro de um papel.</summary>
    public enum Metrica
    {
        Julgamentos,
        Absolvicoes,
        Condenacoes,
        PenasSupremas,
        ProvasFalsasDerrubadas,
        SubornosAceitos,
        SubornosRecusados,
        CasosDiferentes,
        /// <summary>Como Bandido, só vale caso vencido: ver <see cref="Perfil.CasoVencido"/>.</summary>
        CasosDiferentesComAbsolvicao,
        CasosDiferentesComCondenacao,
        OponentesDiferentesComAbsolvicao,

        // Com o que o save já guardava antes da versão 8.
        AbsolvicoesNoRecurso,
        /// <summary>Os artigos são do save, não do papel.</summary>
        ArtigosDescobertos,
        /// <summary>A Pena Suprema também conta.</summary>
        MaisDerrotasNumCaso,

        // Contam desde a versão 8 do save.
        ContradicoesApontadas,
        AbsolvicoesComSegredoContado,
        VitoriasSemOfensa,
        AbsolvicoesNoUltimoAviso,
        AbsolvicoesComRegraInventada,
        SessoesEncerradas,
        Panes,
        CasosInventadosTerminados,
        CasosInventadosAbsolvidos,
        CasosInventadosGuardados
    }

    /// <summary>Em que parte da tela a conquista fica, nesta ordem. O nome está no texto "conquistas.grupo.X".</summary>
    public enum GrupoDeConquistas { Carreira, CasoDaIA }

    public sealed class Conquista
    {
        /// <summary>Também dá nome ao símbolo e aos textos "conquista.id.nome" e "conquista.id.descricao".</summary>
        public string Id { get; set; }
        public Papel? Papel { get; set; }
        public Metrica? Metrica { get; set; }
        public int Meta { get; set; }

        /// <summary>Só muda o destaque na tela.</summary>
        public bool Rara { get; set; }

        public GrupoDeConquistas Grupo { get; set; }

        /// <summary>Até ser ganha, a tela não conta qual é nem como ganhar.</summary>
        public bool Secreta { get; set; }

        /// <summary>O modo dela ainda não existe no jogo: não aparece, não entra no total e não pode ser ganha.</summary>
        public bool Aguarda { get; set; }
    }

    public sealed class Caso
    {
        public string Id { get; set; }

        /// <summary>Id do juiz responsável: só a absolvição dele, ou o recurso contra ele, vence o caso. Cada caso tem o seu.</summary>
        public string Juiz { get; set; }
    }

    public sealed class Personagem
    {
        public string Id { get; set; }
        public string Nome { get; set; }
        public Papel? Papel { get; set; }
    }

    /// <summary>Conteúdo do jogo que a progressão conhece. Vem dos JSON em Resources/Dados.</summary>
    public sealed class Catalogo
    {
        private sealed class ArquivoConteudo
        {
            public List<Caso> Casos { get; set; }
            public List<Personagem> Personagens { get; set; }
        }

        private Catalogo(List<Caso> casos, List<Personagem> personagens, List<Conquista> conquistas)
        {
            Casos = casos;
            Personagens = personagens;
            Conquistas = conquistas;
        }

        /// <summary>Na ordem em que são liberados.</summary>
        public IReadOnlyList<Caso> Casos { get; }
        public IReadOnlyList<Personagem> Personagens { get; }
        public IReadOnlyList<Conquista> Conquistas { get; }

        /// <summary>Lê os dois JSON e recusa conteúdo malformado já ao abrir o jogo.</summary>
        public static Catalogo Ler(string jsonConteudo, string jsonConquistas)
        {
            var conteudo = Json.Ler<ArquivoConteudo>(jsonConteudo);
            var conquistas = Json.Ler<List<Conquista>>(jsonConquistas);
            if (conteudo?.Casos == null || conteudo.Personagens == null || conquistas == null)
                throw new FormatException("Catálogo incompleto.");

            ConferirIds("caso", conteudo.Casos.Select(c => c.Id));
            ConferirIds("personagem", conteudo.Personagens.Select(p => p.Id));
            ConferirIds("conquista", conquistas.Select(c => c.Id));

            foreach (var p in conteudo.Personagens)
                if (p.Papel == null || string.IsNullOrWhiteSpace(p.Nome))
                    throw new FormatException($"Personagem '{p.Id}' sem papel ou nome.");
            ConferirIds("juiz responsável", conteudo.Casos.Select(c => c.Juiz));
            foreach (var c in conteudo.Casos)
                if (!conteudo.Personagens.Any(p => p.Id == c.Juiz && p.Papel == Papel.Juiz))
                    throw new FormatException($"O juiz '{c.Juiz}', do caso '{c.Id}', não existe.");
            foreach (var c in conquistas)
                if (c.Papel == null || c.Metrica == null || c.Meta < 1)
                    throw new FormatException($"Conquista '{c.Id}' incompleta.");

            return new Catalogo(conteudo.Casos, conteudo.Personagens, conquistas);
        }

        private static void ConferirIds(string tipo, IEnumerable<string> ids)
        {
            var vistos = new HashSet<string>();
            foreach (var id in ids)
                if (string.IsNullOrWhiteSpace(id) || !vistos.Add(id))
                    throw new FormatException($"Id de {tipo} vazio ou repetido: '{id}'.");
        }
    }
}
