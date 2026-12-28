using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using UnityEngine;
using UnityEngine.UIElements;

namespace TribunalZureta
{
    /// <summary>Quem mexe a boca na sala.</summary>
    internal enum Boca { Ninguem, Juiz, Narrador }

    internal enum ForcaDoMartelo { Fraco, Medio, Forte }

    /// <summary>O tribunal do caso escolhido: cenário, testemunha, objeto do crime e o personagem da IA.</summary>
    public sealed class TribunalEmCena : TelaDeCena
    {
        private const float EntradaDaTestemunha = 0.6f, EntradaDoObjeto = 0.9f, EntradaDoJuiz = 1.3f, PrimeiraMartelada = 2f, EntreMarteladas = 0.35f, AntesDaBatida = 0.35f;
        private const float GiroDoMartelo = 96f; // igual a Posicoes.uss
        private const float SubidaDoNarrador = 0.45f, DescidaDoNarrador = 0.3f;
        private const float NarradorEscondido = 430f; // px abaixo do lugar dele: some atrás do balcão
        internal const float MusicaNoJulgamento = 0.25f; // para a placa de teste de som; ver MudarMusica
        private const int ArtigoDaConsulta = 55; // proíbe ler o regulamento durante o julgamento

        [SerializeField] private AudioClip somDaAbertura, somDeVitoria, somDeDerrota, somDaPlateia, somDaMedalha;
        [SerializeField] private VisualTreeAsset folhaDaAta;
        [SerializeField] private AudioClip marteloFraco, marteloMedio, marteloForte, plateiaMurmurio, plateiaRiso, plateiaAplauso;
        [SerializeField] private AudioClip musicaCalma, musicaTensa, musicaDoRecurso, musicaDaPenaSuprema;

        private VisualElement _sala, _lugarDaTestemunha, _lugarDoObjeto, _lugarDoJuiz, _lugarDoNarrador, _martelo, _cortinaEsq, _cortinaDir;
        private Boneco _testemunha, _objeto, _juiz, _narrador;
        private PecinhasDoCenario _vida;
        private PlateiaNaSala _plateia;
        private CarimboNaTela _carimbo;
        private EfeitosDaSala _efeitos;
        private PapeisDoDesfecho _papeis;
        private RostoDoJuiz _rosto;
        private VisualElement[] _fundo;
        private readonly RostosNaMemoria _rostos = new RostosNaMemoria();
        private readonly AberturaDaBoca _voz = new AberturaDaBoca();
        private int _marteladas, _quantasMarteladas;
        private ForcaDoMartelo _forca;
        private OpiniaoDaPlateia? _opiniao;
        private float _primeiraMartelada, _entrouATestemunha, _entrouOObjeto, _entrouOJuiz;
        private string _roupaDoNarrador;
        private bool _chamouONarrador, _narradorEmPe;
        private float _narradorMudou, _narradorSaiuDe, _alturaDoNarrador;
        private CenaDoCaso _dados;
        private AberturaDoTribunal _abertura;
        private QuadroDoDesfecho _desfecho;
        private MedalhasGanhas _medalhas;
        private string _juizNaCena;
        private JulgamentoEmCena _julgamento;
        private VisualElement _comandos, _infracao;
        private LivroDoRegulamento _livro;
        private Focusable _antesDoLivro;
        private float _abriuOLivro;
        private float _ar; // relógio do que só enfeita o cenário: para enquanto ele está tapado e continua de onde estava

        /// <summary>O jogador abriu o regulamento, o que quebra o artigo 55. Quem julga decide a punição.</summary>
        public event Action ConsultouOsArtigos;

        /// <summary>Ações rápidas do jogador. Só as que alguém liga funcionam.</summary>
        public BarraDeAcoes Acoes { get; private set; }

        public bool LivroAberto => _livro.Aberto;

