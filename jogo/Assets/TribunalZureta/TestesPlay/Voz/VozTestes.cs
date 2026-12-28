using System;
using System.Collections;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;

namespace TribunalZureta.Testes
{
    public class VozTestes
    {
        /// <summary>Mede o que chega ao AudioListener e apaga em seguida: nada sai na caixa de som.</summary>
        private sealed class Escuta : MonoBehaviour
        {
            public volatile bool Ouviu;

            private void OnAudioFilterRead(float[] amostras, int canais)
            {
                foreach (var a in amostras) Ouviu |= Mathf.Abs(a) > 0.1f;
                Array.Clear(amostras, 0, amostras.Length);
            }
        }

        private GameObject _objeto;
        private GameObject _ouvinte;
        private int _volumeDoJogador;

        [SetUp]
        public void Preparar()
        {
            _volumeDoJogador = Opcoes.VolumeVoz;
            Opcoes.VolumeVoz = Opcoes.VolumeMaximo; // no zero, a voz não carrega
            _ouvinte = new GameObject("ouvinte", typeof(AudioListener));
            _objeto = new GameObject("voz", typeof(SaidaDeVoz));
        }

        [TearDown]
        public void Limpar()
        {
            Opcoes.VolumeVoz = _volumeDoJogador;
            UnityEngine.Object.Destroy(_objeto);
            UnityEngine.Object.Destroy(_ouvinte);
        }

        [UnityTest]
        public IEnumerator Saida_TocaNaDuracaoCerta_EMarcaNaThreadPrincipal()
        {
            var saida = _objeto.GetComponent<SaidaDeVoz>();
            var som = Enumerable.Range(0, 44100).Select(i => 0.5f * Mathf.Sin(2 * Mathf.PI * 440 * i / 44100f)).ToArray();
            var principal = Thread.CurrentThread.ManagedThreadId;
            var marcaEm = -1;
            var nivel = 0f;
            var escuta = _ouvinte.AddComponent<Escuta>();
            _objeto.GetComponent<AudioSource>().ignoreListenerVolume = true; // com o volume zero de SemSom, nada chegaria à escuta

            var relogio = Stopwatch.StartNew();
            yield return Esperar(saida.EscreverAsync(som, 0, som.Length, CancellationToken.None));
            saida.Marcar(() => marcaEm = Thread.CurrentThread.ManagedThreadId);
            var fim = saida.EsperarFimAsync(CancellationToken.None);
            while (!fim.IsCompleted)
            {
                nivel = Mathf.Max(nivel, saida.Nivel);
                Assert.That(relogio.Elapsed.TotalSeconds, Is.LessThan(5), "o som não terminou");
                yield return null;
            }
            Assert.That(relogio.Elapsed.TotalSeconds, Is.EqualTo(1).Within(0.3));
            Assert.That(marcaEm, Is.EqualTo(principal));
            Assert.That(nivel, Is.EqualTo(0.35f).Within(0.05f));
            Assert.That(escuta.Ouviu, "nada chegou ao AudioListener");
        }

        [UnityTest]
        public IEnumerator Saida_Limpar_CalaNaHora_EEsqueceAsMarcas()
        {
            var saida = _objeto.GetComponent<SaidaDeVoz>();
            var som = new float[44100 * 5];
            yield return Esperar(saida.EscreverAsync(som, 0, som.Length, CancellationToken.None));
            saida.Marcar(() => Assert.Fail("a marca devia ter sido descartada"));
            saida.Limpar();
            var relogio = Stopwatch.StartNew();
            yield return Esperar(saida.EsperarFimAsync(CancellationToken.None));
            Assert.That(relogio.Elapsed.TotalSeconds, Is.LessThan(0.5));
        }

