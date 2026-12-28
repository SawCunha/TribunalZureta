using System;
using System.Collections.Generic;
using System.IO;
using NUnit.Framework;

namespace TribunalZureta.Testes
{
    public class GuiaDaPartidaTestes
    {
        private HashSet<string> _vistos;
        private GuiaDaPartida _guia;
        private Julgamento _j;

        [SetUp]
        public void Preparar()
        {
            _vistos = new HashSet<string>();
            _guia = new GuiaDaPartida();
            var regras = RegrasDoTribunal.Ler(File.ReadAllText("Assets/TribunalZureta/Resources/Dados/regras-do-tribunal.json"));
            _j = new Julgamento(regras, "01-nuvem-vaga-idoso", "dramelio-faniquito", Papel.Bandido, Idioma.Portugues, LadoDaTestemunha.Contra, new Random(1));
        }

        /// <summary>Como a tela faz: pede o aviso e o anota.</summary>
        private string Ver()
        {
            var aviso = _guia.Proximo(_j, _vistos.Contains);
            if (aviso != null) _vistos.Add(aviso);
            return aviso;
        }

        [Test]
        public void CadaAviso_SaiNaHoraDele_EUmaVezSo()
        {
            Assert.AreEqual(GuiaDaPartida.Resposta, Ver());
            Assert.IsNull(Ver());
            _guia.Mostrou(TipoDeEvento.Assunto);
            Assert.IsNull(Ver());
            _guia.Mostrou(TipoDeEvento.Prova);
            Assert.AreEqual(GuiaDaPartida.Prova, Ver());
            _guia.Mostrou(TipoDeEvento.Prova);
            Assert.IsNull(Ver());
            _guia.Mostrou(TipoDeEvento.TestemunhaOculta);
            Assert.IsNull(Ver(), "O furo é do depoimento lido, e não da testemunha oculta.");
            _guia.Mostrou(TipoDeEvento.Depoimento);
            Assert.AreEqual(GuiaDaPartida.Depoimento, Ver());

            while (_j.Paciencia == _j.Juiz.Paciencia)
            {
                Assert.IsNull(Ver());
                _j.Jogar("Que tribunal feio", Jogada.Ofender);
            }
            Assert.AreEqual(GuiaDaPartida.Paciencia, Ver());
            Assert.IsNull(Ver());
        }

        [Test]
        public void ProvaQueAindaNaoApareceuNaTela_NaoTemAviso()
        {
            Ver();
            for (var n = 0; _j.EventosAteAqui.Count == 0; n++)
            {
                Assert.Less(n, 10);
                _j.Jogar("Nada a declarar", Jogada.Improvisar);
                _j.Reagir(ReacaoDoJuiz.Indiferente);
            }
            Assert.IsNull(Ver());
        }

        [Test]
        public void SessaoEncerrada_NaoAvisaDaPaciencia()
        {
            Ver();
            for (var n = 0; _j.Fase == Fase.Interrogatorio; n++)
            {
                Assert.Less(n, 60);
                _j.Jogar("Que tribunal feio", Jogada.Ofender);
            }
            Assert.IsNull(Ver());
        }

        [Test]
        public void TodoAviso_TemTexto_EmTodoIdioma_ENenhumEntregaAResposta()
        {
            var tabela = TabelaDeTextos.Ler(File.ReadAllText("Assets/TribunalZureta/Resources/Dados/textos.json"));
            foreach (var idioma in Textos.Idiomas)
            foreach (var aviso in GuiaDaPartida.Avisos)
            foreach (var chave in aviso == GuiaDaPartida.Resposta ? new[] { "guia.resposta.voz", "guia.resposta.texto" } : new[] { "guia." + aviso })
            {
                Assert.IsTrue(tabela.Tem(chave, idioma), $"{chave} em {idioma}");
                StringAssert.DoesNotContain("{", tabela.De(chave, idioma));
                Assert.LessOrEqual(tabela.De(chave, idioma).Length, 100, $"{chave} em {idioma}: é para ser um aviso curto.");
            }
        }
    }
}
