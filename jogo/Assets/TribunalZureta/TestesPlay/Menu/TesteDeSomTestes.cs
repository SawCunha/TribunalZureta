using System;
using System.Collections;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;
using UnityEngine.UIElements;

namespace TribunalZureta.Testes
{
    /// <summary>A placa "Testar som e microfone" no menu, com microfone e ouvido de mentira. No tribunal, ver JulgamentoEmCenaTestes.</summary>
    public class TesteDeSomTestes
    {
        private sealed class MicrofoneFalso : IMicrofone
        {
            public bool Existe = true, Abre = true;
            public IEscuta Escuta;
            public bool Gravando => Escuta != null;
            public bool TemAparelho => Existe;
            public bool Perdido { get; set; }

            public bool Comecar(IEscuta escuta, string aparelho = null)
            {
                Perdido = false;
                if (!Existe || !Abre) return false;
                Escuta = escuta;
                return true;
            }

            public void Parar() => Escuta = null;

            /// <summary>Entrega um tom, como se alguém falasse.</summary>
            public void Ouvir(float forca, float segundos) => Escuta.Receber(Enumerable.Range(0, (int)(segundos * EscutaDeTeste.Taxa))
                .Select(i => Mathf.Clamp(forca * Mathf.Sin(2f * Mathf.PI * 180f * i / EscutaDeTeste.Taxa), -1f, 1f)).ToArray());
        }

        private sealed class OuvidoFalso : IReconhecimentoDeVoz, IEscuta
        {
            public string Final = "";
            public int Abertas;
            public Idioma Idioma;
            public bool Quebrado;
            public string Parcial { get; set; } = "";
            public bool Falou => Parcial.Length > 0;
            public bool FimDaFala { get; set; }

            public IEscuta Escutar(Idioma idioma)
            {
                if (Quebrado) throw new InvalidOperationException("quebrou");
                Idioma = idioma;
                Abertas++;
                return this;
            }

            public void Receber(float[] amostras) { }
            public Task<string> TerminarAsync(CancellationToken cancelar) => Task.FromResult(Final);
            public void Dispose() => Abertas--;
        }

        private MenuInicial _menu;
        private MicrofoneFalso _microfone;
        private OuvidoFalso _ouvido;
        private EstadoDoOuvido _estado;
        private Func<(EstadoDoOuvido, IReconhecimentoDeVoz)> _lerOuvido;
        private Func<GameObject, IMicrofone> _criarMicrofone;
        private int _musica, _efeitos, _voz;
        private string _idioma;
        private bool _jaViuAbertura;

        [UnitySetUp]
        public IEnumerator Abrir()
        {
            (_musica, _efeitos, _voz) = (Opcoes.VolumeMusica, Opcoes.VolumeEfeitos, Opcoes.VolumeVoz);
            _idioma = PlayerPrefs.HasKey("idioma") ? Opcoes.Idioma : null;
            Opcoes.Idioma = "pt-BR";
            Opcoes.VolumeMusica = Opcoes.VolumeEfeitos = Opcoes.VolumeVoz = Opcoes.VolumeMaximo;
            _jaViuAbertura = Partida.JaViuAbertura;
            Partida.JaViuAbertura = true;
            _microfone = new MicrofoneFalso();
            _ouvido = new OuvidoFalso();
            _estado = EstadoDoOuvido.Pronto;
            _lerOuvido = MenuInicial.LerOuvido;
            _criarMicrofone = MenuInicial.CriarMicrofone;
            MenuInicial.LerOuvido = () => (_estado, _estado == EstadoDoOuvido.Pronto ? _ouvido : null);
            MenuInicial.CriarMicrofone = _ => _microfone;
            yield return SceneManager.LoadSceneAsync("Menu");
            _menu = UnityEngine.Object.FindAnyObjectByType<MenuInicial>();
            for (var i = 0; i < 60 && _menu.Tela == null; i++) yield return null;
            Assert.IsNotNull(_menu.Tela, "A tela não foi criada.");
            yield return new WaitForSecondsRealtime(0.8f);
            yield return Confirmar("opcoes");
            yield return Confirmar("testar-som");
            Assert.IsTrue(Aberta("tela-teste"));
            Assert.AreEqual("teste-musica", Foco);
        }

