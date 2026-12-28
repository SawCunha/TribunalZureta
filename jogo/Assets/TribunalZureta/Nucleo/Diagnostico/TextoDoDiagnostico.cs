using System;
using System.Collections.Generic;
using System.Globalization;
using System.Text;
using System.Text.RegularExpressions;

namespace TribunalZureta
{
    /// <summary>O que entra no diagnóstico. Só fatos do PC e do jogo: não há campo para falas, nomes nem pastas.</summary>
    public sealed class DadosDoDiagnostico
    {
        public DateTime Quando { get; set; }
        public string VersaoDoJogo { get; set; }
        public bool NoEditor { get; set; }
        /// <summary>As IAs vieram no pacote do jogo; falso para as instaladas à parte.</summary>
        public bool IasDoPacote { get; set; }
        public string Sistema { get; set; }
        public string Processador { get; set; }
        public int Nucleos { get; set; }
        public int MemoriaMb { get; set; }
        public string Placa { get; set; }
        public int MemoriaDeVideoMb { get; set; }
        /// <summary>O que o llama-server respondeu antes de carregar o modelo.</summary>
        public PlacasDaIA PlacasDaIA { get; set; } = PlacasDaIA.SemResposta;
        public string Desenho { get; set; }
        public string Tela { get; set; }
        /// <summary>A opção do jogador; o que vale mesmo é o <see cref="Ritmo"/>.</summary>
        public bool VSync { get; set; }
        /// <summary>Zero se não deu para ler.</summary>
        public double HzDoMonitor { get; set; }
        public RitmoDoMonitor Ritmo { get; set; }
        /// <summary>Quadros por segundo sem o VSync.</summary>
        public int LimiteDeQuadros { get; set; }
        public string Idioma { get; set; }
        public string Modelo { get; set; }
        public string Resposta { get; set; }
        public string Llm { get; set; }
        public string Voz { get; set; }
        public string Ouvido { get; set; }
        public int Microfones { get; set; }
        /// <summary>Zero se a IA não terminou de carregar nesta sessão.</summary>
        public double SegundosParaLigar { get; set; }
        /// <summary>Null se nada foi medido.</summary>
        public ConferenciaDoPc Conferencia { get; set; }
        public LimitesDoPc Limites { get; set; }
        public IReadOnlyList<ErroAnotado> Erros { get; set; } = Array.Empty<ErroAnotado>();
    }

    /// <summary>
    /// Escreve o diagnóstico que o jogador copia. Sempre em português, a língua de quem dá suporte, qualquer que seja o idioma do jogo.
    /// </summary>
    public static class TextoDoDiagnostico
    {
        private const int MemoriaMinimaMb = 7000; // um PC de 8 GB informa menos, porque o sistema reserva uma parte

        // Só caminhos completos: "RTX 5060/PCIe/SSE2" não é pasta.
        private static readonly Regex Caminho = new Regex(@"(?:\b[A-Za-z]:[\\/]|\\\\|~[\\/]|%\w+%|\bfile:|(?<![\w)])/(?=[\w.])).*", RegexOptions.CultureInvariant | RegexOptions.Singleline);

        /// <param name="nomes">Nome do usuário e do computador, para cortar se o sistema os tiver posto em algum valor.</param>
        public static string Escrever(DadosDoDiagnostico d, params string[] nomes)
        {
            string V(string valor) => SemDadosPessoais(valor, nomes);
            var texto = new StringBuilder();
            void Linha(string rotulo, string valor) => texto.Append(rotulo).Append(": ").Append(valor).Append('\n');

            texto.Append("TRIBUNAL ZURETA: DIAGNÓSTICO\n");
            texto.Append("Sem falas da partida, sem nome de usuário e sem pastas. O jogo não envia nada: este texto só foi copiado.\n\n");
            Linha("Resumo", Resumo(d));
            Linha("Copiado em", d.Quando.ToString("yyyy-MM-dd HH:mm", CultureInfo.InvariantCulture) + " UTC");

            texto.Append("\nJOGO\n");
            Linha("Versão", V(d.VersaoDoJogo) + (d.NoEditor ? " (no editor da Unity)" : ""));
            Linha("Idioma", V(d.Idioma));
            Linha("Responde por", V(d.Resposta));
            Linha("Arquivos da IA", d.IasDoPacote ? "do pacote do jogo" : "instalados à parte, fora do pacote");

            texto.Append("\nPC\n");
            Linha("Sistema", V(d.Sistema));
            Linha("Processador", $"{V(d.Processador)} ({d.Nucleos} núcleos lógicos)");
            Linha("Memória", Gb(d.MemoriaMb) + (d.MemoriaMb > 0 && d.MemoriaMb < MemoriaMinimaMb ? " (abaixo do mínimo de 8 GB)" : ""));
            Linha("Placa de vídeo do jogo", $"{V(d.Placa)}, {Gb(d.MemoriaDeVideoMb)} de memória de vídeo (valor aproximado)");
            Linha("Desenho e driver", V(d.Desenho));
            Linha("Tela", V(d.Tela));
            Linha("VSync", VSync(d));

            texto.Append("\nIA\n");
            Linha("Modelo de linguagem", $"{V(d.Modelo)}, {d.Llm}");
            Linha("Placas com Vulkan", Placas(d.PlacasDaIA, V));
            Linha("Voz", d.Voz);
            Linha("Ouvido", d.Ouvido);
            Linha("Microfones achados", d.Microfones.ToString(CultureInfo.InvariantCulture));
            Linha("Tempo para carregar", d.SegundosParaLigar > 0 ? Segundos(d.SegundosParaLigar) + ", com a voz e o aquecimento" : "não terminou de carregar nesta vez");
            Linha("Resposta curta", Medida(d));

            texto.Append($"\nÚLTIMOS ERROS E AVISOS DESTA VEZ ({d.Erros.Count}, do mais novo para o mais antigo)\n");
            if (d.Erros.Count == 0) texto.Append("Nenhum.\n");
            for (var i = 0; i < d.Erros.Count; i++)
            {
                var erro = d.Erros[i];
                texto.Append($"{i + 1}. {Ha(d.Quando - erro.Quando)}, {erro.Tipo}{(erro.Vezes > 1 ? $", {erro.Vezes} vezes" : "")}: {erro.Resumo}\n");
            }
            return texto.ToString();
        }

