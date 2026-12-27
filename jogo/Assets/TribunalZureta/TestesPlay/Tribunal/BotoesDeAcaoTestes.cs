using System.Collections;
using System.Linq;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.LowLevel;
using UnityEngine.TestTools;

namespace TribunalZureta.Testes
{
    public class BotoesDeAcaoTestes
    {
        private BotoesFalsos _botoes;
        private string[] _doJogador;

        private static string[] Todos() =>
            BotoesDeAcao.Acoes.SelectMany(a => new[] { BotoesDeAcao.De(a, Aparelho.Teclado), BotoesDeAcao.De(a, Aparelho.Controle) }).ToArray();

        [SetUp]
        public void Preparar()
        {
            _botoes = new BotoesFalsos();
            _doJogador = Todos();
            BotoesDeAcao.Restaurar();
        }

        [TearDown]
        public void Limpar()
        {
            var padrao = Todos();
            BotoesDeAcao.Restaurar();
            for (var i = 0; i < _doJogador.Length; i++)
                if (_doJogador[i] != padrao[i]) BotoesDeAcao.Definir(BotoesDeAcao.Acoes[i / 2], (Aparelho)(i % 2), _doJogador[i]);
            _botoes.Dispose();
        }

        [Test]
        public void Padrao_TemUmBotaoDiferentePorAcao()
        {
            foreach (var aparelho in new[] { Aparelho.Teclado, Aparelho.Controle })
            {
                var botoes = BotoesDeAcao.Acoes.Select(a => BotoesDeAcao.De(a, aparelho)).ToList();
                Assert.IsTrue(botoes.All(b => BotoesDeAcao.PodeUsar(b, aparelho)), string.Join(" ", botoes));
                CollectionAssert.AllItemsAreUnique(botoes);
            }
        }

        [Test]
        public void BotaoOcupado_TrocaAsDuasAcoes()
        {
            Assert.IsTrue(BotoesDeAcao.Definir(AcaoRapida.Artigos, Aparelho.Teclado, "p"));
            Assert.AreEqual("p", BotoesDeAcao.De(AcaoRapida.Artigos, Aparelho.Teclado));
            Assert.AreEqual("r", BotoesDeAcao.De(AcaoRapida.Provas, Aparelho.Teclado));
            BotoesDeAcao.Restaurar();
            Assert.AreEqual("r", BotoesDeAcao.De(AcaoRapida.Artigos, Aparelho.Teclado));
        }

        [TestCase("enter", Aparelho.Teclado)]
        [TestCase("upArrow", Aparelho.Teclado)]
        [TestCase("nada", Aparelho.Teclado)]
        [TestCase("buttonSouth", Aparelho.Controle)]
        [TestCase("dpad", Aparelho.Controle)]
        public void BotaoDaInterface_NaoViraAtalho(string botao, Aparelho aparelho) =>
            Assert.IsFalse(BotoesDeAcao.Definir(AcaoRapida.Artigos, aparelho, botao));

        [UnityTest]
        public IEnumerator Apertar_FuncionaNoTecladoENoControle()
        {
            Assert.IsFalse(BotoesDeAcao.Apertou(AcaoRapida.Artigos));
            InputSystem.QueueStateEvent(_botoes.Teclado, new KeyboardState(Key.R));
            yield return null;
            Assert.IsTrue(BotoesDeAcao.Apertou(AcaoRapida.Artigos));
            Assert.AreEqual("r", BotoesDeAcao.Escolhido(Aparelho.Teclado));
            yield return null;
            Assert.IsFalse(BotoesDeAcao.Apertou(AcaoRapida.Artigos), "Só no quadro em que apertou.");
            Assert.IsTrue(BotoesDeAcao.Segurando(AcaoRapida.Artigos));

            InputSystem.QueueStateEvent(_botoes.Controle, new GamepadState(GamepadButton.North));
            yield return null;
            Assert.IsTrue(BotoesDeAcao.Apertou(AcaoRapida.Escrever));
            Assert.AreEqual("buttonNorth", BotoesDeAcao.Escolhido(Aparelho.Controle));
        }
    }
}