        [TearDown]
        public void Devolver()
        {
            MenuInicial.LerOuvido = _lerOuvido;
            MenuInicial.CriarMicrofone = _criarMicrofone;
            (Opcoes.VolumeMusica, Opcoes.VolumeEfeitos, Opcoes.VolumeVoz) = (_musica, _efeitos, _voz);
            if (_idioma == null) PlayerPrefs.DeleteKey("idioma");
            else Opcoes.Idioma = _idioma;
            Opcoes.Salvar();
            Partida.JaViuAbertura = _jaViuAbertura;
        }

        private VisualElement Peca(string nome) => _menu.Tela.Q(nome);
        private string Foco => (_menu.Tela.focusController.focusedElement as VisualElement)?.name;
        private bool Aberta(string placa) => Peca(placa).resolvedStyle.display == DisplayStyle.Flex;
        private string Recado => _menu.Tela.Q<Label>("teste-recado").text;
        private string Quem => _menu.Tela.Q<Label>("teste-quem").text;
        private float Barra => Peca("teste-barra").resolvedStyle.scale.value.x;
        private AudioSource Musica => _menu.GetComponents<AudioSource>()[1];
        private AudioSource Efeitos => _menu.GetComponents<AudioSource>()[2];
        private AudioSource Som => _menu.GetComponentsInChildren<AudioSource>().Single(s => s.name == "teste de som");

        private IEnumerator Confirmar(string botao)
        {
            var alvo = Peca(botao);
            Assert.IsTrue(alvo.enabledInHierarchy, botao);
            alvo.Focus();
            using (var e = NavigationSubmitEvent.GetPooled())
            {
                e.target = alvo;
                alvo.SendEvent(e);
            }
            yield return null;
            yield return null;
        }

        private IEnumerator Mover(NavigationMoveEvent.Direction direcao)
        {
            var alvo = (VisualElement)_menu.Tela.focusController.focusedElement;
            using (var e = NavigationMoveEvent.GetPooled(direcao))
            {
                e.target = alvo;
                alvo.SendEvent(e);
            }
            yield return null;
        }

        private IEnumerator Cancelar()
        {
            var alvo = (VisualElement)_menu.Tela.focusController.focusedElement;
            using (var e = NavigationCancelEvent.GetPooled())
            {
                e.target = alvo;
                alvo.SendEvent(e);
            }
            yield return null;
            yield return null;
        }

        [UnityTest]
        public IEnumerator Gravar_MostraAsPalavrasDuranteAFala_ERepeteAGravacao()
        {
            Assert.IsFalse(_microfone.Gravando, "O microfone ligou só de abrir a placa.");
            yield return Confirmar("teste-gravar");
            Assert.IsTrue(_microfone.Gravando);
            Assert.AreEqual(0f, Musica.volume, "A música entra no microfone.");
            Assert.AreEqual(("Você", "…", "Parar"), (Quem, Recado, ((Button)Peca("teste-gravar")).text));
            Assert.AreEqual(Idioma.Portugues, _ouvido.Idioma);
            Assert.AreEqual(0f, Barra);

            _microfone.Ouvir(0.3f, 1f);
            _ouvido.Parcial = "eu sou";
            yield return null;
            yield return null;
            Assert.AreEqual("eu sou", Recado);
            Assert.Greater(Barra, 0.5f, "A barra não subiu com a voz.");
            _ouvido.Parcial = "eu sou inocente";
            yield return null;
            yield return null;
            Assert.AreEqual("eu sou inocente", Recado);

            _ouvido.Final = "Eu sou inocente.";
            yield return Confirmar("teste-gravar");
            Assert.IsFalse(_microfone.Gravando);
            Assert.AreEqual("Entendi: “Eu sou inocente.”", Recado);
            Assert.AreEqual(0, _ouvido.Abertas);
            Assert.IsTrue(Som.isPlaying, "O jogador não ouviu a própria gravação.");
            Assert.AreEqual(1f, Som.clip.length, 0.01f);

            var gravacao = Som.clip;
            yield return Cancelar();
            Assert.IsTrue(gravacao == null, "A gravação sobrou depois de fechar a placa.");
        }

