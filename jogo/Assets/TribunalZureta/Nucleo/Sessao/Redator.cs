using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;

namespace TribunalZureta
{
    /// <summary>Pede à LLM notícias engraçadas do caso, para o jornal da tela de carregamento.</summary>
    public static class Redator
    {
        private const int Noticias = 3;
        // O formato fica garantido; o que a LLM decide é só o texto.
        private const string Gramatica = "root ::= noticia noticia noticia\nnoticia ::= [^|\\n]{12,75} \" | \" [^|\\n]{12,95} \"\\n\"";

        /// <summary>Não recebe o segredo nem as provas: o jornal não entrega o caso.</summary>
        /// <param name="aoEscrever">Recebe cada notícia assim que fica pronta, fora da thread principal.</param>
        /// <returns>Quantas passaram no filtro. Sem a LLM, zero.</returns>
        public static async Task<int> EscreverAsync(ILinguagem llm, TextosDaIA.DoJornal textos, TextosDoCaso caso, bool palavraoLivre, Action<Manchete> aoEscrever, CancellationToken cancelar)
        {
            var mensagens = new[]
            {
                new Mensagem(Autor.Sistema, textos.Instrucoes),
                new Mensagem(Autor.Jogador, TextosDaIA.Preencher(textos.Pedido, new Dictionary<string, string> { ["crime"] = caso.Crime, ["narracao"] = string.Join("\n", caso.Narracao) }))
            };
            var publicadas = 0;
            var linha = "";
            try
            {
                await llm.GerarAsync(mensagens, new OpcoesDeGeracao { Temperatura = 0.7f, TopP = 0.95f, MaxTokens = 80 * Noticias, Gramatica = Gramatica, Avulsa = true }, pedaco =>
                {
                    linha += pedaco;
                    for (int fim; (fim = linha.IndexOf('\n')) >= 0; linha = linha.Substring(fim + 1))
                    {
                        var noticia = Ler(linha.Substring(0, fim), textos.Instrucoes, palavraoLivre);
                        if (noticia == null) continue;
                        publicadas++;
                        aoEscrever(noticia);
                    }
                    return true;
                }, cancelar).ConfigureAwait(false);
            }
            catch (FalhaDeMotorException) { /* O jornal é enfeite: sem ele, ficam as notícias prontas. */ }
            return publicadas;
        }

        /// <returns>Null se a linha não serve: fora do formato, cortada, com palavrão ou copiada dos exemplos.</returns>
        public static Manchete Ler(string linha, string exemplos, bool palavraoLivre)
        {
            var partes = linha.Split('|').Select(p => p.Trim().Trim('*', '"', '“', '”', '-', ' ')).ToArray();
            if (partes.Length != 2 || partes.Any(p => p.Length < 5)) return null;
            if (partes.Any(p => !FiltroDePalavrao.PodeSerDita(p, palavraoLivre) || exemplos.IndexOf(p.TrimEnd('.'), StringComparison.OrdinalIgnoreCase) >= 0)) return null;
            if (".!?…".IndexOf(partes[1][partes[1].Length - 1]) < 0) return null; // o limite de letras cortou a frase
            return new Manchete { Titulo = partes[0].TrimEnd('.'), Linha = partes[1] };
        }
    }
}
