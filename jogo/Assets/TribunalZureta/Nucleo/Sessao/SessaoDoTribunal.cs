using System;
using System.Collections.Generic;
using System.Linq;
using System.Text.RegularExpressions;
using System.Threading;
using System.Threading.Tasks;

namespace TribunalZureta
{
    /// <summary>
    /// O julgamento jogável com a IA de juiz: reconhece a fala do réu, aplica as regras do <see cref="Julgamento"/> e faz o juiz responder.
    /// Quem chama segue <see cref="Julgamento.Fase"/> e mostra eventos, pena e textos do narrador; aqui não há tela.
    /// Uma chamada por vez. Se uma for cancelada ou falhar antes de a fala valer, o julgamento não muda.
    /// </summary>
    public sealed partial class SessaoDoTribunal
    {
        private const int TentativasDeRegra = 4;
        private const double RegraRepetida = 0.6;
        // Todas as histórias aceitas, repetidas em cada resposta, acabariam não cabendo na memória da LLM.
        private const int HistoriasCitadas = 6;
        // Com mais perguntas do que isto, o juiz responde só estas e reclama do interrogatório.
        private const int PerguntasRespondidas = 3;

        private readonly ILinguagem _llm;
        private readonly Causa _causa;
        private readonly Func<string, FichaDoJuiz> _fichaDe;
        private readonly Func<Interprete, Conversa> _novaConversa;
        private readonly Func<string, Voz> _vozDe;
        private readonly Idioma _idioma;
        private readonly bool _palavraoLivre, _semFiltro;
        private readonly Reconhecedor _reconhecedor;
        private readonly PalavrasGastas _gastas;
        private readonly List<RespostaDoJuiz> _respostas = new List<RespostaDoJuiz>();

        private Interprete _interprete;
        private Conversa _conversa;
        private string _recurso;
        private bool _depoimentoLido;
        private int _semPalavras;

        /// <param name="fichaDe">Ficha pelo id do juiz: no recurso, entra outro.</param>
        /// <param name="novaConversa">Cria a conversa com ou sem voz; ver MotorDoJogo.NovaConversa.</param>
        /// <param name="vozDe">Voz pelo id do juiz, ou null para jogar só com texto.</param>
        /// <param name="semFiltro">Modo sem filtro: o juiz solta a língua, e o palavrão fica livre seja qual for a opção. Só a fala muda.</param>
        /// <param name="continuar">O que <see cref="Guardar"/> devolveu, ou null para começar.</param>
        public SessaoDoTribunal(Julgamento julgamento, ILinguagem llm, Causa causa, Func<string, FichaDoJuiz> fichaDe,
            Func<Interprete, Conversa> novaConversa, Idioma idioma, bool palavraoLivre, Func<string, Voz> vozDe = null, EstadoDaSessao continuar = null, bool semFiltro = false)
        {
            Julgamento = julgamento ?? throw new ArgumentNullException(nameof(julgamento));
            _llm = llm ?? throw new ArgumentNullException(nameof(llm));
            _causa = causa ?? throw new ArgumentNullException(nameof(causa));
            _fichaDe = fichaDe ?? throw new ArgumentNullException(nameof(fichaDe));
            _novaConversa = novaConversa ?? throw new ArgumentNullException(nameof(novaConversa));
            _vozDe = vozDe;
            _idioma = idioma;
            _semFiltro = semFiltro;
            _palavraoLivre = palavraoLivre || semFiltro;
            _reconhecedor = new Reconhecedor(llm, causa);
            _gastas = new PalavrasGastas(causa.Assunto);
            if (continuar != null) (_recurso, _depoimentoLido, _semPalavras) = (continuar.Recurso, continuar.DepoimentoLido, continuar.SemPalavras);
            if (continuar?.Respostas != null) _respostas.AddRange(continuar.Respostas);
            Sentar();
            if (continuar != null) _conversa.Lembrar(continuar.Conversa);
        }

        /// <summary>Cópia para o save, junto com <see cref="Julgamento.Diario"/>. Não chame enquanto o juiz responde.</summary>
        public EstadoDaSessao Guardar() =>
            new EstadoDaSessao { Conversa = _conversa.Historico.ToList(), Recurso = _recurso, DepoimentoLido = _depoimentoLido, SemPalavras = _semPalavras, Respostas = _respostas.ToList() };

