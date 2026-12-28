using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using UnityEngine.UIElements;

namespace TribunalZureta
{
    /// <summary>Mostra as medalhas de um perfil, por grupo, e os detalhes da que está selecionada.</summary>
    public sealed class TelaDeConquistas
    {
        internal const int Colunas = 5; // como em Menu.uss

        private readonly VisualElement _raiz, _grupos;
        private readonly ScrollView _rolo;
        private readonly Button _voltar;
        private readonly Action<VisualElement> _ligarFoco;
        private readonly List<List<VisualElement>> _fileiras = new List<List<VisualElement>>();
        private Perfil _perfil;
        private HashSet<string> _novas;
        private VisualElement _ultima;

        /// <param name="ligarFoco">Dá a cada medalha o mesmo comportamento de seleção dos botões do menu.</param>
        public TelaDeConquistas(VisualElement raiz, Action<VisualElement> ligarFoco)
        {
            _raiz = raiz;
            _rolo = raiz.Q<ScrollView>("medalhas-rolo");
            _grupos = raiz.Q("medalhas");
            _voltar = raiz.Q<Button>("conquistas-voltar");
            _ligarFoco = ligarFoco;
            _rolo.verticalScroller.slider.focusable = false; // quem rola é a seleção ou o mouse
            Navegacao.Guiar(_voltar, d => d == NavigationMoveEvent.Direction.Up ? _ultima : null);
        }

        /// <returns>A primeira medalha, para receber a seleção.</returns>
        public VisualElement Mostrar(Perfil perfil)
        {
            _perfil = perfil;
            _novas = new HashSet<string>(perfil.TirarNovas().Select(c => c.Id));
            _grupos.Clear();
            _fileiras.Clear();
            _rolo.scrollOffset = Vector2.zero;

            var grupos = perfil.Conquistas.GroupBy(c => c.Grupo).OrderBy(g => g.Key).ToList();
            foreach (var grupo in grupos) CriarGrupo(grupo, grupos.Count > 1);
            _raiz.Q<Label>("conquistas-total").text = string.Format(Textos.De("conquistas.total"), perfil.Conquistas.Count(c => perfil.Conquistou(c.Id)), perfil.Conquistas.Count);
            Detalhar(grupos[0].First());
            return _ultima = _fileiras[0][0];
        }

        private void CriarGrupo(IGrouping<GrupoDeConquistas, Conquista> grupo, bool comTitulo)
        {
            var titulo = new Label(Textos.De("conquistas.grupo." + grupo.Key)) { pickingMode = PickingMode.Ignore };
            titulo.AddToClassList("medalhas-titulo");
            if (comTitulo) _grupos.Add(titulo);
            var medalhas = new VisualElement { name = "medalhas-" + grupo.Key };
            medalhas.AddToClassList("medalhas");
            _grupos.Add(medalhas);

            var primeira = _fileiras.Count;
            var coluna = Colunas;
            foreach (var conquista in grupo)
            {
                if (coluna == Colunas)
                {
                    _fileiras.Add(new List<VisualElement>());
                    coluna = 0;
                }
                var fileira = _fileiras.Count - 1;
                var medalha = CriarMedalha(conquista, fileira, coluna++, comTitulo && fileira == primeira ? titulo : null);
                _fileiras[fileira].Add(medalha);
                medalhas.Add(medalha);
            }
        }

