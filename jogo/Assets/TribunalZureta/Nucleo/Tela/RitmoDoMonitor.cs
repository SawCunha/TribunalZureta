using System;

namespace TribunalZureta
{
    /// <summary>
    /// De quantas em quantas atualizações do monitor o jogo mostra um quadro, com o VSync. É o ritmo mais perto da meta sem ficar abaixo dela:
    /// menos quadros estragam as animações rápidas, e mais quadros tiram placa da LLM.
    /// </summary>
    public readonly struct RitmoDoMonitor
    {
        /// <summary>O vSyncCount da Unity não passa disso.</summary>
        public const int MaximoDeSincronias = 4;

        // 59,94 Hz ainda conta como 60, e 29 quadros, como 30.
        private const double Tolerancia = 0.95;
        private const double MenorHz = 20, MaiorHz = 1000; // fora disso, o sistema informou errado

        private RitmoDoMonitor(double hz, int sincronias, int intervalo)
        {
            Hz = hz;
            Sincronias = sincronias;
            Intervalo = intervalo;
        }

        public double Hz { get; }
        /// <summary>Para o vSyncCount. Zero: sem VSync, vale o limite de quadros do jogo.</summary>
        public int Sincronias { get; }
        /// <summary>
        /// Para o OnDemandRendering.renderFrameInterval: a cada quantos quadros da Unity um é desenhado.
        /// Só passa de 1 em monitor muito rápido, com as sincronias já no máximo: assim, nunca desenha mais do que sem ele.
        /// </summary>
        public int Intervalo { get; }
        public bool Ligado => Sincronias > 0;
        /// <summary>Quadros da Unity por segundo, contando os que não são desenhados.</summary>
        public double Passos => Ligado ? Hz / Sincronias : 0;
        public double Quadros => Ligado ? Passos / Intervalo : 0;

        /// <param name="hz">A taxa do monitor; zero se não deu para ler.</param>
        /// <param name="meta">Os quadros por segundo desejados.</param>
        public static RitmoDoMonitor Calcular(double hz, int meta)
        {
            if (!(hz >= MenorHz && hz <= MaiorHz)) return new RitmoDoMonitor(0, 0, 1);
            var atualizacoes = Math.Max(1, (int)(hz / (meta * Tolerancia)));
            return new RitmoDoMonitor(hz, Math.Min(atualizacoes, MaximoDeSincronias), Math.Max(1, atualizacoes / MaximoDeSincronias));
        }
    }

    /// <summary>
    /// Percebe quando o VSync não segura o jogo: desligado no driver da placa ou taxa do monitor informada errada.
    /// Como a Unity ignora o limite de quadros com o VSync ligado, o jogo tomaria a placa da LLM.
    /// </summary>
    public sealed class VigiaDoVSync
    {
        private const double Janela = 1; // s
        private const int JanelasSeguidas = 3; // uma ou duas podem ser a troca de tela
        private const double Excesso = 1.4;

        private double _tempo;
        private int _passos, _rapidas;

        public void Zerar()
        {
            _tempo = 0;
            _passos = _rapidas = 0;
        }

        /// <summary>Uma vez por quadro da Unity.</summary>
        /// <returns>Verdadeiro se o jogo corre bem mais do que devia.</returns>
        public bool Correu(double segundos, RitmoDoMonitor ritmo)
        {
            if (!ritmo.Ligado) return false;
            _tempo += segundos;
            _passos++;
            if (_tempo < Janela) return false;
            _rapidas = _passos / _tempo > ritmo.Passos * Excesso ? _rapidas + 1 : 0;
            _tempo = 0;
            _passos = 0;
            return _rapidas >= JanelasSeguidas;
        }
    }
}