        [UnityTest]
        public IEnumerator Gravar_ParaSozinho_NoFimDaFalaOuEmCincoSegundos()
        {
            yield return Confirmar("teste-gravar");
            _microfone.Ouvir(0.3f, 1f);
            _ouvido.FimDaFala = true;
            yield return null;
            yield return null;
            Assert.IsFalse(_microfone.Gravando);

            _estado = EstadoDoOuvido.Falhou; // sem a IA, ninguém percebe o fim da fala
            yield return Confirmar("teste-gravar");
            var inicio = Time.realtimeSinceStartup;
            while (_microfone.Gravando && Time.realtimeSinceStartup - inicio < 8f) yield return null;
            Assert.AreEqual(5f, Time.realtimeSinceStartup - inicio, 0.7f);
        }

        [UnityTest]
        public IEnumerator Resultado_DizOQueHouveComOMicrofone()
        {
            foreach (var (forca, texto, chaves) in new[]
            {
                (0f, "", new[] { "teste.silencio" }),
                (0.012f, "", new[] { "teste.baixo" }),
                (0.012f, "oi", new[] { "teste.baixo", "teste.entendi" }),
                (4f, "", new[] { "teste.alto" }),
                (0.3f, "", new[] { "teste.sem-palavras" }),
                (0.3f, "oi", new[] { "teste.entendi" })
            })
            {
                _ouvido.Final = texto;
                yield return Confirmar("teste-gravar");
                _microfone.Ouvir(forca, 1f);
                yield return Confirmar("teste-gravar");
                Assert.AreEqual(string.Join("\n", chaves.Select(c => string.Format(Textos.De(c), texto))), Recado, $"força {forca}");
                Assert.AreEqual("Microfônio Vozeirão", Quem);
            }
        }

        [UnityTest]
        public IEnumerator SemMicrofone_OuQueNaoAbre_ExplicaENaoTrava()
        {
            _microfone.Existe = false;
            yield return Confirmar("teste-gravar");
            Assert.AreEqual(Textos.De("teste.sem-microfone"), Recado);
            _microfone.Existe = true;
            _microfone.Abre = false;
            yield return Confirmar("teste-gravar");
            Assert.AreEqual(Textos.De("teste.nao-abriu"), Recado);
            Assert.AreEqual(0, _ouvido.Abertas);
            Assert.AreEqual("Gravar", ((Button)Peca("teste-gravar")).text);

            _microfone.Abre = true;
            yield return Confirmar("teste-gravar");
            Assert.IsTrue(_microfone.Gravando);
            _microfone.Existe = false; // tirou da tomada no meio
            _microfone.Perdido = true;
            yield return null;
            yield return null;
            Assert.IsFalse(_microfone.Gravando);
            Assert.AreEqual(Textos.De("teste.sem-microfone"), Recado);
            Assert.AreEqual(0, _ouvido.Abertas);
        }

        [UnityTest]
        public IEnumerator SemAIA_ABarraEAGravacaoFuncionam()
        {
            var nota = _menu.Tela.Q<Label>("teste-nota");
            Assert.AreEqual(Visibility.Hidden, nota.resolvedStyle.visibility);
            foreach (var (estado, chave) in new[] { (EstadoDoOuvido.Acordando, "teste.acordando"), (EstadoDoOuvido.PorTexto, "teste.por-texto"), (EstadoDoOuvido.Falhou, "teste.sem-ouvido") })
            {
                _estado = estado;
                yield return null;
                yield return null;
                Assert.AreEqual(Visibility.Visible, nota.resolvedStyle.visibility);
                Assert.AreEqual(Textos.De(chave), nota.text);
                yield return Confirmar("teste-gravar");
                _microfone.Ouvir(0.3f, 1f);
                yield return null;
                yield return null;
                Assert.Greater(Barra, 0.5f, chave);
                yield return Confirmar("teste-gravar");
                Assert.AreEqual(Textos.De("teste.funciona"), Recado);
                Assert.IsTrue(Som.isPlaying);
            }

            _estado = EstadoDoOuvido.Pronto; // acordou com a placa aberta
            yield return null;
            yield return null;
            Assert.AreEqual(Visibility.Hidden, nota.resolvedStyle.visibility);
            _ouvido.Quebrado = true;
            LogAssert.Expect(LogType.Warning, new System.Text.RegularExpressions.Regex("sem transcrição"));
            yield return Confirmar("teste-gravar");
            Assert.IsTrue(_microfone.Gravando, "O ouvido quebrado impediu a gravação.");
        }

