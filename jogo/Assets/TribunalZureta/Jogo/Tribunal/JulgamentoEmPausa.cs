using System.Threading;
using System.Threading.Tasks;
using UnityEngine;

namespace TribunalZureta
{
    // A pausa. A transcrição e a LLM não param: elas terminam por trás, e o que trouxerem espera. O que para é o que o jogador perderia:
    // a voz, a leitura das legendas, o relógio do silêncio e a passagem para a próxima fala.
    public sealed partial class JulgamentoEmCena
    {
        private bool _pausado;
        private float _parado, _pausouEm;

        /// <summary>Relógio do julgamento, que não anda na pausa.</summary>
        private float Agora => (_pausado ? _pausouEm : Time.realtimeSinceStartup) - _parado;

        private void Pausar()
        {
            if (!_pausado) _pausouEm = Time.realtimeSinceStartup;
            _pausado = true;
            _motor.Pausar(true);
            _quadro.Mostrar(Textos.De("partida.pausa"), Textos.De(_guardado ? "partida.pausa.guardado" : "partida.pausa.texto"),
                new[] { Textos.De("casos.continuar"), Textos.De("menu.sair") }, i =>
                {
                    if (i == 0) Retomar();
                    else _cena.SairParaSelecao(); // continua em silêncio enquanto a cortina fecha
                }, Retomar);
        }

        private void Retomar()
        {
            if (!_pausado) return;
            _pausado = false;
            _parado += Time.realtimeSinceStartup - _pausouEm;
            _motor.Pausar(false);
        }

        private async Task EsperarPausaAsync(CancellationToken sinal)
        {
            while (_pausado) await Awaitable.NextFrameAsync(sinal);
        }

        private void AnimarFalas(float segundos)
        {
            if (!_pausado) _quadro?.AnimarLegenda(segundos);
            var trilha = _cena == null ? null : _cena.Trilha;
            if (trilha == null) return;
            trilha.Voz = _temVoz && _motor.Nivel > AberturaDaBoca.Silencio;
            trilha.Microfone = _gravando;
            trilha.Pausa = _pausado;
        }
    }
}
