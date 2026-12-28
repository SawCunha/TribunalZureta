using NUnit.Framework;
using UnityEngine;

namespace TribunalZureta.Testes
{
    public class SegundoPlanoTestes
    {
        private bool _antes;

        [SetUp]
        public void Preparar()
        {
            _antes = Application.runInBackground;
            Application.runInBackground = false;
        }

        [TearDown]
        public void Limpar()
        {
            foreach (MotivoDoSegundoPlano motivo in System.Enum.GetValues(typeof(MotivoDoSegundoPlano))) SegundoPlano.Manter(motivo, false);
            Application.runInBackground = _antes;
        }

        [Test]
        public void SoDesliga_QuandoOUltimoMotivoAcaba()
        {
            SegundoPlano.Manter(MotivoDoSegundoPlano.Carregando, true);
            SegundoPlano.Manter(MotivoDoSegundoPlano.TestandoATela, true);
            SegundoPlano.Manter(MotivoDoSegundoPlano.Carregando, true);
            Assert.IsTrue(Application.runInBackground);
            SegundoPlano.Manter(MotivoDoSegundoPlano.Carregando, false);
            Assert.IsTrue(Application.runInBackground, "A IA ligou no meio da confirmação da tela, e a contagem pararia.");
            SegundoPlano.Manter(MotivoDoSegundoPlano.TestandoATela, false);
            Assert.IsFalse(Application.runInBackground, "Sem motivo, o jogo continuaria sem foco, e a partida não pausaria.");
        }

        [Test]
        public void QuemJaRodavaSemFoco_ContinuaRodando()
        {
            Application.runInBackground = true;
            SegundoPlano.Manter(MotivoDoSegundoPlano.Carregando, true);
            SegundoPlano.Manter(MotivoDoSegundoPlano.Carregando, false);
            Assert.IsTrue(Application.runInBackground);
        }
    }
}
