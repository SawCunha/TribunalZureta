using System;
using System.Collections.Generic;

namespace TribunalZureta
{
    /// <summary>
    /// Refaz a conversa inteira de um julgamento guardado. A conversa com a LLM só tem o juiz atual e pode ter perdido o começo; as falas
    /// anotadas têm tudo, até as ouvidas pelo juiz de antes do recurso, mas não os comentários dele entre uma e outra.
    /// </summary>
    public static class HistoricoGuardado
    {
        private const int PalavrasDeUmaParte = 4;

        /// <param name="falas">Vazio num save antigo: aí volta só a conversa guardada.</param>
        /// <param name="juizId">Quem está na mesa agora, com quem foi a conversa guardada.</param>
        public static void Lembrar(HistoricoDaPartida historico, IReadOnlyList<FalaMarcante> falas, IReadOnlyList<Mensagem> conversa, string juizId, string jogador, Func<string, string> nomeDe)
        {
            // Do fim para o começo: a conversa é sempre o trecho mais recente, e o réu pode ter dito duas vezes a mesma coisa.
            var inteiras = new Dictionary<int, FalaMarcante>();
            var primeira = falas.Count;
            for (var m = conversa.Count - 1; m >= 0; m--)
            {
                var dita = conversa[m].Autor == Autor.Jogador ? Conversa.FalaDoJogador(conversa[m].Texto) : null;
                if (string.IsNullOrWhiteSpace(dita)) continue;
                for (var f = primeira - 1; f >= 0 && falas[f].JuizId == juizId; f--)
                {
                    if (!EhAMesma(falas[f].Texto, dita)) continue;
                    inteiras[m] = falas[f];
                    primeira = f;
                    break;
                }
            }
            if (inteiras.Count == 0)
                while (primeira > 0 && falas[primeira - 1].JuizId == juizId) primeira--;

            for (var f = 0; f < primeira; f++)
            {
                historico.Anotar(jogador, falas[f].Texto);
                historico.Anotar(nomeDe(falas[f].JuizId), falas[f].Resposta);
            }
            for (var m = 0; m < conversa.Count; m++)
                if (inteiras.TryGetValue(m, out var inteira)) historico.Anotar(jogador, inteira.Texto);
                else historico.Lembrar(new[] { conversa[m] }, jogador, nomeDe(juizId));
        }

        // A conversa guarda a fala sem colchetes, só com o começo se ela for longa, e pode ter só uma parte dela. Uma parte de poucas
        // palavras caberia em qualquer fala.
        private static bool EhAMesma(string fala, string dita)
        {
            string SemColchetes(string texto) => texto.Trim().Replace('[', '(').Replace(']', ')');
            return SemColchetes(Conversa.Encurtar(fala)) == dita.Trim()
                || LeituraDaFala.Palavras(dita).Length >= PalavrasDeUmaParte && SemColchetes(fala).IndexOf(dita.Trim(), StringComparison.Ordinal) >= 0;
        }
    }
}
