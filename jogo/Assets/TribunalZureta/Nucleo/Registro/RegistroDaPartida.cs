using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using Newtonsoft.Json;

namespace TribunalZureta
{
    /// <summary>
    /// Uma partida contada do começo ao fim, para analisar depois de jogar. As regras são jogadas de novo a partir do
    /// <see cref="DiarioDoJulgamento"/>; tempos e falas do juiz vêm das <see cref="Anotacoes"/>.
    /// Mostra o lado da testemunha oculta e a prova falsa: nenhuma tela pode usar isto.
    /// </summary>
    public sealed class RegistroDaPartida
    {
        /// <summary>Suba ao tirar ou mudar o sentido de um campo. Campo novo não precisa.</summary>
        public const int FormatoAtual = 1;

        /// <summary>Separa, no arquivo, o texto para gente das linhas para scripts. Aparece uma vez só, sozinha na linha.</summary>
        public const string Marca = "=== DADOS PARA SCRIPTS ===";

        public sealed class RegrasUsadas
        {
            public int Falas { get; set; }
            /// <summary>O limite desta partida e o normal do caso. O primeiro é menor se o réu já perdeu este caso.</summary>
            public double Absolve { get; set; }
            public double? AbsolveNormal { get; set; }
            public double Minima { get; set; }
            public double Maxima { get; set; }
            public bool TemPenaSuprema { get; set; }
        }

        public int Formato { get; set; } = FormatoAtual;
        public string Id { get; set; }
        public string VersaoDoJogo { get; set; }

        /// <summary>Código do idioma em que a IA julgou.</summary>
        public string Idioma { get; set; }
        public string CasoId { get; set; }
        public string NomeDoCaso { get; set; }

        /// <summary>O papel do jogador.</summary>
        public Papel Papel { get; set; }
        public string JuizId { get; set; }
        public string NomeDoJuiz { get; set; }

        /// <summary>Null se não houve recurso.</summary>
        public string JuizDoRecursoId { get; set; }
        public string NomeDoJuizDoRecurso { get; set; }

        /// <summary>De que lado a testemunha oculta estava, em relação ao jogador. O jogo nunca conta.</summary>
        public LadoDaTestemunha? LadoDaOculta { get; set; }
        public int? TestemunhaOculta { get; set; }

        public int PartidasAntes { get; set; }
        public bool JaVencido { get; set; }
        public RegrasUsadas Regras { get; set; }
        public List<SessaoJogada> Sessoes { get; set; }

        /// <summary>Falso se o jogador saiu no meio, ou se a partida ainda está acontecendo.</summary>
        public bool Terminada { get; set; }

        /// <summary>Onde a partida está.</summary>
        public Fase Fase { get; set; }
        public int NaFase { get; set; }

        /// <summary>Falas do réu na primeira instância, com a defesa final.</summary>
        public int Falas { get; set; }
        public int FalasNoRecurso { get; set; }
        public TrocaDeFase? Troca { get; set; }

        /// <summary>A primeira sentença e a que vale agora, depois do recurso.</summary>
        public Pena? PrimeiraPena { get; set; }
        public Pena? Pena { get; set; }

        /// <summary>Primeira fala em que o total chegou ao limite de absolver. Null se nunca chegou na primeira instância.</summary>
        public int? PassouDoLimiteNaFala { get; set; }

        /// <summary>Fala a partir da qual o total não caiu mais do limite, até a primeira sentença. A mesma conta de scripts/equilibrio.</summary>
        public int? GanhaNaFala { get; set; }
        public bool EncerrouPorPaciencia { get; set; }
        public bool EncerrouNoRecurso { get; set; }

        [JsonIgnore] public List<LinhaDoRegistro> Linhas { get; private set; } = new List<LinhaDoRegistro>();

        [JsonIgnore] public double SegundosJogados => Sessoes.Sum(s => s.Segundos);

        /// <summary>Não mexe em nada do que recebe: pode rodar fora da thread principal.</summary>
        /// <exception cref="InvalidOperationException">O diário não combina com as regras.</exception>
        public static RegistroDaPartida Montar(RegrasDoTribunal regras, DiarioDoJulgamento diario, TextosDoCaso caso, Anotacoes anotacoes) =>
            new Montador(regras, diario, caso, anotacoes).Montar();