        /// <summary>A música do julgamento, ou null se a cena abriu sem um.</summary>
        internal TrilhaDoJulgamento Trilha { get; private set; }

        /// <summary>Quem abre e fecha a boca agora.</summary>
        internal Boca Falando { get; set; }

        /// <summary>Volume da voz de quem fala, ou null se só há legenda.</summary>
        internal float? NivelDaVoz { get; set; }

        /// <summary>Para os efeitos, o pisca e os pontinhos de quem pensa.</summary>
        internal bool Pausada { get; set; }

        /// <summary>A LLM ainda escreve a fala do juiz.</summary>
        internal bool Pensando { set => _efeitos.Pensando = value; }

        /// <summary>Escurece a sala e deixa só o juiz no claro.</summary>
        internal bool LuzNoJuiz { set => _efeitos.LuzNoJuiz = value; }

        protected override void Montar()
        {
            var catalogo = ServicoPerfil.LerCatalogo();
            // Sem escolha, por exemplo ao abrir a cena direto no editor, mostra o primeiro de cada.
            Partida.CasoId ??= catalogo.Casos[0].Id;
            Partida.OponenteId ??= catalogo.Personagens.First(p => p.Papel != Partida.Papel).Id;
            var cena = _dados = CenaDoCaso.LerTodas(ServicoPerfil.LerTexto("Dados/cenas"))[Partida.CasoId];
            _marteladas = 0;
            _quantasMarteladas = 2;
            _forca = ForcaDoMartelo.Fraco;
            _opiniao = null;
            _primeiraMartelada = PrimeiraMartelada;
            _entrouATestemunha = EntradaDaTestemunha;
            _entrouOObjeto = EntradaDoObjeto;
            _entrouOJuiz = EntradaDoJuiz;
            _juizNaCena = Partida.OponenteId;

            _sala = Tela.Q("sala");
            _abertura = new AberturaDoTribunal(Tela);
            _desfecho = new QuadroDoDesfecho(Tela);
            _medalhas = new MedalhasGanhas(Tela.Q("medalhas-ganhas"), () => Tocar(somDaMedalha));
            _martelo = Tela.Q("martelo");
            _cortinaEsq = Tela.Q("cortina-esq");
            _cortinaDir = Tela.Q("cortina-dir");
            _fundo = new[] { Tela.Q("cenario"), Tela.Q("vida") };
            _fundo[0].style.backgroundImage = Boneco.Imagem($"Casos/{Partida.CasoId}/cenario");
            // Sem peça própria do caso, fica a comum, do Posicoes.uss.
            foreach (var peca in new[] { "bancada", "palanque", "mesa-provas", "bambolina" })
            {
                var desenho = Resources.Load<VectorImage>($"Casos/{Partida.CasoId}/{peca}");
                if (desenho != null) Tela.Q(peca).style.backgroundImage = Background.FromVectorImage(desenho);
            }
            _vida = new PecinhasDoCenario(Tela.Q("vida"), 1920f, 760f, 84f, 7);
            _vida.Vestir(Partida.CasoId, cena.Vida);

            _lugarDaTestemunha = Tela.Q("testemunha");
            _testemunha = new Boneco(_lugarDaTestemunha) { Movimento = cena.Testemunha };
            _testemunha.VestirTestemunha(Partida.CasoId);
            _lugarDoObjeto = Tela.Q("objeto");
            _objeto = new Boneco(_lugarDoObjeto) { Movimento = cena.Objeto };
            _objeto.VestirCaso(Partida.CasoId, "objeto");
            _lugarDoJuiz = Tela.Q("juiz");
            _juiz = new Boneco(_lugarDoJuiz);
            _rosto = new RostoDoJuiz(_lugarDoJuiz, _juiz);
            Expressar("calmo");
            _lugarDoNarrador = Tela.Q("narrador");
            _narrador = new Boneco(_lugarDoNarrador) { Movimento = Movimento.Respira };
            _narrador.VestirPersonagem("narrador", _roupaDoNarrador = "calmo");
            _rostos.Preparar("narrador", "lendo");
            _lugarDoNarrador.style.display = DisplayStyle.None;
            _plateia = new PlateiaNaSala(Tela);
            _carimbo = new CarimboNaTela(Tela);
            _efeitos = new EfeitosDaSala(Tela);
            _papeis = new PapeisDoDesfecho(Tela);
            Falando = Boca.Ninguem;
            _chamouONarrador = _narradorEmPe = false;
            _narradorMudou = float.NegativeInfinity;
            _narradorSaiuDe = _alturaDoNarrador = NarradorEscondido;
            foreach (var peca in new[] { _sala, _martelo, _cortinaEsq, _cortinaDir, _lugarDaTestemunha, _lugarDoObjeto, _lugarDoJuiz, _lugarDoNarrador, _fundo[0], _fundo[1] }) peca.usageHints = UsageHints.DynamicTransform;

            var voltar = Tela.Q<Button>("voltar");
            voltar.clicked += AoCancelar;
            LigarFoco(voltar);

            _comandos = Tela.Q("comandos");
            _infracao = Tela.Q("infracao");
            _infracao.usageHints = UsageHints.DynamicTransform;
            _livro = new LivroDoRegulamento(Tela.Q("regulamento"), LigarFoco, AoFecharLivro);
            Acoes = new BarraDeAcoes(Tela.Q("acoes"), LigarFoco, voltar);
            Acoes.Ligar(AcaoRapida.Artigos, AlternarLivro);
            FocarSemSom(Acoes.Primeira ?? voltar);

            if (_julgamento != null) Destroy(_julgamento.gameObject); // a tela foi recriada
            _julgamento = null;
            var depoimento = Partida.Depoimento;
            Partida.Depoimento = null;
            if (depoimento == null) return;
            AbaixarMusica(0f); // a do menu dá lugar à do julgamento
            Trilha ??= new TrilhaDoJulgamento(gameObject, musicaCalma, musicaTensa);
            _julgamento = new GameObject("julgamento").AddComponent<JulgamentoEmCena>();
            _julgamento.Comecar(this, depoimento, LigarFoco);
        }

