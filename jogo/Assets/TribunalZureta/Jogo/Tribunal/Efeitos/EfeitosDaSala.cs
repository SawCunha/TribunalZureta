using UnityEngine;
using UnityEngine.UIElements;

namespace TribunalZureta
{
    /// <summary>
    /// O que dá peso à sala: sombras, a luz da sentença, o balão de quem pensa, o que o martelo levanta e o susto da testemunha.
    /// As peças são criadas uma vez e reaproveitadas; os lugares delas ficam em Posicoes.uss. O relógio daqui para na pausa.
    /// </summary>
    internal sealed class EfeitosDaSala
    {
        private const float Sombra = 0.3f, Escuro = 0.5f, Acende = 0.4f; // opacidade, opacidade, s

        private readonly VisualElement _sombraDaTestemunha, _sombraDoObjeto, _sombraDoNarrador, _luz;
        private readonly BalaoDePensar _balao;
        private readonly ImpactoDoMartelo _impacto;
        private readonly SustoDaTestemunha _susto;
        private float _escuro;

        public EfeitosDaSala(VisualElement tela)
        {
            _sombraDaTestemunha = Criar(tela, "sombra-testemunha", "palanque", 1);
            _sombraDoObjeto = Criar(tela, "sombra-objeto", "objeto", 0);
            _sombraDoNarrador = Criar(tela, "sombra-narrador", "balcao", 1);
            foreach (var sombra in new[] { _sombraDaTestemunha, _sombraDoObjeto, _sombraDoNarrador }) sombra.style.opacity = Sombra;
            // Atrás do narrador: é ele quem lê a sentença.
            _luz = Criar(tela, "luz", "narrador", 0);
            _luz.style.visibility = Visibility.Hidden;
            _balao = new BalaoDePensar(Criar(tela, "balao", "narrador", 0));
            _impacto = new ImpactoDoMartelo(tela.Q("martelo"));
            _susto = new SustoDaTestemunha(tela.Q("testemunha"), Resources.Load<VectorImage>($"Casos/{Partida.CasoId}/carta") == null);
        }

        /// <summary>Quem julga ainda não sabe o que dizer.</summary>
        public bool Pensando { get; set; }

        /// <summary>Só o juiz fica no claro.</summary>
        public bool LuzNoJuiz { get; set; }

        public float Relogio { get; private set; }

        public void Bater(ForcaDoMartelo forca) => _impacto.Bater(forca, Relogio);

        /// <param name="espera">Segundos até a martelada.</param>
        public void Assustar(float espera) => _susto.Assustar(Relogio + espera);

        /// <param name="testemunha">Quanto cada um já chegou ao lugar dele, de 0 a 1.</param>
        public void Animar(float segundos, float testemunha, float objeto, float narrador)
        {
            Relogio += segundos;
            _sombraDaTestemunha.Escalar(testemunha, testemunha);
            _sombraDoObjeto.Escalar(objeto, objeto);
            _sombraDoNarrador.Escalar(narrador, narrador);
            Iluminar(segundos);
            _balao.Animar(Relogio, Pensando);
            _impacto.Animar(Relogio);
            _susto.Animar(Relogio);
        }

        private void Iluminar(float segundos)
        {
            var alvo = LuzNoJuiz ? Escuro : 0f;
            if (_escuro == alvo) return;
            _escuro = MenosMovimento.Ligado ? alvo : Mathf.MoveTowards(_escuro, alvo, Escuro * segundos / Acende);
            _luz.style.opacity = _escuro;
            _luz.style.visibility = _escuro > 0f ? Visibility.Visible : Visibility.Hidden;
        }

        private static VisualElement Criar(VisualElement tela, string nome, string vizinho, int depois)
        {
            var peca = new VisualElement { name = nome, pickingMode = PickingMode.Ignore, usageHints = UsageHints.DynamicTransform };
            var perto = tela.Q(vizinho);
            perto.parent.Insert(perto.parent.IndexOf(perto) + depois, peca);
            return peca;
        }

        /// <summary>Peça pequena, escondida, com o centro em (x, y) do pai.</summary>
        internal static VisualElement Pedaco(VisualElement pai, string desenho, float x, float y, float largura, float altura)
        {
            var peca = new VisualElement { pickingMode = PickingMode.Ignore, usageHints = UsageHints.DynamicTransform };
            peca.style.position = Position.Absolute;
            peca.style.left = x - largura / 2f;
            peca.style.top = y - altura / 2f;
            peca.style.width = largura;
            peca.style.height = altura;
            peca.style.visibility = Visibility.Hidden;
            if (desenho != null) peca.style.backgroundImage = Boneco.Imagem("Comum/Efeitos/" + desenho);
            pai.Add(peca);
            return peca;
        }
    }
}
