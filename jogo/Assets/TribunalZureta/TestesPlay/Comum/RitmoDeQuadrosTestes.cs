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
            Assert.AreEqual(30, Application.targetFrameRate);
        }

        [UnityTest]
        public IEnumerator JogoNaoPassaDe30Quadros()
        {
            for (var i = 0; i < 15; i++) yield return null; // deixa a abertura assentar
            var inicio = Time.realtimeSinceStartupAsDouble;
            for (var i = 0; i < 60; i++) yield return null;
            var quadros = 60 / (Time.realtimeSinceStartupAsDouble - inicio);
            Debug.Log($"RITMO_DE_QUADROS {quadros:F1}");
            Assert.LessOrEqual(quadros, 31.5);
        }
    }
}
