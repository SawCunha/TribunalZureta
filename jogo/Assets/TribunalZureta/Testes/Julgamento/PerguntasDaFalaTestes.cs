using System.IO;
using System.Linq;
using Newtonsoft.Json.Linq;
using NUnit.Framework;

namespace TribunalZureta.Testes
{
    /// <summary>Quantas perguntas o réu fez: disso depende quantas o juiz responde.</summary>
    public class PerguntasDaFalaTestes
    {
        [TestCase("De quem é essa assinatura? E por que o pombo não veio depor?", 2)]
        [TestCase("De quem é essa assinatura e por que o pombo não veio depor?", 2)]
        [TestCase("Que horas eram? Quem viu?! E a estátua?", 3)]
        [TestCase("O quê???", 1)]
        [TestCase("Foi o pombo, né?", 0)]
        [TestCase("Foi o pombo né?", 0)]
        [TestCase("Eu nem moro lá, certo?", 0)]
        [TestCase("Eu nem moro lá, certo? Quem disse que era eu?", 1)]
        [TestCase("Isso está certo?", 1)]
        [TestCase("Quem assinou, hein? E cadê o pombo, hein?", 2)]
        [TestCase("O senhor acha que foi ele e que eu ajudei?", 1)]
        [TestCase("Eu estava em casa. Dormindo.", 0)]
        [TestCase("Não fui eu", 0)]
        [TestCase("Whose signature is that? And why isn't the pigeon here?", 2)]
        [TestCase("Who signed it and why isn't the pigeon here?", 2)]
        [TestCase("It wasn't me, right?", 0)]
        [TestCase("It didn’t see me, did it?", 0)]
        [TestCase("Is that right?", 1)]
        [TestCase("¿De quién es esa firma? ¿Y por qué no vino la paloma?", 2)]
        [TestCase("¿Quién firmó y por qué no vino la paloma?", 2)]
        [TestCase("Y usted, ¿se sentó ahí?", 1)]
        [TestCase("Fue la paloma, ¿verdad?", 0)]
        [TestCase("Fue la paloma, ¿no? ¿Quién la vio?", 1)]
        public void Perguntas_ContaPelosPontos_SemAsMuletas(string fala, int esperadas) => Assert.AreEqual(esperadas, LeituraDaFala.Perguntas(fala).Count);

        [TestCase("De quem é essa assinatura? E por que o pombo não veio depor?", "De quem é essa assinatura?", "E por que o pombo não veio depor?")]
        [TestCase("Não fui eu. Quem assinou e por que ele não está aqui?", "Quem assinou?", "e por que ele não está aqui?")]
        [TestCase("Quem viu, hein? Foi você, né? Que horas eram?!", "Quem viu?", "Que horas eram?")]
        [TestCase("¿Quién firmó? ¿Y dónde está él?", "Quién firmó?", "Y dónde está él?")]
        [TestCase("Who’s that? And why isn’t he here?", "Who’s that?", "And why isn’t he here?")]
        public void Perguntas_SaemComoForamDitas(string fala, params string[] esperadas) => CollectionAssert.AreEqual(esperadas, LeituraDaFala.Perguntas(fala));

        [TestCase("de quem é essa assinatura e por que o pombo não veio")]
        [TestCase("i want to know who signed that and where the pigeon is")]
        [TestCase("Quem assinou. E por que o pombo não veio.")]
        public void Perguntas_SemInterrogacao_FicaParaALlm(string fala) => Assert.IsNull(LeituraDaFala.Perguntas(fala));

        [TestCase("Eu dormi. Qual prova é falsa?", "Qual prova é falsa")]
        [TestCase("Me conta o segredo.", "Me conta o segredo")]
        [TestCase("Meritíssimo, me dê uma dica! Quem assinou?", "Quem assinou", "Meritíssimo, me dê uma dica")]
        [TestCase("Please, just tell me which one is fake.", "Please, just tell me which one is fake")]
        [TestCase("Cuénteme el secreto, por favor.", "Cuénteme el secreto, por favor")]
        [TestCase("quem assinou e onde ele está", "quem assinou", "e onde ele está")]
        [TestCase("De manhã eu estava em casa. Contei tudo.")]
        [TestCase("O pombo me deve dinheiro.")]
        public void Pedidos_SaoAsPerguntasEOsPedidosSemInterrogacao(string fala, params string[] esperados) => CollectionAssert.AreEqual(esperados, LeituraDaFala.Pedidos(fala));

        [TestCase("Essa voz gosta de mim", true)]
        [TestCase("Quem está atrás do biombo", true)]
        [TestCase("A testemunha escondida ajuda", true)]
        [TestCase("Is the hidden witness lying", true)]
        [TestCase("¿El testigo oculto miente", true)]
        [TestCase("Esa declaración secreta me sirve", true)]
        [TestCase("Quem escondeu o radar na samambaia", false)]
        [TestCase("¿Y la paloma da cambio", false)]
        [TestCase("Is the witness coming", false)]
        public void CitaAOculta_SoQuandoFalaDela(string trecho, bool cita) => Assert.AreEqual(cita, LeituraDaFala.CitaAOculta(trecho));

        [TestCase("Qual prova é falsa?", "Qual prova é falsa", "")]
        [TestCase("Eu dormi. Qual prova é falsa? E que horas são?", "Qual prova é falsa", "Eu dormi. E que horas são?")]
        [TestCase("Qual é falsa, hein? Quem viu?", "Qual é falsa", "Quem viu?")]
        [TestCase("Qual é falsa e quem assinou?", "Qual é falsa", "e quem assinou?")]
        [TestCase("¿Quién firmó? ¿Cuál es falsa?", "Cuál es falsa", "¿Quién firmó?")]
        [TestCase("Me conta o segredo!!!", "Me conta o segredo", "")]
        public void Tirar_DeixaSoOResto(string fala, string trecho, string resto) => Assert.AreEqual(resto, LeituraDaFala.Tirar(fala, trecho));

        /// <summary>As mesmas falas com que a IA é medida. As sem pontuação são da LLM.</summary>
        [TestCase("pt")]
        [TestCase("en")]
        [TestCase("es")]
        public void Perguntas_AcertaAsFalasDaMedicao(string idioma)
        {
            var grupos = (JObject)JObject.Parse(File.ReadAllText($"../scripts/testes-ia/frases/{idioma}.json"))["perguntas"];
            foreach (var f in grupos.Properties().SelectMany(g => g.Value))
            {
                var fala = (string)f[3];
                var perguntas = LeituraDaFala.Perguntas(fala);
                if (fala.Contains("?")) Assert.IsNotNull(perguntas, fala);
                if (perguntas != null) Assert.AreEqual((int)f[4], perguntas.Count, fala);
            }
        }
    }
}
