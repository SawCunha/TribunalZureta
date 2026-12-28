namespace TribunalZureta
{
    /// <summary>Um caso criado pela IA. Não está no catálogo: quem o guarda leva tudo o que a partida usa.</summary>
    public sealed class CasoInventado
    {
        /// <summary>O título do cartaz, no idioma em que o caso nasceu.</summary>
        public string Nome { get; set; }

        /// <summary>Ids dos casos do catálogo de onde vem cada desenho.</summary>
        public string Testemunha { get; set; }
        public string Objeto { get; set; }
        public string Cenario { get; set; }

        public TextosDoCaso Textos { get; set; }

        internal bool Completo => !string.IsNullOrEmpty(Nome) && !string.IsNullOrEmpty(Testemunha) && !string.IsNullOrEmpty(Objeto)
            && !string.IsNullOrEmpty(Cenario) && Textos != null;
    }
}
