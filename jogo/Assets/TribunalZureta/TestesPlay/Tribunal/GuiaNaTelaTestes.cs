using System.Collections;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.TestTools;
using UnityEngine.UIElements;

namespace TribunalZureta.Testes
{
    // A primeira partida guiada. Fica à parte só pelo tamanho: usa a IA de mentira e os comandos dos outros testes do julgamento.
    public partial class JulgamentoEmCenaTestes
    {
        private static readonly string[] TextosDoGuia = { "guia.resposta.voz", "guia.resposta.texto", "guia.prova", "guia.depoimento", "guia.paciencia" };

        private bool LendoAviso(string chave) => QuemLe("partida.narrador") && Texto("legenda-texto") == Textos.De(chave);
        private bool AlguemPodeFalar => MinhaVez || MinhaVezDeFalar;

        /// <summary>Abre sem jornal nem abertura e só então dá tempo às leituras, para dar para olhar a tela.</summary>
        private IEnumerator AbrirGuiado(float leitura, bool novato = true)
        {
            if (novato) ServicoPerfil.Atual.ReverGuia();
            _motor.Demora = new TaskCompletionSource<bool>();
            yield return Abrir();
            _motor.Demora.SetResult(true);
            yield return Ate(() => QuemLe("partida.narrador"), "a narração começar");
            JulgamentoEmCena.Leitura = leitura;
        }

        /// <summary>Joga até o aviso estar na tela.</summary>
        private IEnumerator JogarAteOAviso(string chave)
        {
            for (var n = 0; !LendoAviso(chave); n++)
            {
                Assert.Less(n, 12, chave + " não veio.");
                yield return Falar($"História número {n}, com um tio diferente.");
                yield return Ate(() => !MinhaVez, "a vez passar");
                yield return Ate(() => MinhaVez || LendoAviso(chave), "o julgamento andar", 60f);
            }
        }

        [UnityTest, Timeout(180000)]
        public IEnumerator Guia_DaCadaAvisoNaHoraDele_UmaVezSo_SemTomarAVez()
        {
            yield return AbrirGuiado(0.05f);
            var vistos = new List<string>();
            var anterior = "";
            bool Olhar()
            {
                var texto = Texto("legenda-texto");
                var aviso = TextosDoGuia.FirstOrDefault(LendoAviso);
                if (aviso != null)
                {
                    Assert.IsFalse(MinhaVez, "O aviso saiu na vez do réu.");
                    if (texto != anterior) vistos.Add(aviso);
                    if (aviso == "guia.prova") Assert.IsTrue(Peca("acao-provas").enabledSelf, "O aviso veio antes da prova.");
                    if (aviso == "guia.depoimento") Assert.IsTrue(Peca("acao-depoimento").enabledSelf, "O aviso veio antes do depoimento.");
                }
                anterior = texto;
                return MinhaVez;
            }

            yield return Ate(Olhar, "chegar a vez do réu", 60f);
            CollectionAssert.AreEqual(new[] { "guia.resposta.texto" }, vistos);
            Assert.AreEqual((Texto("painel-nome"), _motor.Frase), (Texto("legenda-quem"), Texto("legenda-texto")), "A pergunta do juiz não voltou.");

            for (var n = 0; n < DepoisDoDepoimento + 3; n++)
            {
                _motor.Jogada = n == 2 || n == 3 ? "G" : "J"; // a primeira ofensa só rende advertência
                yield return Falar($"História número {n}, com um tio diferente.");
                yield return Ate(() => { Olhar(); return !MinhaVez; }, "a vez passar");
                yield return Ate(Olhar, "o julgamento andar", 60f);
                Assert.AreEqual(Texto("painel-nome"), Texto("legenda-quem"), "O aviso ficou na legenda na vez do réu.");
            }
            CollectionAssert.AreEquivalent(new[] { "guia.resposta.texto", "guia.prova", "guia.depoimento", "guia.paciencia" }, vistos);
            foreach (var pedido in _motor.Pedidos)
                foreach (var chave in TextosDoGuia) StringAssert.DoesNotContain(Textos.De(chave), pedido, "A IA recebeu um aviso do guia.");
            var perfil = ServicoPerfil.Abrir(1);
            Assert.IsTrue(GuiaDaPartida.Avisos.All(perfil.ViuAviso), "Os avisos vistos não foram para o save.");
        }

        [UnityTest, Timeout(120000)]
        public IEnumerator Guia_PrimeiroAviso_SegueOModoDeResposta([Values] FormaDeResposta modo)
        {
            Opcoes.Resposta = modo;
            yield return AbrirGuiado(0.05f);
            var certo = modo == FormaDeResposta.Voz ? "guia.resposta.voz" : "guia.resposta.texto";
            yield return Ate(() =>
            {
                Assert.IsFalse(AlguemPodeFalar, "A vez abriu sem o aviso.");
                return TextosDoGuia.Any(LendoAviso);
            }, "o aviso sair", 60f);
            Assert.IsTrue(LendoAviso(certo), Texto("legenda-texto"));
            yield return Ate(() => NarradorNaSala, "o narrador aparecer");
            yield return Ate(() => AlguemPodeFalar, "chegar a vez do réu");
            Assert.AreEqual(0, _microfone.Gravacoes);
        }

