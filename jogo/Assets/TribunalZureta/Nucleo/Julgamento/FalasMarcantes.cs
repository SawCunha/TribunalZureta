using System;
using System.Collections.Generic;
using System.Linq;

namespace TribunalZureta
{
    /// <summary>O que o juiz respondeu a uma ação do réu. O <see cref="DiarioDoJulgamento"/> só guarda o lado do réu.</summary>
    public sealed class RespostaDoJuiz
    {
        /// <summary>Número da ação, a partir de 0: ver <see cref="Julgamento.Acoes"/>.</summary>
        public int Acao { get; set; }
        public string Texto { get; set; }
    }

    /// <summary>Uma fala do réu, com a resposta que ela teve.</summary>
    public sealed class FalaMarcante
    {
        public Jogada Jogada { get; set; }
        public string Texto { get; set; }

        /// <summary>Null se a IA falhou ou se a fala vem de um julgamento guardado antes de o jogo anotar as respostas.</summary>
        public string Resposta { get; set; }

        /// <summary>Quem ouviu a fala: no recurso, é outro.</summary>
        public string JuizId { get; set; }

        /// <summary>Rendeu prova ou humor ao réu.</summary>
        public bool Ajudou { get; set; }

        /// <summary>A testemunha oculta já tinha deposto.</summary>
        public bool DepoisDaOculta { get; set; }
    }

    /// <summary>Escolhe, entre tudo o que o réu disse, a fala que vale a pena citar. É o único lugar que decide isso.</summary>
    public static class FalasMarcantes
    {
        /// <summary>Refaz a partida pelo diário. Vale para o julgamento inteiro, com o recurso.</summary>
        /// <param name="respostas">As de <see cref="SessaoDoTribunal.Respostas"/>; pode faltar alguma.</param>
        public static IReadOnlyList<FalaMarcante> Listar(RegrasDoTribunal regras, DiarioDoJulgamento diario, IEnumerable<RespostaDoJuiz> respostas)
        {
            var porAcao = new Dictionary<int, string>();
            foreach (var r in respostas) if (!string.IsNullOrWhiteSpace(r?.Texto)) porAcao[r.Acao] = r.Texto;

            var falas = new List<FalaMarcante>();
            var (acao, provas, humor, oculta, juiz) = (0, 0, 0, false, "");
            foreach (var (j, passo, _, _) in Julgamento.Rever(regras, diario))
            {
                var ajudou = j.Provas > provas || j.Humor > humor;
                if (passo?.Tipo == TipoDePasso.Jogar)
                    falas.Add(new FalaMarcante
                    {
                        Jogada = passo.Jogada.Value, Texto = passo.Fala, Resposta = porAcao.TryGetValue(acao, out var resposta) ? resposta : null,
                        JuizId = juiz, Ajudou = ajudou, DepoisDaOculta = oculta
                    });
                else if (passo?.Tipo == TipoDePasso.Reagir) falas[falas.Count - 1].Ajudou |= ajudou;
                if (passo != null && Julgamento.EhAcao(passo.Tipo)) acao++;
                (provas, humor, oculta, juiz) = (j.Provas, j.Humor, j.OcultaDepos, j.Juiz.Id);
            }
            return falas;
        }

        /// <summary>
        /// Primeiro, a que ajudou o réu; depois, a que melhor conta a história, na ordem de <see cref="Julgamento.FatosParaResumo"/>; no empate, a mais longa.
        /// </summary>
        /// <param name="serve">Deixa de fora o que quem chama não pode citar.</param>
        /// <returns>Null se nenhuma serve.</returns>
        public static FalaMarcante Melhor(IEnumerable<FalaMarcante> falas, Func<FalaMarcante, bool> serve = null) =>
            falas.Where(f => serve == null || serve(f)).OrderByDescending(f => f.Ajudou).ThenBy(f => Julgamento.InteresseDe(f.Jogada))
                .ThenByDescending(f => f.Texto.Length).FirstOrDefault();
    }
}
