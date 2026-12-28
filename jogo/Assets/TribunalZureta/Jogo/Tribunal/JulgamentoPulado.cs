using System;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;

namespace TribunalZureta
{
    // Pular a fala do juiz. O primeiro toque cala a voz e mostra o texto inteiro; o seguinte passa adiante, ou vira a página se a legenda
    // tiver mais de uma. Sem voz, o texto já está à vista, e um toque basta. A LLM nunca é interrompida: enquanto ela escreve, não se passa.
    public sealed partial class JulgamentoEmCena
    {
        private const float ToqueAMais = 0.45f; // s, em que o botão de confirmar ainda vale como Pular

        private Conversa _conversa; // com o juiz de agora
        private Action _calarBordao; // null se ele não está lendo um texto pronto em voz alta
        private bool _calado, _passou, _escrevendo;
        private float _lendoDesde, _pulouEm = float.MinValue;

        /// <param name="daIA">A LLM ainda vai escrever esta fala.</param>
        private void PrepararPulo(bool daIA) => (_calado, _passou, _escrevendo, _lendoDesde) = (false, false, daIA, 0f);

        private void PularJuiz()
        {
            if (_pausado || _quadro.TemPlaca || _cena.LivroAberto) return;
            _pulouEm = Agora;
            if (_temVoz && !_calado)
            {
                _calado = true;
                _lendoDesde = Agora; // agora é o jogador que lê
                if (_calarBordao != null) _calarBordao();
                else _conversa.Pular();
                return;
            }
            if (!_quadro.VirarPagina() && !_escrevendo) _passou = true;
        }

        private void EsconderPulo()
        {
            if (!Saiu) _quadro.PermitirPular(null);
        }

        /// <summary>Um bordão em voz alta. Calado, o que falta dele aparece de uma vez.</summary>
        private async Task DizerProntoAsync(string texto, Voz voz, CancellationToken parar)
        {
            var (dizer, ditas) = (AoFalar(true), 0);
            using (var calar = CancellationTokenSource.CreateLinkedTokenSource(parar))
            {
                _calarBordao = calar.Cancel;
                try { await _motor.Locutor.NarrarAsync(texto, voz, frase => { ditas++; dizer(frase); }, calar.Token); }
                catch (Exception) when (_calado && !parar.IsCancellationRequested)
                {
                    foreach (var frase in texto.Split('\n').SelectMany(SeparadorDeFrases.Dividir).Skip(ditas)) dizer(frase);
                }
                finally { _calarBordao = null; }
            }
        }

        /// <summary>
        /// Quem aperta várias vezes para passar a fala não abre sem querer o que ficou selecionado no lugar de Pular. Cada toque recusado
        /// conta de novo; os botões rápidos do teclado e do controle, que não pulam nada, valem sempre.
        /// </summary>
        private bool EhToqueAMais()
        {
            if (Agora - _pulouEm > ToqueAMais) return false;
            _pulouEm = Agora;
            return true;
        }
    }
}
