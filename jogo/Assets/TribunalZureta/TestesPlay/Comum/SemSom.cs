using NUnit.Framework;
using UnityEngine;

namespace TribunalZureta.Testes
{
    /// <summary>Os testes que abrem o jogo rodam mudos e sem carregar as IAs no menu. As opções de volume do jogador não mudam.</summary>
    [SetUpFixture]
    public sealed class SemSom
    {
        private float _volume;

        [OneTimeSetUp]
        public void Calar()
        {
            MotorDoJogo.LigaComOJogo = false;
            _volume = AudioListener.volume;
            AudioListener.volume = 0f;
        }

        [OneTimeTearDown]
        public void Devolver()
        {
            MotorDoJogo.LigaComOJogo = true;
            AudioListener.volume = _volume;
        }
    }
}