        /// <summary>A última fala do juiz, ou null se ele ainda não falou.</summary>
        public string UltimaFala => _conversa.Historico.LastOrDefault(m => m.Autor == Autor.Ia)?.Texto;

        /// <summary>O que o juiz respondeu a cada fala, para <see cref="FalasMarcantes.Listar"/>.</summary>
        public IReadOnlyList<RespostaDoJuiz> Respostas => _respostas;

        public Julgamento Julgamento { get; }
        public FichaDoJuiz Juiz { get; private set; }

        /// <summary>O juiz lê a acusação e faz a primeira pergunta. O bordão de abertura e a narração vêm antes. Se ele inverteu as fases, já pede a defesa final.</summary>
        public Task<Resposta> AbrirAsync(Action<string> aoFalar, CancellationToken cancelar) =>
            SaudarAsync(Julgamento.Troca == TrocaDeFase.DefesaPrimeiro ? Momento.DefesaPrimeiro : Momento.Abertura, aoFalar, cancelar);

        /// <summary>Com as fases invertidas, a defesa final acabou e o interrogatório começa agora.</summary>
        public Task<Resposta> ComecarPerguntasAsync(Action<string> aoFalar, CancellationToken cancelar) => MomentoAsync(Momento.PerguntasDepois, aoFalar, cancelar);

        /// <summary>O juiz comenta um de <see cref="Julgamento.Eventos"/>. O depoimento e a testemunha oculta são lidos pelo jogo antes.</summary>
        public Task<Resposta> ComentarAsync(EventoDoRoteiro evento, Action<string> aoFalar, CancellationToken cancelar)
        {
            switch (evento.Tipo)
            {
                case TipoDeEvento.Prova:
                    var prova = _causa.Caso.ProvaDe(evento);
                    return MomentoAsync(Momento.Prova, aoFalar, cancelar, ("nome", prova.Nome), ("acusacao", prova.Acusacao));
                case TipoDeEvento.Assunto:
                    return MomentoAsync(Momento.Assunto, aoFalar, cancelar, ("pergunta", _causa.Caso.PerguntaDe(evento)));
                case TipoDeEvento.Depoimento:
                    _depoimentoLido = true;
                    return MomentoAsync(Momento.Depoimento, aoFalar, cancelar);
                default:
                    return MomentoAsync(Momento.Oculta, aoFalar, cancelar);
            }
        }

        /// <summary>Voz do juiz nas próximas falas, como a de quem está sob pressão; null é a de sempre.</summary>
        public Voz Tom { get; set; }

        /// <summary>Uma fala do réu, do reconhecimento à resposta do juiz.</summary>
        /// <param name="aoJulgar">Chamado quando o efeito já vale e o juiz ainda não respondeu: hora de atualizar a tela e a expressão dele.</param>
        public async Task<Lance> ResponderAsync(string fala, Action<Lance> aoJulgar, Action<string> aoFalar, CancellationToken cancelar)
        {
            if (string.IsNullOrWhiteSpace(fala)) throw new ArgumentException("Fala vazia.", nameof(fala));
            var naSegunda = Julgamento.Fase == Fase.SegundaInstancia;
            // Tudo o que pode falhar vem antes de mexer no julgamento. A reação depende do lance; se ela falhar, o juiz fica indiferente.
            var leitura = await _reconhecedor.LerAsync(fala, Julgamento.OcultaDepos, cancelar);
            var jogada = leitura.Jogada;
            var soPesca = leitura.Resto.Length == 0;
            var (perguntas, quais) = soPesca ? (0, Array.Empty<string>()) : await AcharPerguntasAsync(leitura.Resto, cancelar);
            var (usada, quebrada) = await ConferirRegrasAsync(fala, cancelar);
            // A regra do juiz só toma o lugar de uma fala sem efeito fixo: a boa jogada sempre vale.
            Citacao citacao = null;
            if (usada != null && !soPesca && (jogada == Jogada.CitarArtigo || jogada == Jogada.Improvisar || !Julgamento.JaApareceu(jogada))) (jogada, citacao) = (Jogada.CitarArtigo, new Citacao(null, null, true, usada));
            else if (jogada == Jogada.CitarArtigo) citacao = await _reconhecedor.CitacaoAsync(fala, cancelar);

            var acao = Julgamento.Acoes;
            var lance = Julgamento.Jogar(fala, jogada, citacao, quebrada);
            var reacao = ReacaoDoJuiz.Indiferente;
            if (lance.PedeReacao && soPesca) Julgamento.Reagir(reacao);
            else if (lance.PedeReacao)
            {
                try { reacao = await _reconhecedor.ReacaoAsync(lance, Juiz, cancelar); }
                catch (FalhaDeMotorException) { }
                finally { Julgamento.Reagir(reacao); }
            }
            aoJulgar?.Invoke(lance);
            var recusas = leitura.Pescas.Select(Recusar).ToList();
            var resposta = soPesca ? await RecusarAsync(lance, recusas, aoFalar, cancelar)
                : await DizerAsync(leitura.Resto, Direcao(lance, reacao, naSegunda, leitura.Resto, perguntas, quais, recusas.Count > 0), aoFalar, cancelar, maxFrases: perguntas > 1 ? FrasesPara(perguntas) : (int?)null, prontas: recusas);
            _respostas.Add(new RespostaDoJuiz { Acao = acao, Texto = resposta.Texto });
            return lance;
        }