        /// <summary>Ninguém entra nem bate o martelo enquanto o jornal cobre a sala.</summary>
        internal void Esperar() => _entrouATestemunha = _entrouOObjeto = _entrouOJuiz = _primeiraMartelada = float.PositiveInfinity;

        /// <summary>Todos entram, como ao abrir a cena.</summary>
        internal void Entrar()
        {
            _marteladas = 0;
            _quantasMarteladas = 2;
            _forca = ForcaDoMartelo.Fraco;
            _entrouATestemunha = Relogio + EntradaDaTestemunha;
            _entrouOObjeto = Relogio + EntradaDoObjeto;
            _entrouOJuiz = Relogio + EntradaDoJuiz;
            _primeiraMartelada = Relogio + PrimeiraMartelada;
        }

        /// <summary>Mostra o tribunal do caso de perto, antes de a sessão começar.</summary>
        /// <param name="juizDoRecurso">Quem assume na segunda instância. Null na primeira.</param>
        /// <param name="ritmo">Multiplica a duração; com 0, não há abertura.</param>
        internal Task AbrirSessaoAsync(string juizDoRecurso, string numero, string nome, string linha, float ritmo)
        {
            var acabou = new TaskCompletionSource<bool>();
            if (juizDoRecurso == null) Comecar();
            else PorTrasDaCortina(() =>
            {
                _juizNaCena = juizDoRecurso;
                Expressar("calmo");
                _entrouOJuiz = Relogio;
                Comecar();
            });
            return acabou.Task;

            void Comecar()
            {
                if (ritmo <= 0f)
                {
                    acabou.TrySetResult(true);
                    return;
                }
                var quadros = juizDoRecurso == null ? _dados.Abertura : _dados.Recurso;
                LuzNoJuiz = false;
                Recolher(true);
                if (juizDoRecurso != null) Trilha.Passar(musicaDoRecurso);
                else TocarNoLugar(somDaAbertura);
                _abertura.Comecar(quadros, numero, nome, linha, Relogio, ritmo, () =>
                {
                    Recolher(false);
                    acabou.TrySetResult(true);
                });
                // Cada um entra quando a câmera chega nele, e o juiz, por último.
                _entrouOJuiz = _abertura.Chegada(quadros.Count) + 0.2f;
                for (var i = 0; i < quadros.Count; i++)
                {
                    var chega = _abertura.Chegada(i) + 0.35f;
                    if (quadros[i].Peca == Peca.Juiz) _entrouOJuiz = chega;
                    else if (juizDoRecurso != null) continue; // já estão na sala
                    else if (quadros[i].Peca == Peca.Testemunha) _entrouATestemunha = chega;
                    else if (quadros[i].Peca == Peca.Objeto) _entrouOObjeto = chega;
                }
                _marteladas = 0;
                _quantasMarteladas = 2;
                _forca = ForcaDoMartelo.Fraco;
                _primeiraMartelada = _abertura.Chegada(quadros.Count) + 1f;
            }
        }