        /// <summary>Corta do começo de uma pasta até o fim do texto e tira os nomes. Na dúvida, corta a mais.</summary>
        public static string SemDadosPessoais(string valor, params string[] nomes)
        {
            if (string.IsNullOrWhiteSpace(valor)) return "não informado";
            var limpo = Caminho.Replace(valor, "(pasta cortada)");
            foreach (var nome in nomes)
            {
                if (string.IsNullOrWhiteSpace(nome)) continue;
                limpo = Regex.Replace(limpo, @"(?<!\w)" + Regex.Escape(nome.Trim()) + @"(?!\w)", "(cortado)", RegexOptions.IgnoreCase | RegexOptions.CultureInvariant);
            }
            return limpo.Replace('\n', ' ').Replace('\r', ' ').Trim();
        }

        private static string Resumo(DadosDoDiagnostico d)
        {
            if (d.Conferencia == null) return "o PC ainda não foi conferido.";
            return d.Conferencia.Resultado switch
            {
                ResultadoDoPc.Bom => "o PC está pronto para o jogo.",
                ResultadoDoPc.Lento => "o jogo roda, mas a IA responde devagar.",
                ResultadoDoPc.NaoCabe => d.Conferencia.Segundos > 0
                    ? "a IA responde devagar demais. O mais provável é não caber inteira na placa de vídeo."
                    : "a IA não abriu porque faltou memória.",
                ResultadoDoPc.SemVulkan => "a IA não achou placa de vídeo com Vulkan e roda no processador, devagar demais. O mais provável é faltar o driver da placa.",
                _ => "a IA não ligou. Ver os erros no fim."
            };
        }

        private static string VSync(DadosDoDiagnostico d)
        {
            var monitor = d.HzDoMonitor > 0 ? $"monitor de {Numero(d.HzDoMonitor)} Hz" : "taxa do monitor não informada";
            if (d.VSync && d.Ritmo.Ligado) return $"ligado, {monitor}, {Numero(d.Ritmo.Quadros)} quadros por segundo";
            var limite = $"{monitor}, limite de {d.LimiteDeQuadros} quadros por segundo";
            if (!d.VSync) return $"desligado, {limite}";
            return d.HzDoMonitor > 0 ? $"ligado nas opções, mas não segurou os quadros neste PC; {limite}" : $"ligado nas opções, mas sem efeito; {limite}";
        }

        private static string Placas(PlacasDaIA vistas, Func<string, string> limpar)
        {
            if (!vistas.Respondeu) return "não informado";
            if (vistas.SemVulkan) return "nenhuma";
            var textos = new List<string>();
            foreach (var placa in vistas.Placas) textos.Add($"{limpar(placa.Nome)}, {Gb(placa.TotalMb)}, com {Numero(placa.LivreMb / 1024.0)} GB livres antes de a IA carregar");
            return string.Join("; ", textos);
        }

        private static string Medida(DadosDoDiagnostico d)
        {
            var c = d.Conferencia;
            if (c == null || c.Segundos <= 0) return "não medida";
            var texto = c.Segundos >= d.Limites.SegundosDeCorte ? "mais de " + Segundos(d.Limites.SegundosDeCorte) : Segundos(c.Segundos);
            return $"{texto}, a {Numero(c.PartesPorSegundo)} partes por segundo (bom até {Segundos(d.Limites.SegundosBom)}, lento até {Segundos(d.Limites.SegundosLento)}" +
                (d.Limites.Provisorio ? "; limites provisórios)" : ")");
        }

        private static string Ha(TimeSpan tempo) =>
            tempo.TotalMinutes < 1 ? "há menos de 1 min" : tempo.TotalHours < 1 ? $"há {(int)tempo.TotalMinutes} min" : $"há {(int)tempo.TotalHours} h {tempo.Minutes} min";

        private static string Segundos(double valor) => Numero(valor) + " s";
        private static string Gb(long mb) => mb > 0 ? Numero(mb / 1024.0) + " GB" : "tamanho não informado";
        private static string Numero(double valor) => valor.ToString("0.0", CultureInfo.InvariantCulture).Replace('.', ',');
    }
}
