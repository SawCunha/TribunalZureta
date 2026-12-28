using System;
using NUnit.Framework;
using UnityEngine;

namespace TribunalZureta.Testes
{
    public class TextoDoDiagnosticoTestes
    {
        private static DadosDoDiagnostico Dados() => new DadosDoDiagnostico
        {
            Quando = new DateTime(2026, 12, 28, 14, 5, 0, DateTimeKind.Utc),
            VersaoDoJogo = "1.1.0",
            IasDoPacote = true,
            Sistema = "Windows 11 (10.0.26200) 64bit",
            Processador = "AMD Ryzen 5 5500",
            Nucleos = 12,
            MemoriaMb = 15900,
            Placa = "NVIDIA GeForce RTX 5060/PCIe/SSE2",
            MemoriaDeVideoMb = 8188,
            Desenho = "Direct3D12, Direct3D 12 [level 12.2]",
            PlacasDaIA = PlacasDaIA.Ler("Available devices:\n  Vulkan0: NVIDIA GeForce RTX 5060 (8188 MiB, 7270 MiB free)\n"),
            Tela = "1920x1080",
            Idioma = "pt-BR",
            Modelo = "S5-nano-Q8_0.gguf",
            Resposta = "voz",
            Llm = "ligado",
            Voz = "ligada",
            Ouvido = "ligado",
            SegundosParaLigar = 11.24,
            Limites = LimitesDoPcTestes.Limites(),
            Conferencia = new ConferenciaDoPc { Resultado = ResultadoDoPc.Lento, Segundos = 3.42, PartesPorSegundo = 12.1 }
        };

        [Test]
        public void TemTudoOQueOSuportePerguntaria()
        {
            var dados = Dados();
            var erros = new UltimosErros();
            erros.Anotar("aviso", "A IA falhou: LLM parou de responder.", "", false, dados.Quando.AddMinutes(-3));
            dados.Erros = erros.Listar();
            var texto = TextoDoDiagnostico.Escrever(dados);
            foreach (var parte in new[]
            {
                "a IA responde devagar", "1.1.0", "Windows 11", "AMD Ryzen 5 5500 (12 núcleos lógicos)", "15,5 GB", "RTX 5060/PCIe/SSE2", "8,0 GB", "com 7,1 GB livres antes de a IA carregar", "pt-BR",
                "S5-nano-Q8_0.gguf", "11,2 s", "3,4 s, a 12,1 partes por segundo", "bom até 2,0 s", "há 3 min, aviso: A IA falhou"
            }) StringAssert.Contains(parte, texto);
        }

        [Test]
        public void SemMedidaNemErro_AindaSeEntende()
        {
            var dados = Dados();
            dados.Conferencia = null;
            dados.SegundosParaLigar = 0;
            dados.Placa = null;
            var texto = TextoDoDiagnostico.Escrever(dados);
            StringAssert.Contains("ainda não foi conferido", texto);
            StringAssert.Contains("Resposta curta: não medida", texto);
            StringAssert.Contains("não informado", texto);
            StringAssert.Contains("Nenhum.", texto);
        }

        [Test]
        public void SemPlacaComVulkan_FicaNoResumo_ESemRespostaNao()
        {
            var dados = Dados();
            dados.PlacasDaIA = PlacasDaIA.Ler("Available devices:\n  (none)\n");
            dados.Conferencia = new ConferenciaDoPc { Resultado = ResultadoDoPc.SemVulkan };
            var texto = TextoDoDiagnostico.Escrever(dados);
            StringAssert.Contains("Resumo: a IA não achou placa de vídeo com Vulkan", texto);
            StringAssert.Contains("Placas com Vulkan: nenhuma", texto);
            dados.PlacasDaIA = PlacasDaIA.SemResposta;
            StringAssert.Contains("Placas com Vulkan: não informado", TextoDoDiagnostico.Escrever(dados));
        }

        [TestCase(true, 144, true, "VSync: ligado, monitor de 144,0 Hz, 36,0 quadros por segundo")]
        [TestCase(true, 0, true, "VSync: ligado nas opções, mas sem efeito; taxa do monitor não informada, limite de 30 quadros por segundo")]
        [TestCase(true, 60, false, "VSync: ligado nas opções, mas não segurou os quadros neste PC; monitor de 60,0 Hz, limite de 30 quadros por segundo")]
        [TestCase(false, 60, false, "VSync: desligado, monitor de 60,0 Hz, limite de 30 quadros por segundo")]
        public void VSync_DizSeEstaLigadoEQuantosQuadrosDa(bool opcao, double hz, bool emUso, string linha)
        {
            var dados = Dados();
            (dados.VSync, dados.HzDoMonitor, dados.LimiteDeQuadros) = (opcao, hz, 30);
            if (emUso) dados.Ritmo = RitmoDoMonitor.Calcular(hz, 30);
            StringAssert.Contains(linha + "\n", TextoDoDiagnostico.Escrever(dados));
        }

        [Test]
        public void MemoriaAbaixoDoMinimo_FicaClaro()
        {
            var dados = Dados();
            dados.MemoriaMb = 3900;
            StringAssert.Contains("abaixo do mínimo", TextoDoDiagnostico.Escrever(dados));
            dados.MemoriaMb = 7700; // PC de 8 GB, já sem a parte do sistema
            StringAssert.DoesNotContain("abaixo do mínimo", TextoDoDiagnostico.Escrever(dados));
        }

        [TestCase("driver em /home/joão da Silva/.cache/nvidia", "driver em (pasta cortada)")]
        [TestCase("C:\\Users\\João Conceição\\driver.dll 1.0", "(pasta cortada)")]
        [TestCase("d:/Usuários/ana/x", "(pasta cortada)")]
        [TestCase("\\\\servidor\\ana\\x", "(pasta cortada)")]
        [TestCase("~/jogos", "(pasta cortada)")]
        [TestCase("file:///home/ana", "(pasta cortada)")]
        [TestCase("Linux de ANA-MARIA, usuário João", "Linux de (cortado), usuário (cortado)")]
        [TestCase("NVIDIA GeForce RTX 5060/PCIe/SSE2", "NVIDIA GeForce RTX 5060/PCIe/SSE2")]
        [TestCase("4.6 (Core Profile) Mesa 25.2.1", "4.6 (Core Profile) Mesa 25.2.1")]
        [TestCase("Banana Pi", "Banana Pi")]
        public void ValorDoSistema_PerdeNomeEPasta(string valor, string esperado) =>
            Assert.AreEqual(esperado, TextoDoDiagnostico.SemDadosPessoais(valor, "joão", "ana-maria", "ana", "", null));

        [Test]
        public void DestePc_NaoTemUsuarioComputadorNemPasta()
        {
            var texto = Diagnostico.Escrever();
            foreach (var pessoal in new[]
            {
                Environment.UserName, Environment.MachineName, Environment.GetFolderPath(Environment.SpecialFolder.UserProfile),
                Application.dataPath, Application.persistentDataPath, "/home/", "/run/", ":\\"
            })
                if (!string.IsNullOrEmpty(pessoal)) StringAssert.DoesNotContain(pessoal.ToLowerInvariant(), texto.ToLowerInvariant());
            StringAssert.Contains(SystemInfo.processorType, texto);
        }
    }
}
