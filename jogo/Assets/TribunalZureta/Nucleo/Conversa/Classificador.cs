using System;
using System.Collections.Generic;
using System.Text;
using System.Threading;
using System.Threading.Tasks;

namespace TribunalZureta
{
    /// <summary>
    /// Faz a LLM escolher uma opção de uma lista, sem poder responder outra coisa.
    /// É como o jogo descobre a jogada do réu antes de decidir o efeito e pedir a fala.
    /// </summary>
    public static class Classificador
    {
        /// <returns>Índice da opção escolhida.</returns>
        public static async Task<int> EscolherAsync(ILinguagem llm, string instrucoes, IReadOnlyList<string> opcoes, string fala, CancellationToken cancelar)
        {
            if (opcoes.Count < 2 || opcoes.Count > 26) throw new ArgumentOutOfRangeException(nameof(opcoes), "Use de 2 a 26 opções.");

            var sistema = new StringBuilder(instrucoes).Append('\n');
            for (var i = 0; i < opcoes.Count; i++) sistema.Append((char)('A' + i)).Append(" = ").Append(opcoes[i]).Append('\n');
            sistema.Append("Responda só com a letra.");

            var resposta = "";
            var geracao = new OpcoesDeGeracao
            {
                Temperatura = 0,
                MaxTokens = 3,
                Gramatica = $"root ::= [A-{(char)('A' + opcoes.Count - 1)}]",
                Avulsa = true
            };
            await llm.GerarAsync(new[] { new Mensagem(Autor.Sistema, sistema.ToString()), new Mensagem(Autor.Jogador, "Fala: " + fala) },
                geracao, pedaco => { resposta += pedaco; return true; }, cancelar).ConfigureAwait(false);

            var escolha = resposta.Trim();
            var indice = escolha.Length == 1 ? escolha[0] - 'A' : -1;
            if (indice < 0 || indice >= opcoes.Count) throw new FalhaDeMotorException($"Classificação inválida: \"{resposta}\".");
            return indice;
        }
    }
}
