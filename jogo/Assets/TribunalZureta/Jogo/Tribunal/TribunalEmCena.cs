using System;
using System.Linq;
using UnityEngine;
using UnityEngine.UIElements;

namespace TribunalZureta
{
    /// <summary>O tribunal do caso escolhido, vivo mas ainda sem julgamento: cenário, testemunha, objeto do crime e o personagem da IA.</summary>
    public sealed class TribunalEmCena : TelaDeCena
    {
        private const float EntradaDaTestemunha = 0.6f, EntradaDoObjeto = 0.9f, EntradaDoJuiz = 1.3f, PrimeiraMartelada = 2f, SegundaMartelada = 2.35f;
        private const float GiroDoMartelo = 96f; // igual a Posicoes.uss
        private const int ArtigoDaConsulta = 55; // proíbe ler o regulamento durante o julgamento

        private VisualElement _sala, _lugarDaTestemunha, _lugarDoObjeto, _lugarDoJuiz, _martelo, _cortinaEsq, _cortinaDir;
        private Boneco _testemunha, _objeto, _juiz;
        private PecinhasDoCenario _vida;
        private int _marteladas;
        private VisualElement _comandos, _infracao;
        private LivroDoRegulamento _livro;
        private Focusable _antesDoLivro;
        private float _abriuOLivro;

        /// <summary>O jogador abriu o regulamento, o que quebra o artigo 55. Quem julga decide a punição.</summary>
        public event Action ConsultouOsArtigos;

        /// <summary>Ações rápidas do jogador. Só as que alguém liga funcionam.</summary>
        public BarraDeAcoes Acoes { get; private set; }

        /// <summary>Enquanto for verdade, o personagem da IA abre e fecha a boca.</summary>
        public bool Falando { get; set; }

        protected override void Montar()
        {
            var catalogo = ServicoPerfil.LerCatalogo();
            // Sem escolha, por exemplo ao abrir a cena direto no editor, mostra o primeiro de cada.
            Partida.CasoId ??= catalogo.Casos[0].Id;
            Partida.OponenteId ??= catalogo.Personagens.First(p => p.Papel != Partida.Papel).Id;
            var cena = CenaDoCaso.LerTodas(ServicoPerfil.LerTexto("Dados/cenas"))[Partida.CasoId];
            _marteladas = 0;

            _sala = Tela.Q("sala");
            _martelo = Tela.Q("martelo");
            _cortinaEsq = Tela.Q("cortina-esq");
            _cortinaDir = Tela.Q("cortina-dir");
            Tela.Q("cenario").style.backgroundImage = Boneco.Imagem($"Casos/{Partida.CasoId}/cenario");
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
            _testemunha.VestirCaso(Partida.CasoId, "testemunha");
            _lugarDoObjeto = Tela.Q("objeto");
            _objeto = new Boneco(_lugarDoObjeto) { Movimento = cena.Objeto };
            _objeto.VestirCaso(Partida.CasoId, "objeto");
            _lugarDoJuiz = Tela.Q("juiz");
            _juiz = new Boneco(_lugarDoJuiz);
            Expressar("calmo");
            foreach (var peca in new[] { _sala, _martelo, _cortinaEsq, _cortinaDir, _lugarDaTestemunha, _lugarDoObjeto, _lugarDoJuiz }) peca.usageHints = UsageHints.DynamicTransform;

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
        }

        /// <param name="expressao">Uma das que existem para ele em Resources/Personagens, como "calmo" ou "sentenca".</param>
        public void Expressar(string expressao) =>
            _juiz.VestirPersonagem(Partida.OponenteId, expressao);

        protected override void AoCancelar()
        {
            if (Saindo) return;
            if (_livro.Aberto)
            {
                _livro.Fechar();
                return;
            }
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
            FocarSemSom(_antesDoLivro);
        }

        // ---- Animação ----

        protected override void Animar(float relogio, float segundos)
        {
            var chegou = Animacao.Mola(Animacao.Parte(relogio, EntradaDaTestemunha, 0.45f));
            _lugarDaTestemunha.Mover(0f, 420f * (1f - chegou));
            _lugarDoObjeto.Mover(0f, -760f * (1f - Animacao.Quique(Animacao.Parte(relogio, EntradaDoObjeto, 0.7f))));
            _lugarDoJuiz.Mover(0f, 345f * (1f - Animacao.Mola(Animacao.Parte(relogio, EntradaDoJuiz, 0.5f))));

            _testemunha.Mexer(relogio);
            _testemunha.Piscar(relogio);
            _objeto.Mexer(relogio + 0.7f);
            _objeto.Piscar(relogio + 2.1f);
            _juiz.Mexer(relogio * 0.8f);
            _juiz.Trocar(Falando && Mathf.Repeat(relogio, 0.24f) < 0.13f);
            _vida.Animar(relogio);
            _cortinaEsq.Escalar(1f + 0.02f * Mathf.Sin(relogio * 0.9f), 1f);
            _cortinaDir.Escalar(1f + 0.02f * Mathf.Sin(relogio * 0.9f + 1.4f), 1f);
            Martelar(relogio);

            _livro.Animar(segundos);
            if (_livro.Aberto)
            {
                var carimbo = Animacao.Mola(Animacao.Parte(relogio, _abriuOLivro + 0.35f, 0.3f)); // depois que o livro cai
                _infracao.Escalar(carimbo, carimbo);
            }
            if (Saindo) Acoes.Suspender();
            Acoes.Atualizar();
        }

        // Levanta devagar, bate de uma vez, e a sala sente. Só para cima, e pouco: o balcão sobra 5 px embaixo da tela.
        private void Martelar(float relogio)
        {
            var angulo = Mathf.Max(Levantado(relogio, PrimeiraMartelada), Levantado(relogio, SegundaMartelada));
            _martelo.Girar(GiroDoMartelo - 42f * angulo);
            var batida = _marteladas == 0 ? PrimeiraMartelada : SegundaMartelada;
            if (_marteladas < 2 && relogio >= batida)
            {
                _marteladas++;
                TocarConfirmar();
            }
            var desde = _marteladas == 0 ? 1f : relogio - (_marteladas == 1 ? PrimeiraMartelada : SegundaMartelada);
            _sala.Mover(0f, desde < 0.25f ? -5f * (1f - desde * 4f) * Mathf.Abs(Mathf.Cos(desde * 60f)) : 0f);
        }

        private static float Levantado(float relogio, float batida)
        {
            var falta = batida - relogio;
            return falta < 0f || falta > 0.3f ? 0f : falta > 0.07f ? Animacao.Suave((0.3f - falta) / 0.23f) : falta / 0.07f;
        }
    }
}