        [UnityTest, Timeout(120000)]
        public IEnumerator Guia_Pular_TiraTodosOsAvisos()
        {
            yield return AbrirGuiado(0.1f);
            yield return Ate(() => LendoAviso("guia.resposta.texto") && Visivel("pular"), "o aviso sair", 60f);
            Assert.AreEqual("Pular dicas", _cena.Tela.Q<Button>("pular").text);
            Assert.AreSame(Peca("pular"), Foco);
            yield return Confirmar(Peca("pular"));
            yield return Ate(() => MinhaVez, "chegar a vez do réu");
            Assert.AreEqual(_motor.Frase, Texto("legenda-texto"));
            Assert.IsFalse(Visivel("pular"));
            Assert.AreEqual("Pular", _cena.Tela.Q<Button>("pular").text);
            Assert.AreSame(Peca("acao-escrever"), Foco);

            JulgamentoEmCena.Leitura = 0.05f;
            for (var n = 0; !Peca("acao-provas").enabledSelf; n++)
            {
                Assert.Less(n, 12, "Nenhuma prova veio.");
                yield return Falar($"História número {n}, com um tio diferente.");
                yield return Ate(() => !MinhaVez, "a vez passar");
                yield return Ate(() =>
                {
                    Assert.IsFalse(TextosDoGuia.Any(LendoAviso), "Um aviso saiu depois de pular.");
                    return MinhaVez;
                }, "o julgamento andar", 60f);
            }
            var perfil = ServicoPerfil.Abrir(1);
            Assert.IsTrue(GuiaDaPartida.Avisos.All(perfil.ViuAviso));
        }

        [UnityTest, Timeout(180000)]
        public IEnumerator Guia_QuemSaiNoMeioDoAviso_OuveDeNovo_ENaoRepeteOsOutros()
        {
            yield return AbrirGuiado(0.05f);
            yield return JogarAteOAviso("guia.prova");
            JulgamentoEmCena.Leitura = 0f;
            yield return SairEVoltar();
            Assert.IsTrue(ServicoPerfil.Atual.ViuAviso(GuiaDaPartida.Resposta));
            Assert.IsFalse(ServicoPerfil.Atual.ViuAviso(GuiaDaPartida.Prova), "Ele não chegou a ouvir o aviso inteiro.");
            JulgamentoEmCena.Leitura = 0.05f;
            yield return Confirmar(Peca("escolha-0"));
            yield return Ate(() =>
            {
                Assert.IsFalse(LendoAviso("guia.resposta.texto"), "O aviso já visto se repetiu.");
                return MinhaVez;
            }, "continuar");
            yield return JogarAteOAviso("guia.prova");
            yield return Ate(() => MinhaVez, "a vez voltar");
            Assert.IsTrue(ServicoPerfil.Atual.ViuAviso(GuiaDaPartida.Prova));
        }

        [UnityTest, Timeout(120000)]
        public IEnumerator Guia_EsperaOLivroFechar_SemContarConsulta()
        {
            yield return AbrirGuiado(0.05f);
            yield return Apertar(Key.R);
            Assert.IsTrue(_cena.LivroAberto);
            yield return Ate(() => Texto("legenda-texto") == _motor.Frase, "o juiz abrir a sessão", 60f);
            for (var fim = Time.realtimeSinceStartup + 1f; Time.realtimeSinceStartup < fim;)
            {
                Assert.IsFalse(TextosDoGuia.Any(LendoAviso), "O aviso saiu atrás do livro.");
                yield return null;
            }
            var pedidos = _motor.Pedidos.Count;
            yield return Apertar(Key.R);
            yield return Ate(() => LendoAviso("guia.resposta.texto"), "o aviso sair");
            yield return Ate(() => MinhaVez, "chegar a vez do réu");
            yield return null;
            yield return null;
            Assert.AreEqual(pedidos, _motor.Pedidos.Count, "O juiz cobrou alguma coisa durante o aviso.");
            Assert.IsTrue(MinhaVez);
        }

        [UnityTest, Timeout(120000)]
        public IEnumerator Guia_NaoVoltaNoSegundoJulgamento()
        {
            ServicoPerfil.Atual.ReverGuia();
            ServicoPerfil.Atual.RegistrarJulgamento(new ResultadoJulgamento { CasoId = _caso.Id, OponenteId = _caso.Juiz, Papel = Papel.Bandido, Veredito = Veredito.Condenado });
            yield return AbrirGuiado(0.05f, novato: false);
            yield return Ate(() =>
            {
                Assert.IsFalse(TextosDoGuia.Any(LendoAviso), "O guia voltou.");
                return MinhaVez;
            }, "chegar a vez do réu", 60f);
        }

        [UnityTest]
        public IEnumerator Guia_CabeNaLegendaENoBotao_EmTodoIdioma()
        {
            yield return Abrir();
            yield return Ate(() => Visivel("legenda") && MinhaVez, "a legenda aparecer");
            var texto = _cena.Tela.Q<Label>("legenda-texto");
            var pular = _cena.Tela.Q<Button>("pular");
            pular.style.display = DisplayStyle.Flex;
            pular.AddToClassList("pular-leitura--guia");
            foreach (var idioma in Textos.Idiomas)
            {
                pular.text = Textos.De("guia.pular", idioma);
                foreach (var chave in TextosDoGuia)
                {
                    texto.text = Textos.De(chave, idioma);
                    yield return null;
                    yield return null;
                    Assert.IsFalse(Peca("legenda").worldBound.Overlaps(Peca("painel").worldBound), $"{idioma}: {texto.text}");
                    Assert.IsFalse(Peca("legenda").worldBound.Overlaps(pular.worldBound), $"{idioma}: o botão cobre a legenda.");
                }
                var largura = pular.MeasureTextSize(pular.text, 0, VisualElement.MeasureMode.Undefined, 0, VisualElement.MeasureMode.Undefined).x;
                Assert.LessOrEqual(largura, pular.contentRect.width + 1f, $"{idioma}: \"{pular.text}\" não cabe.");
            }
        }
    }
}
