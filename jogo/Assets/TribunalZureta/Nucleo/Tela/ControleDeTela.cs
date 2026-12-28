using System;

namespace TribunalZureta
{
    /// <summary>
    /// Troca a resolução e o modo de tela. A troca fica em teste até o jogador confirmar, e só então é guardada:
    /// fechar o jogo, sair da placa, perder o monitor ou deixar o tempo passar volta ao que era.
    /// Também percebe o que muda por fora, como Alt+Enter.
    /// </summary>
    public sealed class ControleDeTela
    {
        public const int SegundosParaConfirmar = 15;

        // A troca leva alguns quadros: antes disso, o que a tela informa ainda não vale.
        private const double TempoDaTroca = 1; // s
        private const double LimiteDaTroca = 3; // s; depois disso, o sistema recusou o modo, e vale o que ele deixou
        private const double Intervalo = 0.25; // s entre as conferências

        private readonly ITelaDoPc _tela;
        private readonly Action<EscolhaDeTela> _guardar;
        private readonly Action _aoTrocar;

        private EscolhaDeTela? _teste;
        private double? _prazo, _trocouEm;
        private double _proxima;
        private bool _trocando, _modoPedido, _modoDiferente;
        private int _assinatura;

        /// <param name="guardar">Só recebe o que foi confirmado, ou o modo que o jogador mudou por fora.</param>
        /// <param name="aoTrocar">Depois de cada troca, já com a tela nova, e quando o jogo muda de monitor.</param>
        public ControleDeTela(ITelaDoPc tela, EscolhaDeTela guardada, Action<EscolhaDeTela> guardar, Action aoTrocar)
        {
            _tela = tela;
            _guardar = guardar;
            _aoTrocar = aoTrocar;
            Confirmada = guardada;
            Monitor = tela.LerMonitor();
            Esperar(guardada.EmJanela);
        }

        public EscolhaDeTela Confirmada { get; private set; }
        /// <summary>A que está na tela agora: a em teste ou a confirmada.</summary>
        public EscolhaDeTela Atual => _teste ?? Confirmada;
        public bool EmTeste => _teste.HasValue;
        /// <summary>Segundos até desfazer sozinho.</summary>
        public int Faltam { get; private set; }
        public MonitorDoPc Monitor { get; private set; }
        /// <summary>A taxa do monitor agora, ou zero se não deu para ler.</summary>
        public double Hz => _tela.Hz;
        /// <summary>Aumenta quando a escolha ou o monitor muda: quem mostra as opções refaz a lista.</summary>
        public int Versao { get; private set; }

        /// <summary>Ao abrir o jogo. Não toca na tela se ela já está como deve.</summary>
        public void Abrir()
        {
            if (_tela.EmJanela != Confirmada.EmJanela || _tela.Tamanho != Monitor.Efetivo(Confirmada)) Aplicar(Confirmada);
        }

        /// <summary>Aceita a tela como ela abriu, sem guardar: quem abriu o jogo por linha de comando pediu assim.</summary>
        public void AceitarComoEsta()
        {
            Confirmada = Confirmada.ComModo(_tela.EmJanela).ComTamanho(_tela.Tamanho);
            Esperar(_tela.EmJanela);
        }

        /// <returns>Falso se não há o que trocar: nada a confirmar.</returns>
        public bool Experimentar(EscolhaDeTela nova)
        {
            if (EmTeste) return false;
            if (nova.EmJanela == Confirmada.EmJanela && Monitor.Efetivo(nova) == Monitor.Efetivo(Confirmada)) return false;
            _teste = nova;
            _prazo = null;
            Faltam = SegundosParaConfirmar;
            Aplicar(nova);
            return true;
        }

        public void Confirmar()
        {
            if (!EmTeste) return;
            Confirmada = Atual;
            _teste = null;
            Versao++;
            _guardar(Confirmada);
        }

        public void Desfazer()
        {
            if (!EmTeste) return;
            _teste = null;
            Aplicar(Confirmada);
        }

        /// <summary>Uma vez por quadro.</summary>
        /// <param name="agora">Segundos de um relógio de verdade, que não para com o jogo.</param>
        public void Atualizar(double agora)
        {
            if (EmTeste)
            {
                _prazo ??= agora + SegundosParaConfirmar;
                Faltam = Math.Max(0, (int)Math.Ceiling(_prazo.Value - agora));
                if (agora >= _prazo.Value) Desfazer();
            }
            if (agora < _proxima) return;
            _proxima = agora + Intervalo;
            if (_trocando) EsperarTroca(agora);
            else Vigiar();
        }

        private void EsperarTroca(double agora)
        {
            _trocouEm ??= agora;
            var passou = agora - _trocouEm.Value;
            var pegou = _tela.EmJanela == _modoPedido;
            if (passou < (pegou ? TempoDaTroca : LimiteDaTroca)) return;
            _trocando = false;
            _assinatura = _tela.Assinatura;
            if (pegou) _aoTrocar();
            else MudouPorFora();
        }

        private void Vigiar()
        {
            var assinatura = _tela.Assinatura;
            if (assinatura != 0 && assinatura != _assinatura)
            {
                _assinatura = assinatura;
                MudouDeMonitor();
                return;
            }
            // Duas vezes seguidas: no meio da troca, o sistema pode informar o modo errado.
            var diferente = _tela.EmJanela != _modoPedido;
            if (diferente && _modoDiferente) MudouPorFora();
            _modoDiferente = diferente && !_modoDiferente;
        }

        // Alt+Enter durante o teste também sai dele: o modo novo vale, e o tamanho em teste não.
        private void MudouPorFora()
        {
            _teste = null;
            Confirmada = Confirmada.ComModo(_tela.EmJanela);
            _guardar(Confirmada);
            // A Unity mantém o tamanho do outro modo: uma janela maior que a tela, por exemplo.
            Aplicar(Confirmada);
        }

        private void MudouDeMonitor()
        {
            Monitor = _tela.LerMonitor();
            Versao++;
            if (EmTeste)
            {
                Desfazer();
                return;
            }
            var certo = Monitor.Efetivo(Confirmada);
            var serve = Confirmada.EmJanela ? _tela.Tamanho.CabeEm(Monitor.AreaUtil) : _tela.Tamanho == certo;
            if (serve || _tela.Tamanho == certo) _aoTrocar();
            else Aplicar(Confirmada);
        }

        private void Aplicar(EscolhaDeTela escolha)
        {
            Monitor = _tela.LerMonitor();
            Versao++;
            var tamanho = Monitor.Efetivo(escolha);
            if (_tela.EmJanela != escolha.EmJanela || _tela.Tamanho != tamanho || _trocando) _tela.Aplicar(tamanho, escolha.EmJanela);
            Esperar(escolha.EmJanela);
        }

        private void Esperar(bool emJanela)
        {
            _modoPedido = emJanela;
            _modoDiferente = false;
            _trocando = true;
            _trocouEm = null;
        }
    }
}
