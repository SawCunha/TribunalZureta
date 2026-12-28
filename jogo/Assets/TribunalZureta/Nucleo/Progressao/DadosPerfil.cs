using System;
using System.Collections.Generic;
using System.Linq;
using Newtonsoft.Json;

namespace TribunalZureta
{
    /// <summary>
    /// Conteúdo do arquivo de save: só números, textos e ids.
    /// Ao mudar o formato, suba <see cref="VersaoAtual"/> e acrescente uma migração em <see cref="Migracoes"/>.
    /// </summary>
    public sealed class DadosPerfil
    {
        public const int VersaoAtual = 8;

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

        /// <summary>Cada julgamento terminado, do mais antigo para o mais novo. Os de antes da versão 5 só estão nos totais.</summary>
        public List<Registro> Historico { get; set; } = new List<Registro>();

        /// <summary>Id do caso → julgamento deixado pela metade. Um por caso.</summary>
        public Dictionary<string, PartidaSalva> Andamentos { get; set; } = new Dictionary<string, PartidaSalva>();

        /// <summary>Avisos da partida guiada que o jogador já viu ou pulou. Vazio: nenhum apareceu.</summary>
        public SortedSet<string> GuiaVisto { get; set; } = new SortedSet<string>(StringComparer.Ordinal);

        /// <summary>O jogador ligou o modo sem filtro neste save. Se ele já está aberto, quem diz são as estatísticas.</summary>
        public bool SemFiltro { get; set; }

        /// <summary>O jogador já soube que o modo sem filtro abriu.</summary>
        public bool SemFiltroAvisado { get; set; }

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
            Historico ??= new List<Registro>();
            Historico.RemoveAll(r => r == null || string.IsNullOrEmpty(r.CasoId) || string.IsNullOrEmpty(r.OponenteId));
            Andamentos ??= new Dictionary<string, PartidaSalva>();
            foreach (var caso in new List<string>(Andamentos.Keys))
                if (Andamentos[caso]?.Completa(caso) != true) Andamentos.Remove(caso);
            GuiaVisto ??= new SortedSet<string>(StringComparer.Ordinal);
            GuiaVisto.RemoveWhere(string.IsNullOrWhiteSpace);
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

        // ---- Desde a versão 8: o que veio antes não foi contado ----

        public int ContradicoesApontadas { get; set; }

        /// <summary>Absolvições em que o réu contou o segredo.</summary>
        public int AbsolvicoesComSegredoContado { get; set; }

        /// <summary>Vezes em que venceu um caso sem ofender nem quebrar o regulamento.</summary>
        public int VitoriasSemOfensa { get; set; }

        /// <summary>Absolvições com o juiz no último aviso.</summary>
        public int AbsolvicoesNoUltimoAviso { get; set; }

        /// <summary>Absolvições em que o réu usou a favor uma regra que o juiz inventou.</summary>
        public int AbsolvicoesComRegraInventada { get; set; }

        /// <summary>Julgamentos que o juiz encerrou por falta de paciência.</summary>
        public int SessoesEncerradas { get; set; }

        /// <summary>Juízes formalistas travados com um artigo contraditório.</summary>
        public int Panes { get; set; }

        /// <summary>Casos criados pela IA. Nada deles entra nas contas da carreira, acima.</summary>
        public int CasosInventadosTerminados { get; set; }
        public int CasosInventadosAbsolvidos { get; set; }

        /// <summary>Quantos o jogador escolheu guardar. Apagar um depois não diminui.</summary>
        public int CasosInventadosGuardados { get; set; }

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
            ContradicoesApontadas = Math.Max(0, ContradicoesApontadas);
            AbsolvicoesComSegredoContado = Math.Max(0, AbsolvicoesComSegredoContado);
            VitoriasSemOfensa = Math.Max(0, VitoriasSemOfensa);
            AbsolvicoesNoUltimoAviso = Math.Max(0, AbsolvicoesNoUltimoAviso);
            AbsolvicoesComRegraInventada = Math.Max(0, AbsolvicoesComRegraInventada);
            SessoesEncerradas = Math.Max(0, SessoesEncerradas);
            Panes = Math.Max(0, Panes);
            CasosInventadosTerminados = Math.Max(0, CasosInventadosTerminados);
            CasosInventadosAbsolvidos = Math.Max(0, CasosInventadosAbsolvidos);
            CasosInventadosGuardados = Math.Max(0, CasosInventadosGuardados);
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

    /// <summary>Um julgamento terminado, para o jogador rever a carreira.</summary>
    public sealed class Registro
    {
        /// <summary>UTC em ISO 8601.</summary>
        public string Data { get; set; }
        public Papel Papel { get; set; }
        public string CasoId { get; set; }
        public string OponenteId { get; set; }

        /// <summary>Quem julgou o recurso, ou null.</summary>
        public string JuizDoRecursoId { get; set; }
        public Veredito Veredito { get; set; }

        /// <summary>A pena exata. Null nos julgamentos de antes da 1.1.0.</summary>
        public Pena? Pena { get; set; }

        /// <summary>A que o primeiro juiz deu. Null também se não houve recurso.</summary>
        public Pena? PenaAntesDoRecurso { get; set; }
    }

    public sealed class Placar
    {
        public int Julgamentos { get; set; }
        public int Absolvicoes { get; set; }

        [JsonIgnore] public int Derrotas => Math.Max(0, Julgamentos - Absolvicoes);

        /// <summary>Só nos casos do Bandido: absolvido pelo juiz responsável, ou no recurso contra ele.</summary>
        public bool Vencido { get; set; }
    }
}