        [UnityTest, Explicit("Usa a GPU e os modelos de verdade; leva cerca de 40 s."), Timeout(180000)]
        public IEnumerator Motor_LigaNoMenu_AtravessaACena_ETrocaDeIdioma()
        {
            var idiomaDoJogador = PlayerPrefs.HasKey("idioma") ? Opcoes.Idioma : null;
            MotorDoJogo.LigaComOJogo = true;
            try
            {
                Opcoes.Idioma = "pt-BR";
                var relogio = Stopwatch.StartNew();
                MotorDoJogo.Preparar();
                var motor = MotorDoJogo.DoJogoTodo;
                yield return UnityEngine.SceneManagement.SceneManager.LoadSceneAsync(Partida.CenaSelecao);
                Assert.IsTrue(motor != null, "Trocar de cena derrubou o motor.");
                Assert.AreEqual(CargaDaIA.Abrindo, MotorDoJogo.Carga);
                yield return Esperar(motor.LigarAsync(Idioma.Portugues));
                UnityEngine.Debug.Log($"MEDIDA ligou em {relogio.Elapsed.TotalSeconds:0.0} s");
                var pid = motor.Motor.PidDaLlm;
                relogio.Restart();
                yield return Esperar(motor.LigarAsync(Idioma.Portugues));
                Assert.Less(relogio.Elapsed.TotalSeconds, 0.5, "Já estava ligado.");
                Assert.AreEqual(pid, motor.Motor.PidDaLlm);
                Assert.AreEqual(CargaDaIA.Parada, MotorDoJogo.Carga);

                Opcoes.Idioma = "en";
                MotorDoJogo.Preparar();
                Opcoes.Idioma = "es";
                MotorDoJogo.Preparar();
                Assert.AreEqual(CargaDaIA.Parada, MotorDoJogo.Carga, "A tela não pode abrir enquanto o jogador escolhe o idioma.");
                yield return new WaitForSecondsRealtime(2.5f);
                Assert.AreEqual(CargaDaIA.TrocandoDeIdioma, MotorDoJogo.Carga);
                yield return Esperar(motor.LigarAsync(Idioma.Espanhol));
                Assert.AreEqual(CargaDaIA.Parada, MotorDoJogo.Carga);
                Assert.AreEqual(Idioma.Espanhol, motor.Motor.Idioma);
                UnityEngine.Debug.Log($"MEDIDA trocou em {relogio.Elapsed.TotalSeconds:0.0} s");
                var novo = motor.Motor.PidDaLlm;
                Assert.AreNotEqual(pid, novo);
                Assert.IsFalse(Vivo(pid), "A LLM do idioma anterior continuou aberta.");
                UnityEngine.Object.Destroy(motor.gameObject);
                for (var limite = Time.realtimeSinceStartup + 5f; Vivo(novo) && Time.realtimeSinceStartup < limite;) yield return null;
                Assert.IsFalse(Vivo(novo), "A LLM ficou aberta depois do jogo.");
            }
            finally
            {
                MotorDoJogo.LigaComOJogo = false;
                if (idiomaDoJogador == null) PlayerPrefs.DeleteKey("idioma");
                else Opcoes.Idioma = idiomaDoJogador;
            }
        }

