using System.Collections;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.TestTools;

namespace TribunalZureta.Testes
{
    public class RitmoDeQuadrosTestes
    {
        private int? _vsync;

        [SetUp]
        public void Guardar()
        {
            _vsync = PlayerPrefs.HasKey("vsync") ? PlayerPrefs.GetInt("vsync") : (int?)null;
            TelaDoJogo.Controle = null;
            Opcoes.VSync = true;
        }

        [TearDown]
        public void Devolver()
        {
            TelaDoJogo.Controle = null;
            if (_vsync == null) PlayerPrefs.DeleteKey("vsync");
            else PlayerPrefs.SetInt("vsync", _vsync.Value);
            RitmoDeQuadros.Recalcular();
        }

        private static void UsarMonitor(double hz)
        {
            TelaDoJogo.Controle = new ControleDeTela(new TelaSimulada { Hz = hz }, default, _ => { }, RitmoDeQuadros.Recalcular);
            RitmoDeQuadros.Recalcular();
        }

        private static void Conferir(int vsync, int intervalo)
        {
            Assert.AreEqual(vsync, QualitySettings.vSyncCount);
            Assert.AreEqual(intervalo, OnDemandRendering.renderFrameInterval);
            Assert.AreEqual(30, Application.targetFrameRate);
        }

        [Test]
        public void VSync_SegueOMonitor_EDesligadoVoltaAoLimite()
        {
            UsarMonitor(144);
            Conferir(4, 1);
            UsarMonitor(240);
            Conferir(4, 2);
            Opcoes.VSync = false;
            Conferir(0, 1);
            Opcoes.VSync = true;
            Conferir(4, 2);
            UsarMonitor(0);
            Conferir(0, 1);
        }

        [Test]
        public void VSyncQueNaoSegura_VoltaAoLimite_ETentaDeNovoComOFoco()
        {
            UsarMonitor(60);
            Conferir(2, 1);
            for (var i = 0; i < 2000; i++) RitmoDeQuadros.Vigiar(0.002f);
            Conferir(0, 1);
            RitmoDeQuadros.TentarDeNovo();
            Conferir(2, 1);
        }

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
