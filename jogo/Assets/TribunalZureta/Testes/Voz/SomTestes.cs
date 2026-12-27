using System.Linq;
using NUnit.Framework;

namespace TribunalZureta.Testes
{
    public class SomTestes
    {
        [Test]
        public void Microfones_IgnoramOPadraoEOSomDasCaixas() => CollectionAssert.AreEqual(
            new[] { "Webcam C920", "Headset" },
            Microfones.Filtrar(new[] { "Default Input Device", "Webcam C920", "Monitor of Ryzen HD Audio", "Headset", "Headset" }));

        [Test]
        public void Saidas_LidasDoPactl()
        {
            var saidas = SaidasDoLinux.LerSaidas("[{\"index\":1,\"name\":\"alsa.hdmi\",\"description\":\"TV\"},{\"index\":2,\"name\":\"bluez.fone\"}]");
            CollectionAssert.AreEqual(new[] { "alsa.hdmi", "bluez.fone" }, saidas.Select(s => s.Id));
            CollectionAssert.AreEqual(new[] { "TV", "bluez.fone" }, saidas.Select(s => s.Nome));
        }

        [Test]
        public void Sons_SoDesteProcesso() => CollectionAssert.AreEqual(new[] { 7 }, SaidasDoLinux.LerSonsDoProcesso(
            "[{\"index\":7,\"properties\":{\"application.process.id\":\"42\"}},{\"index\":8,\"properties\":{\"application.process.id\":\"421\"}},{\"index\":9,\"properties\":{}}]", 42));

        [TestCase("")]
        [TestCase("Connection failure: Connection refused")]
        public void SemRespostaDoSistema_ListaVazia(string resposta)
        {
            Assert.IsEmpty(SaidasDoLinux.LerSaidas(resposta));
            Assert.IsEmpty(SaidasDoLinux.LerSonsDoProcesso(resposta, 1));
        }
    }
}