        [UnityTest, Explicit("Usa a GPU e os modelos de verdade; leva cerca de 40 s."), Timeout(180000)]
        public IEnumerator Motor_SoCarregaOOuvidoDeQuemFala()
        {
            var respostaDoJogador = Opcoes.Resposta;
            MotorDoJogo.LigaComOJogo = true;
            try
            {
                Opcoes.Resposta = FormaDeResposta.Texto;
                MotorDoJogo.Preparar();
                var motor = MotorDoJogo.DoJogoTodo;
                for (var limite = Time.realtimeSinceStartup + 120f; motor.Motor == null && Time.realtimeSinceStartup < limite;) yield return null;
                Assert.IsNotNull(motor.Motor, "A IA não ligou.");
                Assert.IsNull(motor.Ouvido, "O ouvido carregou para quem escreve.");
                Assert.IsNotNull(motor.Motor.Voz, "O juiz fala nos dois modos.");
                var (llm, semOuvido) = (motor.Motor.PidDaLlm, MegasDoProcesso());

                Opcoes.Resposta = FormaDeResposta.Voz;
                MotorDoJogo.Preparar();
                for (var limite = Time.realtimeSinceStartup + 60f; motor.Ouvido == null && Time.realtimeSinceStartup < limite;) yield return null;
                Assert.IsNotNull(motor.Ouvido, "O ouvido não carregou.");
                Assert.AreEqual(CargaDaIA.Parada, MotorDoJogo.Carga, "Só o ouvido não abre a tela de carregamento.");
                var comOuvido = MegasDoProcesso();

                Opcoes.Resposta = FormaDeResposta.Texto;
                MotorDoJogo.Preparar();
                for (var limite = Time.realtimeSinceStartup + 10f; motor.Ouvido != null && Time.realtimeSinceStartup < limite;) yield return null;
                Assert.IsNull(motor.Ouvido, "O ouvido não saiu.");
                yield return new WaitForSecondsRealtime(1f);
                UnityEngine.Debug.Log($"MEDIDA RAM do jogo: {semOuvido} MB sem ouvido, {comOuvido} MB com ele, {MegasDoProcesso()} MB depois de soltar");
                Assert.AreEqual(llm, motor.Motor.PidDaLlm, "Trocar a resposta religou a LLM.");
                UnityEngine.Object.Destroy(motor.gameObject);
                yield return null;
            }
            finally
            {
                MotorDoJogo.LigaComOJogo = false;
                Opcoes.Resposta = respostaDoJogador;
            }
        }

        [UnityTest, Explicit("Usa a GPU e os modelos de verdade; leva cerca de 60 s."), Timeout(240000)]
        public IEnumerator Motor_SoCarregaAVozDeQuemOuve()
        {
            MotorDoJogo.LigaComOJogo = true;
            try
            {
                Opcoes.VolumeVoz = 0;
                MotorDoJogo.Preparar();
                var motor = MotorDoJogo.DoJogoTodo;
                yield return Ate(() => motor.Motor != null, 120f, "A IA não ligou.");
                Assert.IsFalse(motor.TemVoz, "A voz carregou para quem a deixou no zero.");
                Assert.IsFalse(motor.VozFalhou);
                var llm = motor.Motor.PidDaLlm;

                Opcoes.VolumeVoz = 5;
                MotorDoJogo.AplicarVolume();
                yield return Ate(() => motor.TemVoz, 120f, "A voz não carregou.");
                Assert.AreEqual(CargaDaIA.Parada, MotorDoJogo.Carga, "Só a voz não abre a tela de carregamento.");
                var voz = motor.Motor.PidDaVoz;

                // Quem arrasta o volume passa pelo zero.
                Opcoes.VolumeVoz = 0;
                MotorDoJogo.AplicarVolume();
                yield return new WaitForSecondsRealtime(0.3f);
                Opcoes.VolumeVoz = 3;
                MotorDoJogo.AplicarVolume();
                yield return new WaitForSecondsRealtime(2f);
                Assert.AreEqual(voz, motor.Motor.PidDaVoz, "Passar pelo zero religou a voz.");

                Opcoes.VolumeVoz = 0;
                MotorDoJogo.AplicarVolume();
                yield return Ate(() => !motor.TemVoz && !Vivo(voz), 10f, "A voz não saiu.");
                Assert.AreEqual(llm, motor.Motor.PidDaLlm, "Mudar o volume religou a LLM.");
                UnityEngine.Object.Destroy(motor.gameObject);
                yield return null;
            }
            finally { MotorDoJogo.LigaComOJogo = false; }
        }

        private static IEnumerator Ate(Func<bool> pronto, float segundos, string senao)
        {
            for (var limite = Time.realtimeSinceStartup + segundos; !pronto() && Time.realtimeSinceStartup < limite;) yield return null;
            Assert.IsTrue(pronto(), senao);
        }

        private static long MegasDoProcesso()
        {
            using (var processo = System.Diagnostics.Process.GetCurrentProcess()) return processo.WorkingSet64 / (1024 * 1024);
        }

