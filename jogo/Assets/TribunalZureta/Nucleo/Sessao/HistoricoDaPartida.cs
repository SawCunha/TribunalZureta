using System.Collections.Generic;
using System.Text;

namespace TribunalZureta
{
    /// <summary>
    /// O que o juiz e o jogador já disseram, para reler. Só entra o que já foi ouvido ou lido na tela; as ordens do jogo à LLM nunca entram.
    /// </summary>
    public sealed class HistoricoDaPartida
    {
        private readonly List<(string Quem, StringBuilder Texto)> _falas = new List<(string, StringBuilder)>();

        public bool Vazio => _falas.Count == 0;

        /// <param name="juntar">Continua a fala anterior de quem está falando, em vez de abrir outra linha.</param>
        public void Anotar(string quem, string texto, bool juntar = false)
        {
            if (string.IsNullOrWhiteSpace(texto)) return;
            texto = texto.Trim();
            if (!Vazio && _falas[_falas.Count - 1].Quem == quem) _falas[_falas.Count - 1].Texto.Append(juntar ? ' ' : '\n').Append(texto);
            else _falas.Add((quem, new StringBuilder(texto)));
        }

        /// <summary>
        /// Refaz a conversa guardada com o juiz atual. A de um juiz anterior e o começo de uma conversa muito longa não estão nela.
        /// </summary>
        public void Lembrar(IEnumerable<Mensagem> conversa, string jogador, string ia)
        {
            foreach (var mensagem in conversa)
                if (mensagem.Autor == Autor.Ia) Anotar(ia, mensagem.Texto);
                else if (mensagem.Autor == Autor.Jogador) Anotar(jogador, Conversa.FalaDoJogador(mensagem.Texto));
        }

        /// <param name="letras">Perto disto, as falas mais antigas ficam de fora.</param>
        /// <returns>Da mais antiga para a mais nova, com o nome de quem fala em negrito.</returns>
        public string Escrever(int letras)
        {
            var primeira = _falas.Count;
            for (var total = 0; primeira > 0 && (total == 0 || total + _falas[primeira - 1].Texto.Length <= letras); primeira--) total += _falas[primeira - 1].Texto.Length;
            var texto = new StringBuilder(primeira > 0 ? "…" : "");
            for (var i = primeira; i < _falas.Count; i++)
            {
                if (texto.Length > 0) texto.Append("\n\n");
                // O sinal de menor abriria uma marca de texto da tela.
                texto.Append("<b>").Append(_falas[i].Quem).Append("</b>\n").Append(_falas[i].Texto.ToString().Replace('<', '‹'));
            }
            return texto.ToString();
        }
    }
}