        /// <summary>O arquivo inteiro: o texto para gente, a <see cref="Marca"/> e um objeto JSON por linha, com o resumo da partida no primeiro.</summary>
        public string Escrever()
        {
            var texto = new StringWriter { NewLine = "\n" };
            TextoDoRegistro.Escrever(this, texto);
            texto.WriteLine();
            texto.WriteLine(Marca);
            texto.WriteLine(Json.EscreverLinha(this));
            foreach (var linha in Linhas) texto.WriteLine(Json.EscreverLinha(linha));
            return texto.ToString();
        }

        /// <exception cref="FormatException">Não é um registro, está cortado ou é de um jogo mais novo.</exception>
        public static RegistroDaPartida Ler(string arquivo)
        {
            var linhas = arquivo.Split('\n').Select(l => l.TrimEnd('\r')).ToList();
            var marca = linhas.IndexOf(Marca);
            if (marca < 0 || marca + 1 >= linhas.Count) throw new FormatException("O arquivo não é um registro de partida.");
            try
            {
                var registro = Json.Ler<RegistroDaPartida>(linhas[marca + 1]);
                if (registro?.Id == null || registro.Sessoes == null) throw new FormatException("Registro sem o resumo da partida.");
                if (registro.Formato > FormatoAtual) throw new FormatException("O registro é de um jogo mais novo.");
                registro.Linhas = linhas.Skip(marca + 2).Where(l => l.Length > 0).Select(Json.Ler<LinhaDoRegistro>).ToList();
                return registro;
            }
            catch (JsonException e)
            {
                throw new FormatException("O registro está estragado.", e);
            }
        }

        /// <summary>
        /// Passa adiante o que só a cena anterior viu, para quem continua a partida em outro dia.
        /// O arquivo pode estar à frente do save: o que veio depois do ponto guardado não vale mais.
        /// </summary>
        /// <param name="acoes">O <see cref="Julgamento.Acoes"/> de onde a partida continua.</param>
        public void Lembrar(Anotacoes anotacoes, int acoes)
        {
            anotacoes.Sessoes.InsertRange(0, Sessoes);
            anotacoes.Reu.InsertRange(0, Linhas.Where(l => l.Segundos != null && l.Por != null && l.Acao < acoes)
                .Select(l => new VezDoReu { Acao = l.Acao.Value, Segundos = l.Segundos.Value, Por = l.Por.Value, Texto = l.Texto }));
            anotacoes.Juiz.InsertRange(0, Linhas.Select(l => l.Juiz).Where(f => f != null && (f.Responde ? f.Acao < acoes : f.Acao <= acoes)));
        }

        /// <summary>Joga o diário de novo e anota o que cada passo mudou.</summary>
        private sealed class Montador
        {
            private readonly RegrasDoTribunal _regras;
            private readonly DiarioDoJulgamento _diario;
            private readonly TextosDoCaso _caso;
            private readonly Anotacoes _cena;
            private readonly RegistroDaPartida _r;

            private Julgamento _j;
            private Medidas _medidas;
            private (Fase Fase, int Fala, int Total, bool Encerrou, bool Recorreu) _antes;
            private int _acao, _eventos, _fala;
            private Pena? _pena;

            public Montador(RegrasDoTribunal regras, DiarioDoJulgamento diario, TextosDoCaso caso, Anotacoes cena)
            {
                (_regras, _diario, _caso, _cena) = (regras, diario, caso, cena);
                var oculta = diario.Depoimento == null ? null : DepoimentoOculto.Todos.First(d => d.Id == diario.Depoimento);
                _r = new RegistroDaPartida
                {
                    Id = diario.Id, VersaoDoJogo = cena.VersaoDoJogo, Idioma = cena.Idioma, CasoId = diario.CasoId, NomeDoCaso = cena.NomeDoCaso,
                    Papel = diario.Papel, JuizId = diario.JuizId, NomeDoJuiz = Nome(diario.JuizId),
                    LadoDaOculta = oculta?.Lado, TestemunhaOculta = oculta?.Testemunha,
                    PartidasAntes = cena.PartidasAntes, JaVencido = cena.JaVencido, Sessoes = cena.Sessoes
                };
            }

            private string Nome(string id) => _cena.Nomes != null && _cena.Nomes.TryGetValue(id, out var nome) ? nome : id;

