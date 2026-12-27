namespace TribunalZureta
{
    /// <summary>Um julgamento deixado pela metade, na vez do jogador.</summary>
    public sealed class PartidaSalva
    {
        public DiarioDoJulgamento Diario { get; set; }
        public EstadoDaSessao Sessao { get; set; }

        /// <summary>Código do idioma em que a IA julga, como "pt-BR". Pode não ser o da interface.</summary>
        public string Idioma { get; set; }

        internal bool Completa(string casoId) =>
            Diario?.Passos != null && Diario.CasoId == casoId && !string.IsNullOrEmpty(Diario.Id) && !string.IsNullOrEmpty(Diario.JuizId)
            && Sessao?.Conversa != null && !string.IsNullOrEmpty(Idioma);
    }
}
