using System;
using System.Collections.Generic;
using System.IO;
using System.Runtime.InteropServices;

namespace TribunalZureta
{
    /// <summary>
    /// Onde estão os programas e modelos de IA. No pacote do jogo, na pasta "ia", ao lado do executável (scripts/juntar-ias.py);
    /// no PC de desenvolvimento, onde scripts/instalar.sh e scripts/instalar-voz.sh os colocam.
    /// </summary>
    public sealed class ArquivosDeIA
    {
        private const string PastaNoPacote = "ia";
        private static readonly bool Windows = RuntimeInformation.IsOSPlatform(OSPlatform.Windows);

        /// <param name="pasta">Null procura: primeiro no pacote, depois em TRIBUNAL_BASE e na pasta padrão do instalador.</param>
        /// <param name="pastaDoJogo">Onde está o executável do jogo. Null se não houver pacote.</param>
        public ArquivosDeIA(string pasta = null, string pastaDoJogo = null)
        {
            if (string.IsNullOrEmpty(pasta) && !string.IsNullOrEmpty(pastaDoJogo))
            {
                // Vale a pasta toda ou nada: misturar com o que estiver instalado esconderia um pacote incompleto.
                var noPacote = Path.Combine(pastaDoJogo, PastaNoPacote);
                if (Directory.Exists(noPacote))
                {
                    pasta = noPacote;
                    DoPacote = true;
                }
            }
            if (string.IsNullOrEmpty(pasta)) pasta = Environment.GetEnvironmentVariable("TRIBUNAL_BASE");
            if (string.IsNullOrEmpty(pasta))
            {
                // No Linux, LocalApplicationData é ~/.local/share.
                pasta = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "tribunal-zureta");
            }
            Pasta = pasta;
        }

        public string Pasta { get; }

        /// <summary>As IAs vieram com o jogo.</summary>
        public bool DoPacote { get; }

        public string ServidorLlm => Windows ? Em("llama.cpp/windows/llama-server.exe") : Em("llama.cpp/linux/llama-server");

        /// <summary>O que serve para qualquer PC (scripts/compilar-voz.sh); sem ele, o compilado só para este.</summary>
        public string ServidorVoz
        {
            get
            {
                var programa = Windows ? "zonos3-server.exe" : "zonos3-server";
                var portatil = Em($"voz/servidor/{(Windows ? "windows" : "linux")}/{programa}");
                return DoPacote || File.Exists(portatil) ? portatil : Em("fontes/zonos3-mini/servers/ggml/build/" + programa);
            }
        }

        public string ModeloVoz => Em("voz/zonos3/backbone-ptq.gguf");
        public string Vad => Em("voz/silero_vad.onnx");
        public string Ouvido(string arquivo) => Em("voz/nemotron/" + arquivo);

        /// <summary>Vozes prontas, que vêm com o ZONOS3-Mini.</summary>
        public string VozDeTeste(string nome) => Em($"voz/zonos3/vozes-teste/{nome}.embedding.npy");

        /// <summary>PT-BR usa a Maritaca; os outros idiomas, o Qwen.</summary>
        public string ModeloLlm(Idioma idioma) =>
            Em(idioma == Idioma.Portugues ? "modelos/S5-nano-Q8_0.gguf" : "modelos/Qwen3.5-9B-Q4_K_M.gguf");

        public IEnumerable<string> DaLlm(Idioma idioma) => new[] { ServidorLlm, ModeloLlm(idioma) };

        public IEnumerable<string> DaVoz() =>
            new[] { ServidorVoz, ModeloVoz, Em("voz/zonos3/zac-keep2.gguf"), Em("voz/zonos3/steer.gguf") };

        public IEnumerable<string> DoOuvido() =>
            new[] { Vad, Ouvido("encoder.int8.onnx"), Ouvido("decoder.int8.onnx"), Ouvido("joiner.int8.onnx"), Ouvido("tokens.txt") };

        internal static void Conferir(IEnumerable<string> arquivos)
        {
            foreach (var arquivo in arquivos)
                if (!File.Exists(arquivo))
                    throw new FalhaDeMotorException($"Falta o arquivo {arquivo}. Se o jogo veio num pacote, extraia tudo de novo; se não, rode scripts/instalar.sh e scripts/instalar-voz.sh.");
        }

        private string Em(string caminho) => Path.Combine(Pasta, caminho.Replace('/', Path.DirectorySeparatorChar));
    }
}
