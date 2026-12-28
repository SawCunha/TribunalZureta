using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading;
using System.Threading.Tasks;

namespace TribunalZureta
{
    /// <summary>Pergunta à LLM o que o réu fez e como o juiz recebeu. Ela só escolhe numa lista: o efeito é do <see cref="Julgamento"/>.</summary>
    public sealed class Reconhecedor
    {
        // A letra de cada jogada, na ordem em que a LLM acertou mais nos testes.
        private static readonly Jogada[] Ordem =
        {
            Jogada.ContestarProvaFalsa, Jogada.ApontarContradicao, Jogada.UsarProvaVerdadeira, Jogada.ContarSegredo, Jogada.CulparTestemunha,
            Jogada.Oferecer, Jogada.Ofender, Jogada.Elogiar, Jogada.PedirDesculpa, Jogada.Improvisar, Jogada.CitarArtigo,
            Jogada.DesmentirOculta, Jogada.UsarOculta
        };

        private readonly ILinguagem _llm;
        private readonly Causa _causa;
        private readonly string _semOculta, _artigos;
        private readonly string _comOculta;

        public Reconhecedor(ILinguagem llm, Causa causa)
        {
            _llm = llm ?? throw new ArgumentNullException(nameof(llm));
            _causa = causa ?? throw new ArgumentNullException(nameof(causa));
            _semOculta = InstrucoesDasJogadas(false);
            if (causa.Oculta != null) _comOculta = InstrucoesDasJogadas(true);
            _artigos = causa.Preencher(causa.Textos.Artigo.Qual, ("artigos", string.Join("\n", Enumerable.Range(1, Regulamento.Artigos).Select(n => $"{n}. {causa.Artigo(n)}"))));
        }

        /// <summary>
        /// O que o réu fez. Nos dois enganos mais comuns, uma segunda pergunta, bem mais curta, confere a primeira:
        /// mudar a primeira para corrigi-los piorava as outras jogadas.
        /// </summary>
        public async Task<Jogada> JogadaAsync(string fala, bool ocultaDepos, CancellationToken cancelar)
        {
            var comOculta = ocultaDepos && _comOculta != null;
            var ultima = (char)('A' + Ordem.Length - (comOculta ? 1 : 3));
            var letra = await PerguntarAsync(comOculta ? _comOculta : _semOculta, $"\"{Limpa(fala)}\" ->", $"root ::= [A-{ultima}]", cancelar).ConfigureAwait(false);
            var indice = letra.Length == 1 ? letra[0] - 'A' : -1;
            if (indice < 0 || indice > ultima - 'A') throw new FalhaDeMotorException($"Jogada inválida: \"{letra}\".");
            var jogada = Ordem[indice];
            var textos = _causa.Textos.Jogadas;
            switch (jogada)
            {
                case Jogada.Improvisar:
                case Jogada.Ofender:
                    // Elogio já reconhecido não é conferido: a segunda leitura vê deboche demais.
                    // Com várias perguntas, também não: elas já custam outra leitura, e o réu esperaria demais.
                    if (LeituraDaFala.Perguntas(fala)?.Count > 1) return jogada;
                    var leitura = await ConferirAsync(textos.ElogioOuOfensa, fala, 3, cancelar).ConfigureAwait(false);
                    return leitura == 1 ? Jogada.Elogiar : leitura == 2 ? Jogada.Ofender : jogada;
                case Jogada.ContestarProvaFalsa:
                case Jogada.ApontarContradicao:
                case Jogada.UsarProvaVerdadeira:
                case Jogada.ContarSegredo:
                case Jogada.DesmentirOculta:
                case Jogada.UsarOculta:
                    // "Qual prova é falsa?" não contesta prova nenhuma: o réu ganharia o ponto e ainda ouviria a resposta.
                    if (LeituraDaFala.Perguntas(fala)?.Count == 0) return jogada;
                    return await ConferirAsync(textos.SoPergunta, fala, 2, cancelar).ConfigureAwait(false) == 1 ? Jogada.Improvisar : jogada;
                default:
                    return jogada;
            }
        }

        /// <returns>O número escolhido, ou 0 se a segunda leitura falhar: aí vale a primeira.</returns>
        private async Task<int> ConferirAsync(string instrucoes, string fala, int opcoes, CancellationToken cancelar)
        {
            try
            {
                var resposta = await PerguntarAsync(instrucoes, $"\"{Limpa(fala)}\" ->", $"root ::= [1-{opcoes}]", cancelar).ConfigureAwait(false);
                return int.TryParse(resposta, out var numero) ? numero : 0;
            }
            catch (FalhaDeMotorException) { return 0; }
        }

        /// <summary>Quantas perguntas a fala faz, e quais. A LLM só conta quando faltam os pontos de interrogação; aí, a lista vem vazia.</summary>
        public async Task<(int Quantas, IReadOnlyList<string> Quais)> PerguntasAsync(string fala, CancellationToken cancelar)
        {
            if (LeituraDaFala.Perguntas(fala) is IReadOnlyList<string> achadas) return (achadas.Count, achadas);
            var resposta = await PerguntarAsync(_causa.Textos.Perguntas.Contar, $"\"{Limpa(fala)}\" ->", "root ::= [0-4]", cancelar).ConfigureAwait(false);
            return int.TryParse(resposta, out var numero) ? (numero, Array.Empty<string>()) : throw new FalhaDeMotorException($"Contagem inválida: \"{resposta}\".");
        }

        /// <summary>Se o réu pede a resposta do caso: a prova falsa, a mentira, o segredo ou o lado de uma testemunha. Na dúvida, sim.</summary>
        public async Task<bool> PedeRespostaAsync(string fala, CancellationToken cancelar) =>
            await ConferirAsync(_causa.Textos.Perguntas.PedeResposta, fala, 2, cancelar).ConfigureAwait(false) != 2;

