using System;
using System.Collections.Generic;
using UnityEngine.UIElements;

namespace TribunalZureta
{
    /// <summary>As peças de tela do julgamento: legenda, painel do juiz, campo de escrita e as placas com botões. Não decide nada.</summary>
    internal sealed class QuadroDoJulgamento
    {
        private sealed class Placa
        {
            public string Titulo, Texto;
            public string[] Escolhas;
            public Action<int> AoEscolher;
            public Action AoCancelar;
            public bool Medalhas, NoFim;
        }

        private const float PassoDoRolo = 90f;

        private readonly TribunalEmCena _cena;
        private readonly Action<VisualElement, bool> _ligarFoco;
        private readonly VisualElement _painel, _paciencia, _regras, _irritacao, _caixaDaLegenda, _escrever, _papel, _escolhas;
        private readonly Label _aviso, _nome, _fala, _fase, _inventadas, _contador, _titulo, _corpo;
        private readonly Button _pular;
        private readonly TextField _campo;
        private readonly ScrollView _rolo;
        private readonly List<Placa> _placas = new List<Placa>();
        private readonly PiscaDosMedidores _pisca;
        private readonly LegendaNaTela _legenda;
        private readonly int _letras;
        private Focusable _antes;
        private Action _aoPular;
        private Action<string> _aoEnviar;

        public QuadroDoJulgamento(TribunalEmCena cena, Action<VisualElement, bool> ligarFoco, int letras)
        {
            _cena = cena;
            _ligarFoco = ligarFoco;
            _letras = letras;
            var tela = cena.Tela;
            _aviso = tela.Q<Label>("aviso");
            _painel = tela.Q("painel");
            _nome = tela.Q<Label>("painel-nome");
            _fala = tela.Q<Label>("painel-fala");
            _fase = tela.Q<Label>("painel-fase");
            _inventadas = tela.Q<Label>("painel-inventadas");
            _paciencia = tela.Q("paciencia");
            _regras = tela.Q("regras");
            _irritacao = tela.Q("irritacao");
            _pisca = new PiscaDosMedidores(tela);
            _caixaDaLegenda = tela.Q("legenda");
            _legenda = new LegendaNaTela(tela, letras);
            _pular = tela.Q<Button>("pular");
            _escrever = tela.Q("escrever");
            _campo = tela.Q<TextField>("campo");
            _contador = tela.Q<Label>("contador");
            _papel = tela.Q("papel");
            _titulo = tela.Q<Label>("papel-titulo");
            _rolo = tela.Q<ScrollView>("papel-rolo");
            _corpo = tela.Q<Label>("papel-texto");
            _escolhas = tela.Q("papel-escolhas");

            _pular.clicked += () => Pular();
            ligarFoco(_pular, true);
            _campo.maxLength = letras;
            _campo.RegisterValueChangedCallback(_ => Contar());
            _campo.RegisterCallback<KeyDownEvent>(AoTeclar, TrickleDown.TrickleDown);
            // As letras W, A, S e D também movem a seleção: enquanto se escreve, só o Tab sai do campo.
            _campo.RegisterCallback<NavigationMoveEvent>(e =>
            {
                if (e.direction == NavigationMoveEvent.Direction.Next || e.direction == NavigationMoveEvent.Direction.Previous) return;
                e.StopPropagation();
                _campo.focusController.IgnoreEvent(e);
            }, TrickleDown.TrickleDown);
            foreach (var nome in new[] { "enviar", "fechar-campo" }) ligarFoco(tela.Q(nome), true);
            tela.Q<Button>("enviar").clicked += Enviar;
            tela.Q<Button>("fechar-campo").clicked += FecharCampo;
            Contar();
        }

        public bool Escrevendo { get; private set; }
        public bool TemPlaca => _placas.Count > 0;

        /// <summary>O que está na legenda agora.</summary>
        public (string Quem, string Texto) Legenda => _legenda.Atual;

        // ---- Legenda, aviso e painel ----

        /// <param name="chave">Null esconde.</param>
        public void Avisar(string chave)
        {
            _aviso.style.display = chave == null ? DisplayStyle.None : DisplayStyle.Flex;
            if (chave == null) return;
            _aviso.userData = chave;
            _aviso.text = Textos.De(chave);
        }

        public void Legendar(string quem, string texto) => _legenda.Mostrar(quem, texto);

        /// <summary>Uma fala em andamento; ver <see cref="LegendaNaTela.Ler"/>.</summary>
        public void LegendarFala(string quem, string texto, int novo, bool ouvindo, float porLetra) => _legenda.Ler(quem, texto, novo, ouvindo, porLetra);

        /// <summary>Ver <see cref="LegendaNaTela.VirarPagina"/>.</summary>
        public bool VirarPagina() => _legenda.VirarPagina();

