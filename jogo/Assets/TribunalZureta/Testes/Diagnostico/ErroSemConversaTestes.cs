using System;
using System.Linq;
using NUnit.Framework;

namespace TribunalZureta.Testes
{
    public class ErroSemConversaTestes
    {
        private const string Pilha = "UnityEngine.Debug:LogWarning (object)\nTribunalZureta.JulgamentoEmCena:Falhar (System.Exception) (at Assets/TribunalZureta/Jogo/Tribunal/JulgamentoEmCena.cs:852)\n";

        // Tudo o que aparece aqui é pessoal: nada disso pode sobrar no resumo.
        private static readonly string[] Pessoal =
        {
            "joão", "joao", "Conceição", "da Silva", "pombo", "suborno", "chocolate", "meritíssimo", "/home", "C:\\", "Users", "/run", "192.168"
        };

        [TestCase("A IA falhou: A voz não gerou som para: O pombo do João aceitou o suborno, meritíssimo", "a voz não gerou som")]
        [TestCase("A IA falhou: LLM recusou o pedido (500): {\"messages\":[{\"content\":\"dei chocolate ao pombo\"}]}", "recusou o pedido (HTTP 500)")]
        [TestCase("A IA falhou: Classificação inválida: \"o pombo\".", "fora do formato")]
        [TestCase("A IA falhou: eu dei chocolate\nao pombo do João\nem /home/joão da Silva/fotos", "A IA falhou")]
        [TestCase("A IA não ligou no menu: Falta o arquivo /home/joão da Silva/.local/share/tribunal-zureta/modelos/S5-nano-Q8_0.gguf. Se o jogo veio num pacote...", "arquivo S5-nano-Q8_0.gguf")]
        [TestCase("A IA não ligou no menu: Não foi possível abrir C:\\Users\\João Conceição da Silva\\Jogos\\ia\\llama.cpp\\windows\\llama-server.exe.", "o programa não abriu")]
        [TestCase("A IA não ligou: LLM fechou ao iniciar.\nllama_model_load: error loading model: C:/Users/joao/x.gguf\nggml_vulkan: Device memory allocation of size 1073741824 failed.\nvk::Device::allocateMemory: ErrorOutOfDeviceMemory", "faltou memória")]
        [TestCase("O registro da partida não foi gravado: Access to the path \"C:\\Users\\João Conceição\\AppData\\registros\\pombo.txt\" is denied.", "sem permissão")]
        [TestCase("Could not find file \"\\\\192.168.0.7\\joao\\pombo.json\"", "arquivo não achado")]
        [TestCase("João disse: dei um suborno de chocolate ao pombo", ErroSemConversa.Cortado)]
        public void NadaDaMensagemEscapa_EOProblemaAparece(string mensagem, string esperado)
        {
            var resumo = ErroSemConversa.Resumir(mensagem, Pilha, false);
            StringAssert.Contains(esperado, resumo);
            StringAssert.Contains("JulgamentoEmCena.Falhar:852", resumo);
            foreach (var parte in Pessoal) Assert.Less(resumo.IndexOf(parte, StringComparison.OrdinalIgnoreCase), 0, $"\"{parte}\" vazou: {resumo}");
        }

        [Test]
        public void Excecao_MostraOTipo_MasNaoAMensagem()
        {
            var resumo = ErroSemConversa.Resumir("ArgumentException: An item with the same key has already been added. Key: dei chocolate ao pombo", Pilha, true);
            StringAssert.StartsWith("ArgumentException", resumo);
            StringAssert.DoesNotContain("pombo", resumo);
        }

        [Test]
        public void TextoQueImitaExcecao_NumAviso_NaoVale() =>
            StringAssert.DoesNotContain("Joao", ErroSemConversa.Resumir("JoaoDaSilvaException: oi", "", false));

        [TestCase("TribunalZureta.MotorDoJogo+<AbrirAsync>d__41:MoveNext () (at /home/joao da Silva/jogo/MotorDoJogo.cs:210)", "MotorDoJogo.AbrirAsync:210")]
        [TestCase("  at TribunalZureta.ServidorLocal.Iniciar () [0x00012] in C:\\Users\\João\\ServidorLocal.cs:176 ", "ServidorLocal.Iniciar:176")]
        [TestCase("  at TribunalZureta.ServidorLocal.Iniciar () [0x00012] in <0a1b2c>:0 ", "ServidorLocal.Iniciar")]
        [TestCase("TribunalZureta.Conversa/<ResponderAsync>d__20:MoveNext ()", "Conversa.ResponderAsync")]
        public void Pilha_SoTemMetodosDoJogo(string linha, string esperado)
        {
            var resumo = ErroSemConversa.Resumir("x", "System.IO.File:Open (/home/joao/pombo)\nRethrow as Erro: o pombo do João (\n" + linha, false);
            Assert.AreEqual($"{ErroSemConversa.Cortado} [em {esperado}]", resumo);
        }

        [TestCase("ErrorOutOfDeviceMemory", true)]
        [TestCase("ggml_backend: failed to allocate buffer of size 4831838208", true)]
        [TestCase("Falta o arquivo x", false)]
        [TestCase(null, false)]
        public void FaltaDeMemoria_EReconhecida(string mensagem, bool esperado) => Assert.AreEqual(esperado, ErroSemConversa.FaltouMemoria(mensagem));

        [Test]
        public void GuardaSoOsUltimos20_DoMaisNovoParaOMaisAntigo()
        {
            var erros = new UltimosErros();
            var hora = new DateTime(2026, 12, 28, 12, 0, 0, DateTimeKind.Utc);
            for (var i = 0; i < 25; i++) erros.Anotar("erro", $"LLM recusou o pedido ({400 + i}): pombo", "", false, hora.AddMinutes(i));
            var lista = erros.Listar();
            Assert.AreEqual(UltimosErros.Limite, lista.Count);
            StringAssert.Contains("424", lista[0].Resumo);
            StringAssert.Contains("405", lista.Last().Resumo);
        }

        [Test]
        public void ErroRepetido_ContaAsVezes_ESoOcupaUmLugar()
        {
            var erros = new UltimosErros();
            var hora = new DateTime(2026, 12, 28, 12, 0, 0, DateTimeKind.Utc);
            for (var i = 0; i < 300; i++) erros.Anotar("aviso", "A IA falhou: LLM parou de responder.", Pilha, false, hora.AddSeconds(i));
            erros.Anotar("aviso", "Abertura não tocou: x", "", false, hora);
            erros.Anotar("aviso", "A IA falhou: LLM parou de responder.", Pilha, false, hora.AddHours(1));
            var lista = erros.Listar();
            Assert.AreEqual(2, lista.Count);
            Assert.AreEqual(301, lista[0].Vezes);
            Assert.AreEqual(hora.AddHours(1), lista[0].Quando);
        }
    }
}