        [UnityTest]
        public IEnumerator PorTexto_APlacaNaoLigaOOuvido()
        {
            var resposta = Opcoes.Resposta;
            var preparar = MenuInicial.PrepararIA;
            var pedidos = 0;
            MenuInicial.PrepararIA = () => pedidos++;
            MenuInicial.LerOuvido = _lerOuvido; // o de verdade
            try
            {
                Opcoes.Resposta = FormaDeResposta.Texto;
                yield return Confirmar("teste-gravar");
                Assert.AreEqual((EstadoDoOuvido.PorTexto, (IReconhecimentoDeVoz)null), MotorDoJogo.OuvidoDoMenu);
                Assert.AreEqual(Textos.De("teste.por-texto"), _menu.Tela.Q<Label>("teste-nota").text);
                Assert.IsTrue(_microfone.Gravando);
                Assert.AreEqual(0, pedidos, "Testar o microfone pediu a IA.");
            }
            finally
            {
                Opcoes.Resposta = resposta;
                MenuInicial.PrepararIA = preparar;
            }
        }

        [UnityTest]
        public IEnumerator FecharNoMeioDaGravacao_SoltaOMicrofone_EDevolveAMusica()
        {
            foreach (var peloBotao in new[] { false, true })
            {
                yield return Confirmar("teste-gravar");
                Assert.IsTrue(_microfone.Gravando);
                if (peloBotao) yield return Confirmar("teste-voltar");
                else yield return Cancelar();
                Assert.IsFalse(_microfone.Gravando);
                Assert.AreEqual(0, _ouvido.Abertas);
                Assert.IsFalse(Aberta("tela-teste"));
                Assert.IsTrue(Aberta("tela-opcoes"));
                Assert.AreEqual("testar-som", Foco);
                yield return new WaitForSecondsRealtime(0.6f);
                Assert.AreEqual(1f, Musica.volume, 0.001f);
                yield return Confirmar("testar-som");
            }
        }

        [UnityTest]
        public IEnumerator Ouvir_TocaCadaSomNoVolumeEscolhido()
        {
            Opcoes.VolumeMusica = Opcoes.VolumeVoz = 5;
            yield return new WaitForSecondsRealtime(0.5f);
            Assert.AreEqual(0f, Musica.volume, "A música esconde os outros sons.");
            yield return Confirmar("teste-musica");
            yield return new WaitForSecondsRealtime(0.5f);
            Assert.AreEqual(0.25f, Musica.volume, 0.001f);

            yield return Confirmar("teste-voz");
            Assert.IsTrue(Som.isPlaying);
            Assert.AreEqual(0.25f, Som.volume, 0.001f);
            Assert.AreEqual("teste-pt-BR", Som.clip.name);
            Assert.AreEqual("Testando. Se você me ouve, o problema não sou eu.", Recado);
            var abriu = false;
            for (var fim = Time.realtimeSinceStartup + 2f; !abriu && Time.realtimeSinceStartup < fim;)
            {
                abriu = Peca("teste-narrador")[0][1].resolvedStyle.visibility == Visibility.Visible;
                yield return null;
            }
            Assert.IsTrue(abriu, "O Microfônio falou de boca fechada.");
            yield return new WaitForSecondsRealtime(0.4f);
            Assert.AreEqual(0f, Musica.volume, "A música continuou por cima da voz.");

            Efeitos.Stop();
            yield return Confirmar("teste-efeitos");
            Assert.IsTrue(Efeitos.isPlaying);
            Assert.IsFalse(Som.isPlaying);

            Opcoes.VolumeVoz = 0;
            yield return Confirmar("teste-voz");
            Assert.AreEqual(Textos.De("teste.mudo"), Recado);
            Assert.IsFalse(Som.isPlaying);
        }

