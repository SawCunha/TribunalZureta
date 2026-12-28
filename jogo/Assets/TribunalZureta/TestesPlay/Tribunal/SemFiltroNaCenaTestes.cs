using System.Collections;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;

namespace TribunalZureta.Testes
{
    // O modo sem filtro na partida. Fica à parte só pelo tamanho.
    public partial class JulgamentoEmCenaTestes
    {
        private static TextosDaIA DirecaoDoJogo => TextosDaIA.Ler(Resources.Load<TextAsset>(TextosDaIA.Caminho("pt-BR")).text);

        /// <summary>Todos os casos vencidos e perdidos, menos, se pedido, a derrota no caso do teste.</summary>
        private void AbrirCarreiraCompleta(bool faltaPerderEste)
        {
            var dados = new DadosPerfil { SemFiltroAvisado = !faltaPerderEste };
            foreach (var caso in ServicoPerfil.LerCatalogo().Casos)
                dados.Bandido.Casos[caso.Id] = new Placar { Julgamentos = faltaPerderEste && caso.Id == _caso.Id ? 1 : 2, Absolvicoes = 1, Vencido = true };
            Assert.IsTrue(new RepositorioPerfil(_pasta).Salvar(1, dados, out var erro), erro);
            var perfil = ServicoPerfil.Abrir(1);
            perfil.TirarNovas();
            perfil.EncerrarGuia();
            perfil.LigarSemFiltro(true);
            Assert.IsTrue(perfil.Salvar(out erro), erro);
        }

        [UnityTest, Timeout(120000)]
        public IEnumerator SemFiltro_APartidaSegueNoModoEmQueComecou()
        {
            AbrirCarreiraCompleta(false);
            _motor.Frase = "Que merda de nuvem.";
            yield return Abrir();
            yield return Falar("Sou inocente.");
            yield return Ate(() => MinhaVez, "o juiz responder");
            StringAssert.Contains(DirecaoDoJogo.SemFiltro, _motor.Instrucoes);
            Assert.AreEqual("Que merda de nuvem.", Texto("legenda-texto"), "O modo libera o palavrão, seja qual for a opção.");
            Assert.IsTrue(ServicoPerfil.Abrir(1).Andamento(_caso.Id).SemFiltro);

            // Fora da partida, como nas Opções: ela guarda o save que abriu.
            yield return SceneManager.LoadSceneAsync(Partida.CenaSelecao);
            ServicoPerfil.Abrir(1);
            ServicoPerfil.Atual.LigarSemFiltro(false);
            Assert.IsTrue(ServicoPerfil.Atual.Salvar(out var erro), erro);
            yield return SairEVoltar();
            yield return Confirmar(Peca("escolha-0"));
            yield return Falar("Continuo inocente.");
            yield return Ate(() => MinhaVez, "continuar");
            StringAssert.Contains(DirecaoDoJogo.SemFiltro, _motor.Instrucoes, "Desligar não muda o julgamento já começado.");

            _motor.Frase = "Prossiga, réu.";
            yield return SairEVoltar();
            yield return Confirmar(Peca("escolha-1"));
            yield return Falar("Do começo, então.");
            yield return Ate(() => MinhaVez, "começar de novo");
            StringAssert.DoesNotContain(DirecaoDoJogo.SemFiltro, _motor.Instrucoes);
            Assert.IsFalse(ServicoPerfil.Abrir(1).Andamento(_caso.Id).SemFiltro);
        }

        [UnityTest, Timeout(120000)]
        public IEnumerator ADerrotaQueFaltava_AbreOModo_EAvisaNoResultado()
        {
            AbrirCarreiraCompleta(true);
            Assert.IsFalse(ServicoPerfil.Atual.ModoSemFiltro.Aberto);
            _motor.Jogada = "G";
            yield return Abrir();
            yield return FalarAteAPlaca(n => "Que tribunal bagunçado, número " + n);
            Assert.AreEqual("Aceitar ou recorrer?", Texto("papel-titulo"));
            StringAssert.DoesNotContain(DirecaoDoJogo.SemFiltro, _motor.Instrucoes, "Ainda fechado, o modo não vale nem se pedirem.");
            yield return Confirmar(Peca("escolha-0"));
            yield return Ate(() => PlacaAberta && Texto("papel-titulo") == "Condenado", "o resultado sair");
            StringAssert.Contains(string.Format(Textos.De("semfiltro.liberado"), 20), Texto("papel-texto"));

            var perfil = ServicoPerfil.Abrir(1);
            Assert.IsTrue(perfil.ModoSemFiltro.Aberto);
            Assert.IsFalse(perfil.SemFiltro, "Abre desligado.");
            Assert.IsFalse(perfil.TirarAvisoSemFiltro(), "O aviso já saiu.");
        }
    }
}
