using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;

namespace TribunalZureta
{
    /// <summary>Quem a IA interpreta: o Juiz ou o Bandido.</summary>
    public sealed class Interprete
    {
        public string Nome { get; set; }
        public Papel Papel { get; set; }
        public Idioma Idioma { get; set; }
        /// <summary>Personalidade, caso e regras: o que a LLM lê antes da conversa.</summary>
        public string Instrucoes { get; set; }
        /// <summary>Null deixa o personagem só no texto.</summary>
        public Voz Voz { get; set; }
        public int MaxFrases { get; set; } = 2;
        /// <summary>O jogador liberou o palavrão. Preconceito, ameaça e insulto sexual continuam barrados.</summary>
        public bool PalavraoLivre { get; set; }
        public OpcoesDeGeracao Geracao { get; set; } = new OpcoesDeGeracao();
    }

    public sealed class Resposta
    {
        public Resposta(string texto, Exception erroDeVoz)
        {
            Texto = texto;
            ErroDeVoz = erroDeVoz;
        }

        /// <summary>Vazio se nada do que a LLM disse passou no filtro: o jogo usa uma fala pronta do personagem.</summary>
        public string Texto { get; }

        /// <summary>A voz falhou e a resposta saiu só em texto.</summary>
        public Exception ErroDeVoz { get; }
    }

    /// <summary>
    /// Conversa entre o jogador e a IA. Cada frase é filtrada antes de aparecer e já é falada enquanto a LLM escreve a próxima.
    /// Não decide nada do julgamento: o jogo diz o que acontece pela direção.
    /// </summary>
    public sealed class Conversa
    {
        private const int Tentativas = 3;
        // Cerca de 6 mil tokens: cabe com folga no contexto de 8 mil do servidor.
        private const int MaxCaracteres = 18000;
        // Uma fala de 5 minutos tem umas 4.300 letras. Só é lida inteira na hora de responder; depois, basta o começo.
        private const int LetrasLembradas = 500;
        // Parte das palavras de uma pergunta da IA que o jogador acabou de dizer, para ela ser só um eco.
        private const double Eco = 0.5;

        private readonly ILinguagem _llm;
        private readonly Interprete _interprete;
        private readonly Locutor _locutor;
        private readonly List<Mensagem> _historico = new List<Mensagem>();
        private string _semResposta;
        private int _ocupada;
        private volatile FalaPulavel _falaDeAgora;

        /// <param name="locutor">Null para jogar só com texto.</param>
        public Conversa(ILinguagem llm, Interprete interprete, Locutor locutor = null)
        {
            _llm = llm ?? throw new ArgumentNullException(nameof(llm));
            _interprete = interprete ?? throw new ArgumentNullException(nameof(interprete));
            _locutor = locutor;
        }

        public IReadOnlyList<Mensagem> Historico => _historico;

        /// <summary>Lembra uma conversa guardada, antes da primeira fala.</summary>
        public void Lembrar(IEnumerable<Mensagem> historico) => _historico.AddRange(historico);

        /// <summary>Cala a voz e mostra já o texto desta resposta. A LLM continua escrevendo, e o histórico fica inteiro. Entre respostas, não faz nada.</summary>
        public void Pular() => _falaDeAgora?.Pular();