        internal void PularAbertura()
        {
            if (!_abertura.Aberta) return;
            _abertura.Pular(Relogio);
            _entrouATestemunha = Mathf.Min(_entrouATestemunha, Relogio);
            _entrouOObjeto = Mathf.Min(_entrouOObjeto, Relogio);
            _entrouOJuiz = Mathf.Min(_entrouOJuiz, Relogio + 0.2f);
            _primeiraMartelada = Mathf.Min(_primeiraMartelada, Relogio + 1f);
        }

        /// <summary>Troca o tribunal pela cena do que aconteceu depois da sentença.</summary>
        /// <param name="nome">Um dos desfechos de <see cref="CenaDoCaso"/>.</param>
        internal Task MostrarDesfechoAsync(string nome, bool noRecurso)
        {
            var suprema = nome == CenaDoCaso.Suprema;
            var venceu = nome == CenaDoCaso.Vitoria || nome == CenaDoCaso.VitoriaNoRecurso;
            var camadas = suprema ? CenaDoCaso.LerCamadas(ServicoPerfil.LerTexto("Dados/pena-suprema")) : _dados.Desfechos[nome];
            var mostrou = new TaskCompletionSource<bool>();
            Recolher(true);
            PorTrasDaCortina(() =>
            {
                _desfecho.Mostrar(camadas, Partida.CasoId, suprema ? "Comum/Desfecho/suprema" : $"Casos/{Partida.CasoId}/desfecho-{nome}", _juizNaCena, venceu, noRecurso, Relogio);
                _papeis.Cair(venceu, _efeitos.Relogio);
                TocarNoLugar(venceu ? somDeVitoria : somDeDerrota);
                mostrou.TrySetResult(true);
            });
            return mostrou.Task;
        }

        /// <summary>Tira da frente a barra de ações e Voltar, enquanto uma cena passa.</summary>
        private void Recolher(bool recolhidos)
        {
            _comandos.Mover(0f, recolhidos ? 240f : 0f);
            Bloquear(recolhidos);
        }

        /// <summary>Carrega antes as expressões que quem julga vai usar.</summary>
        internal void PrepararRostos(string juizId, Ator ator) => _rostos.Preparar(juizId, "calmo", ator.Agrada, ator.Irrita, "sentenca");

        /// <summary>Põe outro personagem da IA no lugar, sem cena: quem continua um recurso já viu a troca.</summary>
        internal void Sentar(string juizId)
        {
            _juizNaCena = juizId;
            Expressar("calmo");
        }