            public RegistroDaPartida Montar()
            {
                LinhaDoRegistro esperando = null;
                foreach (var (j, passo, lance, desculpa) in Julgamento.Rever(_regras, _diario))
                {
                    _j = j;
                    if (passo == null) Concluir(null);
                    else if (passo.Tipo == TipoDePasso.Reagir)
                    {
                        esperando.Reacao = passo.Reacao;
                        Concluir(esperando);
                    }
                    else if (Julgamento.EhAcao(passo.Tipo))
                    {
                        var linha = Descrever(passo, lance, desculpa);
                        _r.Linhas.Add(linha);
                        // O efeito só sai inteiro depois da reação, que é o próximo passo.
                        if (lance?.PedeReacao == true) esperando = linha;
                        else Concluir(linha);
                    }
                }

                _r.Regras = new RegrasUsadas
                {
                    Falas = _regras.Balanco.Falas, Absolve = _j.Absolve, AbsolveNormal = _regras.Limite(_diario.CasoId), Minima = _regras.Balanco.Minima, Maxima = _regras.Balanco.Maxima,
                    TemPenaSuprema = _regras.TemPenaSuprema(_diario.CasoId)
                };
                (_r.Fase, _r.NaFase, _r.Troca, _r.Pena) = (_j.Fase, _j.Fala, _j.Troca, _j.Pena);
                _r.Terminada = _j.Fase == Fase.Encerrado;
                _r.PrimeiraPena = _j.PenaAntesDoRecurso ?? _j.Pena;
                if (_j.JuizAnterior != null) (_r.JuizDoRecursoId, _r.NomeDoJuizDoRecurso) = (_j.Juiz.Id, Nome(_j.Juiz.Id));
                return _r;
            }

            private LinhaDoRegistro Descrever(Passo passo, Lance lance, RespostaADesculpa? desculpa)
            {
                var linha = new LinhaDoRegistro { Acao = _acao, Fase = _antes.Fase, Antes = _medidas };
                switch (passo.Tipo)
                {
                    case TipoDePasso.Jogar:
                        linha.Tipo = TipoDeLinha.Fala;
                        linha.Fala = ++_fala;
                        if (_antes.Fase == Fase.SegundaInstancia) _r.FalasNoRecurso++;
                        else _r.Falas++;
                        (linha.NaFase, linha.DaFase) = (_antes.Fala, _antes.Total);
                        Ouvir(linha, passo.Fala);
                        linha.Jogada = lance.Jogada;
                        linha.Adiantada = lance.Adiantada;
                        linha.JaApareceu = JaApareceu(lance.Adiantada ?? lance.Jogada.Value);
                        linha.BoaJogada = lance.BoaJogada;
                        linha.Infracao = lance.Infracao;
                        linha.Palavrao = lance.Palavrao;
                        linha.RegraQuebrada = lance.RegraQuebrada?.Texto;
                        linha.RegraUsada = lance.RegraUsada?.Texto;
                        break;
                    case TipoDePasso.Consultar:
                        linha.Tipo = TipoDeLinha.Consulta;
                        break;
                    case TipoDePasso.Silenciar:
                        linha.Tipo = TipoDeLinha.Silencio;
                        break;
                    case TipoDePasso.InventarRegra:
                        linha.Tipo = TipoDeLinha.RegraInventada;
                        linha.Texto = passo.Fala;
                        break;
                    case TipoDePasso.RecusarDefesa:
                        linha.Tipo = TipoDeLinha.DefesaRecusada;
                        Ouvir(linha, passo.Fala);
                        break;
                    case TipoDePasso.AceitarPena:
                        linha.Tipo = TipoDeLinha.AceitouAPena;
                        break;
                    case TipoDePasso.Recorrer:
                        linha.Tipo = TipoDeLinha.Recorreu;
                        (linha.Recurso, linha.JuizId) = (passo.Recurso, _j.Juiz.Id);
                        break;
                    default:
                        linha.Tipo = TipoDeLinha.Desculpa;
                        linha.NaFase = _antes.Fala;
                        linha.Desculpa = desculpa;
                        Ouvir(linha, passo.Fala);
                        break;
                }
                if (lance != null) (linha.Direcao, linha.Artigo, linha.Vezes, linha.SoAviso) = (lance.Direcao, lance.Artigo, lance.Vezes, lance.SoAviso);
                linha.Juiz = _cena.Juiz.LastOrDefault(f => f.Responde && f.Acao == _acao);
                _acao++;
                return linha;
            }

