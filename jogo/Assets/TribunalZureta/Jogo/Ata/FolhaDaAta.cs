using System;
using System.Threading;
using System.Threading.Tasks;
using UnityEngine;
using UnityEngine.Experimental.Rendering;
using UnityEngine.Rendering;
using UnityEngine.UIElements;

namespace TribunalZureta
{
    /// <summary>O que vai escrito na folha, já no idioma do julgamento e já conferido por <see cref="SigiloDoCaso"/>.</summary>
    internal sealed class ConteudoDaAta
    {
        public string Idioma, CasoId, JuizId, Numero, Data, Caso, Crime, Juiz, Pena, FalaDoReu, QuemRespondeu, Resposta;
        public Pena Sentenca;
    }

    /// <summary>
    /// Desenha a ata num painel próprio, fora da tela. O tamanho é sempre o mesmo, e por isso a imagem não muda com a resolução do jogador.
    /// </summary>
    internal static class FolhaDaAta
    {
        public const int Largura = 1600, Altura = 1200;
        private const int Folga = 2; // desenha em dobro e reduz: as bordas dos desenhos vetoriais saem lisas
        private const int MaiorFala = 42, MaiorDado = 34, MenorLetra = 26, PassoDaLetra = 2;
        private const int QuadrosDoLayout = 2, QuadrosDoDesenho = 3;

        /// <param name="modelo">O painel do jogo, de onde vêm o tema e os shaders.</param>
        /// <returns>A imagem, que quem chama destrói, e os pontos dela.</returns>
        public static async Task<(Texture2D Imagem, byte[] Pontos)> DesenharAsync(PanelSettings modelo, VisualTreeAsset folha, ConteudoDaAta conteudo, CancellationToken sinal)
        {
            RenderTexture grande = null, pequena = null;
            PanelSettings ajustes = null;
            GameObject dono = null;
            try
            {
                grande = Tela(Largura * Folga, Altura * Folga, GraphicsFormatUtility.GetDepthStencilFormat(24, 8));
                pequena = Tela(Largura, Altura, GraphicsFormat.None);
                ajustes = UnityEngine.Object.Instantiate(modelo);
                ajustes.targetTexture = grande;
                ajustes.scaleMode = PanelScaleMode.ConstantPixelSize;
                ajustes.scale = Folga;
                ajustes.clearColor = true;
                ajustes.SetScreenToPanelSpaceFunction(_ => new Vector2(float.NaN, float.NaN)); // o mouse não acha a folha

                var montou = new TaskCompletionSource<VisualElement>();
                dono = new GameObject("folha-da-ata");
                dono.SetActive(false);
                var painel = dono.AddComponent<PanelRenderer>();
                painel.panelSettings = ajustes;
                painel.visualTreeAsset = folha;
                painel.RegisterUIReloadCallback((_, r, _) => montou.TrySetResult(r));
                dono.SetActive(true);

                VisualElement raiz;
                using (sinal.Register(() => montou.TrySetCanceled())) raiz = await montou.Task;
                Escrever(raiz, conteudo);
                await AjustarLetrasAsync(raiz.Q("folha-dados"), "folha-dado", MaiorDado, sinal);
                await AjustarLetrasAsync(raiz.Q("folha-falas"), "folha-fala", MaiorFala, sinal);
                await QuadrosAsync(QuadrosDoDesenho, sinal);

                Graphics.Blit(grande, pequena);
                var leitura = await AsyncGPUReadback.RequestAsync(pequena, 0, GraphicsFormat.R8G8B8A8_SRGB);
                sinal.ThrowIfCancellationRequested();
                if (leitura.hasError) throw new InvalidOperationException("A placa de vídeo não devolveu a imagem da ata.");
                var pontos = leitura.GetData<byte>().ToArray(); // a leitura só vale neste quadro
                await QuadrosAsync(1, sinal); // são 7 MB: a cópia e o envio à placa de vídeo não dividem o mesmo quadro
                var imagem = new Texture2D(Largura, Altura, GraphicsFormat.R8G8B8A8_SRGB, TextureCreationFlags.DontInitializePixels) { name = "ata", wrapMode = TextureWrapMode.Clamp };
                imagem.LoadRawTextureData(pontos);
                imagem.Apply(false, true);
                return (imagem, pontos);
            }
            finally
            {
                UnityEngine.Object.Destroy(dono);
                UnityEngine.Object.Destroy(ajustes);
                Soltar(grande);
                Soltar(pequena);
            }
        }

