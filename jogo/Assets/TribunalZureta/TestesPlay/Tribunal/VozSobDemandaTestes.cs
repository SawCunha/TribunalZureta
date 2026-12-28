using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using NUnit.Framework;
using UnityEngine.TestTools;

namespace TribunalZureta.Testes
{
    // O volume da voz no zero, antes e no meio da partida. Fica à parte só pelo tamanho, como ConfortoTestes.cs.
    public partial class JulgamentoEmCenaTestes
    {
        private sealed class VozFalsa : ISinteseDeVoz, ISaidaDeAudio
        {
            public readonly List<string> Ditas = new List<string>();
            public int TaxaDeAmostragem => 1000;

            public async Task SintetizarAsync(string texto, Voz voz, Func<float[], int, Task> aoReceber, CancellationToken cancelar)
            {
                Assert.IsNotNull(voz, "Pediram som sem dizer de quem é a voz.");
                await Task.Yield();
                lock (Ditas) Ditas.Add(texto);
                var som = Enumerable.Repeat(0f, 200).Concat(Enumerable.Repeat(0.5f, 100)).Concat(Enumerable.Repeat(0f, 300)).ToArray();
                await aoReceber(som, som.Length);
            }

            public Task EscreverAsync(float[] amostras, int inicio, int quantidade, CancellationToken cancelar) => Task.CompletedTask;
            public void Marcar(Action acao) => acao();
            public Task EsperarFimAsync(CancellationToken cancelar) => Task.CompletedTask;
            public void Limpar() { }
        }

        private int _volumeDoJogador;
        private VozFalsa _voz;

        [SetUp]
        public void PrepararVoz()
        {
            _volumeDoJogador = Opcoes.VolumeVoz;
            Opcoes.VolumeVoz = Opcoes.VolumeMaximo;
            _voz = new VozFalsa();
        }

        [TearDown]
        public void LimparVoz() => Opcoes.VolumeVoz = _volumeDoJogador;

        private int Ditas { get { lock (_voz.Ditas) return _voz.Ditas.Count; } }

        [UnityTest, Timeout(60000)]
        public IEnumerator VolumeNoZero_JogaLendo_EAumentarNoMeio_TrazAVoz()
        {
            Opcoes.VolumeVoz = 0;
            _motor.Locutor = new Locutor(_voz, _voz);
            yield return Abrir();
            yield return Ate(() => MinhaVez || PlacaAberta, "chegar a vez do réu");
            Assert.IsFalse(PlacaAberta, "Quem deixou no zero não precisa de aviso.");

            Opcoes.VolumeVoz = 5;
            yield return null;
            yield return null;
            CollectionAssert.AreEqual(new[] { true }, _motor.VozesPedidas);
            yield return Falar("Sou inocente.");
            yield return Ate(() => MinhaVez, "o juiz responder enquanto a voz carrega");
            Assert.AreEqual(0, Ditas);

            _motor.TemVoz = true;
            yield return null;
            yield return Falar("Continuo inocente.");
            yield return Ate(() => MinhaVez, "o juiz responder com voz");
            Assert.Greater(Ditas, 0, "A voz ficou pronta, e o juiz continuou mudo.");

            Opcoes.VolumeVoz = 0;
            yield return null;
            yield return null;
            CollectionAssert.AreEqual(new[] { true, false }, _motor.VozesPedidas);
            var ate = Ditas;
            yield return Falar("Ainda sou inocente.");
            yield return Ate(() => MinhaVez, "o juiz responder pela legenda");
            Assert.AreEqual(ate, Ditas, "No zero, a voz não pode ser pedida.");
        }

        [UnityTest, Timeout(60000)]
        public IEnumerator VozQueNaoLiga_Avisa_EOJogadorTentaOuSegueLendo()
        {
            _motor.VozFalhou = true;
            _motor.FalhasDaVoz = 1;
            yield return Abrir();
            yield return Ate(() => PlacaAberta, "avisar que não há voz");
            Assert.AreEqual(Textos.De("partida.juiz-sem-voz"), Texto("papel-titulo"));
            yield return Confirmar(Peca("escolha-0"));
            yield return Ate(() => PlacaAberta, "avisar de novo");
            CollectionAssert.AreEqual(new[] { true }, _motor.VozesPedidas);
            yield return Confirmar(Peca("escolha-1"));
            yield return Ate(() => MinhaVez, "jogar lendo");
        }

        [UnityTest, Timeout(60000)]
        public IEnumerator AumentarNoMeio_ComAVozQuebrada_AvisaSemPararOJulgamento()
        {
            Opcoes.VolumeVoz = 0;
            _motor.FalhasDaVoz = 1;
            yield return Abrir();
            yield return Ate(() => MinhaVez, "chegar a vez do réu");
            Opcoes.VolumeVoz = 5;
            yield return null;
            yield return null;
            Assert.IsFalse(PlacaAberta, "A placa cortaria a vez do réu.");
            yield return Falar("Sou inocente.");
            yield return Ate(() => PlacaAberta, "avisar que não há voz");
            Assert.AreEqual(Textos.De("partida.juiz-sem-voz"), Texto("papel-titulo"));
            yield return Confirmar(Peca("escolha-1"));
            yield return Ate(() => MinhaVez, "seguir lendo");
        }
    }
}