        private static bool Vivo(int pid)
        {
            try { return !System.Diagnostics.Process.GetProcessById(pid).HasExited; }
            catch (System.ArgumentException) { return false; }
        }

        [UnityTest, Explicit("Usa a GPU e os modelos de verdade; leva cerca de 40 s."), Timeout(120000)]
        public IEnumerator Motor_ConversaOuveEFechaTudo()
        {
            var jogo = _objeto.AddComponent<MotorDoJogo>();
            yield return Esperar(jogo.LigarAsync(Idioma.Portugues));
            Assert.That(jogo.Motor.ErroDaVoz, Is.Null);
            Assert.That(jogo.Motor.ErroDoOuvido, Is.Null);
            var processos = new[] { jogo.Motor.PidDaLlm, jogo.Motor.PidDaVoz };

            var conversa = jogo.NovaConversa(new Interprete
            {
                Papel = Papel.Juiz, Idioma = Idioma.Portugues, Voz = new Voz(new ArquivosDeIA().VozDeTeste("Leonor"), Idioma.Portugues),
                Instrucoes = "Você é o juiz de um tribunal absurdo. Responda em uma frase curta."
            });
            var principal = Thread.CurrentThread.ManagedThreadId;
            var ouvidas = new List<string>();
            var relogio = Stopwatch.StartNew();
            var resposta = conversa.ResponderAsync("Excelência, o pombo já sabia contar.", null, null, frase =>
            {
                Assert.That(Thread.CurrentThread.ManagedThreadId, Is.EqualTo(principal));
                if (ouvidas.Count == 0) UnityEngine.Debug.Log($"MEDIDA começou a falar em {relogio.Elapsed.TotalSeconds:0.00} s");
                ouvidas.Add(frase);
            }, CancellationToken.None);
            var piorQuadro = 0f;
            var saida = _objeto.GetComponent<SaidaDeVoz>();
            var nivel = 0f;
            while (!resposta.IsCompleted)
            {
                yield return null;
                piorQuadro = Mathf.Max(piorQuadro, Time.unscaledDeltaTime);
                nivel = Mathf.Max(nivel, saida.Nivel);
            }
            yield return Esperar(resposta);
            UnityEngine.Debug.Log($"MEDIDA \"{resposta.Result.Texto}\" pior quadro {piorQuadro * 1000:0} ms");
            Assert.That(resposta.Result.ErroDeVoz, Is.Null);
            Assert.That(string.Join(" ", ouvidas), Is.EqualTo(resposta.Result.Texto).And.Not.Empty);
            Assert.That(nivel, Is.GreaterThan(0.02f));

            // O ouvido, com um arquivo de voz gerado pelo próprio motor.
            var fala = new List<float>();
            yield return Esperar(jogo.Motor.Voz.SintetizarAsync("O pombo assinou o contrato com a própria pata.", new Voz(new ArquivosDeIA().VozDeTeste("Leonor"), Idioma.Portugues),
                (amostras, n) => { fala.AddRange(amostras.Take(n)); return Task.CompletedTask; }, CancellationToken.None));
            using (var escuta = jogo.Motor.Ouvido.Escutar(Idioma.Portugues))
            {
                escuta.Receber(new Reamostrador(44100, ReconhecimentoSherpa.Taxa).Converter(fala.ToArray()));
                var texto = escuta.TerminarAsync(CancellationToken.None);
                yield return Esperar(texto);
                UnityEngine.Debug.Log($"MEDIDA entendeu: {texto.Result}");
                Assert.That(texto.Result.ToLowerInvariant(), Does.Contain("pombo").And.Contain("contrato"));
            }

            UnityEngine.Object.Destroy(jogo);
            yield return null;
            foreach (var pid in processos)
                Assert.That(Directory.Exists("/proc/" + pid), Is.False, "sobrou o servidor " + pid);
        }

        private static IEnumerator Esperar(Task tarefa)
        {
            while (!tarefa.IsCompleted) yield return null;
            tarefa.GetAwaiter().GetResult();
        }
    }
}
