using System;
using System.IO;
using System.Threading;
using System.Threading.Tasks;
using UnityEngine;

namespace TribunalZureta
{
    /// <summary>O que o jogador vê a IA fazendo no menu.</summary>
    public enum CargaDaIA { Parada, Abrindo, TrocandoDeIdioma }

    /// <summary>
    /// Dono do motor de IA: liga quando o jogo abre, atravessa as cenas e garante que nenhum servidor fique aberto depois do jogo.
    /// </summary>
    [RequireComponent(typeof(SaidaDeVoz))]
    public sealed class MotorDoJogo : MonoBehaviour, IMotorDaPartida
    {
        // Quem passeia pelos idiomas nas opções não liga e desliga a LLM a cada um.
        private const int EsperaPelaEscolha = 1500; // ms

        private static MotorDoJogo _doJogoTodo;

        private SaidaDeVoz _saida;
        private AudioSource _som;
        private Idioma _idioma;
        private CancellationTokenSource _parar;
        private Task _ligando;
        private bool _esperandoEscolha, _trocando;

        /// <summary>Os testes desligam, para abrir o menu sem carregar os modelos.</summary>
        public static bool LigaComOJogo { get; set; } = true;

        /// <summary>Se os modelos estão carregando agora. A espera pela escolha do idioma não conta.</summary>
        public static CargaDaIA Carga
        {
            get
            {
                var motor = _doJogoTodo;
                if (motor == null || motor._ligando == null || motor._ligando.IsCompleted || motor._esperandoEscolha) return CargaDaIA.Parada;
                return motor._trocando ? CargaDaIA.TrocandoDeIdioma : CargaDaIA.Abrindo;
            }
        }

        /// <summary>O motor que atravessa as cenas.</summary>
        public static MotorDoJogo DoJogoTodo
        {
            get
            {
                if (_doJogoTodo != null) return _doJogoTodo;
                var objeto = new GameObject("motor de IA", typeof(SaidaDeVoz));
                DontDestroyOnLoad(objeto);
                return _doJogoTodo = objeto.AddComponent<MotorDoJogo>();
            }
        }

        /// <summary>As IAs que vêm com o jogo ou, no Editor, as instaladas no PC.</summary>
        public static ArquivosDeIA Arquivos() => new ArquivosDeIA(pastaDoJogo: Path.GetDirectoryName(Application.dataPath));

        /// <summary>Null até <see cref="LigarAsync"/> terminar.</summary>
        public MotorDeIA Motor { get; private set; }

        /// <summary>Quem lê a narração. Null se a voz falhou.</summary>
        public Locutor Locutor { get; private set; }

        public ILinguagem Llm => Motor?.Llm;
        public IReconhecimentoDeVoz Ouvido => Motor?.Ouvido;
        public float Nivel => _saida.Nivel;

        /// <summary>Começa a carregar o idioma das opções, sem esperar. Chame ao abrir o menu e ao trocar de idioma.</summary>
        public static async void Preparar()
        {
            if (!LigaComOJogo) return;
            var idioma = Idiomas.DoCodigo(Opcoes.Idioma);
            var motor = DoJogoTodo;
            if (motor.Serve(idioma)) return;
            var primeira = motor._ligando == null;
            motor.Recomecar(idioma, primeira ? 0 : EsperaPelaEscolha);
            try { await motor._ligando; }
            catch (OperationCanceledException) { /* O jogador trocou de idioma ou saiu. */ }
            // A partida tenta de novo e avisa o jogador.
            catch (Exception e) { Debug.LogWarning("A IA não ligou no menu: " + e.Message); }
        }

        /// <summary>Volta na hora se o idioma já está ligado; senão, espera ele carregar.</summary>
        /// <param name="cancelar">Só para de esperar: os modelos continuam carregando.</param>
        public async Task LigarAsync(Idioma idioma, CancellationToken cancelar = default)
        {
            if (!Serve(idioma)) Recomecar(idioma, 0);
            var ligando = _ligando;
            if (!ligando.IsCompleted)
            {
                var desistiu = new TaskCompletionSource<bool>(TaskCreationOptions.RunContinuationsAsynchronously);
                using (cancelar.Register(() => desistiu.TrySetResult(true))) await Task.WhenAny(ligando, desistiu.Task);
                cancelar.ThrowIfCancellationRequested();
            }
            await ligando;
            Calar();
            _som.volume = Opcoes.Ganho(Opcoes.VolumeVoz);
            Locutor = Motor.Voz == null ? null : new Locutor(Motor.Voz, _saida);
        }

        public Conversa NovaConversa(Interprete interprete)
        {
            if (Motor == null) throw new InvalidOperationException("Chame LigarAsync antes.");
            return new Conversa(Motor.Llm, interprete, Locutor);
        }

        public void Calar()
        {
            if (_saida != null) _saida.Limpar();
        }

        public void Desligar()
        {
            _parar?.Cancel();
            _parar = null;
            _ligando = null;
            Motor?.Dispose();
            Motor = null;
            Locutor = null;
        }

        // Ainda carregando, ou ligado e com os processos vivos. Se a voz ou o ouvido falhou, a partida tenta de novo.
        private bool Serve(Idioma idioma)
        {
            if (_ligando == null || _idioma != idioma) return false;
            if (!_ligando.IsCompleted) return true;
            return Motor != null && Motor.PidDaLlm != 0 && Motor.PidDaVoz != 0 && Motor.Ouvido != null;
        }

        private void Recomecar(Idioma idioma, int espera)
        {
            var trocando = _ligando != null && (_idioma != idioma || _trocando && !_ligando.IsCompleted);
            Desligar();
            _trocando = trocando;
            _esperandoEscolha = espera > 0;
            _idioma = idioma;
            _parar = CancellationTokenSource.CreateLinkedTokenSource(destroyCancellationToken);
            _ligando = AbrirAsync(idioma, espera, _parar.Token);
        }

        private async Task AbrirAsync(Idioma idioma, int espera, CancellationToken cancelar)
        {
            if (espera > 0)
            {
                await Task.Delay(espera, cancelar);
                _esperandoEscolha = false;
            }
            var motor = new MotorDeIA(Arquivos(), idioma, Path.Combine(Application.persistentDataPath, "servidores"));
            await motor.LigarAsync(cancelar);
            if (cancelar.IsCancellationRequested)
            {
                motor.Dispose();
                throw new OperationCanceledException();
            }
            if (motor.ErroDaVoz != null) Debug.LogWarning("Sem voz da IA: " + motor.ErroDaVoz.Message);
            if (motor.ErroDoOuvido != null) Debug.LogWarning("Sem reconhecimento de voz: " + motor.ErroDoOuvido.Message);
            Motor = motor;
        }

        private void Awake()
        {
            _saida = GetComponent<SaidaDeVoz>();
            _som = GetComponent<AudioSource>();
        }

        private void OnDestroy() => Desligar();
    }
}