        internal void BaterMartelo(int vezes, ForcaDoMartelo forca)
        {
            _forca = forca;
            _marteladas = 0;
            _quantasMarteladas = vezes;
            _primeiraMartelada = Relogio + AntesDaBatida;
        }

        /// <summary>Boa jogada: uma martelada, o carimbo com ela e o espanto da plateia logo depois.</summary>
        internal void Festejar(string carimbo)
        {
            BaterMartelo(1, ForcaDoMartelo.Medio);
            _carimbo.Bater(carimbo, Relogio + AntesDaBatida);
            _plateia.Festejar(Relogio + AntesDaBatida + 0.1f);
        }

        /// <summary>Apontaram uma contradição da testemunha: ela se encolhe com a martelada.</summary>
        internal void AssustarTestemunha() => _efeitos.Assustar(AntesDaBatida);

        /// <param name="opiniao">Null tira a plateia da sala.</param>
        internal void MostrarPlateia(OpiniaoDaPlateia? opiniao)
        {
            _plateia.Mostrar(opiniao);
            if (opiniao < _opiniao) Trilha.Reagir(plateiaMurmurio); // passou para o lado de lá, e a plaqueta já diz isso
            _opiniao = opiniao;
            if (opiniao == null) _carimbo.Tirar();
        }

        internal void Rir() => Trilha.Reagir(plateiaRiso);
        internal void Aplaudir() => Trilha.Reagir(plateiaAplauso);
        internal void TocarPenaSuprema() => Trilha.Passar(musicaDaPenaSuprema);

        private void TocarNoLugar(AudioClip som)
        {
            Tocar(som);
            Trilha.DarLugar(som);
        }

        internal void Selecionar(Focusable alvo) => FocarSemSom(alvo);
        internal void Confirmou() => TocarConfirmar();
        internal void Voltou() => TocarVoltar();
        /// <param name="parte">Vinda da placa de teste de som. <see cref="MusicaNoJulgamento"/> devolve o controle à trilha.</param>
        internal void MudarMusica(float parte) => Trilha.Fixar(Mathf.Approximately(parte, MusicaNoJulgamento) ? (float?)null : parte);
        /// <summary>Faz as medalhas caírem na placa que vai abrir. Uma lista vazia as tira de lá.</summary>
        internal void MostrarMedalhas(IEnumerable<Conquista> conquistas) => _medalhas.Mostrar(conquistas, Relogio);

        /// <summary>A ata como imagem, desenhada fora da tela.</summary>
        internal Task<(Texture2D Imagem, byte[] Pontos)> DesenharAtaAsync(ConteudoDaAta conteudo, CancellationToken sinal) =>
            FolhaDaAta.DesenharAsync(GetComponent<PanelRenderer>().panelSettings, folhaDaAta, conteudo, sinal);

        internal void SairParaSelecao() => IrPara(Partida.CenaSelecao);

        /// <summary>Com uma placa na frente, nada atrás dela recebe seleção nem botão rápido.</summary>
        internal void Bloquear(bool bloqueado)
        {
            _comandos.SetEnabled(!bloqueado);
            if (bloqueado) Acoes.Suspender();
            else Acoes.Retomar();
        }

        /// <param name="expressao">Uma das que existem para ele em Resources/Personagens, como "calmo" ou "sentenca".</param>
        public void Expressar(string expressao) =>
            _rosto.Trocar(_juizNaCena, expressao, _efeitos?.Relogio ?? 0f);

        /// <summary>
        /// Chama o narrador para o canto da sala ou o manda embora. Só vale no quadro seguinte: quem termina uma leitura
        /// e já começa outra não o faz descer e subir.
        /// </summary>
        /// <param name="expressao">"calmo" ou "lendo". Null esconde.</param>
        internal void MostrarNarrador(string expressao)
        {
            if (expressao != null && expressao != _roupaDoNarrador) _narrador.VestirPersonagem("narrador", _roupaDoNarrador = expressao);
            _chamouONarrador = expressao != null;
        }

