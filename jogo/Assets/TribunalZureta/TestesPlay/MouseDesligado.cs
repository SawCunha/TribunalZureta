using NUnit.Framework;
using UnityEngine.InputSystem;

namespace TribunalZureta.Testes
{
    /// <summary>O mouse de quem está no computador, parado em cima da janela, mudaria a seleção no meio dos testes.</summary>
    [SetUpFixture]
    public class MouseDesligado
    {
        [OneTimeSetUp]
        public void Desligar()
        {
            if (Mouse.current != null) InputSystem.DisableDevice(Mouse.current);
        }

        [OneTimeTearDown]
        public void Ligar()
        {
            if (Mouse.current != null) InputSystem.EnableDevice(Mouse.current);
        }
    }
}
