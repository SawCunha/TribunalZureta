using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UIElements;

namespace TribunalZureta
{
    /// <summary>
    /// Os adversários que o jogador pode enfrentar no caso escolhido, com o responsável sempre em primeiro.
    /// Cabem 3 por vez; a faixa desliza até o que recebe a seleção.
    /// </summary>
    internal sealed class FaixaDeJuizes
    {
        private const int Visiveis = 3;
        private const float Passo = 152f, Rapidez = 14f;

        private sealed class Juiz
        {
            public Personagem Quem;
            public VisualElement Moldura;
            public Boneco Rosto;
        }

        private readonly VisualElement _fila, _antes, _depois;
        private readonly Label _nome;
        private readonly Button _historia;
        private readonly Action<VisualElement, bool> _ligarFoco;
        private readonly Func<NavigationMoveEvent.Direction, Focusable> _sair;
        private readonly Dictionary<string, Juiz> _todos = new Dictionary<string, Juiz>();
        private readonly List<Juiz> _aqui = new List<Juiz>();
        private readonly Perfil _perfil;
        private string _casoId;
        private int _escolhido, _janela;
        private float _relogio, _lugar, _trocou = -10f;
        private bool _aberto;

        /// <param name="sair">Para onde vai a seleção quando a direção não leva a outro juiz.</param>
        public FaixaDeJuizes(VisualElement raiz, Perfil perfil, Action<VisualElement, bool> ligarFoco, Func<NavigationMoveEvent.Direction, Focusable> sair)
        {
            _perfil = perfil;
            _ligarFoco = ligarFoco;
            _sair = sair;
            _fila = raiz.Q("oponentes-fila");
            _fila.usageHints = UsageHints.DynamicTransform;
            _antes = raiz.Q("oponentes-antes");
            _depois = raiz.Q("oponentes-depois");
            _nome = raiz.Q<Label>("oponente-nome");
            _historia = raiz.Q<Button>("ler-historia");
            _antes.RegisterCallback<ClickEvent>(_ => Deslizar(_janela - Visiveis));
            _depois.RegisterCallback<ClickEvent>(_ => Deslizar(_janela + Visiveis));
        }

        /// <summary>Confirmou um juiz: com o teclado ou o controle, a seleção segue para o botão de jogar.</summary>
        public event Action<bool> Escolheu;

        public Personagem Escolhido => _aqui[_escolhido].Quem;

        /// <summary>O juiz que está valendo pode receber a seleção, ou null se o caso está lacrado.</summary>
        public VisualElement Selecionavel => _aberto ? _aqui[_escolhido].Moldura : null;

        /// <summary>O jogador já foi absolvido por quem está escolhido, e pode reler a história dele.</summary>
        public bool TemHistoria => _aberto && _perfil.Venceu(Partida.Papel, Escolhido.Id);

        /// <param name="preferido">Id de quem já estava escolhido neste caso, ou null para começar pelo responsável.</param>
        public void Mostrar(string casoId, bool aberto, string preferido)
        {
            if (casoId == _casoId) return; // voltar à foto não desfaz a escolha
            _casoId = casoId;
            foreach (var juiz in _aqui)
            {
                juiz.Moldura.style.display = DisplayStyle.None;
                juiz.Moldura.RemoveFromClassList("oponente--escolhido");
                juiz.Moldura.RemoveFromClassList("oponente--responsavel");
            }
            _aqui.Clear();
            _aberto = aberto;
            foreach (var quem in _perfil.OponentesDisponiveis(Partida.Papel, casoId))
            {
                if (!aberto && _aqui.Count > 0) break; // caso lacrado: só a silhueta de quem espera lá
                var juiz = Pegar(quem);
                juiz.Moldura.style.display = DisplayStyle.Flex;
                juiz.Moldura.style.left = _aqui.Count * Passo;
                juiz.Moldura.SetEnabled(aberto);
                juiz.Moldura.EnableInClassList("oponente--travado", !aberto);
                _aqui.Add(juiz);
            }
            _aqui[0].Moldura.AddToClassList("oponente--responsavel");
            _escolhido = Mathf.Max(0, _aqui.FindIndex(j => j.Quem.Id == preferido));
            if (aberto) _aqui[_escolhido].Moldura.AddToClassList("oponente--escolhido");
            _janela = 0;
            Enquadrar(_escolhido);
            _lugar = Alvo;
            Nomear(_escolhido);
        }

