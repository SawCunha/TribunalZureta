using System;
using System.Collections.Generic;
using System.IO;
using System.Runtime.InteropServices;

namespace TribunalZureta
{
    /// <summary>Onde estão os programas e modelos instalados por scripts/instalar.sh e scripts/instalar-voz.sh.</summary>
    public sealed class ArquivosDeIA
    {
        private static readonly bool Windows = RuntimeInformation.IsOSPlatform(OSPlatform.Windows);

        /// <param name="pasta">Null usa TRIBUNAL_BASE ou a pasta padrão do instalador.</param>
        public ArquivosDeIA(string pasta = null)
        {
            if (string.IsNullOrEmpty(pasta)) pasta = Environment.GetEnvironmentVariable("TRIBUNAL_BASE");
            if (string.IsNullOrEmpty(pasta))
            {
                // No Linux, LocalApplicationData é ~/.local/share.
                pasta = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "tribunal-zureta");
            }
            Pasta = pasta;
        }

        public string Pasta { get; }

        public string ServidorLlm => Windows ? Em("llama.cpp/windows/llama-server.exe") : Em("llama.cpp/linux/llama-server");
        public string ServidorVoz => Em("fontes/zonos3-mini/servers/ggml/build/zonos3-server") + (Windows ? ".exe" : "");
        public string ModeloVoz => Em("voz/zonos3/backbone-ptq.gguf");
        public string Vad => Em("voz/silero_vad.onnx");
        public string Ouvido(string arquivo) => Em("voz/nemotron/" + arquivo);

        /// <summary>Vozes prontas, só para teste: as do jogo precisam de gravação autorizada.</summary>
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
                if (!File.Exists(arquivo)) throw new FalhaDeMotorException($"Falta o arquivo {arquivo}. Rode scripts/instalar.sh e scripts/instalar-voz.sh.");
        }

        private string Em(string caminho) => Path.Combine(Pasta, caminho.Replace('/', Path.DirectorySeparatorChar));
    }
}