        protected override void AoCancelar()
        {
            if (Saindo) return;
            if (_livro.Aberto)
            {
                _livro.Fechar();
                return;
            }
            if (_julgamento != null && _julgamento.Cancelar()) return;
            TocarVoltar();
            IrPara(Partida.CenaSelecao);
        }

        // ---- Regulamento ----

        private void AlternarLivro()
        {
            if (Saindo) return;
            if (_livro.Aberto) _livro.Fechar();
            else AbrirLivro();
        }

        private void AbrirLivro()
        {
            var perfil = ServicoPerfil.Atual ?? ServicoPerfil.Abrir(Opcoes.UltimoPerfil);
            // Antes de montar o livro, para o artigo quebrado já aparecer nele.
            if (perfil.Descobrir(ArtigoDaConsulta) && !perfil.Salvar(out var erro)) Debug.LogWarning($"O artigo {ArtigoDaConsulta} não foi salvo: {erro}");

            TocarConfirmar();
            _antesDoLivro = Tela.focusController.focusedElement ?? Acoes.Primeira;
            FocarSemSom(_livro.Abrir(perfil));
            _comandos.SetEnabled(false); // nem a tecla Tab chega ao que ficou atrás
            Acoes.Suspender(AcaoRapida.Artigos);
            _infracao.style.display = DisplayStyle.Flex;
            _abriuOLivro = Relogio;
            ConsultouOsArtigos?.Invoke();
        }

        private void AoFecharLivro()
        {
            TocarVoltar();
            _infracao.style.display = DisplayStyle.None;
            _comandos.SetEnabled(true);
            Acoes.Retomar();
            // Pular pode ter saído da tela com o livro aberto.
            var sumiu = _antesDoLivro is VisualElement e && e.style.display == DisplayStyle.None;
            FocarSemSom(sumiu ? Acoes.Primeira ?? _antesDoLivro : _antesDoLivro);
        }

        // ---- Animação ----

        protected override void Animar(float relogio, float segundos)
        {
            var chegou = Animacao.Mola(Animacao.Parte(relogio, _entrouATestemunha, 0.45f));
            _lugarDaTestemunha.Mover(0f, 420f * (1f - chegou));
            var caiu = Animacao.Quique(Animacao.Parte(relogio, _entrouOObjeto, 0.8f));
            _lugarDoObjeto.Mover(0f, -760f * (1f - caiu));
            _lugarDoJuiz.Mover(0f, 345f * (1f - Animacao.Mola(Animacao.Parte(relogio, _entrouOJuiz, 0.5f))));

            _testemunha.Mexer(relogio);
            _testemunha.Piscar(relogio);
            _objeto.Mexer(relogio + 0.7f);
            _objeto.Piscar(relogio + 2.1f);
            _juiz.Mexer(relogio * 0.8f);
            var boca = Falando == Boca.Ninguem ? _voz.Calar() : NivelDaVoz != null ? _voz.Ouvir(NivelDaVoz.Value, segundos) : AberturaDaBoca.NoTempo(relogio);
            _juiz.Abrir(Falando == Boca.Juiz ? boca : TamanhoDaBoca.Fechada);
            _juiz.Pensar(_efeitos.Pensando);
            _juiz.Piscar(_efeitos.Relogio);
            AnimarNarrador(relogio, Falando == Boca.Narrador ? boca : TamanhoDaBoca.Fechada);
            _efeitos.Animar(Pausada ? 0f : segundos, chegou, caiu, _narradorEmPe || _lugarDoNarrador.style.display == DisplayStyle.Flex ? 1f - _alturaDoNarrador / NarradorEscondido : 0f);
            _rosto.Animar(_efeitos.Relogio);
            if (_plateia.Animar(relogio)) Tocar(somDaPlateia);
            _carimbo.Animar(relogio);
            AnimarCenario(segundos);
            Trilha?.Atualizar(segundos);
            _abertura.Animar(relogio);
            _abertura.Filmar(_sala, _fundo, Martelar(relogio));
            _desfecho.Animar(relogio);
            _papeis.Animar(_efeitos.Relogio);
            _medalhas.Animar(relogio);

            _livro.Animar(segundos);
            if (_livro.Aberto)
            {
                var carimbo = Animacao.Mola(Animacao.Parte(relogio, _abriuOLivro + 0.35f, 0.3f)); // depois que o livro cai
                _infracao.Escalar(carimbo, carimbo);
            }
            if (Saindo) Acoes.Suspender();
            Acoes.Atualizar();
        }