        public void Animar(float relogio, float segundos)
        {
            _relogio = relogio;
            _lugar = MenosMovimento.Ligado ? Alvo : Mathf.Lerp(_lugar, Alvo, 1f - Mathf.Exp(-Rapidez * segundos));
            _fila.Mover(_lugar, 0f);
            if (!_aberto) return;
            for (var i = 0; i < _aqui.Count; i++)
            {
                var falando = i == _escolhido && relogio - _trocou < 1.1f;
                _aqui[i].Rosto.Abrir(falando ? AberturaDaBoca.NoTempo(relogio) : TamanhoDaBoca.Fechada);
                if (i == _escolhido) _aqui[i].Rosto.Mexer(relogio);
            }
        }

        // Com até 3 juízes, ficam no meio.
        private float Alvo => _aqui.Count <= Visiveis ? (Visiveis - _aqui.Count) * Passo / 2f : -_janela * Passo;

        private Juiz Pegar(Personagem quem)
        {
            if (_todos.TryGetValue(quem.Id, out var juiz)) return juiz;
            var moldura = new VisualElement { name = quem.Id, focusable = true };
            moldura.AddToClassList("oponente");
            _fila.Add(moldura);
            juiz = new Juiz { Quem = quem, Moldura = moldura, Rosto = new Boneco(Peca(moldura, "oponente-rosto")) };
            juiz.Rosto.VestirPersonagem(quem.Id, "calmo");
            Peca(moldura, "oponente-lacre");
            Peca(moldura, "oponente-alfinete");
            _todos.Add(quem.Id, juiz);

            var este = juiz;
            _ligarFoco(moldura, true);
            moldura.RegisterCallback<FocusEvent>(_ =>
            {
                var i = _aqui.IndexOf(este);
                Enquadrar(i);
                Nomear(i);
            });
            moldura.RegisterCallback<BlurEvent>(_ => Nomear(_escolhido));
            moldura.RegisterCallback<ClickEvent>(_ => Escolher(_aqui.IndexOf(este), false));
            moldura.RegisterCallback<NavigationSubmitEvent>(_ => Escolher(_aqui.IndexOf(este), true));
            Navegacao.Guiar(moldura, d => Vizinho(_aqui.IndexOf(este), d));
            return juiz;
        }

        private static VisualElement Peca(VisualElement pai, string classe)
        {
            var peca = new VisualElement { pickingMode = PickingMode.Ignore };
            peca.AddToClassList(classe);
            pai.Add(peca);
            return peca;
        }

        private Focusable Vizinho(int i, NavigationMoveEvent.Direction direcao) =>
            direcao == NavigationMoveEvent.Direction.Left && i > 0 ? _aqui[i - 1].Moldura
            : direcao == NavigationMoveEvent.Direction.Right && i + 1 < _aqui.Count ? _aqui[i + 1].Moldura
            : _sair(direcao);

        private void Escolher(int i, bool seguir)
        {
            if (!_aberto) return;
            _aqui[_escolhido].Moldura.RemoveFromClassList("oponente--escolhido");
            _escolhido = i;
            _aqui[i].Moldura.AddToClassList("oponente--escolhido");
            _trocou = _relogio;
            Nomear(i);
            Escolheu?.Invoke(seguir);
        }

        private void Nomear(int i)
        {
            _nome.text = _aberto ? _aqui[i].Quem.Nome : "";
            _historia.style.display = TemHistoria ? DisplayStyle.Flex : DisplayStyle.None;
            _nome.EnableInClassList("oponente-nome--com-historia", TemHistoria);
        }

        private void Enquadrar(int i) => Deslizar(Mathf.Clamp(_janela, i - Visiveis + 1, i));

        private void Deslizar(int janela)
        {
            var ultima = Mathf.Max(0, _aqui.Count - Visiveis);
            _janela = Mathf.Clamp(janela, 0, ultima);
            _antes.style.visibility = _janela > 0 ? Visibility.Visible : Visibility.Hidden;
            _depois.style.visibility = _janela < ultima ? Visibility.Visible : Visibility.Hidden;
        }
    }
}
