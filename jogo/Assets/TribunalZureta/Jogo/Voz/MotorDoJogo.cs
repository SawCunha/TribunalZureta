using System;
using System.IO;
using System.Threading;
using System.Threading.Tasks;
using UnityEngine;

namespace TribunalZureta
{
    /// <summary>O que o jogador vê a IA fazendo no menu.</summary>
    public enum CargaDaIA { Parada, Abrindo, TrocandoDeIdioma }

    /// <summary>Se a IA pode transcrever o jogador agora.</summary>
    public enum EstadoDoOuvido { Pronto, PorTexto, Acordando, Falhou }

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
        private bool _esperandoEscolha, _trocando, _comOuvido, _comVoz, _naPartida;
        private double _segundosParaLigar;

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

        /// <summary>O ouvido, para testar o microfone fora da partida. Só olha: não liga nada, nem para quem joga por texto.</summary>
        public static (EstadoDoOuvido Estado, IReconhecimentoDeVoz Ouvido) OuvidoDoMenu
        {
            get
            {
                if (Opcoes.Resposta == FormaDeResposta.Texto) return (EstadoDoOuvido.PorTexto, null);
                var motor = _doJogoTodo;
                if (motor == null || motor._ligando == null) return (EstadoDoOuvido.Falhou, null);
                if (motor.Ouvido != null) return (EstadoDoOuvido.Pronto, motor.Ouvido);
                // Ligado, sem ouvido e sem erro: ele ainda está carregando.
                var falhou = motor._ligando.IsFaulted || motor.Motor?.ErroDoOuvido != null;
                return (falhou ? EstadoDoOuvido.Falhou : EstadoDoOuvido.Acordando, null);
            }
        }

        /// <summary>Para o diagnóstico. Só olha: não liga nada.</summary>
        internal static (string Llm, string Voz, double SegundosParaLigar) EstadoDaIA
        {
            get
            {
                var motor = _doJogoTodo;
                if (motor == null || motor._ligando == null) return ("desligado", "desligada", 0);
                if (!motor._ligando.IsCompleted) return ("carregando", "carregando", 0);
                if (motor.Motor == null) return ("não ligou", "não ligou", 0);
                return (motor.Motor.PidDaLlm != 0 ? "ligado" : "caiu", motor.EstadoDaVoz,
                    motor._segundosParaLigar);
            }
        }

        private string EstadoDaVoz =>
            Motor.ErroDaVoz != null ? "não ligou" : Motor.PidDaVoz != 0 ? "ligada" : Motor.Voz != null ? "caiu" : _comVoz ? "carregando" : "desligada, com o volume no zero";

        /// <summary>Passa o volume da voz das opções para quem já está falando. No zero, a voz sai da memória; acima dele, volta.</summary>
        public static void AplicarVolume()
        {
            var motor = _doJogoTodo;
            if (motor == null) return;
            motor._som.volume = Opcoes.Ganho(Opcoes.VolumeVoz);
            if (motor._ligando != null && motor._comVoz != QuerVoz) motor.SeguirVolume();
        }

        private static bool QuerVoz => Opcoes.VolumeVoz > 0;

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

        /// <summary>Quem lê a narração, o mesmo até o fim da partida. Só fala enquanto <see cref="TemVoz"/>.</summary>
        public Locutor Locutor { get; private set; }

        public ILinguagem Llm => Motor?.Llm;
        public IReconhecimentoDeVoz Ouvido => Motor?.Ouvido;
        public bool TemVoz => Motor?.Voz != null;
        public bool VozFalhou => _comVoz && Motor?.ErroDaVoz != null;
        public float Nivel => _saida.Nivel;

        /// <summary>
        /// Começa a carregar o que as opções pedem, sem esperar. Chame ao abrir o menu e ao mudar o idioma ou a forma de responder.
        /// O ouvido segue a forma de responder, e a voz, o volume dela: os dois carregam e saem da memória sem a tela de carregamento.
        /// </summary>
        public static async void Preparar()
        {
            if (!LigaComOJogo) return;
            PcDoJogador.VoltouAoMenu();
            var idioma = Idiomas.DoCodigo(Opcoes.Idioma);
            var motor = DoJogoTodo;
            motor._comOuvido = Opcoes.Resposta == FormaDeResposta.Voz;
            motor._comVoz = QuerVoz;
            motor._naPartida = false;
            if (!motor.Serve(idioma)) motor.Recomecar(idioma, motor._ligando == null ? 0 : EsperaPelaEscolha);
            try
            {
                await motor._ligando;
                await motor.AcertarOuvidoAsync();
                // A que acabou de falhar é tentada de novo ao entrar na partida.
                if (!motor.VozFalhou) await motor.AcertarVozAsync();
                PcDoJogador.Ligou(motor);
            }
            catch (OperationCanceledException) { /* O jogador trocou de idioma ou saiu. */ }
            // A partida tenta de novo e avisa o jogador.
            catch (Exception e)
            {
                Debug.LogWarning("A IA não ligou no menu: " + e.Message);
                // Se outra carga já começou, quem fala do PC é ela.
                if (motor._ligando != null && motor._ligando.IsFaulted) PcDoJogador.NaoLigou(e);
            }
        }