        private void AnimarCenario(float segundos)
        {
            if (_livro.Aberto || _julgamento != null && _julgamento.TapaASala) return;
            _ar += segundos;
            _vida.Animar(_ar);
            var vento = MenosMovimento.Ligado ? 0f : 0.02f;
            _cortinaEsq.Escalar(1f + vento * Mathf.Sin(_ar * 0.9f), 1f);
            _cortinaDir.Escalar(1f + vento * Mathf.Sin(_ar * 0.9f + 1.4f), 1f);
        }

        private void AnimarNarrador(float relogio, TamanhoDaBoca boca)
        {
            if (_narradorEmPe != _chamouONarrador)
            {
                _narradorEmPe = _chamouONarrador;
                _narradorMudou = relogio;
                _narradorSaiuDe = _alturaDoNarrador; // pode mudar de ideia no meio do caminho
            }
            var parte = Animacao.Parte(relogio, _narradorMudou, _narradorEmPe ? SubidaDoNarrador : DescidaDoNarrador);
            var naSala = _narradorEmPe || parte < 1f;
            _lugarDoNarrador.style.display = naSala ? DisplayStyle.Flex : DisplayStyle.None;
            if (!naSala) return;
            _alturaDoNarrador = Mathf.LerpUnclamped(_narradorSaiuDe, _narradorEmPe ? 0f : NarradorEscondido, _narradorEmPe ? Animacao.Mola(parte) : Animacao.Suave(Animacao.Salto(parte)));
            _lugarDoNarrador.Mover(0f, _alturaDoNarrador);
            _narrador.Mexer(relogio * 0.8f);
            _narrador.Abrir(boca);
        }

        // Levanta devagar, bate de uma vez, e a sala sente. Só para cima, e pouco: o balcão sobra 5 px embaixo da tela.
        // Devolve o quanto a sala treme.
        private float Martelar(float relogio)
        {
            var angulo = Mathf.Max(Levantado(relogio, _primeiraMartelada), _quantasMarteladas < 2 ? 0f : Levantado(relogio, _primeiraMartelada + EntreMarteladas));
            _martelo.Girar(GiroDoMartelo - 42f * angulo);
            var batida = _primeiraMartelada + (_marteladas == 0 ? 0f : EntreMarteladas);
            if (_marteladas < _quantasMarteladas && relogio >= batida)
            {
                _marteladas++;
                _efeitos.Bater(_forca);
                Tocar(_forca == ForcaDoMartelo.Forte ? marteloForte : _forca == ForcaDoMartelo.Medio ? marteloMedio : marteloFraco);
            }
            if (MenosMovimento.Ligado) return 0f;
            var desde = _marteladas == 0 ? 1f : relogio - _primeiraMartelada - (_marteladas == 1 ? 0f : EntreMarteladas);
            return desde < 0.25f ? -5f * (1f - desde * 4f) * Mathf.Abs(Mathf.Cos(desde * 24f)) : 0f;
        }

        private static float Levantado(float relogio, float batida)
        {
            var falta = batida - relogio;
            return falta < 0f || falta > 0.3f ? 0f : falta > 0.1f ? Animacao.Suave((0.3f - falta) / 0.2f) : falta / 0.1f;
        }
    }
}