        /// <param name="titulo">O nome do grupo, na primeira fileira dele: aparece junto ao rolar. Null nas outras.</param>
        private VisualElement CriarMedalha(Conquista conquista, int fileira, int coluna, VisualElement titulo)
        {
            var medalha = new VisualElement { name = conquista.Id, focusable = true };
            medalha.AddToClassList("medalha");
            medalha.EnableInClassList("medalha--falta", !_perfil.Conquistou(conquista.Id));

            medalha.Add(CriarSimbolo(Escondida(conquista) ? "secreta" : conquista.Id));
            var nome = new Label(NomeNaTela(conquista)) { pickingMode = PickingMode.Ignore };
            nome.AddToClassList("medalha-nome");
            medalha.Add(nome);
            if (_novas.Contains(conquista.Id))
            {
                var nova = new Label(Textos.De("conquistas.nova")) { pickingMode = PickingMode.Ignore };
                nova.AddToClassList("medalha-nova");
                medalha.Add(nova);
            }

            medalha.RegisterCallback<FocusEvent>(_ =>
            {
                _ultima = medalha;
                Detalhar(conquista);
                if (!(medalha.layout.height > 0f)) return; // a tela ainda está abrindo, já no começo da lista
                if (titulo != null) _rolo.ScrollTo(titulo);
                _rolo.ScrollTo(medalha);
            });
            Navegacao.Guiar(medalha, d => Vizinha(fileira, coluna, d));
            _ligarFoco(medalha);
            return medalha;
        }

        /// <returns>Null se não há para onde ir.</returns>
        private Focusable Vizinha(int fileira, int coluna, NavigationMoveEvent.Direction direcao)
        {
            switch (direcao)
            {
                case NavigationMoveEvent.Direction.Left: return coluna > 0 ? _fileiras[fileira][coluna - 1] : null;
                case NavigationMoveEvent.Direction.Right: return coluna + 1 < _fileiras[fileira].Count ? _fileiras[fileira][coluna + 1] : null;
                case NavigationMoveEvent.Direction.Up: return fileira > 0 ? NaColuna(fileira - 1) : null;
                default: return fileira + 1 < _fileiras.Count ? (Focusable)NaColuna(fileira + 1) : _voltar;
            }

            // A última fileira de um grupo pode ser mais curta.
            VisualElement NaColuna(int f) => _fileiras[f][Mathf.Min(coluna, _fileiras[f].Count - 1)];
        }

        private void Detalhar(Conquista conquista)
        {
            var escondida = Escondida(conquista);
            _raiz.Q<Label>("detalhe-nome").text = NomeNaTela(conquista) + (conquista.Rara && !escondida ? " · " + Textos.De("conquistas.rara") : "");
            _raiz.Q<Label>("detalhe-descricao").text = Textos.De(escondida ? "conquistas.secreta.dica" : $"conquista.{conquista.Id}.descricao");

            var ganhaEm = _perfil.GanhaEm(conquista.Id);
            // "2 de 3" já entregaria uma secreta.
            var emEtapas = conquista.Meta > 1 && !_perfil.Conquistou(conquista.Id) && !escondida;
            var andamento = _perfil.Andamento(conquista);
            _raiz.Q<Label>("detalhe-situacao").text =
                ganhaEm != null ? string.Format(Textos.De("conquistas.ganha"), Textos.Data(ganhaEm.Value))
                : emEtapas ? string.Format(Textos.De("conquistas.total"), andamento, conquista.Meta)
                : Textos.De("conquistas.falta");
            _raiz.Q("detalhe-barra").style.display = emEtapas ? DisplayStyle.Flex : DisplayStyle.None;
            _raiz.Q("detalhe-andamento").style.width = Length.Percent(100f * andamento / conquista.Meta);
        }

        private bool Escondida(Conquista conquista) => conquista.Secreta && !_perfil.Conquistou(conquista.Id);

        private string NomeNaTela(Conquista conquista) => Escondida(conquista) ? Textos.De("conquistas.secreta") : Nome(conquista);

        internal static string Nome(Conquista conquista) => Textos.De($"conquista.{conquista.Id}.nome");

        /// <param name="desenho">Um dos arquivos de Resources/Conquistas.</param>
        internal static VisualElement CriarSimbolo(string desenho)
        {
            var simbolo = new VisualElement { pickingMode = PickingMode.Ignore };
            simbolo.AddToClassList("medalha-simbolo");
            simbolo.style.backgroundImage = Background.FromVectorImage(Resources.Load<VectorImage>("Conquistas/" + desenho));
            return simbolo;
        }
    }
}
