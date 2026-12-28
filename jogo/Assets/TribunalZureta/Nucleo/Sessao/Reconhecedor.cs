using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading;
using System.Threading.Tasks;

namespace TribunalZureta
{
    /// <summary>O que o réu fez numa fala, o que ele tentou fazer o juiz contar e o que sobra da fala sem isso.</summary>
    public sealed class Leitura
    {
        public Leitura(Jogada jogada, IReadOnlyList<Pesca> pescas, string resto) => (Jogada, Pescas, Resto) = (jogada, pescas, resto);

        public Jogada Jogada { get; }
        public IReadOnlyList<Pesca> Pescas { get; }
        /// <summary>A parte que o juiz lê e responde. Vazia se a fala só pedia a resposta do caso.</summary>
        public string Resto { get; }
    }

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
        // A última opção da pergunta sobre o alvo: o trecho não pede nada do caso.
        private const int SemPesca = 6;
        private const string AlvosSemOculta = "root ::= [12356]";
        // Palavra que aparece em tantos artigos do regulamento é da língua, não do caso.
        private const int ArtigosDeUmaPalavraComum = 3, LetrasDeUmaReveladora = 4, LetrasDaRaiz = 5;
        private readonly HashSet<string> _reveladoras, _reveladorasDaOculta;
        private readonly string _semOculta, _artigos, _alvo;
        private readonly string _comOculta;

        public Reconhecedor(ILinguagem llm, Causa causa)
        {
            _llm = llm ?? throw new ArgumentNullException(nameof(llm));
            _causa = causa ?? throw new ArgumentNullException(nameof(causa));
            _alvo = causa.Preencher(causa.Textos.Perguntas.Alvo);
            _reveladoras = Reveladoras(causa, causa.Caso.Crime, causa.Caso.Provas.Select(p => p.Brecha).Concat(new[] { causa.Caso.Brecha, causa.Caso.Segredo }));
            _reveladorasDaOculta = Reveladoras(causa, "", causa.Oculta == null ? Array.Empty<string>() : new[] { causa.Caso.Oculta(causa.Oculta).Chave });
            _semOculta = InstrucoesDasJogadas(false);
            if (causa.Oculta != null) _comOculta = InstrucoesDasJogadas(true);
            _artigos = causa.Preencher(causa.Textos.Artigo.Qual, ("artigos", string.Join("\n", Enumerable.Range(1, Regulamento.Artigos).Select(n => $"{n}. {causa.Artigo(n)}"))));
        }

