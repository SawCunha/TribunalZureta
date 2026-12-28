using System.Collections.Generic;
using NUnit.Framework;

namespace TribunalZureta.Testes
{
    public class ControleDeTelaTestes
    {
        private static readonly Tamanho Menor = new Tamanho(1280, 720), DoMonitor = new Tamanho(1920, 1080);

        private TelaSimulada _tela;
        private List<EscolhaDeTela> _guardadas;
        private int _recalculos;
        private double _agora;

        [SetUp]
        public void Preparar()
        {
            _tela = new TelaSimulada();
            _guardadas = new List<EscolhaDeTela>();
            _recalculos = 0;
            _agora = 1000;
        }

        private ControleDeTela Criar(EscolhaDeTela guardada = default)
        {
            var controle = new ControleDeTela(_tela, guardada, _guardadas.Add, () => _recalculos++);
            controle.Abrir();
            return controle;
        }

        private void Passar(ControleDeTela controle, double segundos)
        {
            for (var fim = _agora + segundos; _agora < fim;) controle.Atualizar(_agora += 0.05);
        }

        [Test]
        public void MonitorMudaDeTaxa_RecalculaComANova_SemTrocarATela()
        {
            _tela.Hz = 60;
            var controle = Criar();
            Passar(controle, 5);
            Assert.AreEqual(1, _recalculos);
            (_tela.Hz, _tela.Assinatura) = (144, 2);
            Passar(controle, 5);
            Assert.AreEqual(2, _recalculos);
            Assert.AreEqual(144, controle.Hz);
            Assert.AreEqual(0, _tela.Trocas);
        }

        private static EscolhaDeTela EmMenor => default(EscolhaDeTela).ComTamanho(Menor);

        [Test]
        public void Abrir_ComATelaCerta_NaoTocaNela()
        {
            Passar(Criar(), 5);
            Assert.AreEqual(0, _tela.Trocas);
            Assert.AreEqual(1, _recalculos);
            Assert.IsEmpty(_guardadas);
        }

        [Test]
        public void Abrir_ComOutraTela_TrocaUmaVezSo()
        {
            Passar(Criar(default(EscolhaDeTela).ComModo(true)), 5);
            Assert.AreEqual(1, _tela.Trocas);
            Assert.IsTrue(_tela.EmJanela);
            Assert.AreEqual(new Tamanho(1600, 900), _tela.Tamanho);
        }

        [Test]
        public void Abrir_ComResolucaoQueNaoServeMais_UsaADoMonitor_SemPerderAEscolha()
        {
            _tela.Tamanho = Menor;
            var controle = Criar(default(EscolhaDeTela).ComTamanho(new Tamanho(2560, 1440)));
            Assert.AreEqual(DoMonitor, _tela.Tamanho);
            Assert.AreEqual(new Tamanho(2560, 1440), controle.Confirmada.Tamanho);
        }

        [Test]
        public void SemConfirmar_VoltaSozinha_ENadaEGuardado()
        {
            var controle = Criar();
            Passar(controle, 2);
            Assert.IsTrue(controle.Experimentar(EmMenor));
            Assert.AreEqual(Menor, _tela.Tamanho);
            Assert.AreEqual(ControleDeTela.SegundosParaConfirmar, controle.Faltam);
            Passar(controle, 14.1);
            Assert.IsTrue(controle.EmTeste);
            Assert.AreEqual(1, controle.Faltam);
            Passar(controle, 1.2);
            Assert.IsFalse(controle.EmTeste);
            Assert.AreEqual(DoMonitor, _tela.Tamanho);
            Assert.IsEmpty(_guardadas);
        }

        [Test]
        public void JogoParadoNoMeio_VoltaNoPrimeiroQuadro()
        {
            var controle = Criar();
            controle.Experimentar(EmMenor);
            controle.Atualizar(_agora);
            controle.Atualizar(_agora + 600);
            Assert.IsFalse(controle.EmTeste);
            Assert.AreEqual(DoMonitor, _tela.Tamanho);
        }

        [Test]
        public void Confirmada_EGuardada_ENaoVolta()
        {
            var controle = Criar();
            controle.Experimentar(EmMenor);
            Passar(controle, 5);
            controle.Confirmar();
            Passar(controle, 30);
            Assert.AreEqual(Menor, _tela.Tamanho);
            CollectionAssert.AreEqual(new[] { EmMenor }, _guardadas);
        }

