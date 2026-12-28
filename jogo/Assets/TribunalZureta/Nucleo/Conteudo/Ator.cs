using System.Collections.Generic;

namespace TribunalZureta
{
    /// <summary>Como um personagem aparece e soa no julgamento. Fica em Resources/Dados/atores.json, pelo id dele.</summary>
    public sealed class Ator
    {
        /// <summary>Nome do timbre em <c>ArquivosDeIA.VozDeTeste</c>. As vozes são geradas por IA.</summary>
        public string Voz { get; set; }

        /// <summary>Altura do timbre em Hz, para quem lê textos longos soar sempre igual; ver <see cref="TribunalZureta.Voz.AlturaFixa"/>.</summary>
        public float? Altura { get; set; }

        /// <summary>Quem fala no lugar deste em outro idioma, para o sotaque ser do país. O tom que ele não disser é o de sempre.</summary>
        public Dictionary<Idioma, Ator> Nativos { get; set; }

        /// <summary>O jeito de falar: controles do ZONOS3 somados ao timbre.</summary>
        public Dictionary<string, float> Tom { get; set; }

        /// <summary>O que muda no tom sob pressão, por cima do de sempre: é onde ficam os gritos e os sussurros. Null se não muda.</summary>
        public Dictionary<string, float> Pressao { get; set; }
        public float? AlturaSobPressao { get; set; }

        /// <summary>Expressões de quando gosta e de quando se irrita: cada um tem as suas em Resources/Personagens.</summary>
        public string Agrada { get; set; }
        public string Irrita { get; set; }

        public Ator Em(Idioma idioma) => Nativos == null || !Nativos.TryGetValue(idioma, out var nativo) ? this : new Ator
        {
            Voz = nativo.Voz, Altura = nativo.Altura, AlturaSobPressao = nativo.AlturaSobPressao,
            Tom = nativo.Tom ?? Tom, Pressao = nativo.Pressao ?? Pressao, Agrada = Agrada, Irrita = Irrita
        };

        /// <param name="arquivo">Caminho do timbre <see cref="Voz"/>.</param>
        /// <param name="aoVivo">Para a conversa; em texto pronto, a voz fica mais firme sem isto.</param>
        public TribunalZureta.Voz CriarVoz(string arquivo, Idioma idioma, bool aoVivo = false, bool sobPressao = false, bool disfarcada = false)
        {
            var tom = Tom;
            if (sobPressao && Pressao != null)
            {
                tom = Tom == null ? new Dictionary<string, float>() : new Dictionary<string, float>(Tom);
                foreach (var controle in Pressao) tom[controle.Key] = controle.Value;
            }
            return new TribunalZureta.Voz(arquivo, idioma, tom, 7, disfarcada, sobPressao ? AlturaSobPressao ?? Altura : Altura, aoVivo);
        }

        public static Dictionary<string, Ator> LerTodos(string json) => Json.Ler<Dictionary<string, Ator>>(json);
    }
}