        /// <summary>Volta na hora se o idioma já está ligado; senão, espera ele carregar.</summary>
        /// <param name="comOuvido">Falso para quem joga por texto: o ouvido não carrega e, se estava na memória, sai.</param>
        /// <param name="cancelar">Só para de esperar: os modelos continuam carregando.</param>
        public async Task LigarAsync(Idioma idioma, bool comOuvido = true, CancellationToken cancelar = default)
        {
            PcDoJogador.EntrouNaPartida();
            _comOuvido = comOuvido;
            _comVoz = QuerVoz;
            _naPartida = true;
            if (!Serve(idioma)) Recomecar(idioma, 0);
            await EsperarAsync(_ligando, cancelar);
            await EsperarAsync(Task.WhenAll(AcertarOuvidoAsync(), AcertarVozAsync()), cancelar);
            Calar();
            Pausar(false);
            _som.volume = Opcoes.Ganho(Opcoes.VolumeVoz);
            Locutor = new Locutor(new VozDoMotor(() => Motor?.Voz), _saida);
        }

        public Task PedirOuvidoAsync(bool ligado, CancellationToken cancelar)
        {
            _comOuvido = ligado;
            return EsperarAsync(AcertarOuvidoAsync(), cancelar);
        }

        public Task PedirVozAsync(bool ligada, CancellationToken cancelar)
        {
            _comVoz = ligada;
            _som.volume = Opcoes.Ganho(Opcoes.VolumeVoz);
            return EsperarAsync(AcertarVozAsync(), cancelar);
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

        public void Pausar(bool pausada)
        {
            if (_saida != null) _saida.Pausada = pausada;
        }

        public void Desligar()
        {
            PcDoJogador.Parar();
            _parar?.Cancel();
            _parar = null;
            _ligando = null;
            Motor?.Dispose();
            Motor = null;
            Locutor = null;
        }

        private static async Task EsperarAsync(Task tarefa, CancellationToken cancelar)
        {
            if (!tarefa.IsCompleted)
            {
                var desistiu = new TaskCompletionSource<bool>(TaskCreationOptions.RunContinuationsAsynchronously);
                using (cancelar.Register(() => desistiu.TrySetResult(true))) await Task.WhenAny(tarefa, desistiu.Task);
                cancelar.ThrowIfCancellationRequested();
            }
            await tarefa;
        }

        /// <summary>Deixa o ouvido como o último pedido. Quem falhou é tentado de novo, sem religar o resto.</summary>
        private async Task AcertarOuvidoAsync()
        {
            var motor = Motor;
            if (motor == null) return; // o motor que está abrindo já lê o pedido
            await motor.PedirOuvidoAsync(_comOuvido);
            if (motor.ErroDoOuvido != null) Debug.LogWarning("Sem reconhecimento de voz: " + motor.ErroDoOuvido.Message);
        }

        /// <summary>Deixa a voz como o último pedido, sem religar a LLM. Quem falhou ou caiu é tentado de novo.</summary>
        private async Task AcertarVozAsync()
        {
            var motor = Motor;
            if (motor == null) return; // o motor que está abrindo já lê o pedido
            if (_comVoz && motor.Voz != null && motor.PidDaVoz == 0) await motor.PedirVozAsync(false); // caiu: sai o que sobrou dela
            await motor.PedirVozAsync(_comVoz);
            if (motor.ErroDaVoz != null) Debug.LogWarning("Sem voz da IA: " + motor.ErroDaVoz.Message);
        }

        // Quem arrasta o volume passa pelo zero: ligar é na hora, desligar espera. Na partida, quem solta a voz é o julgamento, entre duas falas.
        private async void SeguirVolume()
        {
            _comVoz = QuerVoz;
            try
            {
                if (!_comVoz) await Task.Delay(EsperaPelaEscolha, destroyCancellationToken);
                if (_comVoz || !_naPartida) await AcertarVozAsync();
            }
            catch (OperationCanceledException) { /* O jogo fechou. */ }
            catch (Exception e) { Debug.LogWarning("Sem voz da IA: " + e.Message); }
        }

        // Ainda carregando, ou ligado e com a LLM viva. O ouvido e a voz são acertados à parte.
        private bool Serve(Idioma idioma)
        {
            if (_ligando == null || _idioma != idioma) return false;
            if (!_ligando.IsCompleted) return true;
            return Motor != null && Motor.PidDaLlm != 0;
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
            // Antes de a LLM ocupar a placa, para saber quanta memória de vídeo sobrava.
            PcDoJogador.ViuPlacas(await PerguntaDasPlacas.PerguntarAsync(Arquivos(), cancelar));
            cancelar.ThrowIfCancellationRequested();
            var motor = new MotorDeIA(Arquivos(), idioma, Path.Combine(Application.persistentDataPath, "servidores"));
            var relogio = System.Diagnostics.Stopwatch.StartNew();
            await motor.LigarAsync(cancelar, _comOuvido, _comVoz);
            _segundosParaLigar = relogio.Elapsed.TotalSeconds;
            if (cancelar.IsCancellationRequested)
            {
                motor.Dispose();
                throw new OperationCanceledException();
            }
            if (motor.ErroDaVoz != null) Debug.LogWarning("Sem voz da IA: " + motor.ErroDaVoz.Message);
            Motor = motor;
        }

        private void Awake()
        {
            _saida = GetComponent<SaidaDeVoz>();
            _som = GetComponent<AudioSource>();
        }

        // Sem foco, a Unity para o jogo, e quem trocou de janela para esperar acharia a IA no mesmo ponto.
        private void Update() => SegundoPlano.Manter(MotivoDoSegundoPlano.Carregando, _ligando != null && !_ligando.IsCompleted);

        private void OnDestroy()
        {
            Desligar();
            SegundoPlano.Manter(MotivoDoSegundoPlano.Carregando, false);
        }
    }
}