        /// <param name="fala">O que o jogador disse, por voz ou texto. Null quando a IA fala primeiro.</param>
        /// <param name="direcao">Ordem do jogo para esta fala: fase, emoção, o que revelar. O jogador não vê.</param>
        /// <param name="tom">Voz desta fala; null usa a do intérprete.</param>
        /// <param name="aoFalar">Recebe cada frase quando ela começa a ser ouvida, ou quando fica pronta se não houver voz. Chamado na thread principal.</param>
        /// <param name="cancelar">Interrompe LLM, voz e áudio juntos. O histórico guarda só o que chegou a ser dito.</param>
        /// <param name="maxFrases">Limite só desta resposta; null usa o do intérprete. O espaço em tokens cresce junto.</param>
        /// <param name="prontas">Frases do jogo, ditas antes das da LLM e fora do limite. Ela escreve enquanto a primeira é falada.</param>
        /// <param name="semHistorico">Se houver, a LLM só lê isto: nem as instruções, nem a conversa, nem a fala. A direção só fica no histórico.</param>
        public async Task<Resposta> ResponderAsync(string fala, string direcao, Voz tom, Action<string> aoFalar, CancellationToken cancelar, int? maxFrases = null,
            IReadOnlyList<string> prontas = null, IReadOnlyList<Mensagem> semHistorico = null)
        {
            if (Interlocked.Exchange(ref _ocupada, 1) == 1) throw new InvalidOperationException("A IA ainda está respondendo.");
            try
            {
                return await ResponderUmaVezAsync(fala, direcao, tom ?? _interprete.Voz, aoFalar, maxFrases ?? _interprete.MaxFrases, prontas ?? Array.Empty<string>(), semHistorico, cancelar).ConfigureAwait(false);
            }
            finally
            {
                Volatile.Write(ref _ocupada, 0);
            }
        }

        private async Task<Resposta> ResponderUmaVezAsync(string fala, string direcao, Voz voz, Action<string> aoFalar, int maxFrases, IReadOnlyList<string> prontas,
            IReadOnlyList<Mensagem> semHistorico, CancellationToken cancelar)
        {
            var pedido = MontarPedido(fala, direcao);
            var lembrado = MontarPedido(Encurtar(fala), direcao);
            var mensagens = semHistorico ?? MontarMensagens(pedido, pedido.Length - lembrado.Length);
            var ditas = new List<string>();
            var aceitas = 0;
            // "Que horas eram? Dez da noite." é uma resposta só: o eco vai junto com a frase seguinte e não gasta o limite.
            var juntaEcos = maxFrases > _interprete.MaxFrases || prontas.Count > 0;
            var palavrasDaFala = new HashSet<string>(LeituraDaFala.Palavras(fala ?? ""));
            var eco = "";
            Exception erroDeVoz = null;
            var falando = Task.CompletedTask;
            // Sem voz, as frases saem da thread da rede; a tela só pode ser mexida na principal.
            var contexto = SynchronizationContext.Current;
            var pulavel = new FalaPulavel(_locutor);
            _falaDeAgora = pulavel;

            void Mostrar(string frase)
            {
                lock (ditas) ditas.Add(frase);
                if (aoFalar == null) return;
                if (contexto == null || contexto == SynchronizationContext.Current) aoFalar(frase);
                else contexto.Post(_ => aoFalar(frase), null);
            }

            async Task FalarDepoisDe(Task anterior, string frase, float pausa, CancellationToken parar)
            {
                await anterior.ConfigureAwait(false);
                if (_locutor == null || voz == null || erroDeVoz != null)
                {
                    parar.ThrowIfCancellationRequested();
                    Mostrar(frase);
                    return;
                }
                var mostrada = 0;
                void MostrarUmaVez() { if (Interlocked.Exchange(ref mostrada, 1) == 0) Mostrar(frase); }
                try
                {
                    await pulavel.DizerAsync(frase, voz, pausa, MostrarUmaVez, parar).ConfigureAwait(false);
                }
                catch (Exception e) when (!(e is OperationCanceledException))
                {
                    // Sem voz, o jogo segue por texto. Antes, deixa tocar o que já estava na fila, para as frases não trocarem de ordem.
                    erroDeVoz = e;
                    await _locutor.EsperarFimAsync(parar).ConfigureAwait(false);
                    MostrarUmaVez();
                }
            }

            using (pulavel)
            using (var tudo = CancellationTokenSource.CreateLinkedTokenSource(cancelar))
            {
                void Aceitar(string frase)
                {
                    if (aceitas == 0) frase = SemNomeNaFrente(frase);
                    if (frase.Length == 0 || aceitas >= maxFrases || !PodeSerDita(frase)) return;
                    if (juntaEcos && EhEco(frase, palavrasDaFala))
                    {
                        eco = frase;
                        return;
                    }
                    if (eco.Length > 0) frase = eco + " " + frase;
                    eco = "";
                    falando = FalarDepoisDe(falando, frase, aceitas == 0 && prontas.Count == 0 ? 0 : Locutor.PausaEntreFrases, tudo.Token);
                    aceitas++;
                }

                try
                {
                    for (var i = 0; i < prontas.Count; i++) falando = FalarDepoisDe(falando, prontas[i], i == 0 ? 0 : Locutor.PausaEntreFrases, tudo.Token);
                    for (var tentativa = 0; tentativa < Tentativas && aceitas == 0; tentativa++)
                    {
                        var separador = new SeparadorDeFrases();
                        await _llm.GerarAsync(mensagens, OpcoesDaTentativa(tentativa, maxFrases, semHistorico != null), pedaco =>
                        {
                            foreach (var frase in separador.Juntar(pedaco)) Aceitar(frase);
                            return aceitas < maxFrases;
                        }, tudo.Token).ConfigureAwait(false);

                        var resto = separador.Terminar();
                        // Frase cortada pelo limite de tokens só serve se for a única.
                        if (aceitas == 0 || SeparadorDeFrases.EstaCompleta(resto)) Aceitar(resto);
                        eco = "";
                    }

                    await falando.ConfigureAwait(false);
                    if (_locutor != null && aceitas + prontas.Count > 0) await _locutor.EsperarFimAsync(tudo.Token).ConfigureAwait(false);
                }
                catch (Exception e)
                {
                    tudo.Cancel();
                    _locutor?.Calar();
                    try { await falando.ConfigureAwait(false); }
                    catch (Exception) { /* É consequência do erro original, relançado abaixo. */ }
                    _locutor?.Calar(); // A fala podia estar escrevendo durante o primeiro.

                    Registrar(lembrado, ditas, foiInterrompida: e is OperationCanceledException);
                    throw;
                }
            }

            Registrar(lembrado, ditas, foiInterrompida: false);
            lock (ditas) return new Resposta(string.Join(" ", ditas), erroDeVoz);
        }

