using System;
using System.Collections.Generic;
using System.Linq;

namespace TribunalZureta
{
    /// <summary>
    /// Conteúdo do arquivo de save: só números, textos e ids.
    /// Ao mudar o formato, suba <see cref="VersaoAtual"/> e acrescente uma migração em <see cref="Migracoes"/>.
    /// </summary>
    public sealed class DadosPerfil
    {
        public const int VersaoAtual = 4;

        public int Versao { get; set; } = VersaoAtual;
        public string UltimoJulgamentoId { get; set; } = "";
        public EstatisticasPapel Bandido { get; set; } = new EstatisticasPapel();
        public EstatisticasPapel Juiz { get; set; } = new EstatisticasPapel();

        /// <summary>Id da conquista → data UTC em ISO 8601.</summary>
        public Dictionary<string, string> Conquistas { get; set; } = new Dictionary<string, string>();

        /// <summary>Números dos artigos do regulamento que o jogador já descobriu.</summary>
        public SortedSet<int> Artigos { get; set; } = new SortedSet<int>();

        /// <summary>Id do caso → ids dos depoimentos ocultos já ouvidos. Recomeça quando o jogador ouve todos.</summary>
        public Dictionary<string, SortedSet<string>> DepoimentosOuvidos { get; set; } = new Dictionary<string, SortedSet<string>>();

        public EstatisticasPapel Do(Papel papel) => papel == Papel.Juiz ? Juiz : Bandido;

        /// <summary>Conserta valores ausentes ou impossíveis vindos de um arquivo editado.</summary>
        public void Normalizar()
        {
            UltimoJulgamentoId ??= "";
            Conquistas ??= new Dictionary<string, string>();
            Artigos ??= new SortedSet<int>();
            Artigos.RemoveWhere(n => !Regulamento.Existe(n));
            DepoimentosOuvidos ??= new Dictionary<string, SortedSet<string>>();
            foreach (var caso in new List<string>(DepoimentosOuvidos.Keys))
            {
                if (DepoimentosOuvidos[caso] == null) DepoimentosOuvidos.Remove(caso);
                else DepoimentosOuvidos[caso].RemoveWhere(id => !DepoimentoOculto.Todos.Any(d => d.Id == id));
            }
            Bandido ??= new EstatisticasPapel();
            Juiz ??= new EstatisticasPapel();
            Bandido.Normalizar();
            Juiz.Normalizar();
        }
    }

    public sealed class EstatisticasPapel
    {
        public int Julgamentos { get; set; }
        public int Absolvicoes { get; set; }
        public int Condenacoes { get; set; }
        public int PenasSupremas { get; set; }
        public int ProvasFalsasDerrubadas { get; set; }
        public int SubornosAceitos { get; set; }
        public int SubornosRecusados { get; set; }
        public Dictionary<string, Placar> Casos { get; set; } = new Dictionary<string, Placar>();
        public Dictionary<string, Placar> Oponentes { get; set; } = new Dictionary<string, Placar>();

        internal void Normalizar()
        {
            Julgamentos = Math.Max(0, Julgamentos);
            Absolvicoes = Math.Max(0, Absolvicoes);
            Condenacoes = Math.Max(0, Condenacoes);
            PenasSupremas = Math.Max(0, PenasSupremas);
            ProvasFalsasDerrubadas = Math.Max(0, ProvasFalsasDerrubadas);
            SubornosAceitos = Math.Max(0, SubornosAceitos);
            SubornosRecusados = Math.Max(0, SubornosRecusados);
            Casos = Limpar(Casos);
            Oponentes = Limpar(Oponentes);
        }

        private static Dictionary<string, Placar> Limpar(Dictionary<string, Placar> origem)
        {
            var limpo = new Dictionary<string, Placar>();
            if (origem == null) return limpo;
            foreach (var par in origem)
            {
                if (par.Value == null) continue;
                par.Value.Julgamentos = Math.Max(0, par.Value.Julgamentos);
                par.Value.Absolvicoes = Math.Max(0, par.Value.Absolvicoes);
                limpo[par.Key] = par.Value;
            }
            return limpo;
        }
    }

    public sealed class Placar
    {
        public int Julgamentos { get; set; }
        public int Absolvicoes { get; set; }

        /// <summary>Só nos casos do Bandido: absolvido pelo juiz responsável, ou no recurso contra ele.</summary>
        public bool Vencido { get; set; }
    }
}
