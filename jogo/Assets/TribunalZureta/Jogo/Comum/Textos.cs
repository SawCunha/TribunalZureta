using System;
using System.Globalization;
using Unity.Scripting.LifecycleManagement;
using UnityEngine.UIElements;

namespace TribunalZureta
{
    /// <summary>Textos da interface no idioma escolhido. Ficam em Resources/Dados/textos.json.</summary>
    [AutoStaticsCleanup]
    public static partial class Textos
    {
        private static TabelaDeTextos _tabela;

        public static string[] Idiomas => new[] { "pt-BR", "en", "es", "es-ES" };

        /// <summary>Na ordem de <see cref="Idiomas"/>, cada um escrito na própria língua.</summary>
        public static string[] NomesDosIdiomas => new[] { "Português", "English", "Español (Latinoamérica)", "Español (España)" };

        public static string De(string chave) => De(chave, Opcoes.Idioma);

        public static string De(string chave, string idioma)
        {
            _tabela ??= TabelaDeTextos.Ler(ServicoPerfil.LerTexto("Dados/textos"));
            return _tabela.De(chave, idioma);
        }

        // Formato fixo por idioma: não depende das culturas instaladas no sistema.
        public static string Data(DateTime utc) => utc.ToLocalTime().ToString(FormatoDeData, CultureInfo.InvariantCulture);
        public static string DataEHora(DateTime utc) => utc.ToLocalTime().ToString(FormatoDeData + " HH:mm", CultureInfo.InvariantCulture);
        private static string FormatoDeData => Opcoes.Idioma == "en" ? "MM/dd/yyyy" : "dd/MM/yyyy";

        /// <summary>Traduz os textos escritos no UXML como "#chave". Pode ser repetido ao trocar de idioma.</summary>
        public static void Traduzir(VisualElement raiz) => raiz.Query<TextElement>().ForEach(elemento =>
        {
            if (elemento.text != null && elemento.text.StartsWith("#", StringComparison.Ordinal)) elemento.userData = elemento.text.Substring(1);
            if (elemento.userData is string chave) elemento.text = De(chave);
        });
    }
}
