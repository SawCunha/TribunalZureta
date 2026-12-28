using System;
using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;

namespace TribunalZureta
{
    // O que torna a fala do juiz pessoal: a lembrança de quem já julgou o réu e a fala dele que pesou na sentença. Os fatos e a citação saem
    // prontos do jogo; a LLM só faz a piada. Nada daqui muda pontos nem pena.
    public sealed partial class SessaoDoTribunal
    {
        // O que cabe numa citação sem tomar a fala do juiz.
        private const int LetrasDaCitacao = 120;
        // A acusação e a pergunta já gastam as duas de sempre.
        private const int FrasesComLembranca = 3;

        /// <summary>O que o juiz com este id lembra do réu, com os textos do último caso no idioma do julgamento. Null, ou null dele, para não lembrar nada.</summary>
        public Func<string, (MemoriaDoJuiz Memoria, string NomeDoCaso, TextosDoCaso Caso)?> Lembrar { get; set; }

        /// <summary>Tudo o que o réu disse; ver <see cref="FalasMarcantes.Listar"/>. Null para o juiz comentar só a pena.</summary>
        public Func<IReadOnlyList<FalaMarcante>> FalasDoReu { get; set; }

        private Task<Resposta> SaudarAsync(Momento momento, Action<string> aoFalar, CancellationToken cancelar, params (string, string)[] extras)
        {
            var lembranca = Lembranca();
            return DizerAsync(null, _causa.Preencher(_causa.Textos.Momentos[momento.ToString()], extras) + lembranca, aoFalar, cancelar,
                maxFrases: lembranca.Length > 0 ? FrasesComLembranca : (int?)null);
        }

        private string Lembranca()
        {
            // Quem já perdeu este caso ouve a piada do narrador, e uma basta.
            var lembrado = Julgamento.Amoleceu ? null : Lembrar?.Invoke(Julgamento.Juiz.Id);
            if (lembrado == null) return "";
            var (memoria, nome, caso) = lembrado.Value;
            var (textos, extras) = (_causa.Textos, _causa.Textos.Complementos);
            var fim = memoria.Pena == null ? extras["lembrancaCondenado"]
                : _causa.Preencher(textos.Penas[memoria.Pena.Value], ("penaMinima", caso.PenaMinima), ("penaMaxima", caso.PenaMaxima));
            var vezes = memoria.Vezes == 1 ? extras["lembrancaUmaVez"] : _causa.Preencher(extras["lembrancaVezes"], ("quantas", memoria.Vezes.ToString()));
            return _causa.Preencher(extras["lembranca"], ("vezes", vezes), ("caso", nome), ("fim", fim));
        }

        /// <summary>A fala que mais ajudou, se ele foi absolvido, ou a que mais pesou. Só entram as que este juiz ouviu.</summary>
        private string Citacao()
        {
            var falas = FalasDoReu?.Invoke();
            if (falas == null) return "";
            var extras = _causa.Textos.Complementos;
            var absolvido = Julgamento.Pena == Pena.Absolvido;
            // O que ele disse sobre a testemunha oculta contaria de que lado ela estava.
            bool Ouviu(FalaMarcante f) => f.JuizId == Julgamento.Juiz.Id && !Plateia.EhDaOculta(f.Jogada);
            // Vale até com o palavrão livre: xingar é com o juiz, não com as palavras do jogador na boca dele.
            bool PodeCitar(FalaMarcante f) => FiltroDePalavrao.PodeSerDita(f.Texto, false) && EmCitacao(f.Texto).Length > 0;

            if (absolvido)
            {
                var melhor = FalasMarcantes.Melhor(falas, f => f.Ajudou && Ouviu(f) && PodeCitar(f));
                return melhor == null ? "" : _causa.Preencher(extras["falaQueAjudou"], ("fala", EmCitacao(melhor.Texto)));
            }
            var pior = FalasMarcantes.Pior(falas, f => Ouviu(f) && (f.Falta == Falta.Ofensa || PodeCitar(f)));
            if (pior == null) return "";
            return PodeCitar(pior) ? _causa.Preencher(extras["falaQuePesou"], ("falta", extras["falta" + pior.Falta]), ("fala", EmCitacao(pior.Texto))) : extras["ofensaSemCitar"];
        }

        // Numa linha só e sem aspas nem colchetes, o texto do jogador não consegue sair da citação e se passar por ordem do jogo.
        private static string EmCitacao(string fala)
        {
            var texto = Ata.Limpar(fala);
            foreach (var aspas in new[] { "\"", "“", "”", "«", "»" }) texto = texto.Replace(aspas, "");
            return Ata.Encurtar(texto.Replace('[', '(').Replace(']', ')').Trim(), LetrasDaCitacao);
        }
    }
}
