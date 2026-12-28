using UnityEngine;
using UnityEngine.UIElements;

namespace TribunalZureta
{
    /// <summary>
    /// Desenho com um segundo quadro (olho fechado) por cima do primeiro, para trocar sem refazer a malha. Um personagem tem mais camadas:
    /// o segundo quadro é ele sem a boca, e por cima vão os olhos e a boca do momento.
    /// </summary>
    internal sealed class Boneco
    {
        private readonly VisualElement _corpo, _normal, _outro;
        private VisualElement _meia, _aberta, _piscando, _pensando; // só em personagem
        private bool _temOutro, _mostraOutro, _ehPersonagem, _pensa;
        private TamanhoDaBoca _boca;
        private Label _recado;

        public Boneco(VisualElement lugar)
        {
            _corpo = Camada(lugar);
            _normal = Camada(_corpo);
            _outro = Camada(_corpo);
            _corpo.usageHints = UsageHints.DynamicTransform;
            _outro.style.visibility = Visibility.Hidden;
        }

        /// <summary>De onde ele gira e estica. O padrão são os pés.</summary>
        public Movimento Movimento
        {
            get => _movimento;
            set
            {
                _movimento = value;
                var alto = value == Movimento.Pendula ? 0f : value == Movimento.Pulsa ? 50f : 100f;
                _corpo.style.transformOrigin = new TransformOrigin(Length.Percent(50), Length.Percent(alto));
                _corpo.Mover(0f, 0f);
                _corpo.Girar(0f);
                _corpo.Escalar(1f, 1f);
            }
        }

        private Movimento _movimento;

        /// <param name="outro">Caminho do segundo quadro em Resources; pode não existir, como em quem usa óculos escuros.</param>
        public void Vestir(string normal, string outro)
        {
            if (_ehPersonagem) Despir();
            _normal.style.backgroundImage = Imagem(normal);
            var segundo = Resources.Load<VectorImage>(outro);
            _temOutro = segundo != null;
            _outro.style.backgroundImage = Background.FromVectorImage(segundo);
            Trocar(false);
        }

        public void VestirCaso(string casoId, string peca) => Vestir($"Casos/{casoId}/{peca}", $"Casos/{casoId}/{peca}-piscando");

        /// <param name="expressao">Uma das que existem na pasta dele, em Resources/Personagens.</param>
        public void VestirPersonagem(string id, string expressao)
        {
            var caminho = $"Personagens/{id}/{expressao}";
            Vestir(caminho, caminho + "-fala");
            _ehPersonagem = true;
            _piscando ??= Escondida();
            _pensando ??= Escondida();
            _meia ??= Escondida();
            _aberta ??= Escondida();
            Por(_piscando, caminho + "-piscando");
            Por(_pensando, caminho + "-pensando");
            Por(_meia, caminho + "-boca-meia");
            Por(_aberta, caminho + "-boca-aberta");
            MostrarOlhos(false);
        }

        /// <summary>Quem não veio ao julgamento mandou uma carta, que fica no lugar dele com o recado de "carta.(id do caso)".</summary>
        public void VestirTestemunha(string casoId)
        {
            var faltou = Resources.Load<VectorImage>($"Casos/{casoId}/carta") != null;
            VestirCaso(casoId, faltou ? "carta" : "testemunha");
            _recado?.RemoveFromHierarchy();
            _recado = null;
            if (!faltou) return;
            _recado = new Label(Textos.De("carta." + casoId)) { pickingMode = PickingMode.Ignore };
            _recado.AddToClassList("carta-da-testemunha");
            _corpo.Add(_recado);
        }

        public void Mexer(float t) => Animacao.Mexer(_corpo, _movimento, t);

        /// <summary>Pisca a cada 3,7 s e, de vez em quando, duas vezes seguidas.</summary>
        public void Piscar(float t)
        {
            var ciclo = Mathf.Repeat(t, 7.4f);
            var fechou = ciclo > 3.5f && ciclo < 3.63f || ciclo > 7f && ciclo < 7.12f || ciclo > 7.24f && ciclo < 7.36f;
            if (_ehPersonagem) MostrarOlhos(fechou && !MenosMovimento.Ligado);
            else Trocar(fechou);
        }

        /// <summary>Olha para cima. Aparece no próximo <see cref="Piscar"/>.</summary>
        public void Pensar(bool pensa) => _pensa = pensa;

        /// <summary>Só para personagem.</summary>
        public void Abrir(TamanhoDaBoca boca)
        {
            if (boca == _boca) return;
            _boca = boca;
            MostrarOutro(boca != TamanhoDaBoca.Fechada);
            Mostrar(_meia, boca == TamanhoDaBoca.Meia);
            Mostrar(_aberta, boca == TamanhoDaBoca.Aberta);
        }

        /// <summary>Mostra o segundo quadro. Num personagem, é a boca aberta.</summary>
        public void Trocar(bool outro)
        {
            if (_ehPersonagem) Abrir(outro ? TamanhoDaBoca.Aberta : TamanhoDaBoca.Fechada);
            else MostrarOutro(outro);
        }

        private void MostrarOutro(bool outro)
        {
            outro &= _temOutro;
            if (outro == _mostraOutro) return;
            _mostraOutro = outro;
            _normal.style.visibility = outro ? Visibility.Hidden : Visibility.Visible;
            _outro.style.visibility = outro ? Visibility.Visible : Visibility.Hidden;
        }

        private void MostrarOlhos(bool fechados)
        {
            Mostrar(_piscando, fechados);
            Mostrar(_pensando, _pensa && !fechados && _boca == TamanhoDaBoca.Fechada); // a camada de pensar é da boca fechada
        }

        private static void Mostrar(VisualElement camada, bool visivel)
        {
            var visibilidade = visivel ? Visibility.Visible : Visibility.Hidden;
            if (camada.style.visibility != visibilidade) camada.style.visibility = visibilidade;
        }

        // Nem toda expressão tem todas: quem já está de olhos fechados não pisca.
        private static void Por(VisualElement camada, string caminho) =>
            camada.style.backgroundImage = Background.FromVectorImage(Resources.Load<VectorImage>(caminho));

        private VisualElement Escondida()
        {
            var camada = Camada(_corpo);
            camada.style.visibility = Visibility.Hidden;
            return camada;
        }

        private void Despir()
        {
            Abrir(TamanhoDaBoca.Fechada);
            _pensa = false;
            MostrarOlhos(false);
            _ehPersonagem = false;
        }

        public static Background Imagem(string caminho)
        {
            var imagem = Resources.Load<VectorImage>(caminho);
            if (imagem == null) Debug.LogWarning($"Falta o desenho Resources/{caminho}.svg.");
            return Background.FromVectorImage(imagem);
        }

        public static VisualElement Camada(VisualElement pai)
        {
            var camada = new VisualElement { pickingMode = PickingMode.Ignore };
            camada.style.position = Position.Absolute;
            camada.style.left = camada.style.top = camada.style.right = camada.style.bottom = 0;
            pai.Add(camada);
            return camada;
        }
    }
}
