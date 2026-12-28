using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using UnityEngine.UIElements;

namespace TribunalZureta
{
    /// <summary>
    /// Os juízes em forma de livro: à esquerda, os rostos na ordem dos casos e o placar contra o escolhido; à direita, a história dele,
    /// que só abre depois da primeira absolvição.
    /// </summary>
    internal sealed class LivroDosJuizes
    {
        private const int Colunas = 5;
        private const float EntreRostos = 114f;

        private sealed class Ficha
        {
            public Personagem Quem;
            public string CasoId;
            public bool Encontrado, Venceu;
            public VisualElement Moldura;
            public Boneco Rosto;
        }

        private readonly VisualElement _rostos, _placar, _pagina, _paragrafos, _lacre;
        private readonly Label _nome, _total, _vitorias, _derrotas, _titulo, _aviso;
        private readonly Button _voltar;
        private readonly Action<VisualElement, bool> _ligarFoco;
        private readonly Action _aoFechar;
        private readonly MovimentoDoLivro _movimento;
        private readonly List<Ficha> _fichas = new List<Ficha>();
        private Perfil _perfil;
        private int _escolhido;
        private float _chegada = 1f, _relogio;

        /// <param name="ligarFoco">Som e seleção da tela que mostra o livro.</param>
        /// <param name="aoFechar">Devolve a seleção a quem abriu o livro.</param>
        public LivroDosJuizes(VisualElement raiz, Action<VisualElement, bool> ligarFoco, Action aoFechar)
        {
            _ligarFoco = ligarFoco;
            _aoFechar = aoFechar;
            _movimento = new MovimentoDoLivro(raiz);
            _rostos = raiz.Q("juizes-rostos");
            _placar = raiz.Q("juizes-placar");
            _pagina = raiz.Q("juizes-pagina");
            _paragrafos = raiz.Q("juizes-historia");
            _lacre = raiz.Q("juizes-lacre");
            _nome = raiz.Q<Label>("juizes-nome");
            _total = raiz.Q<Label>("juizes-total");
            _vitorias = raiz.Q<Label>("juizes-vitorias");
            _derrotas = raiz.Q<Label>("juizes-derrotas");
            _titulo = raiz.Q<Label>("juizes-titulo");
            _aviso = raiz.Q<Label>("juizes-aviso");
            _voltar = raiz.Q<Button>("juizes-voltar");
            _pagina.usageHints = UsageHints.DynamicTransform;
            _voltar.clicked += Fechar;
            _ligarFoco(_voltar, true);
            Navegacao.Guiar(_voltar, d => d == NavigationMoveEvent.Direction.Left || d == NavigationMoveEvent.Direction.Up ? _fichas[_escolhido].Moldura : null);
        }

        public bool Aberto { get; private set; }

        /// <returns>O rosto que deve receber a seleção.</returns>
        public VisualElement Abrir(Perfil perfil)
        {
            _perfil = perfil;
            Aberto = true;
            if (_fichas.Count == 0)
                foreach (var caso in perfil.Casos) Criar(caso);
            foreach (var ficha in _fichas)
            {
                ficha.Venceu = perfil.Venceu(Papel.Bandido, ficha.Quem.Id);
                ficha.Encontrado = ficha.Venceu || perfil.Liberado(ficha.CasoId) || perfil.PlacarContra(Papel.Bandido, ficha.Quem.Id).Julgamentos > 0;
                ficha.Moldura.EnableInClassList("juiz--oculto", !ficha.Encontrado);
                ficha.Moldura.EnableInClassList("juiz--vencido", ficha.Venceu);
            }
            _total.text = string.Format(Textos.De("juizes.total"), _fichas.Count(f => f.Venceu), _fichas.Count);
            Mostrar(_escolhido);
            _movimento.Abrir();
            return _fichas[_escolhido].Moldura;
        }

        public void Fechar()
        {
            if (!Aberto) return;
            Aberto = false;
            _aoFechar();
            _movimento.Fechar();
        }

