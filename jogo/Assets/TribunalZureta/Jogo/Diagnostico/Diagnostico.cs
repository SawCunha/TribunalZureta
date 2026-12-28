using System;
using System.IO;
using UnityEngine;

namespace TribunalZureta
{
    /// <summary>Junta os dados do PC e copia o diagnóstico. Nada é enviado nem gravado: só vai para a área de transferência.</summary>
    public static class Diagnostico
    {
        /// <returns>Falso se o sistema não deixou copiar.</returns>
        public static bool Copiar()
        {
            var texto = Escrever();
            GUIUtility.systemCopyBuffer = texto;
            return Normal(GUIUtility.systemCopyBuffer) == Normal(texto);
        }

        public static string Escrever() => TextoDoDiagnostico.Escrever(Juntar(), Environment.UserName, Environment.MachineName, SystemInfo.deviceName);

        private static DadosDoDiagnostico Juntar()
        {
            var arquivos = MotorDoJogo.Arquivos();
            var ia = MotorDoJogo.EstadoDaIA;
            return new DadosDoDiagnostico
            {
                Quando = DateTime.UtcNow,
                VersaoDoJogo = Application.version,
                NoEditor = Application.isEditor,
                IasDoPacote = arquivos.DoPacote,
                Sistema = SystemInfo.operatingSystem,
                Processador = SystemInfo.processorType,
                Nucleos = SystemInfo.processorCount,
                MemoriaMb = SystemInfo.systemMemorySize,
                Placa = SystemInfo.graphicsDeviceName,
                MemoriaDeVideoMb = SystemInfo.graphicsMemorySize,
                PlacasDaIA = PcDoJogador.Placas,
                Desenho = $"{SystemInfo.graphicsDeviceType}, {SystemInfo.graphicsDeviceVersion}",
                Tela = $"{Screen.width}x{Screen.height}, {(Screen.fullScreen ? "tela cheia" : "janela")}, monitor de {Screen.currentResolution.width}x{Screen.currentResolution.height}",
                VSync = Opcoes.VSync,
                HzDoMonitor = TelaDoJogo.Controle.Hz,
                Ritmo = RitmoDeQuadros.Atual,
                LimiteDeQuadros = RitmoDeQuadros.QuadrosPorSegundo,
                Idioma = Opcoes.Idioma,
                Modelo = Path.GetFileName(arquivos.ModeloLlm(Idiomas.DoCodigo(Opcoes.Idioma))),
                Resposta = Opcoes.Resposta == FormaDeResposta.Voz ? "voz" : "texto",
                Llm = ia.Llm,
                Voz = ia.Voz,
                Ouvido = Ouvido(MotorDoJogo.OuvidoDoMenu.Estado),
                // Só quantos: o nome do aparelho pode trazer o nome do dono.
                Microfones = Microfones.Listar().Count,
                SegundosParaLigar = ia.SegundosParaLigar,
                Conferencia = PcDoJogador.Conferencia,
                Limites = PcDoJogador.Limites,
                Erros = ColetorDeErros.Erros.Listar()
            };
        }

        private static string Ouvido(EstadoDoOuvido estado) => estado switch
        {
            EstadoDoOuvido.Pronto => "ligado",
            EstadoDoOuvido.PorTexto => "desligado, porque o jogador responde por texto",
            EstadoDoOuvido.Acordando => "carregando",
            _ => "não ligou"
        };

        // O Windows pode devolver as quebras de linha dele.
        private static string Normal(string texto) => (texto ?? "").Replace("\r\n", "\n").TrimEnd();
    }
}