        private string Recusar(Pesca pesca)
        {
            var frases = _causa.Textos.Perguntas.Recusas[pesca];
            return frases[Julgamento.Fala % frases.Count];
        }

        /// <summary>
        /// O réu só pediu a resposta do caso. O jogo recusa com uma frase pronta, e a seguinte a LLM escreve sem ver o caso nem o pedido:
        /// ela não sabe a resposta, mas os palpites dela acertavam.
        /// </summary>
        private Task<Resposta> RecusarAsync(Lance lance, IReadOnlyList<string> recusas, Action<string> aoFalar, CancellationToken cancelar)
        {
            var textos = _causa.Textos;
            var direcao = _causa.Preencher(textos.Complementos["recusou"]);
            var cobrancas = Cobrancas(lance);
            if (lance.Direcao == TribunalZureta.Direcao.FingirQueSegueAsRegras) cobrancas = " " + _causa.Preencher(textos.Direcoes[lance.Direcao.ToString()]) + cobrancas;
            // Se há algo a cobrar, ele fala do jeito de sempre, mas continua sem ver o pedido.
            if (cobrancas.Length > 0) return DizerAsync(null, direcao + cobrancas + textos.Complementos["fim"], aoFalar, cancelar, maxFrases: 1, prontas: recusas);
            var coisas = textos.Perguntas.CoisasDaSala;
            var mensagens = new[]
            {
                new Mensagem(Autor.Sistema, _causa.Preencher(textos.Perguntas.DepoisDaRecusa, ("juiz", Juiz.Nome), ("cargo", Juiz.Cargo), ("ficha", Juiz.Ficha))),
                new Mensagem(Autor.Jogador, _causa.Preencher(textos.Perguntas.PedidoDepoisDaRecusa, ("coisa", coisas[(Julgamento.Fala + Juiz.Nome.Length) % coisas.Count])))
            };
            return DizerAsync(null, direcao, aoFalar, cancelar, maxFrases: 1, prontas: recusas, semHistorico: mensagens);
        }

        /// <summary>Quando <see cref="Julgamento.PodeInventarRegra"/>: a LLM cria a regra, o jogo guarda e o juiz anuncia.</summary>
        /// <returns>Null se nenhuma tentativa serviu: o juiz não diz nada, e a partida segue.</returns>
        public async Task<RegraInventada> InventarRegraAsync(Action<string> aoFalar, CancellationToken cancelar)
        {
            var regra = await CriarRegraAsync(cancelar);
            if (regra == null) return null;
            // O número que ele der à regra não é de um artigo do regulamento.
            await DizerAsync(null, _causa.Preencher(_causa.Textos.Momentos[Momento.RegraNova.ToString()], ("regra", regra.Texto)), aoFalar, cancelar, citaArtigos: false);
            return regra;
        }

