using System.Linq;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.UIElements;

namespace TribunalZureta.Testes
{
    public class AtoresTestes
    {
        [Test]
        public void TodoJuiz_TemVozEExpressoesQueExistem()
        {
            var atores = Ator.LerTodos(Resources.Load<TextAsset>("Dados/atores").text);
            foreach (var juiz in ServicoPerfil.LerCatalogo().Personagens.Where(p => p.Papel == Papel.Juiz))
            {
                var ator = atores[juiz.Id];
                Assert.IsNotEmpty(ator.Voz, juiz.Id);
                Assert.IsNotEmpty(ator.Tom, juiz.Id);
                Assert.IsNotEmpty(ator.Pressao, juiz.Id);
                // Abaixo de 90 Hz, o MedidorDeVoz não acha a altura.
                foreach (var altura in new[] { ator.Altura, ator.AlturaSobPressao }) Assert.That(altura, Is.InRange(95f, 400f), juiz.Id);
                foreach (var expressao in new[] { "calmo", "sentenca", ator.Agrada, ator.Irrita })
                    Assert.IsNotNull(Resources.Load<VectorImage>($"Personagens/{juiz.Id}/{expressao}"), $"{juiz.Id}: {expressao}");
            }
            foreach (var outro in new[] { "narrador", "testemunha-oculta" }) Assert.IsNotEmpty(atores[outro].Voz);
        }

        [Test]
        public void SobPressao_MudaSoOQueDiz_ESoNaquelaVoz()
        {
            var ator = Ator.LerTodos("{\"a\": {\"voz\": \"x\", \"altura\": 100, \"alturaSobPressao\": 150, \"tom\": {\"texture.deep\": 2, \"delivery.loud\": 0}, \"pressao\": {\"delivery.loud\": 2}}}")["a"];
            var bravo = ator.CriarVoz("x", Idioma.Portugues, aoVivo: true, sobPressao: true);
            Assert.AreEqual((150f, 2f, 2f, true), (bravo.AlturaFixa.Value, bravo.Tom["texture.deep"], bravo.Tom["delivery.loud"], bravo.AoVivo));
            var calmo = ator.CriarVoz("x", Idioma.Portugues);
            Assert.AreEqual((100f, 0f, false), (calmo.AlturaFixa.Value, calmo.Tom["delivery.loud"], calmo.AoVivo));
        }

        [Test]
        public void Narrador_TemVozNativaEmCadaIdioma()
        {
            var narrador = Ator.LerTodos(Resources.Load<TextAsset>("Dados/atores").text)["narrador"];
            CollectionAssert.AreEqual(new[] { "Leonor", "Savannah", "Ximena" }, new[] { Idioma.Portugues, Idioma.Ingles, Idioma.Espanhol }.Select(i => narrador.Em(i).Voz));
            foreach (var idioma in new[] { Idioma.Ingles, Idioma.Espanhol }) Assert.That(narrador.Em(idioma).Altura, Is.InRange(95f, 400f));
        }
    }
}
