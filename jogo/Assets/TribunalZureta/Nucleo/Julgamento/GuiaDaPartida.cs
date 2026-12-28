using System;
using System.Collections.Generic;

namespace TribunalZureta
{
    /// <summary>
    /// A primeira partida guiada: diz qual aviso serve agora. Ensina que existem prova falsa e furo no depoimento, sem dizer quais.
    /// Os textos são "guia.&lt;id&gt;" em textos.json, e os já vistos ficam no save (<see cref="Perfil.ViuAviso"/>).
    /// </summary>
    public sealed class GuiaDaPartida
    {
        public const string Resposta = "resposta", Prova = "prova", Depoimento = "depoimento", Paciencia = "paciencia";

        /// <summary>Todos, na ordem em que têm vez quando dois servem ao mesmo tempo. Os ids estão nos saves: não mude.</summary>
        public static IReadOnlyList<string> Avisos { get; } = new[] { Resposta, Prova, Depoimento, Paciencia };

        private readonly HashSet<TipoDeEvento> _mostrados = new HashSet<TipoDeEvento>();

        /// <summary>O jogador já viu um destes na tela, agora ou antes de sair e continuar.</summary>
        public void Mostrou(TipoDeEvento tipo) => _mostrados.Add(tipo);

        /// <summary>Um por vez, para não virar palestra: os outros ficam para a próxima pergunta.</summary>
        /// <param name="visto">Diz se o jogador já viu ou pulou o aviso com este id.</param>
        /// <returns>Id do aviso, ou null se nenhum serve agora.</returns>
        public string Proximo(Julgamento j, Func<string, bool> visto)
        {
            foreach (var aviso in Avisos)
                if (!visto(aviso) && Serve(aviso, j)) return aviso;
            return null;
        }

        private bool Serve(string aviso, Julgamento j)
        {
            var perguntas = j.Fase == Fase.Interrogatorio || j.Fase == Fase.SegundaInstancia;
            switch (aviso)
            {
                case Resposta: return perguntas || j.Fase == Fase.DefesaFinal; // o juiz pode começar pela defesa final
                case Prova: return perguntas && _mostrados.Contains(TipoDeEvento.Prova);
                case Depoimento: return perguntas && _mostrados.Contains(TipoDeEvento.Depoimento);
                default: return perguntas && j.Paciencia < j.Juiz.Paciencia;
            }
        }
    }
}
