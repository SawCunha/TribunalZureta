using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine.UIElements;

namespace TribunalZureta
{
    /// <summary>
    /// Modo de tela, resolução e VSync, na aba Tela, e a placa que pede para confirmar. O modo troca na hora; a resolução espera "Aplicar",
    /// para dar para olhar a lista sem a tela mudar a cada passo.
    /// </summary>
    public sealed class OpcoesDeTela
    {
        private readonly VisualElement _painel, _linhaDaResolucao;
        private readonly Seletor _modo, _resolucao, _vsync;
        private readonly Button _aplicar, _desfazer;
        private readonly Label _contagem;
        private readonly Action _som, _fechar;
        private readonly Action<VisualElement, Focusable, Focusable> _abrir;

        private IReadOnlyList<Tamanho> _lista;
        private int _versao, _segundos;
        private bool _aberta;

        /// <param name="abrir">Abre uma placa: a placa, quem recebe a seleção depois e quem a recebe agora.</param>
        /// <param name="fechar">Fecha a placa de cima; quem fecha chama <see cref="AoFechar"/>.</param>
        public OpcoesDeTela(VisualElement tela, Action som, Action<VisualElement, Focusable, Focusable> abrir, Action fechar)
        {
            _som = som;
            _abrir = abrir;
            _fechar = fechar;
            Placa = tela.Q("tela-confirmar");
            _painel = tela.Q("painel-tela");
            _linhaDaResolucao = tela.Q("linha-resolucao");
            _modo = tela.Q<Seletor>("modo-de-tela");
            _resolucao = tela.Q<Seletor>("resolucao");
            _vsync = tela.Q<Seletor>("vsync");
            _aplicar = tela.Q<Button>("resolucao-aplicar");
            _desfazer = tela.Q<Button>("tela-desfazer");
            _contagem = tela.Q<Label>("tela-contagem");
            Controle.Desfazer(); // a tela foi recriada no meio de um teste: não há mais onde confirmar

            _modo.Mudou += i => Experimentar(Controle.Confirmada.ComModo(i == 1), _modo);
            _resolucao.Mudou += _ =>
            {
                MostrarAplicar();
                _som();
            };
            _vsync.Mudou += i =>
            {
                Opcoes.VSync = i == 1;
                _som();
            };
            _aplicar.clicked += Aplicar;
            _desfazer.clicked += _fechar;
            tela.Q<Button>("tela-manter").clicked += () =>
            {
                Controle.Confirmar();
                _fechar();
            };

            // Confirmar na linha aplica o que está nela, em vez de passar para a próxima.
            _resolucao.RegisterCallback<NavigationSubmitEvent>(e =>
            {
                if (!Falta) return;
                e.StopImmediatePropagation();
                Aplicar();
            }, TrickleDown.TrickleDown);
            Navegacao.BaixoVaiPara(_modo, () => _resolucao);
            Navegacao.CimaVaiPara(_resolucao, () => _modo);
            Navegacao.BaixoVaiPara(_resolucao, () => Falta ? _aplicar : Abaixo(_linhaDaResolucao));
            Navegacao.Guiar(_aplicar, direcao => direcao switch
            {
                NavigationMoveEvent.Direction.Down => Abaixo(_linhaDaResolucao),
                NavigationMoveEvent.Direction.Right => null,
                _ => _resolucao
            });
            Navegacao.CimaVaiPara(_vsync, () => _resolucao);
            Navegacao.BaixoVaiPara(_vsync, () => Abaixo(_vsync));
            Mostrar();
        }

        /// <summary>"Ficou bom?"</summary>
        public VisualElement Placa { get; }

        private static ControleDeTela Controle => TelaDoJogo.Controle;

        /// <summary>A resolução na linha ainda não é a da tela.</summary>
        private bool Falta => _lista[_resolucao.Indice] != Controle.Monitor.Efetivo(Controle.Atual);

        /// <summary>Uma vez por quadro: a contagem e o que mudou por fora, como Alt+Enter ou outro monitor.</summary>
        public void Atualizar()
        {
            if (_versao != Controle.Versao) Mostrar();
            if (!_aberta) return;
            if (!Controle.EmTeste) _fechar();
            else if (_segundos != Controle.Faltam) MostrarContagem();
        }

        /// <summary>Refaz as linhas pelo que está na tela. A resolução olhada e não aplicada é esquecida.</summary>
        public void Mostrar()
        {
            _versao = Controle.Versao;
            var (atual, monitor) = (Controle.Atual, Controle.Monitor);
            _lista = monitor.Resolucoes(atual.EmJanela);
            var recomendada = monitor.Recomendada(atual.EmJanela);
            _modo.Definir(new[] { Textos.De("opcoes.tela.cheia"), Textos.De("opcoes.tela.janela") }, atual.EmJanela ? 1 : 0);
            _resolucao.Definir(_lista.Select(t => Nome(t, t == recomendada)).ToArray(), Math.Max(0, _lista.ToList().IndexOf(monitor.Efetivo(atual))));
            _vsync.Rotulo = $"{Textos.De("opcoes.tela.vsync")}\n<size=24>{Textos.De("opcoes.tela.vsync.explica")}</size>";
            _vsync.Definir(new[] { Textos.De("opcoes.registro.desligado"), Textos.De("opcoes.registro.ligado") }, Opcoes.VSync ? 1 : 0);
            MostrarAplicar();
            MostrarContagem();
        }

        /// <summary>A placa fechou. Sem confirmação, por qualquer caminho, a tela volta ao que era.</summary>
        public void AoFechar()
        {
            _aberta = false;
            Controle.Desfazer();
            Mostrar();
        }

        private void Aplicar()
        {
            var tamanho = _lista[_resolucao.Indice];
            // A recomendada fica guardada como "a do monitor": se ele mudar, ela muda junto.
            var recomendada = tamanho == Controle.Monitor.Recomendada(Controle.Atual.EmJanela);
            Experimentar(Controle.Confirmada.ComTamanho(recomendada ? default : tamanho), _resolucao);
        }

        // A seleção começa em desfazer: com a tela preta, apertar qualquer coisa volta ao que era, e um aperto repetido não confirma sem querer.
        private void Experimentar(EscolhaDeTela nova, Focusable origem)
        {
            if (_aberta || !Controle.Experimentar(nova))
            {
                Mostrar();
                return;
            }
            Mostrar();
            _aberta = true;
            _abrir(Placa, origem, _desfazer);
        }

        private void MostrarAplicar()
        {
            // Botão desligado perde a seleção: ela passa para a linha.
            if (!Falta && _aplicar.focusController?.focusedElement == _aplicar) _resolucao.Focus();
            _aplicar.SetEnabled(Falta);
        }

        private void MostrarContagem()
        {
            _segundos = Controle.Faltam;
            _contagem.text = string.Format(Textos.De("opcoes.tela.contagem"), _segundos);
        }

        private static string Nome(Tamanho tamanho, bool recomendada) =>
            $"{tamanho.Largura} × {tamanho.Altura}" + (recomendada ? $"\n<size=22>{Textos.De("opcoes.tela.recomendada")}</size>" : "");

        // A linha seguinte da aba, seja qual for.
        private Focusable Abaixo(VisualElement linha)
        {
            for (var i = _painel.IndexOf(linha) + 1; i < _painel.childCount; i++)
            {
                if (_painel[i].canGrabFocus) return _painel[i];
                var dentro = _painel[i].Query<VisualElement>().Where(e => e.canGrabFocus).First();
                if (dentro != null) return dentro;
            }
            return null;
        }
    }
}
