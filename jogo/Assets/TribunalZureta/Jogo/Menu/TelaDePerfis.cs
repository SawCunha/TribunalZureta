using System;
using UnityEngine.UIElements;

namespace TribunalZureta
{
    /// <summary>Lista os saves. Só mostra e avisa o que o jogador escolheu; abrir e apagar ficam com o menu.</summary>
    public sealed class TelaDePerfis
    {
        private readonly VisualElement _raiz;
        private readonly Linha[] _linhas = new Linha[RepositorioPerfil.QuantidadeSlots];

        private struct Linha
        {
            public Button Abrir, Apagar;
            public Label Nome, Resumo, Data, Acao;
        }

        public TelaDePerfis(VisualElement raiz, Action<int> aoAbrir, Action<int> aoPedirParaApagar)
        {
            _raiz = raiz;
            var lista = raiz.Q("perfis");
            for (var i = 0; i < _linhas.Length; i++)
            {
                var slot = i + 1;
                var linha = CriarLinha(slot, lista);
                linha.Abrir.clicked += () => aoAbrir(slot);
                linha.Apagar.clicked += () => aoPedirParaApagar(slot);
                _linhas[i] = linha;
            }
            Navegacao.BaixoVaiPara(_linhas[_linhas.Length - 1].Apagar, () => raiz.Q<Button>("perfis-voltar"));
        }

        public Button BotaoAbrir(int slot) => _linhas[slot - 1].Abrir;
        public Button BotaoApagar(int slot) => _linhas[slot - 1].Apagar;

        /// <returns>O melhor lugar para começar: o último save usado, se ele puder ser aberto.</returns>
        public Focusable Mostrar()
        {
            for (var slot = 1; slot <= _linhas.Length; slot++) Preencher(_linhas[slot - 1], ServicoPerfil.Resumir(slot));
            var ultimo = BotaoAbrir(Opcoes.UltimoPerfil);
            if (ultimo.enabledSelf) return ultimo;
            foreach (var linha in _linhas)
                if (linha.Abrir.enabledSelf) return linha.Abrir;
            return _raiz.Q<Button>("perfis-voltar");
        }

        private static Linha CriarLinha(int slot, VisualElement lista)
        {
            var fila = new VisualElement();
            fila.AddToClassList("perfil-fila");
            lista.Add(fila);

            var linha = new Linha { Abrir = new Button { name = "perfil-" + slot }, Apagar = new Button { name = "apagar-" + slot } };
            linha.Abrir.AddToClassList("botao");
            linha.Abrir.AddToClassList("perfil");
            linha.Apagar.AddToClassList("botao");
            linha.Apagar.AddToClassList("perfil-apagar");
            fila.Add(linha.Abrir);
            fila.Add(linha.Apagar);

            var textos = new VisualElement { pickingMode = PickingMode.Ignore };
            textos.AddToClassList("perfil-textos");
            linha.Abrir.Add(textos);
            linha.Nome = CriarTexto("perfil-nome", textos);
            linha.Resumo = CriarTexto("perfil-detalhe", textos);
            linha.Data = CriarTexto("perfil-detalhe", textos);
            linha.Acao = CriarTexto("perfil-acao", linha.Abrir);
            return linha;
        }

        private static Label CriarTexto(string classe, VisualElement pai)
        {
            var texto = new Label { pickingMode = PickingMode.Ignore };
            texto.AddToClassList(classe);
            pai.Add(texto);
            return texto;
        }

        private static void Preencher(Linha linha, ResumoSlot save)
        {
            linha.Nome.text = string.Format(Textos.De("perfis.nome"), save.Slot);
            linha.Resumo.text = Resumo(save);
            linha.Data.text = save.SalvoEm == null ? "" : string.Format(Textos.De("perfis.salvo"), Textos.DataEHora(save.SalvoEm.Value));
            linha.Data.style.display = save.SalvoEm == null ? DisplayStyle.None : DisplayStyle.Flex;
            linha.Acao.text = save.Estado == EstadoCarga.Novo ? Textos.De("perfis.novo")
                : save.Estado == EstadoCarga.Corrompido ? Textos.De("perfis.recomecar")
                : save.PodeAbrir ? Textos.De("perfis.continuar") : "";
            linha.Abrir.EnableInClassList("perfil--vazio", save.Estado == EstadoCarga.Novo);
            linha.Abrir.SetEnabled(save.PodeAbrir);
            linha.Abrir.EnableInClassList("perfil--bloqueado", !save.PodeAbrir);
            linha.Apagar.text = Textos.De("perfis.apagar");
            linha.Apagar.style.visibility = save.Estado == EstadoCarga.Novo ? Visibility.Hidden : Visibility.Visible;
            linha.Apagar.SetEnabled(save.Estado != EstadoCarga.Novo);
        }

        private static string Resumo(ResumoSlot save)
        {
            switch (save.Estado)
            {
                case EstadoCarga.Novo: return Textos.De("perfis.vazio");
                case EstadoCarga.Corrompido: return Textos.De("perfis.danificado");
                case EstadoCarga.VersaoMaisNova: return Textos.De("perfis.mais-novo");
                case EstadoCarga.ErroDeLeitura: return Textos.De("perfis.ilegivel");
                default: return string.Format(Textos.De("perfis.resumo"), save.Julgamentos, save.CasosTerminados, save.Conquistas);
            }
        }
    }
}