        private void Criar(Caso caso)
        {
            var i = _fichas.Count;
            var moldura = new VisualElement { name = "juiz-" + caso.Juiz, focusable = true };
            moldura.AddToClassList("juiz");
            moldura.style.left = i % Colunas * EntreRostos;
            moldura.style.top = i / Colunas * EntreRostos;
            var rosto = new VisualElement { pickingMode = PickingMode.Ignore };
            rosto.AddToClassList("juiz-rosto");
            moldura.Add(rosto);
            var lacre = new VisualElement { pickingMode = PickingMode.Ignore };
            lacre.AddToClassList("juiz-lacre");
            moldura.Add(lacre);
            _rostos.Add(moldura);

            var ficha = new Ficha { Quem = _perfil.Personagem(caso.Juiz), CasoId = caso.Id, Moldura = moldura, Rosto = new Boneco(rosto) };
            ficha.Rosto.VestirPersonagem(caso.Juiz, "calmo");
            _fichas.Add(ficha);
            _ligarFoco(moldura, true);
            moldura.RegisterCallback<FocusEvent>(_ => Escolher(i));
            Navegacao.Guiar(moldura, d => Vizinho(i, d));
        }

        private Focusable Vizinho(int i, NavigationMoveEvent.Direction direcao)
        {
            switch (direcao)
            {
                case NavigationMoveEvent.Direction.Left: return i % Colunas > 0 ? _fichas[i - 1].Moldura : null;
                case NavigationMoveEvent.Direction.Right: return i % Colunas < Colunas - 1 && i + 1 < _fichas.Count ? _fichas[i + 1].Moldura : _voltar;
                case NavigationMoveEvent.Direction.Up: return i >= Colunas ? _fichas[i - Colunas].Moldura : null;
                default: return i + Colunas < _fichas.Count ? _fichas[i + Colunas].Moldura : _voltar;
            }
        }

        private void Escolher(int i)
        {
            if (i == _escolhido) return;
            _movimento.Virar(i > _escolhido);
            Mostrar(i);
        }

        private void Mostrar(int i)
        {
            _fichas[_escolhido].Moldura.RemoveFromClassList("juiz--escolhido");
            _fichas[_escolhido].Rosto.Trocar(false);
            _escolhido = i;
            _chegada = 0f;
            _relogio = 0f;
            var ficha = _fichas[i];
            ficha.Moldura.AddToClassList("juiz--escolhido");

            var placar = _perfil.PlacarContra(Papel.Bandido, ficha.Quem.Id);
            _nome.text = ficha.Encontrado ? ficha.Quem.Nome : Textos.De("juizes.desconhecido");
            _placar.style.visibility = ficha.Encontrado ? Visibility.Visible : Visibility.Hidden;
            _vitorias.text = string.Format(Textos.De("juizes.vitorias"), placar.Absolvicoes);
            _derrotas.text = string.Format(Textos.De("juizes.derrotas"), placar.Derrotas);

            _paragrafos.Clear();
            _pagina.EnableInClassList("juizes-pagina--lacrada", !ficha.Venceu);
            _titulo.style.display = ficha.Venceu ? DisplayStyle.Flex : DisplayStyle.None;
            _lacre.style.display = _aviso.style.display = ficha.Venceu ? DisplayStyle.None : DisplayStyle.Flex;
            if (!ficha.Venceu)
            {
                _aviso.text = ficha.Encontrado ? string.Format(Textos.De("juizes.trancada"), ficha.Quem.Nome) : Textos.De("juizes.longe");
                return;
            }
            var historia = Historia.Ler(ServicoPerfil.LerTexto(Historia.Caminho(ficha.Quem.Id)), Opcoes.Idioma);
            _titulo.text = historia.Titulo;
            foreach (var texto in historia.Texto)
            {
                var linha = new Label(texto) { pickingMode = PickingMode.Ignore };
                linha.AddToClassList("juizes-paragrafo");
                _paragrafos.Add(linha);
            }
        }

        public void Animar(float segundos)
        {
            if (!Aberto) return;
            _movimento.Animar(segundos);
            _relogio += segundos;
            _chegada = Mathf.Min(1f, _chegada + segundos / 0.3f);
            _pagina.style.opacity = _chegada;
            _pagina.Mover(0f, 14f * (1f - Animacao.Suave(Animacao.Salto(_chegada))));

            var ficha = _fichas[_escolhido];
            if (!ficha.Encontrado) return;
            ficha.Rosto.Abrir(_relogio < 1.1f ? AberturaDaBoca.NoTempo(_relogio) : TamanhoDaBoca.Fechada);
            ficha.Rosto.Mexer(_relogio);
        }
    }
}