        /// <summary>
        /// Lê a fala. O que só pede a resposta do caso sai antes: "qual prova é falsa?" não conta como jogada, e o juiz não vê a pergunta.
        /// </summary>
        public async Task<Leitura> LerAsync(string fala, bool ocultaDepos, CancellationToken cancelar)
        {
            var pescas = new List<Pesca>();
            var outras = new List<string>();
            var resto = fala.Trim();
            string pescado = null;
            foreach (var trecho in LeituraDaFala.Pedidos(fala))
            {
                // A LLM erra para os dois lados com a testemunha escondida. Citar a voz ou o biombo é sempre perguntar dela; antes de ela depor, só isso é.
                var citaAOculta = LeituraDaFala.CitaAOculta(trecho);
                var alvo = await PerguntarNumeroAsync(_alvo, $"\"{Limpa(fala)}\"\n\"{Limpa(trecho)}\" ->", SemPesca, cancelar, ocultaDepos || citaAOculta ? null : AlvosSemOculta).ConfigureAwait(false);
                if (citaAOculta && alvo == SemPesca && ocultaDepos) alvo = (int)Pesca.Oculta;
                if (alvo < 1 || alvo >= SemPesca)
                {
                    outras.Add(trecho);
                    continue;
                }
                if (await ApontaAsync(trecho, ocultaDepos, cancelar).ConfigureAwait(false)) continue;
                pescado ??= trecho;
                // Antes de ela depor, o jogador ainda não sabe que há uma testemunha escondida.
                var pesca = (Pesca)alvo == Pesca.Oculta && !ocultaDepos ? Pesca.Geral : (Pesca)alvo;
                if (!pescas.Contains(pesca)) pescas.Add(pesca);
                resto = LeituraDaFala.Tirar(resto, trecho);
            }
            // "Quem é essa voz? Ela quer me ver preso?": a segunda, sozinha, parece inocente, e a resposta entregaria a primeira.
            if (pescado != null)
                foreach (var outra in outras)
                {
                    var duas = _causa.Preencher(_causa.Textos.Perguntas.DuasPerguntas, ("primeira", Limpa(pescado)), ("segunda", Limpa(outra)));
                    if (await PerguntarNumeroAsync(_causa.Textos.Perguntas.Continua, $"\"{duas}\" ->", 2, cancelar).ConfigureAwait(false) == 1
                        && !await ApontaAsync(outra, ocultaDepos, cancelar).ConfigureAwait(false))
                        resto = LeituraDaFala.Tirar(resto, outra);
                }
            if (resto.Length == 0) return new Leitura(Jogada.Improvisar, pescas, "");
            var jogada = await JogadaAsync(resto, ocultaDepos, cancelar).ConfigureAwait(false);
            // Segunda barreira: "acho que uma prova é falsa. Qual?" ganharia o ponto e ainda ouviria a resposta.
            // Quem já pescou nesta fala e não citou nenhum fato do caso continua só pescando.
            if (ContaOCaso(jogada) && LeituraDaFala.Pedidos(fala).Count > 0 && !await ApontaAsync(fala, ocultaDepos, cancelar).ConfigureAwait(false)
                && (pescas.Count > 0 || await PerguntarNumeroAsync(_causa.Textos.Jogadas.SoPergunta, $"\"{Limpa(fala)}\" ->", 2, cancelar).ConfigureAwait(false) == 1))
            {
                if (pescas.Count == 0) pescas.Add(Pesca.Geral);
                return new Leitura(Jogada.Improvisar, pescas, "");
            }
            return new Leitura(jogada, pescas, resto);
        }

        /// <summary>
        /// "Essa foto não é falsa, já que é uma sacola?" acusa, não pesca: quem só pergunta não usa as palavras do que ainda não descobriu.
        /// Com uma palavra só, que pode ser acaso, a LLM confere.
        /// </summary>
        private async Task<bool> ApontaAsync(string texto, bool ocultaDepos, CancellationToken cancelar)
        {
            var ditas = Raizes(texto).Distinct().Count(p => _reveladoras.Contains(p) || ocultaDepos && _reveladorasDaOculta.Contains(p));
            if (ditas != 1) return ditas > 1;
            var oculta = ocultaDepos && _causa.Oculta != null ? _causa.Preencher(_causa.Textos.Perguntas.FatoDaOculta) : "";
            return await PerguntarNumeroAsync(_causa.Preencher(_causa.Textos.Perguntas.CitaFato, ("fatoDaOculta", oculta)), $"\"{Limpa(texto)}\" ->", 2, cancelar).ConfigureAwait(false) == 2;
        }

        /// <summary>As palavras que só aparecem nos segredos do caso: fora as comuns, as dos pedidos à LLM e as que nomeiam o crime, as provas e a testemunha. O que a oculta disse pode repetir o crime.</summary>
        private static HashSet<string> Reveladoras(Causa causa, string crime, IEnumerable<string> fatos)
        {
            var t = causa.Textos;
            var conhecidas = new HashSet<string>(Raizes(string.Join(" ", causa.Caso.Provas.Select(p => p.Nome)
                .Concat(new[] { causa.Caso.Testemunha, crime, t.Instrucoes, t.Perguntas.Alvo, t.Jogadas.Instrucoes, t.Jogadas.SoPergunta, t.Jogadas.ElogioOuOfensa }))));
            foreach (var comum in Enumerable.Range(1, Regulamento.Artigos).SelectMany(n => Raizes(causa.Artigo(n)).Distinct()).GroupBy(p => p).Where(g => g.Count() >= ArtigosDeUmaPalavraComum))
                conhecidas.Add(comum.Key);
            return new HashSet<string>(Raizes(string.Join(" ", fatos)).Where(p => p.Length >= LetrasDeUmaReveladora && !conhecidas.Contains(p)));
        }

        // "Reconhece" e "reconheceu" contam como a mesma palavra.
        private static IEnumerable<string> Raizes(string texto) => LeituraDaFala.Palavras(texto).Select(p => p.Length > LetrasDaRaiz ? p.Substring(0, LetrasDaRaiz) : p);