        [Test]
        public void Desfazer_LogoDepois_Volta()
        {
            var controle = Criar();
            controle.Experimentar(default(EscolhaDeTela).ComModo(true));
            controle.Desfazer();
            Assert.IsFalse(_tela.EmJanela);
            Assert.AreEqual(DoMonitor, _tela.Tamanho);
            Passar(controle, 5);
            Assert.IsEmpty(_guardadas);
        }

        [Test]
        public void MesmaTela_NaoPedeConfirmacao() => Assert.IsFalse(Criar().Experimentar(default(EscolhaDeTela).ComTamanho(DoMonitor)));

        [Test]
        public void AltEnter_EGuardado_ECadaModoLembraOSeuTamanho()
        {
            var controle = Criar(EmMenor);
            Passar(controle, 2);
            _tela.EmJanela = true;
            _tela.Tamanho = DoMonitor; // a janela não caberia
            Passar(controle, 2);
            Assert.IsTrue(controle.Atual.EmJanela);
            Assert.AreEqual(new Tamanho(1600, 900), _tela.Tamanho);
            _tela.EmJanela = false;
            Passar(controle, 2);
            Assert.AreEqual(Menor, _tela.Tamanho);
            Assert.AreEqual(2, _guardadas.Count);
            Assert.AreEqual(EmMenor, _guardadas[1]);
        }

        [Test]
        public void AltEnter_DuranteOTeste_SaiDele_SemGuardarOTamanho()
        {
            var controle = Criar();
            Passar(controle, 2);
            controle.Experimentar(EmMenor);
            Passar(controle, 3);
            _tela.EmJanela = true;
            Passar(controle, 2);
            Assert.IsFalse(controle.EmTeste);
            CollectionAssert.AreEqual(new[] { default(EscolhaDeTela).ComModo(true) }, _guardadas);
        }

        [Test]
        public void ModoErradoPorUmInstante_NaoConta()
        {
            var controle = Criar();
            Passar(controle, 2);
            _tela.EmJanela = true;
            Passar(controle, 0.25);
            _tela.EmJanela = false;
            Passar(controle, 2);
            Assert.IsEmpty(_guardadas);
        }

        [Test]
        public void SistemaQueRecusaOModo_FicaComoEsta_SemInsistir()
        {
            var controle = Criar();
            Passar(controle, 2);
            _tela.RecusaModo = true;
            controle.Experimentar(default(EscolhaDeTela).ComModo(true));
            Passar(controle, 10);
            Assert.IsFalse(controle.EmTeste);
            Assert.IsFalse(controle.Atual.EmJanela);
            Assert.AreEqual(DoMonitor, _tela.Tamanho);
            var trocas = _tela.Trocas;
            Passar(controle, 10);
            Assert.AreEqual(trocas, _tela.Trocas);
        }

        [Test]
        public void MonitorDesligado_DuranteOTeste_DesfazNoMonitorQueSobrou()
        {
            var controle = Criar();
            Passar(controle, 2);
            controle.Experimentar(EmMenor);
            Passar(controle, 3);
            (_tela.Assinatura, _tela.Monitor) = (2, new MonitorDoPc(new Tamanho(1366, 768), default, null));
            Passar(controle, 2);
            Assert.IsFalse(controle.EmTeste);
            Assert.AreEqual(new Tamanho(1366, 768), _tela.Tamanho);
            Assert.IsEmpty(_guardadas);
        }

        [Test]
        public void OutroMonitor_RefazALista_ERecalculaOsQuadros_MesmoSemTrocarNada()
        {
            var controle = Criar();
            Passar(controle, 2);
            var (versao, recalculos) = (controle.Versao, _recalculos);
            _tela.Assinatura = 2;
            Passar(controle, 1);
            Assert.Greater(controle.Versao, versao);
            Assert.AreEqual(recalculos + 1, _recalculos);
            _tela.Assinatura = 0; // leitura que falhou
            Passar(controle, 1);
            Assert.AreEqual(recalculos + 1, _recalculos);
        }

        [Test]
        public void LinhaDeComando_Vale_ENaoEGuardada()
        {
            _tela.EmJanela = true;
            _tela.Tamanho = Menor;
            var controle = new ControleDeTela(_tela, default, _guardadas.Add, () => _recalculos++);
            controle.AceitarComoEsta();
            Passar(controle, 5);
            Assert.AreEqual(0, _tela.Trocas);
            Assert.AreEqual(Menor, controle.Atual.Tamanho);
            Assert.IsEmpty(_guardadas);
        }
    }
}
