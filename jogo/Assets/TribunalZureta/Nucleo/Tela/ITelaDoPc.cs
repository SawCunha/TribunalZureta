namespace TribunalZureta
{
    /// <summary>A janela do jogo no sistema.</summary>
    public interface ITelaDoPc
    {
        bool EmJanela { get; }
        Tamanho Tamanho { get; }

        /// <summary>Muda quando o jogo vai para outro monitor ou o monitor muda. Zero se não deu para ler.</summary>
        int Assinatura { get; }

        /// <summary>Quantas vezes por segundo o monitor do jogo atualiza a imagem. Zero se não deu para ler.</summary>
        double Hz { get; }

        MonitorDoPc LerMonitor();

        /// <summary>Pede a troca. Ela pode levar alguns quadros, e o sistema pode recusar.</summary>
        void Aplicar(Tamanho tamanho, bool emJanela);
    }

    /// <summary>Uma tela que só existe na memória: a do editor e dos testes, que não podem mexer na do PC.</summary>
    public sealed class TelaSimulada : ITelaDoPc
    {
        public bool EmJanela { get; set; }
        public Tamanho Tamanho { get; set; } = new Tamanho(1920, 1080);
        public int Assinatura { get; set; } = 1;
        /// <summary>Zero, para o editor e os testes ficarem no limite fixo de quadros.</summary>
        public double Hz { get; set; }
        public MonitorDoPc Monitor { get; set; } = new MonitorDoPc(new Tamanho(1920, 1080), new Tamanho(1920, 1000), null);
        /// <summary>Imita um sistema que não deixa trocar de modo.</summary>
        public bool RecusaModo { get; set; }
        public int Trocas { get; private set; }

        public MonitorDoPc LerMonitor() => Monitor;

        public void Aplicar(Tamanho tamanho, bool emJanela)
        {
            Trocas++;
            Tamanho = tamanho;
            if (!RecusaModo) EmJanela = emJanela;
        }
    }
}