        public void AnimarLegenda(float segundos) => _legenda.Animar(segundos);

        public void Animar(float segundos) => _pisca.Animar(segundos);

        /// <param name="avisar">Ver <see cref="PiscaDosMedidores.Conferir"/>.</param>
        public void Atualizar(Julgamento j, string nome, bool avisar = true)
        {
            _pisca.Conferir(j, avisar);
            _painel.style.display = DisplayStyle.Flex;
            _nome.text = nome;
            _paciencia.Escalar((float)j.Paciencia / j.Juiz.Paciencia, 1f);
            _regras.Escalar((float)j.Nivel / RegrasDoJuiz.NivelMaximo, 1f);
            _irritacao.Escalar(Math.Min(1f, j.Irritacao / 6f), 1f);
            var contam = j.Fase == Fase.Interrogatorio || j.Fase == Fase.SegundaInstancia;
            _fala.style.display = contam ? DisplayStyle.Flex : DisplayStyle.None;
            if (contam) _fala.text = string.Format(Textos.De("partida.fala"), Math.Min(j.Fala, j.TotalDeFalas), j.TotalDeFalas);

            // No recurso, a ordem e as regras do juiz anterior não contam mais.
            var trocou = j.Troca != null && j.JuizAnterior == null;
            _fase.style.display = trocou ? DisplayStyle.Flex : DisplayStyle.None;
            if (trocou) _fase.text = Textos.De("partida.fase." + j.Troca);
            _inventadas.style.display = j.RegrasInventadas.Count > 0 ? DisplayStyle.Flex : DisplayStyle.None;
            var texto = $"<b>{Textos.De("partida.inventadas")}</b>";
            foreach (var regra in j.RegrasInventadas) texto += $"\n{regra.Numero}. {regra.Texto}";
            _inventadas.text = texto;
        }

        /// <param name="aoPular">Null esconde o botão.</param>
        public void PermitirPular(Action aoPular)
        {
            var tinhaFoco = _pular.focusController?.focusedElement == _pular;
            _aoPular = aoPular;
            _pular.style.display = aoPular == null ? DisplayStyle.None : DisplayStyle.Flex;
            // Quem está com um papel ou o livro na frente continua nele.
            if (aoPular != null && (TemPlaca || Escrevendo || _cena.LivroAberto)) return;
            if (aoPular != null) _cena.Selecionar(_pular);
            else if (tinhaFoco) SelecionarAlgo();
        }

        /// <param name="chave">O que Pular diz enquanto não é o de sempre. Null volta ao normal.</param>
        public void RotularPular(string chave)
        {
            _pular.text = Textos.De(chave ?? "partida.pular");
            _pular.EnableInClassList("pular-leitura--guia", chave != null);
        }

        /// <summary>Durante uma cena, só a legenda e Pular ficam na tela, mais embaixo.</summary>
        public void PrepararCena()
        {
            Avisar(null);
            Legendar(null, null);
            _painel.style.display = DisplayStyle.None;
            _caixaDaLegenda.AddToClassList("legenda--na-cena");
            _pular.AddToClassList("pular-leitura--na-cena");
        }

        public void TerminarCena()
        {
            _caixaDaLegenda.RemoveFromClassList("legenda--na-cena");
            _pular.RemoveFromClassList("pular-leitura--na-cena");
        }

        /// <returns>False se não há o que pular.</returns>
        public bool Pular()
        {
            if (_aoPular == null) return false;
            _aoPular();
            return true;
        }

        // ---- Escrever ----

        public void AbrirCampo(Action<string> aoEnviar)
        {
            if (Escrevendo) return;
            Escrevendo = true;
            _aoEnviar = aoEnviar;
            _antes = _cena.Tela.focusController.focusedElement;
            _escrever.style.display = DisplayStyle.Flex;
            _cena.Bloquear(true);
            // Um instante depois, para a letra do botão rápido não entrar no texto.
            _campo.schedule.Execute(() => { if (Escrevendo && !TemPlaca) _cena.Selecionar(_campo); }).StartingIn(60);
        }

        /// <summary>O que foi escrito continua lá, para quem abrir de novo.</summary>
        public void FecharCampo()
        {
            if (!Escrevendo) return;
            Escrevendo = false;
            _escrever.style.display = DisplayStyle.None;
            if (!TemPlaca) _cena.Bloquear(false);
            Devolver(_antes);
        }

        private void Enviar()
        {
            var texto = _campo.value.Trim();
            if (texto.Length == 0 || !Escrevendo) return;
            _cena.Confirmou();
            _campo.value = "";
            FecharCampo();
            _aoEnviar(texto);
        }

