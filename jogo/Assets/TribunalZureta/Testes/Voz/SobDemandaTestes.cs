using System;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using NUnit.Framework;

namespace TribunalZureta.Testes
{
    public class SobDemandaTestes
    {
        private sealed class OuvidoFalso : IReconhecimentoDeVoz, IDisposable
        {
            public bool Solto;
            public IEscuta Escutar(Idioma idioma) => throw new NotSupportedException();
            public void Dispose() => Solto = true;
        }

        private readonly ManualResetEventSlim _porta = new ManualResetEventSlim(true);
        private OuvidoFalso[] _abertos;
        private Exception _falha;
        private SobDemanda<IReconhecimentoDeVoz> _ouvido;

        [SetUp]
        public void Preparar()
        {
            _porta.Set();
            _abertos = Array.Empty<OuvidoFalso>();
            _falha = null;
            _ouvido = new SobDemanda<IReconhecimentoDeVoz>(() =>
            {
                var novo = new OuvidoFalso();
                _abertos = _abertos.Append(novo).ToArray();
                _porta.Wait();
                if (_falha != null) throw _falha;
                return novo;
            }, e => e is FalhaDeMotorException);
        }

        private void EsperarAbrir() => Assert.IsTrue(SpinWait.SpinUntil(() => _abertos.Length > 0, 5000), "Não começou a carregar.");

        [Test]
        public async Task QuemEscreve_NaoCarrega_EQuemMudaDeIdeia_CarregaESolta()
        {
            await _ouvido.PedirAsync(false);
            Assert.AreEqual((0, true), (_abertos.Length, _ouvido.Parte == null));
            await _ouvido.PedirAsync(true);
            await _ouvido.PedirAsync(true);
            Assert.AreEqual(1, _abertos.Length, "Carregou de novo o que já estava pronto.");
            Assert.AreSame(_abertos[0], _ouvido.Parte);
            await _ouvido.PedirAsync(false);
            Assert.IsNull(_ouvido.Parte);
            Assert.IsTrue(_abertos[0].Solto, "O ouvido ficou na memória.");
        }

        [Test]
        public async Task TrocasNoMeioDoCarregamento_ValeAUltima_SemDoisNaMemoria()
        {
            _porta.Reset();
            var primeiro = _ouvido.PedirAsync(true);
            EsperarAbrir();
            _ = _ouvido.PedirAsync(false);
            _ = _ouvido.PedirAsync(true);
            var ultimo = _ouvido.PedirAsync(false);
            Assert.IsNull(_ouvido.Parte);
            _porta.Set();
            await Task.WhenAll(primeiro, ultimo);
            Assert.IsNull(_ouvido.Parte);
            Assert.AreEqual((1, true), (_abertos.Length, _abertos[0].Solto));
        }

        [Test]
        public async Task Falha_FicaAnotada_EPedirDeNovoTentaDeNovo()
        {
            _falha = new FalhaDeMotorException("falta um arquivo");
            await _ouvido.PedirAsync(true);
            Assert.AreSame(_falha, _ouvido.Erro);
            Assert.IsNull(_ouvido.Parte);
            _falha = null;
            await _ouvido.PedirAsync(true);
            Assert.IsNull(_ouvido.Erro);
            Assert.IsNotNull(_ouvido.Parte);
        }

        [Test]
        public async Task FalhaInesperada_SobeParaQuemPediu_ENaoTravaOProximo()
        {
            _falha = new InvalidOperationException("bug");
            Exception subiu = null;
            try { await _ouvido.PedirAsync(true); }
            catch (InvalidOperationException e) { subiu = e; }
            Assert.AreSame(_falha, subiu);
            _falha = null;
            await _ouvido.PedirAsync(true);
            Assert.IsNotNull(_ouvido.Parte);
        }

        [Test]
        public async Task FecharOJogo_NoMeioDoCarregamento_SoltaOQueChegar()
        {
            _porta.Reset();
            var pedido = _ouvido.PedirAsync(true);
            EsperarAbrir();
            _ouvido.Dispose();
            _porta.Set();
            await pedido;
            Assert.IsNull(_ouvido.Parte);
            Assert.IsTrue(_abertos[0].Solto);
            await _ouvido.PedirAsync(true);
            Assert.AreEqual(1, _abertos.Length, "Carregou depois de fechado.");
        }

        [Test]
        public async Task FecharOJogo_QuandoOCarregamentoFalhaPorIsso_NaoViraErro()
        {
            _porta.Reset();
            var pedido = _ouvido.PedirAsync(true);
            EsperarAbrir();
            _falha = new OperationCanceledException("o servidor da voz foi fechado");
            _ouvido.Dispose();
            _porta.Set();
            await pedido;
            Assert.IsNull(_ouvido.Parte);
        }
    }
}
