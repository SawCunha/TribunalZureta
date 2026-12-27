using System.Collections;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;

namespace TribunalZureta.Testes
{
    public class RitmoDeQuadrosTestes
    {
        [Test]
        public void HaUmaSoQualidade_EOLimiteEstaAplicado()
        {
            Assert.AreEqual(1, QualitySettings.names.Length);
            Assert.AreEqual(0, QualitySettings.vSyncCount);
            Assert.AreEqual(60, Application.targetFrameRate);
        }

        [UnityTest]
        public IEnumerator JogoNaoPassaDe60Quadros()
        {
            for (var i = 0; i < 30; i++) yield return null; // deixa a abertura assentar
            var inicio = Time.realtimeSinceStartupAsDouble;
            for (var i = 0; i < 120; i++) yield return null;
            var quadros = 120 / (Time.realtimeSinceStartupAsDouble - inicio);
            Debug.Log($"RITMO_DE_QUADROS {quadros:F1}");
            Assert.LessOrEqual(quadros, 63);
        }
    }
}
