using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Text;
using UnityEngine;
using UnityEngine.Rendering;

namespace TribunalZureta
{
    /// <summary>
    /// Grava o tempo de cada quadro do jogo compilado, para scripts/medir-desenho.py. Só existe quando o jogo abre com -medir-desenho ARQUIVO.csv.
    /// Outros argumentos: -medir-segundos S (0 grava até fechar o jogo), -medir-quadros N, -medir-vsync 0|1, -medir-msaa N, -medir-hdr 0|1 e -medir-captura ARQUIVO.png.
    /// </summary>
    public sealed class MedicaoDoDesenho : MonoBehaviour
    {
        private const float LimiteDaCarga = 240f, Assentar = 3f; // s

        private readonly List<float> _quadros = new List<float>(1 << 17); // mais de uma hora: aumentar a lista no meio mudaria a medida
        private readonly List<double> _partesPorSegundo = new List<double>();
        private string _saida, _captura;
        private float _quadro; // s desde o último quadro desenhado
        private float _segundos, _comecou = -1f, _pronto = -1f, _fotografou = -1f, _pediu = -1f;
        private int _ritmo;
        private bool _gravou;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
        private static void Abrir()
        {
            var saida = Valor("-medir-desenho");
            if (saida == null || Application.isEditor) return;
            Partida.JaViuAbertura = true;
            var objeto = new GameObject("medição do desenho");
            DontDestroyOnLoad(objeto);
            objeto.AddComponent<MedicaoDoDesenho>().Preparar(saida);
        }

        private void Preparar(string saida)
        {
            _saida = saida;
            _captura = Valor("-medir-captura");
            _segundos = Numero("-medir-segundos", 20);
            _ritmo = Numero("-medir-quadros", RitmoDeQuadros.QuadrosPorSegundo);
            RitmoDeQuadros.Medir(_ritmo, Numero("-medir-vsync", 0) != 0); // a opção do jogador não muda a medida
            // Sem referência ao pacote URP, que o código do jogo não usa em mais nenhum lugar.
            Mudar("msaaSampleCount", Valor("-medir-msaa") == null ? (object)null : Numero("-medir-msaa", 1));
            Mudar("supportsHDR", Valor("-medir-hdr") == null ? (object)null : Numero("-medir-hdr", 1) != 0);
            Application.runInBackground = true;
            Application.quitting += Gravar;
        }

        private void Update()
        {
            var agora = Time.realtimeSinceStartup;
            if (_segundos <= 0f)
            {
                AnotarQuadro();
                return;
            }
            if (_fotografou >= 0f)
            {
                if (agora - _fotografou > 2f) Application.Quit();
                return;
            }
            if (_comecou < 0f)
            {
                EsperarAIA(agora);
                return;
            }
            AnotarQuadro();
            ManterAIAOcupada(agora);
            if (agora - _comecou >= _segundos) Terminar(agora);
        }

        // Em monitor muito rápido, a Unity passa por quadros que não desenha: eles contam como tempo do próximo.
        private void AnotarQuadro()
        {
            _quadro += Time.unscaledDeltaTime;
            if (!OnDemandRendering.willCurrentFrameRender) return;
            _quadros.Add(_quadro);
            _quadro = 0f;
        }

        // A primeira medida da IA começa sozinha quando ela liga. Depois, uma atrás da outra: é o jogo com o juiz sempre respondendo.
        private void EsperarAIA(float agora)
        {
            var carregou = MotorDoJogo.Carga == CargaDaIA.Parada && agora > Assentar;
            if (!carregou && agora < LimiteDaCarga) return;
            if (_pronto < 0f) _pronto = agora;
            if (agora - _pronto < Assentar) return;
            _comecou = agora;
        }

        private void ManterAIAOcupada(float agora)
        {
            var situacao = PcDoJogador.Situacao;
            if (situacao.Conferindo || agora - _pediu < 0.5f) return; // sem IA, o pedido volta na hora
            if (_pediu >= 0f && situacao.Conferencia?.PartesPorSegundo > 0) _partesPorSegundo.Add(situacao.Conferencia.PartesPorSegundo);
            _pediu = agora;
            PcDoJogador.Refazer();
        }

        private void Terminar(float agora)
        {
            Gravar();
            _fotografou = agora;
            if (_captura == null) return;
            MenosMovimento.Ligado = true; // o menu fica no repouso, e as capturas de duas configurações podem ser comparadas
            Invoke(nameof(Fotografar), 1f);
        }

        private void Fotografar() => ScreenCapture.CaptureScreenshot(Path.GetFullPath(_captura));

        private void Gravar()
        {
            if (_gravou) return;
            _gravou = true;
            var texto = new StringBuilder("ms\n", _quadros.Count * 8);
            foreach (var quadro in _quadros) texto.Append((quadro * 1000f).ToString("0.###", CultureInfo.InvariantCulture)).Append('\n');
            File.WriteAllText(_saida, texto.ToString());

            var partes = string.Join(", ", _partesPorSegundo.ConvertAll(p => p.ToString("0.0", CultureInfo.InvariantCulture)));
            File.WriteAllText(_saida + ".json", "{\n" +
                $"  \"api\": \"{SystemInfo.graphicsDeviceType}\",\n" +
                $"  \"driver\": \"{SystemInfo.graphicsDeviceVersion.Replace('"', ' ').Replace('\\', ' ')}\",\n" +
                $"  \"tela\": \"{Screen.width}x{Screen.height}\",\n" +
                $"  \"ritmo\": {_ritmo},\n" +
                $"  \"hz\": {TelaDoJogo.Controle.Hz.ToString("0.##", CultureInfo.InvariantCulture)},\n" +
                $"  \"vsync\": {QualitySettings.vSyncCount},\n" +
                $"  \"intervalo\": {OnDemandRendering.renderFrameInterval},\n" +
                $"  \"msaa\": {Ler("msaaSampleCount")},\n" +
                $"  \"msaaDaTela\": {Screen.currentBackbufferMSAASamples},\n" +
                $"  \"hdr\": {Ler("supportsHDR")},\n" +
                $"  \"partesPorSegundo\": [{partes}]\n}}\n");
        }

        private static void Mudar(string propriedade, object valor)
        {
            var urp = GraphicsSettings.currentRenderPipeline;
            if (valor != null && urp != null) urp.GetType().GetProperty(propriedade)?.SetValue(urp, valor);
        }

        private static string Ler(string propriedade)
        {
            var urp = GraphicsSettings.currentRenderPipeline;
            var valor = urp == null ? null : urp.GetType().GetProperty(propriedade)?.GetValue(urp);
            return valor == null ? "null" : valor.ToString().ToLowerInvariant();
        }

        private static int Numero(string nome, int padrao) =>
            int.TryParse(Valor(nome), NumberStyles.Integer, CultureInfo.InvariantCulture, out var numero) ? numero : padrao;

        private static string Valor(string nome)
        {
            var argumentos = Environment.GetCommandLineArgs();
            var i = Array.IndexOf(argumentos, nome);
            return i >= 0 && i + 1 < argumentos.Length ? argumentos[i + 1] : null;
        }
    }
}