        /// <summary>Pode rodar fora da thread principal.</summary>
        public static byte[] ParaPng(byte[] pontos) =>
            ImageConversion.EncodeArrayToPNG(pontos, GraphicsFormat.R8G8B8A8_SRGB, Largura, Altura);

        private static void Escrever(VisualElement raiz, ConteudoDaAta c)
        {
            void Por(string nome, string texto)
            {
                var rotulo = raiz.Q<Label>(nome);
                rotulo.enableRichText = false; // o que o jogador disse não vira formatação
                rotulo.parseEscapeSequences = false;
                rotulo.text = texto;
            }
            string De(string chave) => Textos.De(chave, c.Idioma);

            Por("folha-jogo", "Tribunal Zureta");
            Por("folha-titulo", De("ata.titulo"));
            Por("folha-numero", c.Numero);
            Por("folha-data", c.Data);
            Por("folha-caso", c.Caso);
            Por("folha-crime", string.Format(De("ata.crime"), c.Crime));
            Por("folha-juiz", string.Format(De("ata.juiz"), c.Juiz));
            Por("folha-pena", string.Format(De("ata.pena"), c.Pena));
            Por("folha-quem-reu", De("ata.fala-do-reu"));
            Por("folha-reu", c.FalaDoReu == null ? De("ata.sem-fala") : Citar(c.FalaDoReu));
            Por("folha-quem-juiz", string.Format(De("ata.fala-do-juiz"), c.QuemRespondeu));
            Por("folha-fala-juiz", c.Resposta == null ? De("ata.sem-resposta") : Citar(c.Resposta));
            Por("folha-rodape", De("ata.rodape"));
            raiz.Q("folha-resposta").style.display = c.FalaDoReu == null ? DisplayStyle.None : DisplayStyle.Flex;
            raiz.Q("folha-retrato").style.backgroundImage = Boneco.Imagem($"Personagens/{c.JuizId}/calmo");
            raiz.Q("folha-veredito").AddToClassList("status-simbolo--" + c.Sentenca switch { Pena.Absolvido => "absolvido", Pena.Suprema => "suprema", _ => "condenado" });
        }

        private static string Citar(string fala) => $"“{fala}”";

        /// <summary>Diminui as letras até caberem no lugar delas. Os cortes de <see cref="Ata"/> garantem que a menor sirva.</summary>
        private static async Task AjustarLetrasAsync(VisualElement lugar, string classe, int maior, CancellationToken sinal)
        {
            for (var letra = maior; letra >= MenorLetra; letra -= PassoDaLetra)
            {
                lugar.Query(className: classe).ForEach(l => l.style.fontSize = letra);
                await QuadrosAsync(QuadrosDoLayout, sinal);
                if (AlturaDosFilhos(lugar) <= lugar.layout.height) return;
            }
            Debug.LogWarning("A ata não coube na folha: " + lugar.name);
        }

        private static float AlturaDosFilhos(VisualElement lugar)
        {
            var (cima, baixo) = (float.MaxValue, 0f);
            foreach (var filho in lugar.Children())
            {
                if (filho.resolvedStyle.display == DisplayStyle.None) continue;
                (cima, baixo) = (Mathf.Min(cima, filho.layout.yMin), Mathf.Max(baixo, filho.layout.yMax));
            }
            return Mathf.Max(0f, baixo - cima);
        }

        private static async Task QuadrosAsync(int quantos, CancellationToken sinal)
        {
            for (var i = 0; i < quantos; i++) await Awaitable.NextFrameAsync(sinal);
        }

        private static RenderTexture Tela(int largura, int altura, GraphicsFormat profundidade)
        {
            var tela = new RenderTexture(largura, altura, GraphicsFormat.R8G8B8A8_SRGB, profundidade) { name = "ata", filterMode = FilterMode.Bilinear };
            tela.Create();
            return tela;
        }

        private static void Soltar(RenderTexture tela)
        {
            if (tela == null) return;
            tela.Release();
            UnityEngine.Object.Destroy(tela);
        }
    }
}