        private void Registrar(string pedido, List<string> ditas, bool foiInterrompida)
        {
            string texto;
            lock (ditas) texto = string.Join(" ", ditas);
            if (texto.Length > 0)
            {
                _historico.Add(new Mensagem(Autor.Jogador, pedido));
                _historico.Add(new Mensagem(Autor.Ia, texto));
                _semResposta = null;
            }
            // O que o jogador disse antes de interromper não se perde: vai junto com a próxima fala.
            else if (foiInterrompida) _semResposta = pedido;
        }

        private OpcoesDeGeracao OpcoesDaTentativa(int tentativa, int maxFrases, bool avulsa)
        {
            var g = _interprete.Geracao;
            return new OpcoesDeGeracao
            {
                Temperatura = g.Temperatura, TopP = g.TopP, MaxTokens = g.MaxTokens * Math.Max(maxFrases, _interprete.MaxFrases) / _interprete.MaxFrases, Gramatica = g.Gramatica,
                Semente = g.Semente + tentativa,
                // Outra memória: a da conversa continua pronta para a próxima fala.
                Avulsa = avulsa
            };
        }

        /// <summary>Pergunta de uma ou duas palavras, ou feita com as que o jogador acabou de usar.</summary>
        private static bool EhEco(string frase, HashSet<string> daFala)
        {
            if (!frase.EndsWith("?", StringComparison.Ordinal)) return false;
            var palavras = LeituraDaFala.Palavras(frase);
            return palavras.Length <= 2 || palavras.Count(daFala.Contains) >= palavras.Length * Eco;
        }

        /// <summary>Uma fala longa fica só com o começo, até uma palavra inteira.</summary>
        internal static string Encurtar(string fala)
        {
            if (fala == null || fala.Length <= LetrasLembradas) return fala;
            var fim = fala.LastIndexOf(' ', LetrasLembradas - 1);
            return fala.Substring(0, fim > 0 ? fim : LetrasLembradas) + "...";
        }

