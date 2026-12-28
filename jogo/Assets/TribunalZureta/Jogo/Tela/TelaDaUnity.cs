using System.Linq;
using UnityEngine;

namespace TribunalZureta
{
    /// <summary>
    /// A janela de verdade. A tela cheia é sempre a FullScreenWindow, no Linux e no Windows: o monitor não muda de resolução, a Unity amplia a imagem.
    /// Assim a tela não fica preta na troca, Alt+Tab é imediato e qualquer resolução serve. A exclusiva só existe no Windows.
    /// </summary>
    internal sealed class TelaDaUnity : ITelaDoPc
    {
        private const float BarraDoTitulo = 40f; // pixels a 96 dpi, com folga

        public bool EmJanela => Screen.fullScreenMode == FullScreenMode.Windowed;
        public Tamanho Tamanho => new Tamanho(Screen.width, Screen.height);

        public int Assinatura
        {
            get
            {
                var monitor = Screen.mainWindowDisplayInfo;
                if (monitor.width <= 0 || monitor.height <= 0) return 0;
                var hz = Mathf.RoundToInt((float)monitor.refreshRate.value);
                var conta = ((monitor.name?.GetHashCode() ?? 0) * 397 ^ monitor.width) * 397 ^ monitor.height * 397 ^ hz;
                return conta == 0 ? 1 : conta;
            }
        }

        public double Hz
        {
            get
            {
                var hz = Screen.mainWindowDisplayInfo.refreshRate.value;
                if (!(hz > 0)) hz = Screen.currentResolution.refreshRateRatio.value;
                return hz > 0 ? hz : 0; // sem taxa, a conta da Unity pode dar NaN
            }
        }

        public MonitorDoPc LerMonitor()
        {
            var aceitas = (Screen.resolutions ?? new Resolution[0]).Select(r => new Tamanho(r.width, r.height)).ToList();
            var monitor = Screen.mainWindowDisplayInfo;
            var tela = new Tamanho(monitor.width, monitor.height);
            if (tela.Vazio) tela = new Tamanho(Screen.currentResolution.width, Screen.currentResolution.height);
            if (tela.Vazio && aceitas.Count > 0) tela = aceitas.OrderByDescending(t => (long)t.Largura * t.Altura).First();
            if (tela.Vazio) tela = Tamanho;

            var livre = new Tamanho(monitor.workArea.width, monitor.workArea.height);
            if (livre.Vazio || !livre.CabeEm(tela)) livre = tela;
            var barra = Mathf.CeilToInt(BarraDoTitulo * Mathf.Clamp(Screen.dpi / 96f, 1f, 3f));
            return new MonitorDoPc(tela, new Tamanho(livre.Largura, livre.Altura - barra), aceitas);
        }

        public void Aplicar(Tamanho tamanho, bool emJanela) =>
            Screen.SetResolution(tamanho.Largura, tamanho.Altura, emJanela ? FullScreenMode.Windowed : FullScreenMode.FullScreenWindow);
    }
}