        /// <summary>O réu abriu o regulamento.</summary>
        public Task<Resposta> ConsultarAsync(Action<string> aoFalar, CancellationToken cancelar) => RepreenderAsync(Julgamento.ConsultarRegulamento(), aoFalar, cancelar);

        /// <summary>O réu ficou calado. Se a paciência acabar, a fase muda: siga com <see cref="EncerrarAsync"/>.</summary>
        public Task<Resposta> CobrarAsync(Action<string> aoFalar, CancellationToken cancelar) => RepreenderAsync(Julgamento.Silenciar(), aoFalar, cancelar);

        public Task<Resposta> PedirDefesaFinalAsync(Action<string> aoFalar, CancellationToken cancelar) =>
            MomentoAsync(Julgamento.Troca == TrocaDeFase.CortarPerguntas ? Momento.CortarPerguntas : Momento.DefesaFinal, aoFalar, cancelar);

        /// <summary>Quando <see cref="Julgamento.DispensouDefesaFinal"/>: antes da sentença, o juiz avisa que vai direto a ela.</summary>
        public Task<Resposta> DispensarDefesaAsync(Action<string> aoFalar, CancellationToken cancelar) =>
            MomentoAsync(Julgamento.Troca == TrocaDeFase.PularDefesa ? Momento.PularDefesa : Momento.DefesaJaOuvida, aoFalar, cancelar);

        /// <summary>O juiz perdeu a paciência e cortou o que faltava.</summary>
        public Task<Resposta> EncerrarAsync(Action<string> aoFalar, CancellationToken cancelar) => MomentoAsync(Momento.Encerrar, aoFalar, cancelar);

        /// <summary>A defesa final que o juiz não quer mais ouvir. Depois dela vem a sentença.</summary>
        public Task<Resposta> RecusarDefesaAsync(string fala, Action<string> aoFalar, CancellationToken cancelar) =>
            DizerAsync(fala, _causa.Preencher(_causa.Textos.Direcoes[Julgamento.RecusarDefesa().ToString()]), aoFalar, cancelar);

        /// <summary>O juiz comenta a pena, que a tela já mostrou. O bordão de sentença vem depois.</summary>
        public Task<Resposta> ComentarSentencaAsync(Action<string> aoFalar, CancellationToken cancelar) =>
            DizerAsync(null, _causa.Preencher(_causa.Textos.Momentos[Momento.Sentenca.ToString()], ("pena", _causa.Preencher(_causa.Textos.Penas[Julgamento.Pena.Value]))) + Citacao(), aoFalar, cancelar);

        /// <summary>Leva a causa a outro juiz.</summary>
        /// <returns>O resumo que o narrador lê antes de o novo juiz falar.</returns>
        public async Task<string> RecorrerAsync(Recurso recurso, CancellationToken cancelar)
        {
            var anterior = Juiz.Nome;
            var pena = Julgamento.Pena.Value;
            var resumo = await ResumirAsync(anterior, pena, cancelar);
            Julgamento.Recorrer(recurso);
            _recurso = _causa.Preencher(_causa.Textos.SegundaInstancia,
                ("anterior", anterior), ("resumo", resumo), ("pena", _causa.Preencher(_causa.Textos.Penas[pena])), ("recurso", _causa.Textos.Recursos[recurso]));
            Sentar();
            return resumo;
        }

        /// <summary>O novo juiz, depois do bordão dele, comenta a sentença do colega.</summary>
        public Task<Resposta> AssumirRecursoAsync(Action<string> aoFalar, CancellationToken cancelar) =>
            SaudarAsync(Momento.AssumirRecurso, aoFalar, cancelar, ("anterior", _fichaDe(Julgamento.JuizAnterior.Id).Nome));

        /// <summary>Uma tentativa na Pena Suprema.</summary>
        public async Task<RespostaADesculpa> PedirDesculpaAsync(string fala, Action<string> aoFalar, CancellationToken cancelar)
        {
            var resposta = Julgamento.PedirDesculpa(fala);
            var momento = resposta == RespostaADesculpa.Aceita ? Momento.AceitarDesculpa
                : resposta == RespostaADesculpa.RecusadaPorOfensa ? Momento.RecusarDesculpaComOfensa
                : resposta == RespostaADesculpa.RecusadaPorSerCurtaOuRepetida ? Momento.RecusarDesculpaCurta : Momento.RecusarDesculpa;
            await DizerAsync(fala, _causa.Preencher(_causa.Textos.Momentos[momento.ToString()]), aoFalar, cancelar);
            return resposta;
        }

