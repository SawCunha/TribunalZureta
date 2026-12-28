using NUnit.Framework;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;

namespace TribunalZureta.Testes
{
    /// <summary>As escolhas de desenho que ficam nos arquivos de configuração, onde uma troca no editor passaria despercebida.</summary>
    public class DesenhoTestes
    {
        [Test]
        public void Linux_UsaVulkan_ComOpenGLDeReserva()
        {
            Assert.IsFalse(PlayerSettings.GetUseDefaultGraphicsAPIs(BuildTarget.StandaloneLinux64));
            CollectionAssert.AreEqual(new[] { GraphicsDeviceType.Vulkan, GraphicsDeviceType.OpenGLCore }, PlayerSettings.GetGraphicsAPIs(BuildTarget.StandaloneLinux64));
        }

        [Test]
        public void Windows_ContinuaNaEscolhaDaUnity() => Assert.IsTrue(PlayerSettings.GetUseDefaultGraphicsAPIs(BuildTarget.StandaloneWindows64));

        [Test]
        public void ContornosSuavizados()
        {
            // Pelo arquivo, para os testes não dependerem do pacote URP.
            var urp = new SerializedObject(AssetDatabase.LoadMainAssetAtPath("Assets/Settings/UniversalRP.asset"));
            Assert.AreEqual(4, urp.FindProperty("m_MSAA").intValue);
        }

        [Test]
        public void Passo_AceitaUmQuadroAtrasado_ESeguraUmaTravada()
        {
            const float quadro = 1f / RitmoDeQuadros.QuadrosPorSegundo;
            Assert.AreEqual(30, RitmoDeQuadros.QuadrosPorSegundo);
            Assert.AreEqual(quadro, RitmoDeQuadros.Limitar(quadro));
            Assert.AreEqual(2f * quadro, RitmoDeQuadros.Limitar(2f * quadro), 0.0001f, "Com um quadro perdido, a animação atrasaria.");
            Assert.AreEqual(RitmoDeQuadros.MaiorPasso, RitmoDeQuadros.Limitar(2f));
        }
    }
}
