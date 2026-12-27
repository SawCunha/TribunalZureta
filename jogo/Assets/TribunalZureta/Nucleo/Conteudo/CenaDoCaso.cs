using System.Collections.Generic;

namespace TribunalZureta
{
    /// <summary>Jeito de se mexer de um personagem ou objeto parado.</summary>
    public enum Movimento { Respira, Danca, Pula, Treme, Flutua, Pulsa, Pendula }

    /// <summary>Por onde passam as pecinhas do cenário.</summary>
    public enum Trajeto { Cai, Sobe, Atravessa }

    /// <summary>Movimentos de um caso. Vêm de Resources/Dados/cenas.json, gerado por arte/casos.</summary>
    public sealed class CenaDoCaso
    {
        public Movimento Testemunha { get; set; }
        public Movimento Objeto { get; set; }
        public Trajeto Vida { get; set; }

        public static Dictionary<string, CenaDoCaso> LerTodas(string json) => Json.Ler<Dictionary<string, CenaDoCaso>>(json);
    }
}