        private void Sentar()
        {
            var id = Julgamento.Juiz.Id;
            Tom = null;
            Juiz = _fichaDe(id);
            _interprete = new Interprete { Nome = Juiz.Nome, Papel = Papel.Juiz, Idioma = _idioma, PalavraoLivre = _palavraoLivre, Voz = _vozDe?.Invoke(id) };
            AtualizarInstrucoes();
            _conversa = _novaConversa(_interprete);
        }

        private void AtualizarInstrucoes() =>
            _interprete.Instrucoes = _causa.Instrucoes(Juiz, Julgamento.Juiz.Id, _palavraoLivre, _depoimentoLido || _recurso != null, Julgamento.OcultaDepos, _recurso, Julgamento.RegrasInventadas, _semFiltro);

        private Task<Resposta> MomentoAsync(Momento momento, Action<string> aoFalar, CancellationToken cancelar, params (string, string)[] extras) =>
            DizerAsync(null, _causa.Preencher(_causa.Textos.Momentos[momento.ToString()], extras), aoFalar, cancelar);

        private Task<Resposta> RepreenderAsync(Lance lance, Action<string> aoFalar, CancellationToken cancelar) =>
            DizerAsync(null, Direcao(lance, ReacaoDoJuiz.Indiferente, false, null), aoFalar, cancelar);

        // Se a contagem falhar, o juiz responde como a uma fala comum.
        private async Task<(int, IReadOnlyList<string>)> AcharPerguntasAsync(string fala, CancellationToken cancelar)
        {
            try { return await _reconhecedor.PerguntasAsync(fala, cancelar); }
            catch (FalhaDeMotorException) { return (0, Array.Empty<string>()); }
        }

        // Se a pergunta falhar, o juiz deixa passar: a partida não para por causa de uma regra dele.
        private async Task<(int? usada, int? quebrada)> ConferirRegrasAsync(string fala, CancellationToken cancelar)
        {
            if (Julgamento.RegrasInventadas.Count == 0) return (null, null);
            try { return await _reconhecedor.RegraAsync(fala, Julgamento.RegrasInventadas, cancelar); }
            catch (FalhaDeMotorException) { return (null, null); }
        }

        private async Task<RegraInventada> CriarRegraAsync(CancellationToken cancelar)
        {
            var t = _causa.Textos.Regra;
            var antigas = Julgamento.RegrasInventadas.Select(r => r.Texto).ToList();
            var ultima = _conversa.Historico.LastOrDefault(m => m.Autor == Autor.Jogador && !m.Texto.StartsWith("[", StringComparison.Ordinal))?.Texto.Split('\n')[0];
            var mensagens = new[]
            {
                new Mensagem(Autor.Sistema, _causa.Preencher(t.Inventar, ("juiz", Juiz.Nome), ("cargo", Juiz.Cargo), ("ficha", Juiz.Ficha),
                    ("jaInventadas", antigas.Count == 0 ? "" : _causa.Preencher(t.JaInventadas, ("regras", string.Join(" / ", antigas)))))),
                new Mensagem(Autor.Jogador, _causa.Preencher(t.Pedido, ("fala", ultima ?? t.AindaNaoFalou)))
            };
            for (var tentativa = 0; tentativa < TentativasDeRegra; tentativa++)
            {
                var texto = "";
                try
                {
                    await _llm.GerarAsync(mensagens, new OpcoesDeGeracao { Temperatura = 0.9f, TopP = 0.95f, MaxTokens = 60, Avulsa = true },
                        pedaco => { texto += pedaco; return true; }, cancelar);
                }
                catch (FalhaDeMotorException) { return null; }
                var palavras = LeituraDaFala.Palavras(texto);
                if (Regex.IsMatch(texto, t.Proibido, RegexOptions.IgnoreCase) || antigas.Any(a => LeituraDaFala.Semelhanca(LeituraDaFala.Palavras(a), palavras) > RegraRepetida)) continue;
                var regra = Julgamento.InventarRegra(texto);
                if (regra != null) return regra;
            }
            return null;
        }