        private void AoTeclar(KeyDownEvent e)
        {
            var enter = e.keyCode == UnityEngine.KeyCode.Return || e.keyCode == UnityEngine.KeyCode.KeypadEnter;
            if (!enter && e.character != '\n') return;
            e.StopImmediatePropagation();
            _campo.focusController.IgnoreEvent(e);
            if (enter) Enviar();
        }

        private void Contar() => _contador.text = $"{_campo.value.Length}/{_letras}";

        // ---- Placas ----

        /// <summary>Põe uma placa na frente das outras. Escolher ou cancelar devolve a de trás.</summary>
        /// <param name="aoCancelar">Null: Esc não fecha esta placa.</param>
        /// <param name="medalhas">Abre espaço para as conquistas do resultado.</param>
        /// <param name="noFim">Abre rolada até a última linha.</param>
        public void Mostrar(string titulo, string texto, string[] escolhas, Action<int> aoEscolher, Action aoCancelar, bool medalhas = false, bool noFim = false)
        {
            if (!TemPlaca && !Escrevendo) _antes = _cena.Tela.focusController.focusedElement;
            _placas.Add(new Placa { Titulo = titulo, Texto = texto, Escolhas = escolhas, AoEscolher = aoEscolher, AoCancelar = aoCancelar, Medalhas = medalhas, NoFim = noFim });
            Montar();
        }

        /// <returns>False se a placa da frente não aceita Esc.</returns>
        public bool CancelarPlaca()
        {
            var placa = _placas[_placas.Count - 1];
            if (placa.AoCancelar == null) return false;
            Tirar(placa);
            placa.AoCancelar();
            return true;
        }

        private void Escolher(Placa placa, int escolha)
        {
            if (_placas.Count == 0 || _placas[_placas.Count - 1] != placa) return;
            _cena.Confirmou();
            Tirar(placa);
            placa.AoEscolher(escolha);
        }

        private void Tirar(Placa placa)
        {
            _placas.Remove(placa);
            if (TemPlaca)
            {
                Montar();
                return;
            }
            _papel.RemoveFromClassList("aviso--aberto");
            _cena.Bloquear(Escrevendo);
            _escrever.SetEnabled(true);
            if (Escrevendo) _cena.Selecionar(_campo);
            else Devolver(_antes);
        }

        private void Montar()
        {
            var placa = _placas[_placas.Count - 1];
            _titulo.text = placa.Titulo;
            _corpo.text = placa.Texto;
            _rolo.scrollOffset = UnityEngine.Vector2.zero;
            // A altura do texto só é conhecida depois de ele ser medido.
            if (placa.NoFim) _rolo.schedule.Execute(() =>
            {
                if (TemPlaca && _placas[_placas.Count - 1] == placa) _rolo.scrollOffset = new UnityEngine.Vector2(0f, _rolo.verticalScroller.highValue);
            }).StartingIn(40);
            _escolhas.Clear();
            _papel[0].EnableInClassList("papel--largo", placa.Escolhas.Length > 2);
            _papel[0].EnableInClassList("papel--medalhas", placa.Medalhas);
            for (var i = 0; i < placa.Escolhas.Length; i++)
            {
                var escolha = i;
                var botao = new Button { name = "escolha-" + i, text = placa.Escolhas[i] };
                botao.AddToClassList("botao");
                botao.AddToClassList("papel-escolha");
                botao.clicked += () => Escolher(placa, escolha);
                _ligarFoco(botao, true);
                _escolhas.Add(botao);
                // Para os lados troca de botão; para cima e para baixo rola o texto, sem precisar de mouse.
                Navegacao.Guiar(botao, d =>
                {
                    if (d == NavigationMoveEvent.Direction.Up || d == NavigationMoveEvent.Direction.Down)
                    {
                        _rolo.scrollOffset += new UnityEngine.Vector2(0f, d == NavigationMoveEvent.Direction.Up ? -PassoDoRolo : PassoDoRolo);
                        return null;
                    }
                    var outro = escolha + (d == NavigationMoveEvent.Direction.Right ? 1 : -1);
                    return outro >= 0 && outro < _escolhas.childCount ? _escolhas[outro] : null;
                });
            }
            _cena.Bloquear(true);
            _escrever.SetEnabled(false);
            _papel.AddToClassList("aviso--aberto");
            _cena.Selecionar(_escolhas[0]);
        }

        private void Devolver(Focusable alvo)
        {
            if (alvo is VisualElement e && e.panel != null && e.canGrabFocus && e.resolvedStyle.display == DisplayStyle.Flex) _cena.Selecionar(alvo);
            else SelecionarAlgo();
        }

        public void SelecionarAlgo() => _cena.Selecionar(_cena.Acoes.Primeira ?? _cena.Tela.Q("voltar"));
    }
}
