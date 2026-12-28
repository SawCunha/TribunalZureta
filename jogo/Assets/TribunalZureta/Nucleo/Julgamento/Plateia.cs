using System;

namespace TribunalZureta
{
    /// <summary>De que lado a plateia está, em relação ao réu. É o que o jogador vê de <see cref="Julgamento.Total"/>, sem o número.</summary>
    public enum OpiniaoDaPlateia { Contra, Dividida, Favor }

    /// <summary>
    /// Mostra o que sairia se a sentença fosse agora: absolvição, pena mínima ou pior.
    /// O que o réu ganhou com a testemunha oculta fica de fora até ele ganhar outra coisa: se a plateia mudasse logo depois
    /// de usá-la ou desmenti-la, contaria de que lado ela estava.
    /// </summary>
    public static class Plateia
    {
        /// <summary>Refaz a partida pelo diário: quem continua um julgamento guardado vê a mesma plateia.</summary>
        /// <returns>Null com a pena já decidida: antes de ela ser lida, a plateia não pode adiantá-la. Depois, use <see cref="DaPena"/>.</returns>
        public static OpiniaoDaPlateia? Opiniao(RegrasDoTribunal regras, DiarioDoJulgamento diario)
        {
            Julgamento j = null;
            int provas = 0, humor = 0, nivel = 0, provasEmSegredo = 0, nivelEmSegredo = 0;
            Recurso? recurso = null;
            foreach (var (julgamento, passo, _, _) in Julgamento.Rever(regras, diario))
            {
                j = julgamento;
                if (passo?.Tipo == TipoDePasso.Recorrer)
                {
                    // Com outro juiz tudo recomeça, e a mudança se explica por ele.
                    recurso = passo.Recurso;
                    provasEmSegredo = nivelEmSegredo = 0;
                }
                else if (passo?.Tipo == TipoDePasso.Jogar && EhDaOculta(passo.Jogada))
                {
                    provasEmSegredo += j.Provas - provas;
                    nivelEmSegredo += j.Nivel - nivel;
                }
                else if (j.Provas > provas || j.Humor > humor) provasEmSegredo = nivelEmSegredo = 0;
                (provas, humor, nivel) = (j.Provas, j.Humor, j.Nivel);
            }
            if (j.Fase == Fase.Sentenca || j.Fase == Fase.PenaSuprema || j.Fase == Fase.Encerrado) return null;

            var total = Julgamento.Somar(Math.Max(1, Math.Min(RegrasDoJuiz.NivelMaximo, nivel - nivelEmSegredo)), provas - provasEmSegredo, humor);
            if (recurso == null) return total >= j.Absolve ? OpiniaoDaPlateia.Favor : total >= regras.Balanco.Minima ? OpiniaoDaPlateia.Dividida : OpiniaoDaPlateia.Contra;

            // No recurso só conta o que se ganhou nele, como em Julgamento.DecidirRecurso.
            var ganho = j.GanhoNoRecurso - provasEmSegredo;
            if (recurso == Recurso.Reducao) return ganho > 0 ? OpiniaoDaPlateia.Favor : ganho == 0 ? OpiniaoDaPlateia.Dividida : OpiniaoDaPlateia.Contra;
            return ganho <= 0 ? OpiniaoDaPlateia.Contra : total >= j.Absolve ? OpiniaoDaPlateia.Favor : OpiniaoDaPlateia.Dividida;
        }

        /// <summary>Depois que a pena é lida.</summary>
        public static OpiniaoDaPlateia DaPena(Pena pena) =>
            pena == Pena.Absolvido ? OpiniaoDaPlateia.Favor : pena == Pena.Minima ? OpiniaoDaPlateia.Dividida : OpiniaoDaPlateia.Contra;

        /// <summary>A tela não festeja nem acusa estas jogadas: só o juiz reage a elas.</summary>
        public static bool EhDaOculta(Jogada? jogada) => jogada == Jogada.DesmentirOculta || jogada == Jogada.UsarOculta;
    }

    /// <summary>O que aconteceu numa boa jogada, para o carimbo na tela. O texto fica em "partida.carimbo.(nome)".</summary>
    public enum Carimbo { ProvaDerrubada, ContradicaoExposta, JuizEmPane }

    public static class Carimbos
    {
        /// <returns>Null se a fala não merece carimbo. Boa jogada com a testemunha oculta nunca tem: revelaria o lado dela.</returns>
        public static Carimbo? De(Lance lance)
        {
            if (!lance.BoaJogada || Plateia.EhDaOculta(lance.Jogada)) return null;
            switch (lance.Direcao)
            {
                case Direcao.DescartarProvaFalsa: return Carimbo.ProvaDerrubada;
                case Direcao.ReconhecerContradicao: return Carimbo.ContradicaoExposta;
                case Direcao.EntrarEmPane: return Carimbo.JuizEmPane;
                default: return null;
            }
        }
    }
}