        private async Task<Resposta> DizerAsync(string fala, string direcao, Action<string> aoFalar, CancellationToken cancelar, bool citaArtigos = true, int? maxFrases = null,
            IReadOnlyList<string> prontas = null, IReadOnlyList<Mensagem> semHistorico = null)
        {
            AtualizarInstrucoes();
            var gastas = _gastas.Achar(_conversa.Historico.Where(m => m.Autor == Autor.Ia).Select(m => m.Texto).ToList(), fala);
            if (gastas.Count > 0 && _causa.Textos.Complementos.TryGetValue("gastas", out var modelo))
                direcao += _causa.Preencher(modelo, ("palavras", string.Join(", ", gastas)));
            var resposta = await _conversa.ResponderAsync(fala, direcao, Tom, aoFalar, cancelar, maxFrases, prontas, semHistorico);
            if (resposta.Texto.Length == 0)
            {
                // Nada passou no filtro: o juiz diz algo pronto, para a partida não parar.
                var reservas = _causa.Textos.SemPalavras;
                resposta = new Resposta(reservas[_semPalavras++ % reservas.Count], resposta.ErroDeVoz);
                aoFalar?.Invoke(resposta.Texto);
            }
            if (citaArtigos) Julgamento.OuvirJuiz(resposta.Texto);
            return resposta;
        }

        private string Direcao(Lance lance, ReacaoDoJuiz reacao, bool naSegunda, string fala, int perguntas = 0, IReadOnlyList<string> quais = null, bool recusou = false)
        {
            var textos = _causa.Textos;
            var extras = textos.Complementos;

            var chave = lance.PedeReacao ? $"{lance.Direcao}.{reacao}" : lance.Direcao.ToString();
            var modelo = naSegunda && extras.TryGetValue("SegundaInstancia." + chave, out var outro) ? outro
                : (perguntas > 1 || recusou && perguntas > 0) && extras.TryGetValue("VariasPerguntas." + chave, out var semPergunta) ? semPergunta : textos.Direcoes[chave];
            var direcao = _causa.Preencher(modelo, lance.RegraUsada != null ? DaRegra(lance.RegraUsada) : Do(lance.Artigo));

            if (lance.ErrouONumero) direcao += _causa.Preencher(extras["errouONumero"], Do(lance.Artigo));
            // O artigo que ele citaria por conta própria tomaria o lugar de uma resposta.
            if (lance.ArtigoSugerido != null && perguntas < 2) direcao += _causa.Preencher(extras["citar"], Do(lance.ArtigoSugerido));
            direcao += Cobrancas(lance);
            // A história aceita agora já está na direção.
            var antigas = Julgamento.HistoriasAceitas.Where(h => h != lance.Fala).Reverse().Take(HistoriasCitadas).Reverse().Select(Conversa.Encurtar).ToList();
            if (antigas.Count > 0) direcao += _causa.Preencher(extras["aceitas"], ("historias", string.Join(" / ", antigas).Replace('[', '(').Replace(']', ')')));
            if (Julgamento.QuaseSemPaciencia) direcao += extras["seco"];
            if (lance.Adiantada != null) direcao += extras["adiantou"];
            // Só a melhor jogada vale. A outra, se houver, o juiz comenta sem confirmar, e o réu ainda pode usar depois.
            if (lance.BoaJogada && SeparadorDeFrases.Dividir(fala).Count > 1) direcao += extras["outroPonto"];
            // Sem este lembrete, a pergunta que sobrou ficava sem resposta.
            if (recusou && perguntas == 1) return direcao + _causa.Preencher(extras["umaPergunta"], ("quais", Listar(quais)));
            if (perguntas < 2) return direcao + extras["fim"];
            return direcao + _causa.Preencher(extras[perguntas > PerguntasRespondidas ? "muitasPerguntas" : "variasPerguntas"], ("quantas", perguntas.ToString()), ("frases", FrasesPara(perguntas).ToString()), ("quais", Listar(quais)));
        }

