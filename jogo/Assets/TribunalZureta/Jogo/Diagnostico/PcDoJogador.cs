using System;
using System.Diagnostics;
using System.IO;
using System.Threading;
using System.Threading.Tasks;
using Unity.Scripting.LifecycleManagement;
using UnityEngine;
using Debug = UnityEngine.Debug;

namespace TribunalZureta
{
    /// <summary>O que a tela mostra sobre a conferência do PC.</summary>
    public readonly struct SituacaoDoPc
    {
        public SituacaoDoPc(bool conferindo, ConferenciaDoPc conferencia)
        {
            Conferindo = conferindo;
            Conferencia = conferencia;
        }

        public bool Conferindo { get; }
        /// <summary>Null se nada foi medido ainda.</summary>
        public ConferenciaDoPc Conferencia { get; }
    }

    /// <summary>
    /// Mede a velocidade da IA no menu, depois que ela carregou: o jogador já pode mexer em tudo.
    /// Começar um julgamento, trocar de idioma ou fechar o jogo interrompe a medida, e ela fica para a próxima vez no menu.
    /// </summary>
    [AutoStaticsCleanup]
    public static partial class PcDoJogador
    {
        private static LimitesDoPc _limites;
        private static Medicao _medindo;
        private static ConferenciaDoPc _destaVez; // não vai para as opções: na próxima, a IA pode ligar ou ter a placa livre
        private static PlacasDaIA _placas;
        private static ConferenciaDoPc _guardada;
        private static bool _leu, _naPartida, _refazer, _novidade;

        // A limpeza automática dos estáticos não aceita um CancellationTokenSource solto.
        private sealed class Medicao
        {
            public readonly CancellationTokenSource Parar = CancellationTokenSource.CreateLinkedTokenSource(Application.exitCancellationToken);
        }

        public static LimitesDoPc Limites => _limites ??= LimitesDoPc.Ler(ServicoPerfil.LerTexto("Dados/conferir-pc"));

        /// <summary>Null se nada foi medido ainda.</summary>
        public static ConferenciaDoPc Conferencia => _destaVez ?? Guardada;

        /// <summary>As placas que a LLM pode usar, vistas antes de ela carregar.</summary>
        public static PlacasDaIA Placas => _placas ?? PlacasDaIA.SemResposta;

        public static SituacaoDoPc Situacao => new SituacaoDoPc(_refazer || _medindo != null, Conferencia);

        // A tela pergunta a cada quadro: só lê as opções na primeira vez.
        private static ConferenciaDoPc Guardada
        {
            get
            {
                if (_leu) return _guardada;
                _leu = true;
                return _guardada = ConferenciaDoPc.Ler(Opcoes.ConferenciaDoPc);
            }
            set
            {
                _guardada = value;
                Opcoes.ConferenciaDoPc = value.Escrever();
                Opcoes.Salvar();
            }
        }

        /// <summary>Verdadeiro uma vez só por resultado que o jogador ainda não viu.</summary>
        public static bool TirarNovidade()
        {
            var havia = _novidade;
            _novidade = false;
            return havia;
        }

        /// <summary>Mede de novo, a pedido do jogador. Se a IA não estiver ligada, tenta ligar antes.</summary>
        public static void Refazer()
        {
            if (_medindo != null || !MotorDoJogo.LigaComOJogo) return;
            _refazer = true;
            MotorDoJogo.Preparar();
        }

        // ---- Avisos do MotorDoJogo ----

        internal static void VoltouAoMenu() => _naPartida = false;

        /// <summary>A IA é toda do julgamento: solta a medida na hora.</summary>
        internal static void EntrouNaPartida()
        {
            _naPartida = true;
            Parar();
        }

        internal static void Parar()
        {
            _medindo?.Parar.Cancel();
            _medindo = null;
        }

        /// <summary>Sem placa com Vulkan, avisa logo: medir a IA no processador levaria minutos, e o jogador pode entrar na partida antes.</summary>
        internal static void ViuPlacas(PlacasDaIA placas)
        {
            _placas = placas;
            if (!placas.SemVulkan || _destaVez?.Resultado == ResultadoDoPc.SemVulkan) return;
            _destaVez = new ConferenciaDoPc { Resultado = ResultadoDoPc.SemVulkan };
            _novidade = !_refazer;
        }

        internal static void NaoLigou(Exception erro)
        {
            if (Placas.SemVulkan)
            {
                _refazer = false;
                return; // o aviso da placa já explica
            }
            _destaVez = new ConferenciaDoPc { Resultado = ErroSemConversa.FaltouMemoria(erro.Message) ? ResultadoDoPc.NaoCabe : ResultadoDoPc.NaoLigou };
            _novidade = !_refazer;
            _refazer = false;
        }

        internal static async void Ligou(MotorDoJogo motor)
        {
            if (Placas.SemVulkan)
            {
                _refazer = false;
                return;
            }
            if (_destaVez != null && _destaVez.Segundos <= 0)
            {
                _destaVez = null;
                _novidade = false; // o aviso de que ela não ligou não vale mais
            }
            if (_naPartida || _medindo != null || motor.Llm == null) return;
            var modelo = new FileInfo(MotorDoJogo.Arquivos().ModeloLlm(motor.Motor.Idioma));
            var chave = ConferenciaDoPc.CriarChave(SystemInfo.graphicsDeviceName, modelo.Name);
            // Com a placa ocupada por outro programa, a medida guardada não vale, e a de agora não serve para a próxima vez.
            var ocupada = modelo.Exists && Placas.OcupadaPara(modelo.Length);
            if (!ocupada) _destaVez = null;
            if (!_refazer && (ocupada ? _destaVez?.Chave == chave : !ConferenciaDoPc.Falta(Guardada, chave))) return;

            var pedida = _refazer;
            var medindo = _medindo = new Medicao();
            var parar = medindo.Parar.Token;
            try
            {
                var (llm, limites, processo) = (motor.Llm, Limites, motor.Motor.PidDaLlm);
                var relogio = Stopwatch.StartNew();
                // Fora da thread do jogo: um quadro lento do menu não pode parecer lentidão da IA.
                var medida = await Task.Run(() => MedidorDaIA.MedirAsync(llm, limites, () => relogio.Elapsed.TotalSeconds, parar), parar);
                if (_medindo != medindo) return;
                // Se o servidor caiu, ele religa sozinho no meio, e o tempo de carregar entraria na conta.
                if (processo == 0 || motor.Motor == null || motor.Motor.PidDaLlm != processo) throw new FalhaDeMotorException("LLM caiu durante o pedido.");
                var achada = new ConferenciaDoPc
                {
                    Chave = chave,
                    Resultado = limites.Classificar(medida.Segundos),
                    Segundos = Math.Round(medida.Segundos, 2),
                    PartesPorSegundo = Math.Round(medida.PartesPorSegundo, 1)
                };
                if (ocupada) _destaVez = achada;
                else Guardada = achada;
                _novidade = !pedida && !(ocupada && achada.Resultado == ResultadoDoPc.Bom);
            }
            catch (OperationCanceledException) { /* O jogador começou a jogar, trocou de idioma ou saiu. */ }
            // Sem resultado novo, vale o anterior; a próxima vez no menu tenta de novo.
            catch (Exception e) { Debug.LogWarning("A medida da IA parou: " + e.Message); }
            finally
            {
                if (_medindo == medindo)
                {
                    _medindo = null;
                    _refazer = false;
                }
                medindo.Parar.Dispose();
            }
        }
    }
}