            private void Ouvir(LinhaDoRegistro linha, string fala)
            {
                // Se a IA falhou antes de a fala valer, o réu respondeu de novo.
                var vez = _cena.Reu.LastOrDefault(v => v.Acao == _acao);
                linha.Texto = fala ?? vez?.Texto;
                linha.Letras = linha.Texto?.Length;
                if (vez != null) (linha.Segundos, linha.Por) = (vez.Segundos, vez.Por);
            }

            /// <summary>O que cada jogada precisa que já tenha aparecido. O segredo o réu sabe desde o começo.</summary>
            private bool? JaApareceu(Jogada jogada)
            {
                // A fala já abriu os eventos da próxima: só valem os que vieram antes dela.
                var antes = _j.EventosAteAqui.Take(_eventos);
                switch (jogada)
                {
                    case Jogada.ContestarProvaFalsa: return antes.Any(e => e.Tipo == TipoDeEvento.Prova && _caso.ProvaDe(e).Falsa);
                    case Jogada.UsarProvaVerdadeira: return antes.Any(e => e.Tipo == TipoDeEvento.Prova && !_caso.ProvaDe(e).Falsa);
                    case Jogada.ApontarContradicao: return antes.Any(e => e.Tipo == TipoDeEvento.Depoimento);
                    default: return null;
                }
            }

            /// <summary>Fecha a linha e anota o que ela causou: sentença, eventos da próxima fala e o que o juiz disse em seguida.</summary>
            private void Concluir(LinhaDoRegistro linha)
            {
                var agora = Medidas.De(_j);
                var recorreu = _j.JuizAnterior != null;
                if (linha != null)
                {
                    linha.Depois = agora;
                    if (_j.JuizEncerrou && !_antes.Encerrou)
                    {
                        linha.JuizEncerrou = true;
                        if (recorreu) _r.EncerrouNoRecurso = true;
                        else _r.EncerrouPorPaciencia = true;
                    }
                }

                if (!recorreu && _pena == null) ConferirLimite(agora.Total);
                if (_pena == null && _j.Pena != null) Sentenciar(TipoDeLinha.Sentenca, agora);
                else if (_antes.Recorreu && _antes.Fase == Fase.SegundaInstancia && _j.Fase != Fase.SegundaInstancia) Sentenciar(TipoDeLinha.SentencaDoRecurso, agora);

                foreach (var evento in _j.EventosAteAqui.Skip(_eventos)) _r.Linhas.Add(Descrever(evento));
                foreach (var fala in _cena.Juiz.Where(f => !f.Responde && f.Acao == _acao))
                    _r.Linhas.Add(new LinhaDoRegistro { Tipo = TipoDeLinha.Juiz, Fase = _j.Fase, Juiz = fala });

                _eventos = _j.EventosAteAqui.Count;
                _pena = _j.Pena;
                _medidas = agora;
                _antes = (_j.Fase, _j.Fala, _j.TotalDeFalas, _j.JuizEncerrou, recorreu);
            }

            private void ConferirLimite(double total)
            {
                if (total < _j.Absolve) _r.GanhaNaFala = null;
                else
                {
                    _r.PassouDoLimiteNaFala ??= _fala;
                    _r.GanhaNaFala ??= _fala;
                }
            }

            private void Sentenciar(TipoDeLinha tipo, Medidas agora) => _r.Linhas.Add(new LinhaDoRegistro
            {
                Tipo = tipo, Pena = _j.Pena, JuizId = _j.Juiz.Id, Depois = agora, Ganho = tipo == TipoDeLinha.SentencaDoRecurso ? _j.GanhoNoRecurso : (int?)null
            });

            private LinhaDoRegistro Descrever(EventoDoRoteiro evento) => new LinhaDoRegistro
            {
                Tipo = TipoDeLinha.Evento, Fase = _j.Fase, Evento = evento.Tipo, NumeroDoEvento = evento.Numero == 0 ? (int?)null : evento.Numero,
                ProvaFalsa = evento.Tipo == TipoDeEvento.Prova ? _caso.ProvaDe(evento).Falsa : (bool?)null,
                Texto = evento.Tipo switch
                {
                    TipoDeEvento.Prova => _caso.ProvaDe(evento).Nome,
                    TipoDeEvento.Assunto => _caso.PerguntaDe(evento),
                    TipoDeEvento.Depoimento => _caso.Testemunha,
                    _ => _r.TestemunhaOculta == null ? null : _caso.Ocultas[_r.TestemunhaOculta.Value - 1].Quem
                }
            };
        }
    }
}