        /// <summary>O que o juiz reclama além de responder.</summary>
        private string Cobrancas(Lance lance)
        {
            var extras = _causa.Textos.Complementos;
            var texto = "";
            if (lance.Infracao != null) texto += _causa.Preencher(extras["infracao"], Do(lance.Infracao));
            if (lance.RegraQuebrada != null) texto += _causa.Preencher(extras[lance.RegraQuebrada.Cobrancas > 1 ? "quebrouRegra" : "quebrouRegraAviso"], DaRegra(lance.RegraQuebrada));
            if (lance.Palavrao) texto += extras[_palavraoLivre ? "palavraoLivre" : "palavrao"];
            return texto;
        }

        private (string, string)[] Do(int? artigo) => artigo == null ? Array.Empty<(string, string)>()
            : new[] { ("artigo", artigo.Value.ToString()), ("textoDoArtigo", Regulamento.Existe(artigo.Value) ? _causa.Artigo(artigo.Value) : "") };

        private static (string, string)[] DaRegra(RegraInventada regra) => new[] { ("regra", regra.Texto) };

        // Uma para cada resposta e mais uma, para a pergunta ou a reclamação dele. Com sobra, a LLM repetia as respostas.
        private static int FrasesPara(int perguntas) => Math.Min(perguntas, PerguntasRespondidas) + 1;

        /// <summary>As perguntas que o juiz deve responder. Sem números: ele os repetia na resposta. Vazio se só se sabe quantas são.</summary>
        private static string Listar(IReadOnlyList<string> perguntas) => perguntas.Count == 0 ? ""
            : " " + string.Join(" / ", perguntas.Take(PerguntasRespondidas).Select(p => Conversa.Encurtar(p).Replace('[', '(').Replace(']', ')')));

        /// <summary>A LLM só costura fatos que o jogo registrou; juiz e pena entram prontos no fim.</summary>
        private async Task<string> ResumirAsync(string anterior, Pena pena, CancellationToken cancelar)
        {
            var t = _causa.Textos.Resumo;
            var fatos = Julgamento.FatosParaResumo();
            var confessou = fatos.Any(f => f.Jogada == Jogada.ContarSegredo || f.Jogada == Jogada.PedirDesculpa);
            var fim = _causa.Preencher(t.Fim, ("juiz", anterior), ("pena", _causa.Preencher(t.Penas[pena])));

            string Fato(Lance f) =>
                f.Jogada == Jogada.Ofender || f.Palavrao ? t.FatoOfensa
                : f.Jogada == Jogada.CitarArtigo && f.Artigo != null ? t.FatoComArtigo.Replace("{artigo}", f.Artigo.ToString())
                : _causa.Preencher(t.FatoComFala, ("feito", t.Feitos[f.Jogada.Value]), ("fala", Conversa.Encurtar(f.Fala)));

            var mensagens = new[]
            {
                new Mensagem(Autor.Sistema, _causa.Preencher(t.Instrucoes, ("confissao", confessou ? "" : t.NaoConfessou))),
                new Mensagem(Autor.Jogador, _causa.Preencher(t.Pedido, ("fatos", string.Join("\n", fatos.Select(Fato)))))
            };
            for (var tentativa = 0; tentativa < 3 && fatos.Count > 0; tentativa++)
            {
                var texto = "";
                try
                {
                    await _llm.GerarAsync(mensagens, new OpcoesDeGeracao { Temperatura = 0.3f, MaxTokens = 140, Semente = tentativa, Avulsa = true },
                        pedaco => { texto += pedaco; return true; }, cancelar);
                }
                catch (FalhaDeMotorException) { break; }
                texto = Regex.Replace(texto, @"\s+", " ").Trim().Trim('"');
                texto = texto.Substring(0, texto.LastIndexOf('.') + 1); // descarta frase cortada
                if (texto.Length > 0 && FiltroDePalavrao.PodeSerDita(texto, false) && (confessou || !Regex.IsMatch(texto, t.Proibido, RegexOptions.IgnoreCase))) return texto + " " + fim;
            }
            return t.Reserva + " " + fim;
        }
    }
}