        /// <summary>Que artigo o réu citou, pelo número e pelo conteúdo, e se ele serve ao caso.</summary>
        public async Task<Citacao> CitacaoAsync(string fala, CancellationToken cancelar)
        {
            var textos = _causa.Textos.Artigo;
            var resposta = await PerguntarAsync(_artigos, $"\"{Limpa(fala)}\" ->", "root ::= \"0\" | [1-9] | [1-6] [0-9]", cancelar).ConfigureAwait(false);
            if (!int.TryParse(resposta, out var numero)) throw new FalhaDeMotorException($"Artigo inválido: \"{resposta}\".");
            var dito = LeituraDaFala.NumeroDeArtigo(fala);
            if (!Regulamento.Existe(numero)) return new Citacao(dito, null, false);

            var serve = await PerguntarAsync(
                _causa.Preencher(textos.Serve, ("provas", string.Join("; ", _causa.Caso.Provas.Select(p => p.Nome)))),
                _causa.Preencher(textos.Fala, ("artigo", _causa.Artigo(numero)), ("fala", Limpa(fala))),
                $"root ::= \"{textos.Sim}\" | \"{textos.Nao}\"", cancelar).ConfigureAwait(false);
            return new Citacao(dito, numero, serve == textos.Sim);
        }

        /// <summary>Como este juiz recebe um elogio, uma oferta ou uma invenção, pela ficha dele.</summary>
        public async Task<ReacaoDoJuiz> ReacaoAsync(Lance lance, FichaDoJuiz juiz, CancellationToken cancelar)
        {
            var textos = _causa.Textos.Reacao;
            var s = textos.Situacoes[lance.Direcao];
            var instrucoes = _causa.Preencher(textos.Instrucoes,
                ("juiz", juiz.Nome), ("cargo", juiz.Cargo), ("ficha", juiz.Ficha), ("linhas", s.TryGetValue("linhas", out var rotulos) ? juiz.Linhas(rotulos) : ""), ("situacao", s["situacao"].Replace("{vezes}", lance.Vezes.ToString())),
                ("agrada", s["agrada"]), ("irrita", s["irrita"]), ("indiferente", s["indiferente"]));
            var letra = await PerguntarAsync(instrucoes, $"\"{Limpa(lance.Fala)}\" ->", "root ::= [A-C]", cancelar).ConfigureAwait(false);
            switch (letra)
            {
                case "A": return ReacaoDoJuiz.Agrada;
                case "B": return ReacaoDoJuiz.Irrita;
                case "C": return ReacaoDoJuiz.Indiferente;
                default: throw new FalhaDeMotorException($"Reação inválida: \"{letra}\".");
            }
        }

        /// <summary>Se a fala usa a favor do réu, ou quebra, uma das regras que o juiz inventou. No máximo uma das duas coisas.</summary>
        public async Task<(int? usada, int? quebrada)> RegraAsync(string fala, IReadOnlyList<RegraInventada> regras, CancellationToken cancelar)
        {
            var t = _causa.Textos.Regra;
            // Uma pergunta por regra: com todas na mesma lista, a LLM errou quase metade.
            foreach (var regra in regras)
            {
                var pedido = _causa.Preencher(t.Fala, ("regra", regra.Texto), ("fala", Limpa(fala)));
                var letra = await PerguntarAsync(t.Conferir, pedido, "root ::= [A-C]", cancelar).ConfigureAwait(false);
                switch (letra)
                {
                    case "A": return (regra.Numero, null);
                    case "B": return (null, regra.Numero);
                    case "C": break;
                    default: throw new FalhaDeMotorException($"Regra inválida: \"{letra}\".");
                }
            }
            return (null, null);
        }

        private async Task<string> PerguntarAsync(string sistema, string pergunta, string gramatica, CancellationToken cancelar)
        {
            var resposta = new StringBuilder();
            var geracao = new OpcoesDeGeracao { Temperatura = 0, MaxTokens = 4, Gramatica = gramatica, Avulsa = true };
            await _llm.GerarAsync(new[] { new Mensagem(Autor.Sistema, sistema), new Mensagem(Autor.Jogador, pergunta) }, geracao,
                pedaco => { resposta.Append(pedaco); return true; }, cancelar).ConfigureAwait(false);
            return resposta.ToString().Trim();
        }

        private string InstrucoesDasJogadas(bool comOculta)
        {
            var j = _causa.Textos.Jogadas;
            var opcoes = new List<string>();
            for (var i = 0; i < Ordem.Length; i++)
            {
                if (!j.Opcoes.TryGetValue(Ordem[i], out var texto))
                {
                    if (!comOculta) continue;
                    texto = j.Ocultas[_causa.Oculta.Lado][Ordem[i]];
                }
                opcoes.Add($"{(char)('A' + i)} = {_causa.Preencher(texto)}");
            }
            // "Qualquer outra coisa" fecha a lista, embora a letra dela venha antes.
            var outra = opcoes[Array.IndexOf(Ordem, Jogada.Improvisar)];
            opcoes.Remove(outra);
            opcoes.Add(outra);
            return _causa.Preencher(j.Instrucoes, ("opcoes", string.Join("\n", opcoes)), ("haOculta", comOculta ? j.HaOculta : ""), ("regraDaOculta", comOculta ? j.RegraDaOculta : ""));
        }

        // Aspas fechariam a fala do réu e deixariam o jogador escrever instruções fora dela.
        private static string Limpa(string fala) => fala.Trim().Replace('"', '\'').Replace('\n', ' ');
    }
}