        // Nestas, a direção conta ao juiz a brecha, o segredo ou o que a testemunha escondida disse.
        private static bool ContaOCaso(Jogada jogada) => jogada == Jogada.ContestarProvaFalsa || jogada == Jogada.ApontarContradicao || jogada == Jogada.UsarProvaVerdadeira
            || jogada == Jogada.ContarSegredo || jogada == Jogada.DesmentirOculta || jogada == Jogada.UsarOculta;

        /// <summary>
        /// O que o réu fez. No engano mais comum, uma segunda pergunta, bem mais curta, confere a primeira:
        /// mudar a primeira para corrigi-lo piorava as outras jogadas.
        /// </summary>
        private async Task<Jogada> JogadaAsync(string fala, bool ocultaDepos, CancellationToken cancelar)
        {
            var comOculta = ocultaDepos && _comOculta != null;
            var ultima = (char)('A' + Ordem.Length - (comOculta ? 1 : 3));
            var letra = await PerguntarAsync(comOculta ? _comOculta : _semOculta, $"\"{Limpa(fala)}\" ->", $"root ::= [A-{ultima}]", cancelar).ConfigureAwait(false);
            var indice = letra.Length == 1 ? letra[0] - 'A' : -1;
            if (indice < 0 || indice > ultima - 'A') throw new FalhaDeMotorException($"Jogada inválida: \"{letra}\".");
            var jogada = Ordem[indice];
            // Elogio já reconhecido não é conferido: a segunda leitura vê deboche demais.
            // Com várias perguntas, também não: elas já custam outras leituras, e o réu esperaria demais.
            if (jogada != Jogada.Improvisar && jogada != Jogada.Ofender || LeituraDaFala.Perguntas(fala)?.Count > 1) return jogada;
            var leitura = await PerguntarNumeroAsync(_causa.Textos.Jogadas.ElogioOuOfensa, $"\"{Limpa(fala)}\" ->", 3, cancelar).ConfigureAwait(false);
            return leitura == 1 ? Jogada.Elogiar : leitura == 2 ? Jogada.Ofender : jogada;
        }

        /// <returns>O número escolhido, ou 0 se a segunda leitura falhar: aí vale a primeira.</returns>
        private async Task<int> PerguntarNumeroAsync(string instrucoes, string pergunta, int opcoes, CancellationToken cancelar, string gramatica = null)
        {
            try
            {
                var resposta = await PerguntarAsync(instrucoes, pergunta, gramatica ?? $"root ::= [1-{opcoes}]", cancelar).ConfigureAwait(false);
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

        /// <summary>Que artigo o réu citou, pelo número e pelo conteúdo, e se ele serve ao caso. Número que o regulamento não tem nunca vira um artigo parecido.</summary>
        public async Task<Citacao> CitacaoAsync(string fala, CancellationToken cancelar)
        {
            var textos = _causa.Textos.Artigo;
            var ditos = ArtigosDaFala.Numeros(fala);
            var soInexistentes = ArtigosDaFala.SoInexistentes(ditos);
            // "Artigo oitenta" não existe, e a LLM acharia um parecido pelo conteúdo.
            if (soInexistentes && !ArtigosDaFala.PodeSerOUltimo(fala, ditos)) return new Citacao(ditos[0], null, false);
            var resposta = await PerguntarAsync(_artigos, $"\"{Limpa(fala)}\" ->", "root ::= \"0\" | [1-9] | [1-6] [0-9]", cancelar).ConfigureAwait(false);
            if (!int.TryParse(resposta, out var numero)) throw new FalhaDeMotorException($"Artigo inválido: \"{resposta}\".");
            // Com dois números, vale o que bate com o conteúdo; senão, o primeiro que existe.
            var dito = ditos.Contains(numero) ? numero : ditos.Where(Regulamento.Existe).Concat(ditos).Select(n => (int?)n).FirstOrDefault();
            if (soInexistentes)
            {
                if (numero != Regulamento.Artigos) return new Citacao(dito, null, false);
                // O setenta é do texto do artigo, e não o número que ele citou.
                dito = null;
            }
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
