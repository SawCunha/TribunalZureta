using System;
using System.Threading.Tasks;
using UnityEngine;

namespace TribunalZureta
{
    // A voz da IA segue o volume dela: no zero, ela nem está na memória. A troca só vale entre duas falas, para não cortar ninguém;
    // enquanto a voz carrega, o julgamento segue pela legenda.
    public sealed partial class JulgamentoEmCena
    {
        private Interprete _interprete; // o juiz de agora
        private int _falas; // uma leitura pode chamar outra
        private bool _querVoz;
        private bool _vozParou; // no meio de uma fala: daí em diante, joga-se lendo
        private bool _avisarSemVoz; // o jogador aumentou o volume, e a voz não ligou

        private Conversa NovaConversa(Interprete interprete)
        {
            _interprete = interprete;
            return _conversa = new Conversa(_motor.Llm, interprete, _motor.Locutor);
        }

        /// <summary>Antes do julgamento: quem deixou o volume ligado e ficou sem voz escolhe entre tentar de novo e jogar lendo.</summary>
        private async Task ConferirVozAsync()
        {
            _querVoz = Opcoes.VolumeVoz > 0;
            await OferecerVozAsync();
            _temVoz = _querVoz && _motor.TemVoz;
        }

        private async Task OferecerVozAsync()
        {
            while (_motor.VozFalhou)
            {
                _quadro.Avisar(null);
                if (await EscolherAsync("partida.juiz-sem-voz", Textos.De("partida.juiz-sem-voz.texto"), "partida.tentar", "partida.lendo") == 1) break;
                Esperar("partida.ligando");
                await PedirVozAsync(true);
                _quadro.Avisar(null);
            }
        }

        private void ComecarFala() => _falas++;

        private void TerminarFala()
        {
            _falas--;
            SeguirVolume();
        }

        /// <summary>Chamado entre as falas e enquanto o jogador pensa.</summary>
        private void SeguirVolume()
        {
            if (_falas > 0 || _interprete == null || Saiu) return;
            var quer = Opcoes.VolumeVoz > 0;
            if (quer != _querVoz)
            {
                _querVoz = quer;
                _vozParou = _avisarSemVoz = false;
                TrocarVoz(quer);
            }
            var tem = quer && !_vozParou && _motor.TemVoz;
            if (tem == _temVoz) return;
            _temVoz = tem;
            _interprete.Voz = VozDe(J.Juiz.Id, aoVivo: true);
            _sessao.Tom = null; // era da voz de antes
        }

        // Quem chama não espera: o julgamento não para por causa disto.
        private async void TrocarVoz(bool ligada)
        {
            try
            {
                await PedirVozAsync(ligada);
                _avisarSemVoz = ligada && _querVoz && _motor.VozFalhou;
            }
            catch (OperationCanceledException) { /* O jogador saiu da cena. */ }
        }

        private async Task PedirVozAsync(bool ligada)
        {
            try { await _motor.PedirVozAsync(ligada, Sinal); }
            catch (Exception e) when (!(e is OperationCanceledException)) { Debug.LogWarning("Sem voz da IA: " + e.Message); }
        }

        /// <summary>Entre as falas, com a vez do réu fechada: ele aumentou o volume e continuaria sem ouvir nada nem saber por quê.</summary>
        private async Task AvisarSemVozAsync()
        {
            if (!_avisarSemVoz) return;
            _avisarSemVoz = false;
            while (_cena.LivroAberto || _quadro.TemPlaca) await Awaitable.NextFrameAsync(Sinal);
            await OferecerVozAsync();
        }
    }
}
