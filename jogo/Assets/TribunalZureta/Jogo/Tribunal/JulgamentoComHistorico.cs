using System;
using System.Threading.Tasks;
using UnityEngine;

namespace TribunalZureta
{
    // Reler a conversa e corrigir o que o ouvido entendeu.
    public sealed partial class JulgamentoEmCena
    {
        private const int LetrasDoHistorico = 12000; // o texto de um Label só tem limite, e dois recursos inteiros cabem nisto
        private const float TempoParaRefazer = 2f; // s

        private readonly HistoricoDaPartida _conversado = new HistoricoDaPartida();
        private bool _gravando;

        /// <param name="juntar">Ver <see cref="HistoricoDaPartida.Anotar"/>.</param>
        private void Anotar(string quem, string texto, bool juntar)
        {
            _conversado.Anotar(quem, texto, juntar);
            LigarHistorico();
        }

        /// <summary>Quem continua um julgamento guardado relê tudo, até o que disse ao juiz de antes do recurso.</summary>
        private void LembrarConversa()
        {
            // Um save antigo não tem as respostas: nele, vale só a conversa guardada.
            var falas = _sessao.Respostas.Count > 0 ? ListarFalas() : Array.Empty<FalaMarcante>();
            HistoricoGuardado.Lembrar(_conversado, falas, _sessao.Guardar().Conversa, J.Juiz.Id, Textos.De("partida.voce"), id => id == J.Juiz.Id ? _sessao.Juiz.Nome : NomeDe(id));
            if (!_conversado.Vazio) LigarHistorico();
        }

        private void LigarHistorico() => _cena.Acoes.Ligar(AcaoRapida.Conversa,
            () => _quadro.Mostrar(Textos.De("partida.conversa"), _conversado.Escrever(LetrasDoHistorico), new[] { Textos.De("partida.fechar") }, _ => { }, () => { }, noFim: true));

        /// <summary>
        /// Mostra o que o ouvido entendeu e espera um instante, para o jogador poder repetir. Não gasta a fala nem conta silêncio,
        /// e o tempo para enquanto uma placa ou o regulamento cobrem a legenda.
        /// </summary>
        /// <returns>True se ele quer falar de novo; a gravação já fica pedida.</returns>
        private async Task<bool> QuerRefazerAsync()
        {
            var falta = TempoParaRefazer * Leitura;
            if (falta <= 0f) return false;
            _apertouFalar = false;
            _quadro.Legendar(Textos.De("partida.voce"), _dita);
            _quadro.Avisar("partida.anotado");
            _quadro.RotularPular("partida.falar-de-novo");
            _quadro.PermitirPular(() => _apertouFalar = true);
            try
            {
                while (falta > 0f && !_apertouFalar)
                {
                    await Awaitable.NextFrameAsync(Sinal);
                    if (!_cena.LivroAberto && !_quadro.TemPlaca) falta -= Time.unscaledDeltaTime;
                }
            }
            finally
            {
                if (!Saiu)
                {
                    _quadro.PermitirPular(null);
                    _quadro.RotularPular(null);
                }
            }
            return _apertouFalar;
        }
    }
}
