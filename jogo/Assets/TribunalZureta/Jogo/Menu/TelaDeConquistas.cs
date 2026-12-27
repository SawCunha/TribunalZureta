using System;
using UnityEngine;
using UnityEngine.UIElements;

namespace TribunalZureta
{
    /// <summary>Mostra as medalhas de um perfil e os detalhes da que está selecionada.</summary>
    public sealed class TelaDeConquistas
    {
        private const int Colunas = 5; // como em Menu.uss

        private readonly VisualElement _raiz, _medalhas;
        private readonly Action<VisualElement> _ligarFoco;
        private Perfil _perfil;

        /// <param name="ligarFoco">Dá a cada medalha o mesmo comportamento de seleção dos botões do menu.</param>
        public TelaDeConquistas(VisualElement raiz, Action<VisualElement> ligarFoco)
        {
            _raiz = raiz;
            _medalhas = raiz.Q("medalhas");
            _ligarFoco = ligarFoco;
        }

        /// <returns>A primeira medalha, para receber a seleção.</returns>
        public VisualElement Mostrar(Perfil perfil)
        {
            _perfil = perfil;
            _medalhas.Clear();
            var ganhas = 0;
            foreach (var conquista in perfil.Conquistas)
            {
                _medalhas.Add(CriarMedalha(conquista));
                if (perfil.Conquistou(conquista.Id)) ganhas++;
            }
            _raiz.Q<Label>("conquistas-total").text = string.Format(Textos.De("conquistas.total"), ganhas, perfil.Conquistas.Count);
            Detalhar(perfil.Conquistas[0]);
            return _medalhas[0];
        }

        private VisualElement CriarMedalha(Conquista conquista)
        {
            var medalha = new VisualElement { name = conquista.Id, focusable = true };
            medalha.AddToClassList("medalha");
            medalha.EnableInClassList("medalha--falta", !_perfil.Conquistou(conquista.Id));

            var simbolo = new VisualElement { pickingMode = PickingMode.Ignore };
            simbolo.AddToClassList("medalha-simbolo");
            simbolo.style.backgroundImage = Background.FromVectorImage(Resources.Load<VectorImage>("Conquistas/" + conquista.Id));
            medalha.Add(simbolo);

            var nome = new Label(Nome(conquista)) { pickingMode = PickingMode.Ignore };
            nome.AddToClassList("medalha-nome");
            medalha.Add(nome);

            medalha.RegisterCallback<FocusEvent>(_ => Detalhar(conquista));
            if (_medalhas.childCount + Colunas >= _perfil.Conquistas.Count) Navegacao.BaixoVaiPara(medalha, () => _raiz.Q<Button>("conquistas-voltar"));
            _ligarFoco(medalha);
            return medalha;
        }

        private void Detalhar(Conquista conquista)
        {
            _raiz.Q<Label>("detalhe-nome").text = Nome(conquista) + (conquista.Rara ? " · " + Textos.De("conquistas.rara") : "");
            _raiz.Q<Label>("detalhe-descricao").text = Textos.De($"conquista.{conquista.Id}.descricao");

            var ganhaEm = _perfil.GanhaEm(conquista.Id);
            var emEtapas = conquista.Meta > 1 && !_perfil.Conquistou(conquista.Id);
            var andamento = _perfil.Andamento(conquista);
            _raiz.Q<Label>("detalhe-situacao").text =
                ganhaEm != null ? string.Format(Textos.De("conquistas.ganha"), Textos.Data(ganhaEm.Value))
                : emEtapas ? string.Format(Textos.De("conquistas.total"), andamento, conquista.Meta)
                : Textos.De("conquistas.falta");
            _raiz.Q("detalhe-barra").style.display = emEtapas ? DisplayStyle.Flex : DisplayStyle.None;
            _raiz.Q("detalhe-andamento").style.width = Length.Percent(100f * andamento / conquista.Meta);
        }

        private static string Nome(Conquista conquista) => Textos.De($"conquista.{conquista.Id}.nome");
    }
}
