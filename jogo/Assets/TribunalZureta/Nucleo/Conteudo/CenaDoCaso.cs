using System.Collections.Generic;

namespace TribunalZureta
{
    /// <summary>Jeito de se mexer de um personagem ou objeto parado.</summary>
    public enum Movimento { Respira, Danca, Pula, Treme, Flutua, Pulsa, Pendula }

    /// <summary>Por onde passam as pecinhas do cenário.</summary>
    public enum Trajeto { Cai, Sobe, Atravessa }

    /// <summary>O que já existe no tribunal e aparece também nas outras cenas.</summary>
    public enum Peca { Testemunha, Objeto, Juiz }

    /// <summary>Uma parada da câmera na abertura: uma peça do tribunal ou um ponto do cenário.</summary>
    public sealed class Enquadramento
    {
        public Peca? Peca { get; set; }
        public float X { get; set; }
        public float Y { get; set; }
        public float Zoom { get; set; }
    }

    /// <summary>
    /// Um desenho de um desfecho. Com <see cref="Peca"/>, X e Y são o centro dela; sem, o desenho ocupa o quadro inteiro
    /// e X e Y são o ponto de onde ele gira e estica.
    /// </summary>
    public sealed class CamadaDoDesfecho
    {
        public Peca? Peca { get; set; }
        public float X { get; set; }
        public float Y { get; set; }
        public float Lado { get; set; }
        public Movimento Movimento { get; set; }
    }

    /// <summary>Movimentos, abertura e desfechos de um caso. Vêm de Resources/Dados/cenas.json, gerado por arte/casos.</summary>
    public sealed class CenaDoCaso
    {
        /// <summary>Os desfechos de cada caso, em <see cref="Desfechos"/> e nos textos dele.</summary>
        public const string Vitoria = "vitoria", Minima = "minima", Maxima = "maxima", VitoriaNoRecurso = "vitoria-recurso", DerrotaNoRecurso = "derrota-recurso";

        /// <summary>Igual para todos os casos: o desenho fica em Dados/pena-suprema.</summary>
        public const string Suprema = "suprema";

        public Movimento Testemunha { get; set; }
        public Movimento Objeto { get; set; }
        public Trajeto Vida { get; set; }
        public List<Enquadramento> Abertura { get; set; }
        public List<Enquadramento> Recurso { get; set; }
        /// <summary>As camadas de cada desfecho, de trás para a frente.</summary>
        public Dictionary<string, List<CamadaDoDesfecho>> Desfechos { get; set; }

        public static Dictionary<string, CenaDoCaso> LerTodas(string json) => Json.Ler<Dictionary<string, CenaDoCaso>>(json);

        public static List<CamadaDoDesfecho> LerCamadas(string json) => Json.Ler<List<CamadaDoDesfecho>>(json);

        public static string DesfechoDe(Pena pena, bool noRecurso) => pena switch
        {
            Pena.Suprema => Suprema,
            Pena.Absolvido => noRecurso ? VitoriaNoRecurso : Vitoria,
            _ when noRecurso => DerrotaNoRecurso,
            Pena.Maxima => Maxima,
            _ => Minima
        };
    }
}
