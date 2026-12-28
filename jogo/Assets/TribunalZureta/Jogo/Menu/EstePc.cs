using System;
using System.Globalization;
using UnityEngine;
using UnityEngine.UIElements;

namespace TribunalZureta
{
    /// <summary>
    /// O que o jogo achou deste PC: um recado no menu, quando há novidade, e o pé da aba Tela das Opções, com os botões de conferir e de copiar o diagnóstico.
    /// </summary>
    public sealed class EstePc
    {
        private const float TempoDoRecado = 8f; // s
        private const float TempoDoAlerta = 16f; // s; é mais texto, e pede uma atitude
        private const float TempoDaResposta = 8f; // s que o aviso de copiado fica

        /// <summary>De onde vem a conferência. Os testes trocam, para não medir IA nenhuma nem mexer na área de transferência do PC.</summary>
        public static Func<SituacaoDoPc> Ler { get; set; } = () => PcDoJogador.Situacao;
        public static Func<bool> TirarNovidade { get; set; } = PcDoJogador.TirarNovidade;
        public static Action Refazer { get; set; } = PcDoJogador.Refazer;
        public static Func<bool> Copiar { get; set; } = Diagnostico.Copiar;

        private readonly Label _resultado, _detalhe, _recado;
        private SituacaoDoPc _mostrada;
        private string _resposta; // chave do texto que está no lugar do detalhe
        private float _faltaDaResposta, _faltaDoRecado;

        public EstePc(VisualElement tela, Action aoConfirmar)
        {
            _resultado = tela.Q<Label>("pc-resultado");
            _detalhe = tela.Q<Label>("pc-detalhe");
            _recado = tela.Q<Label>("recado-do-pc");
            var conferir = tela.Q<Button>("conferir-pc");
            var copiar = tela.Q<Button>("copiar-diagnostico");
            conferir.clicked += () =>
            {
                aoConfirmar();
                Responder(null);
                Refazer();
            };
            copiar.clicked += () =>
            {
                aoConfirmar();
                Responder(Copiar() ? "pc.copiado" : "pc.nao-copiou");
            };

            Navegacao.Guiar(conferir, direcao => Vizinho(tela, direcao, null, copiar));
            Navegacao.Guiar(copiar, direcao => Vizinho(tela, direcao, conferir, null));
            Traduzir();
        }

        /// <param name="menuLivre">Falso com a tela de carregamento por cima: o recado espera.</param>
        public void Atualizar(float segundos, bool menuLivre)
        {
            var situacao = Ler();
            if (situacao.Conferindo != _mostrada.Conferindo || situacao.Conferencia != _mostrada.Conferencia) Mostrar(situacao);

            if (_resposta != null && (_faltaDaResposta -= segundos) <= 0f) Responder(null);
            if (_faltaDoRecado > 0f && (_faltaDoRecado -= segundos) <= 0f) _recado.RemoveFromClassList("recado-do-pc--visivel");
            if (!menuLivre || situacao.Conferencia == null || !TirarNovidade()) return;
            var bom = situacao.Conferencia.Resultado == ResultadoDoPc.Bom;
            _recado.AddToClassList("recado-do-pc--visivel");
            _faltaDoRecado = bom ? TempoDoRecado : TempoDoAlerta;
        }

        public void Traduzir() => Mostrar(Ler());

        private void Mostrar(SituacaoDoPc situacao)
        {
            _mostrada = situacao;
            var conferencia = situacao.Conferencia;
            var resultado = Textos.De(conferencia == null ? "pc.sem-medida" : Chave(conferencia.Resultado));
            _resultado.text = situacao.Conferindo ? Textos.De("pc.conferindo") : resultado;
            _recado.text = conferencia == null || conferencia.Resultado == ResultadoDoPc.Bom ? resultado : resultado + " " + Textos.De("pc.onde");
            _detalhe.text = _resposta != null ? Textos.De(_resposta) : Detalhe(situacao.Conferindo ? null : conferencia);
        }

        private void Responder(string chave)
        {
            _resposta = chave;
            _faltaDaResposta = TempoDaResposta;
            Mostrar(Ler());
        }

        private static string Chave(ResultadoDoPc resultado) => resultado switch
        {
            ResultadoDoPc.Bom => "pc.bom",
            ResultadoDoPc.Lento => "pc.lento",
            ResultadoDoPc.NaoCabe => "pc.nao-cabe",
            ResultadoDoPc.SemVulkan => "pc.sem-vulkan",
            _ => "pc.nao-ligou"
        };

        private static string Detalhe(ConferenciaDoPc conferencia)
        {
            // Pelo OpenGL, o nome da placa vem com "/PCIe/SSE2" no fim.
            var pc = string.Format(Textos.De("pc.detalhe"), Mathf.RoundToInt(SystemInfo.systemMemorySize / 1024f), SystemInfo.graphicsDeviceName.Split('/')[0]);
            if (conferencia == null || conferencia.Segundos <= 0) return pc;
            var passou = conferencia.Segundos >= PcDoJogador.Limites.SegundosDeCorte;
            var tempo = string.Format(Textos.De(passou ? "pc.detalhe.tempo-mais" : "pc.detalhe.tempo"), Numero(conferencia.Segundos));
            return pc + "\n" + tempo;
        }

        private static string Numero(double segundos)
        {
            var numero = segundos.ToString("0.0", CultureInfo.InvariantCulture);
            return Opcoes.Idioma == "en" ? numero : numero.Replace('.', ',');
        }

        private static Focusable Vizinho(VisualElement tela, NavigationMoveEvent.Direction direcao, Focusable esquerda, Focusable direita) => direcao switch
        {
            NavigationMoveEvent.Direction.Left => esquerda,
            NavigationMoveEvent.Direction.Right => direita,
            NavigationMoveEvent.Direction.Down => tela.Q<Button>("opcoes-voltar"),
            _ => LinhaDeCima(tela)
        };

        // A linha de opções logo acima ou, se não há nenhuma, o botão da aba.
        private static Focusable LinhaDeCima(VisualElement tela)
        {
            var painel = tela.Q("painel-tela");
            for (var i = painel.IndexOf(tela.Q("este-pc")) - 1; i >= 0; i--)
            {
                if (painel[i].canGrabFocus) return painel[i];
                // Uma linha pode ser dividida entre a opção e um botão.
                foreach (var parte in painel[i].Children())
                    if (parte.canGrabFocus) return parte;
            }
            return tela.Q<Button>("aba-tela");
        }
    }
}