        [UnityTest]
        public IEnumerator Setas_ChegamATudo()
        {
            foreach (var (direcao, nome) in new[]
            {
                (NavigationMoveEvent.Direction.Right, "teste-efeitos"), (NavigationMoveEvent.Direction.Right, "teste-voz"),
                (NavigationMoveEvent.Direction.Right, "teste-voz"), (NavigationMoveEvent.Direction.Up, "teste-saida"),
                (NavigationMoveEvent.Direction.Up, "teste-saida"), (NavigationMoveEvent.Direction.Down, "teste-musica"),
                (NavigationMoveEvent.Direction.Down, "teste-microfone"), (NavigationMoveEvent.Direction.Down, "teste-gravar"),
                (NavigationMoveEvent.Direction.Down, "teste-voltar"), (NavigationMoveEvent.Direction.Down, "teste-voltar"),
                (NavigationMoveEvent.Direction.Up, "teste-gravar"), (NavigationMoveEvent.Direction.Up, "teste-microfone"),
                (NavigationMoveEvent.Direction.Up, "teste-musica")
            })
            {
                yield return Mover(direcao);
                Assert.AreEqual(nome, Foco, direcao.ToString());
            }
        }

        [UnityTest]
        public IEnumerator Textos_CabemNosQuatroIdiomas_ECadaUmTemAFalaGravada()
        {
            var palco = Peca("palco").worldBound;
            foreach (var idioma in Textos.Idiomas)
            {
                yield return Cancelar();
                Opcoes.Idioma = idioma;
                _menu.SendMessage("Traduzir");
                yield return Confirmar("testar-som");
                yield return Confirmar("teste-voz");
                Assert.AreEqual("teste-" + idioma, Som.clip.name);
                Assert.That(Som.clip.length, Is.InRange(2f, 6f), idioma);

                var placa = Peca("tela-teste").Q(className: "placa").worldBound;
                Assert.IsTrue(placa.yMin >= palco.yMin && placa.yMax <= palco.yMax && placa.xMax <= palco.xMax, $"{idioma}: {placa}");
                var recado = _menu.Tela.Q<Label>("teste-recado");
                // O pior caso junta o aviso de volume e uma frase de 5 segundos.
                var frase = "\n" + string.Format(Textos.De("teste.entendi"), "eu juro que a nuvem já estava parada na vaga quando eu cheguei com o carro");
                foreach (var chave in new[] { "teste.dica", "teste.fala", "teste.mudo", "teste.sem-microfone", "teste.nao-abriu", "teste.silencio", "teste.baixo", "teste.alto", "teste.sem-palavras", "teste.funciona" })
                {
                    recado.text = Textos.De(chave) + (chave == "teste.alto" || chave == "teste.baixo" ? frase : "");
                    yield return null;
                    yield return null;
                    Assert.LessOrEqual(recado.worldBound.yMax, recado.parent.worldBound.yMax, $"{idioma}: {chave}");
                }
                foreach (var chave in new[] { "teste.acordando", "teste.por-texto", "teste.sem-ouvido" })
                    Assert.IsTrue(Cabe(_menu.Tela.Q<Label>("teste-nota"), Textos.De(chave)), $"{idioma}: {chave}");
                Assert.IsTrue(Cabe((Button)Peca("teste-gravar"), Textos.De("teste.parar")), idioma);
                Peca("tela-teste").Query<Button>().ForEach(b => Assert.IsTrue(Cabe(b, b.text), $"{idioma}: {b.text}"));
                Peca("tela-teste").Query<Label>(className: "seletor-rotulo").ForEach(r => Assert.IsTrue(Cabe(r, r.text), $"{idioma}: {r.text}"));
            }
        }

        private static bool Cabe(TextElement onde, string texto) =>
            onde.MeasureTextSize(texto, 0, VisualElement.MeasureMode.Undefined, 0, VisualElement.MeasureMode.Undefined).x <= onde.contentRect.width + 1f;
    }
}
