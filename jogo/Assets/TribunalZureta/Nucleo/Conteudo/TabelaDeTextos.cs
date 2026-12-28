using System.Collections.Generic;

namespace TribunalZureta
{
    /// <summary>Textos da interface, por chave e idioma.</summary>
    public sealed class TabelaDeTextos
    {
        private readonly Dictionary<string, Dictionary<string, string>> _textos;

        private TabelaDeTextos(Dictionary<string, Dictionary<string, string>> textos) => _textos = textos;

        public IReadOnlyCollection<string> Chaves => _textos.Keys;

        public static TabelaDeTextos Ler(string json) =>
            new TabelaDeTextos(Json.Ler<Dictionary<string, Dictionary<string, string>>>(json));

        public bool Tem(string chave, string idioma) => Achar(chave, idioma) != null;

        /// <summary>Sem tradução, devolve a própria chave: a falha aparece na tela em vez de travar o jogo.</summary>
        public string De(string chave, string idioma) => Achar(chave, idioma) ?? chave;

        /// <summary>Todos os textos de um idioma.</summary>
        public IEnumerable<string> Todos(string idioma)
        {
            foreach (var chave in _textos.Keys)
                if (Achar(chave, idioma) is string texto) yield return texto;
        }

        // Sem o texto da região, vale o da língua: "es-ES" lê "es".
        private string Achar(string chave, string idioma)
        {
            if (!_textos.TryGetValue(chave, out var porIdioma)) return null;
            if (!porIdioma.TryGetValue(idioma, out var texto)) porIdioma.TryGetValue(idioma.Split('-')[0], out texto);
            return string.IsNullOrWhiteSpace(texto) ? null : texto;
        }
    }
}
