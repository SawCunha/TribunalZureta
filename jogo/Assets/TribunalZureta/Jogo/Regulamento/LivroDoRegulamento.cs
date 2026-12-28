using System;
using UnityEngine;
using UnityEngine.UIElements;

namespace TribunalZureta
{
    /// <summary>O regulamento em forma de livro. O jogador lê os artigos que descobriu; dos outros, só vê o número.</summary>
    internal sealed class LivroDoRegulamento
    {
        private const int Colunas = 5;
        private const float EntreNumeros = 114f;

        private readonly VisualElement _capitulos, _numeros, _artigo, _lacre;
        private readonly Label _nome, _total, _titulo, _texto;
        private readonly Button _voltar;
        private readonly MovimentoDoLivro _movimento;
        private readonly Action<VisualElement, bool> _ligarFoco;
        private readonly Action _aoFechar;
        private readonly int[] _lidos; // o último artigo visto de cada capítulo
        private Perfil _perfil;
        private int _capitulo;
        private float _chegadaDoArtigo = 1f;

        /// <param name="ligarFoco">Som e seleção da tela que mostra o livro; o segundo valor diz se passar o mouse já seleciona.</param>
        /// <param name="aoFechar">Devolve a seleção a quem abriu o livro.</param>
        public LivroDoRegulamento(VisualElement raiz, Action<VisualElement, bool> ligarFoco, Action aoFechar)
        {
            _ligarFoco = ligarFoco;
            _aoFechar = aoFechar;
            _movimento = new MovimentoDoLivro(raiz);
            _capitulos = raiz.Q("capitulos");
            _numeros = raiz.Q("numeros");
            _artigo = raiz.Q("artigo");
            _lacre = raiz.Q("artigo-lacre");
            _nome = raiz.Q<Label>("capitulo-nome");
            _total = raiz.Q<Label>("livro-total");
            _titulo = raiz.Q<Label>("artigo-numero");
            _texto = raiz.Q<Label>("artigo-texto");
            _voltar = raiz.Q<Button>("livro-voltar");
            _artigo.usageHints = _lacre.usageHints = UsageHints.DynamicTransform;

            _lidos = new int[Regulamento.Capitulos.Count];
            for (var i = 0; i < _lidos.Length; i++)
            {
                _lidos[i] = Regulamento.Capitulos[i].Primeiro;
                CriarCapitulo(i);
            }
            _voltar.clicked += Fechar;
            _ligarFoco(_voltar, true);
            Navegacao.Guiar(_voltar, d => d == NavigationMoveEvent.Direction.Left || d == NavigationMoveEvent.Direction.Up ? Numero(_lidos[_capitulo]) : null);
        }

        public bool Aberto { get; private set; }

        /// <returns>O número que deve receber a seleção.</returns>
        public VisualElement Abrir(Perfil perfil)
        {
            _perfil = perfil;
            Aberto = true;
            _total.text = string.Format(Textos.De("regulamento.total"), perfil.ArtigosDescobertos, Regulamento.Artigos);
            MostrarCapitulo(_capitulo);
            _movimento.Abrir();
            return Numero(_lidos[_capitulo]);
        }

        public void Fechar()
        {
            if (!Aberto) return;
            Aberto = false;
            _aoFechar();
            _movimento.Fechar();
        }

        private VisualElement Numero(int artigo) => _numeros[artigo - Regulamento.Capitulos[_capitulo].Primeiro];

        private void CriarCapitulo(int i)
        {
            var capitulo = Regulamento.Capitulos[i];
            var orelha = new VisualElement { name = "capitulo-" + capitulo.Id, focusable = true };
            orelha.AddToClassList("capitulo");
            var simbolo = new VisualElement { pickingMode = PickingMode.Ignore };
            simbolo.AddToClassList("capitulo-simbolo");
            simbolo.style.backgroundImage = Boneco.Imagem("Regulamento/" + capitulo.Id);
            orelha.Add(simbolo);
            _capitulos.Add(orelha);

            _ligarFoco(orelha, false); // só passar o mouse não vira a página
            orelha.RegisterCallback<FocusEvent>(_ => Virar(i));
            orelha.RegisterCallback<NavigationSubmitEvent>(_ => Numero(_lidos[_capitulo]).Focus());
            Navegacao.Guiar(orelha, d =>
                d == NavigationMoveEvent.Direction.Left && i > 0 ? _capitulos[i - 1]
                : d == NavigationMoveEvent.Direction.Right && i + 1 < _capitulos.childCount ? _capitulos[i + 1]
                : d == NavigationMoveEvent.Direction.Right ? _voltar
                : d == NavigationMoveEvent.Direction.Down ? _numeros[Mathf.Min(i * Colunas / _capitulos.childCount, _numeros.childCount - 1)] : null);
        }