        /// <param name="reserva">Letras a deixar livres: as perguntas avulsas dividem a memória da LLM e já levaram a mesma fala longa.</param>
        private List<Mensagem> MontarMensagens(string pedido, int reserva)
        {
            var tamanho = _interprete.Instrucoes.Length + pedido.Length + reserva;
            foreach (var m in _historico) tamanho += m.Texto.Length;
            // Esquece um bloco de uma vez: cada corte faz a LLM reler a conversa inteira.
            if (tamanho > MaxCaracteres)
            {
                while (_historico.Count >= 2 && tamanho > MaxCaracteres * 3 / 4)
                {
                    tamanho -= _historico[0].Texto.Length + _historico[1].Texto.Length;
                    _historico.RemoveRange(0, 2);
                }
            }

            var mensagens = new List<Mensagem>(_historico.Count + 2) { new Mensagem(Autor.Sistema, _interprete.Instrucoes) };
            mensagens.AddRange(_historico);
            mensagens.Add(new Mensagem(Autor.Jogador, pedido));
            return mensagens;
        }

        private string MontarPedido(string fala, string direcao)
        {
            var linhas = new List<string>();
            if (_semResposta != null) linhas.Add(_semResposta);
            // Sem colchetes, o jogador não consegue se passar pela direção.
            if (!string.IsNullOrWhiteSpace(fala)) linhas.Add(QuemDisse(_interprete.Idioma, _interprete.Papel) + fala.Trim().Replace('[', '(').Replace(']', ')'));
            if (!string.IsNullOrWhiteSpace(direcao)) linhas.Add($"[{PalavraDirecao()}: {direcao.Trim()}]");
            if (linhas.Count == 0) throw new ArgumentException("Falta a fala do jogador ou a direção.");
            return string.Join("\n", linhas);
        }

        /// <summary>Só o que o jogador disse, sem a direção do jogo, que ele não pode ver. Null se ele não falou nesta mensagem.</summary>
        internal static string FalaDoJogador(string pedido)
        {
            foreach (Idioma idioma in Enum.GetValues(typeof(Idioma)))
                foreach (var ia in new[] { Papel.Juiz, Papel.Bandido })
                {
                    var disse = QuemDisse(idioma, ia);
                    if (!pedido.StartsWith(disse, StringComparison.Ordinal)) continue;
                    // A fala não tem colchetes: ver MontarPedido.
                    var direcao = pedido.IndexOf("\n[", StringComparison.Ordinal);
                    return pedido.Substring(disse.Length, (direcao < 0 ? pedido.Length : direcao) - disse.Length);
                }
            return null;
        }

        private static string QuemDisse(Idioma idioma, Papel ia)
        {
            var iaEhJuiz = ia == Papel.Juiz;
            switch (idioma)
            {
                case Idioma.Ingles: return iaEhJuiz ? "The defendant said: " : "The judge said: ";
                case Idioma.Espanhol: return iaEhJuiz ? "La parte acusada dijo: " : "El juez dijo: ";
                default: return iaEhJuiz ? "O réu disse: " : "O juiz disse: ";
            }
        }

        /// <summary>A palavra que as instruções do personagem devem usar para explicar as ordens do jogo.</summary>
        private string PalavraDirecao() =>
            _interprete.Idioma == Idioma.Ingles ? "DIRECTION" : _interprete.Idioma == Idioma.Espanhol ? "DIRECCIÓN" : "DIREÇÃO";

        private bool PodeSerDita(string frase) =>
            FiltroDePalavrao.PodeSerDita(frase, _interprete.PalavraoLivre) && frase.IndexOf(PalavraDirecao(), StringComparison.Ordinal) < 0;

        /// <summary>Tira o "Juiz:" que a LLM às vezes escreve antes da fala.</summary>
        private string SemNomeNaFrente(string frase)
        {
            var doisPontos = frase.IndexOf(':');
            if (doisPontos < 0) return frase;
            var antes = frase.Substring(0, doisPontos).Trim();
            foreach (var nome in new[] { _interprete.Nome, "Juiz", "Juíza", "Réu", "Bandido", "Judge", "Defendant", "Juez", "Jueza", "Acusado", "Parte acusada" })
                if (string.Equals(antes, nome, StringComparison.OrdinalIgnoreCase)) return frase.Substring(doisPontos + 1).Trim();
            return frase;
        }
    }
}
