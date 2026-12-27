using System.Collections.Generic;

namespace TribunalZureta
{
    /// <summary>Parte do regulamento. O id dá nome ao símbolo e ao texto "regulamento.id".</summary>
    public sealed class Capitulo
    {
        internal Capitulo(string id, int primeiro, int ultimo) => (Id, Primeiro, Ultimo) = (id, primeiro, ultimo);

        public string Id { get; }
        public int Primeiro { get; }
        public int Ultimo { get; }
    }

    /// <summary>Os artigos de docs/jogo/regulamento.md. O texto de cada um está em textos.json, em "artigo.numero".</summary>
    public static class Regulamento
    {
        /// <summary>A numeração é fixa: juízes e jogadores citam pelo número.</summary>
        public const int Artigos = 69;

        public static readonly IReadOnlyList<Capitulo> Capitulos = new[]
        {
            new Capitulo("linguagem", 1, 17),
            new Capitulo("etiqueta", 18, 35),
            new Capitulo("prova", 36, 52),
            new Capitulo("contraditorias", 53, Artigos)
        };

        public static bool Existe(int artigo) => artigo >= 1 && artigo <= Artigos;
    }
}
