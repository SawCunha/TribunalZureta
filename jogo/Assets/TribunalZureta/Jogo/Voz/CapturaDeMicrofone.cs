using UnityEngine;

namespace TribunalZureta
{
    /// <summary>Leva o som do microfone para uma escuta enquanto o jogador segura o botão de falar.</summary>
    public sealed class CapturaDeMicrofone : MonoBehaviour
    {
        private const int Taxa = 16000;
        private const int SegundosDeFolga = 10;

        private AudioClip _gravacao;
        private IEscuta _escuta;
        private Reamostrador _reamostrador;
        private string _aparelho;
        private int _lido;

        public bool Gravando => _gravacao != null;

        /// <param name="aparelho">Null usa o microfone padrão.</param>
        /// <returns>Falso se não há microfone: o jogo segue por texto.</returns>
        public bool Comecar(IEscuta escuta, string aparelho = null)
        {
            Parar();
            if (Microphone.devices.Length == 0) return false;

            Microphone.GetDeviceCaps(aparelho, out var minima, out var maxima);
            // Zero nas duas quer dizer que aceita qualquer taxa.
            var taxa = minima == 0 && maxima == 0 ? Taxa : Mathf.Clamp(Taxa, minima, maxima);
            _gravacao = Microphone.Start(aparelho, true, SegundosDeFolga, taxa);
            if (_gravacao == null) return false;

            _reamostrador = _gravacao.frequency == Taxa ? null : new Reamostrador(_gravacao.frequency, Taxa);
            _aparelho = aparelho;
            _escuta = escuta;
            _lido = 0;
            return true;
        }

        /// <summary>Entrega o final da gravação e solta o microfone. O texto vem de <see cref="IEscuta.TerminarAsync"/>.</summary>
        public void Parar()
        {
            if (_gravacao == null) return;
            Entregar();
            Microphone.End(_aparelho);
            Destroy(_gravacao);
            _gravacao = null;
            _escuta = null;
        }

        private void Update()
        {
            if (_gravacao != null) Entregar();
        }

        private void OnDestroy() => Parar();

        private void Entregar()
        {
            var posicao = Microphone.GetPosition(_aparelho);
            var total = _gravacao.samples;
            var novas = (posicao - _lido + total) % total;
            if (novas == 0) return;

            var canais = _gravacao.channels;
            var bruto = new float[novas * canais];
            _gravacao.GetData(bruto, _lido); // Dá a volta sozinho no fim do clipe.
            _lido = posicao;

            var mono = bruto;
            if (canais > 1)
            {
                mono = new float[novas];
                for (var i = 0; i < novas; i++) mono[i] = bruto[i * canais];
            }
            _escuta.Receber(_reamostrador == null ? mono : _reamostrador.Converter(mono));
        }
    }
}
