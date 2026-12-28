namespace TribunalZureta
{
    /// <summary>Como o jogador responde ao tribunal: uma escolha só, que vale para a partida inteira. Os nomes vão para o save: não mude.</summary>
    public enum FormaDeResposta { Voz, Texto }

    /// <summary>Um julgamento deixado pela metade, na vez do jogador.</summary>
    public sealed class PartidaSalva
    {
        public DiarioDoJulgamento Diario { get; set; }
        public EstadoDaSessao Sessao { get; set; }

        /// <summary>Código do idioma em que a IA julga, como "pt-BR". Pode não ser o da interface.</summary>
        public string Idioma { get; set; }

        /// <summary>Null nos julgamentos guardados antes da versão 8: vale a opção atual.</summary>
        public FormaDeResposta? Resposta { get; set; }

        /// <summary>Começou no modo sem filtro, e segue nele mesmo que o jogador o desligue.</summary>
        public bool SemFiltro { get; set; }

        /// <summary>O caso inteiro, se a IA o criou. Null nos casos do catálogo, que têm arquivo próprio.</summary>
        public CasoInventado Caso { get; set; }

        internal bool Completa(string casoId) =>
            Diario?.Passos != null && Diario.CasoId == casoId && !string.IsNullOrEmpty(Diario.Id) && !string.IsNullOrEmpty(Diario.JuizId)
            && Sessao?.Conversa != null && !string.IsNullOrEmpty(Idioma) && (Caso == null || Caso.Completo);
    }
}