        private void Virar(int capitulo)
        {
            if (capitulo == _capitulo) return;
            _movimento.Virar(capitulo > _capitulo);
            MostrarCapitulo(capitulo);
        }

        private void MostrarCapitulo(int i)
        {
            _capitulos[_capitulo].RemoveFromClassList("capitulo--aberto");
            _capitulo = i;
            _capitulos[i].AddToClassList("capitulo--aberto");
            var capitulo = Regulamento.Capitulos[i];
            _nome.text = Textos.De("regulamento." + capitulo.Id);
            _numeros.Clear();
            for (var artigo = capitulo.Primeiro; artigo <= capitulo.Ultimo; artigo++) CriarNumero(artigo);
            MostrarArtigo(_lidos[i]);
        }

        private void CriarNumero(int artigo)
        {
            var numero = new Label(artigo.ToString()) { name = "artigo-" + artigo, focusable = true };
            numero.AddToClassList("numero");
            numero.style.left = _numeros.childCount % Colunas * EntreNumeros;
            numero.style.top = _numeros.childCount / Colunas * EntreNumeros;
            if (!_perfil.Descobriu(artigo))
            {
                numero.AddToClassList("numero--lacrado");
                var lacre = new VisualElement { pickingMode = PickingMode.Ignore };
                lacre.AddToClassList("numero-lacre");
                numero.Add(lacre);
            }
            _numeros.Add(numero);
            _ligarFoco(numero, true);
            numero.RegisterCallback<FocusEvent>(_ => MostrarArtigo(artigo));
            Navegacao.Guiar(numero, d => Vizinho(artigo, d));
        }

        private Focusable Vizinho(int artigo, NavigationMoveEvent.Direction direcao)
        {
            var i = artigo - Regulamento.Capitulos[_capitulo].Primeiro;
            switch (direcao)
            {
                case NavigationMoveEvent.Direction.Left: return i % Colunas > 0 ? _numeros[i - 1] : null;
                case NavigationMoveEvent.Direction.Right: return i % Colunas < Colunas - 1 && i + 1 < _numeros.childCount ? _numeros[i + 1] : _voltar;
                case NavigationMoveEvent.Direction.Up: return i >= Colunas ? _numeros[i - Colunas] : _capitulos[_capitulo];
                default: return i + Colunas < _numeros.childCount ? _numeros[i + Colunas] : _voltar;
            }
        }

        private void MostrarArtigo(int artigo)
        {
            var anterior = _lidos[_capitulo];
            if (_numeros.childCount > 0) Numero(anterior).RemoveFromClassList("numero--lido");
            Numero(artigo).AddToClassList("numero--lido");
            _lidos[_capitulo] = artigo;
            if (artigo != anterior && _perfil.ArtigosDescobertos > 0) _chegadaDoArtigo = 0f;

            // Sem nenhum artigo não há o que ler: a página ensina como conseguir o primeiro.
            var vazio = _perfil.ArtigosDescobertos == 0;
            var descoberto = _perfil.Descobriu(artigo);
            _titulo.text = vazio ? Textos.De("regulamento.como-obter") : string.Format(Textos.De("regulamento.artigo"), artigo);
            _texto.text = Textos.De(vazio ? "regulamento.como-obter.texto" : descoberto ? "artigo." + artigo : "regulamento.lacrado");
            _artigo.EnableInClassList("artigo--como-obter", vazio);
            _artigo.EnableInClassList("artigo--lacrado", !vazio && !descoberto);
            _lacre.style.display = vazio || descoberto ? DisplayStyle.None : DisplayStyle.Flex;
        }

        // ---- Animação ----

        public void Animar(float segundos)
        {
            if (!Aberto) return;
            _movimento.Animar(segundos);
            _chegadaDoArtigo = Mathf.Min(1f, _chegadaDoArtigo + segundos / 0.22f);
            var chegada = 0.9f + 0.1f * Animacao.Mola(_chegadaDoArtigo);
            _artigo.Escalar(chegada, chegada);
            _artigo.style.opacity = _chegadaDoArtigo;
            _lacre.Girar(MenosMovimento.Ligado ? 0f : 7f * (1f - _chegadaDoArtigo) * Mathf.Sin(_chegadaDoArtigo * 20f));
        }
    }
}
