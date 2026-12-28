using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UIElements;

namespace TribunalZureta
{
    /// <summary>
    /// O retrato do juiz e a história dele, por cima da tela. Serve para a primeira absolvição
    /// (<see cref="ResumoProgresso.HistoriaLiberada"/>) e para reler na seleção de casos.
    /// </summary>
    internal sealed class QuadroDaHistoria
    {
        private const float InicioDoTexto = 0.7f, EntreParagrafos = 0.45f, DuracaoDaFala = 2.6f;

        private readonly VisualElement _fundo, _folha, _retrato, _paragrafos;
        private readonly Label _nome, _titulo;
        private readonly Button _voltar;
        private readonly Boneco _juiz;
        private readonly Action _aoFechar;
        private readonly List<Label> _linhas = new List<Label>();
        private float _relogio;

        /// <param name="ligarFoco">Som e seleção da tela que mostra o quadro.</param>
        /// <param name="aoFechar">Devolve a seleção a quem abriu o quadro.</param>
        public QuadroDaHistoria(VisualElement raiz, Action<VisualElement, bool> ligarFoco, Action aoFechar)
        {
            _aoFechar = aoFechar;
            _fundo = raiz.Q("historia-fundo");
            _folha = raiz.Q("historia-folha");
            _retrato = raiz.Q("historia-retrato");
            _paragrafos = raiz.Q("historia-texto");
            _nome = raiz.Q<Label>("historia-nome");
            _titulo = raiz.Q<Label>("historia-titulo");
            _voltar = raiz.Q<Button>("historia-voltar");
            _juiz = new Boneco(raiz.Q("historia-juiz"));
            _folha.usageHints = _retrato.usageHints = UsageHints.DynamicTransform;
            _voltar.clicked += Fechar;
            ligarFoco(_voltar, true);
        }

        public bool Aberto { get; private set; }

        /// <returns>O botão que deve receber a seleção.</returns>
        public VisualElement Abrir(Personagem juiz)
        {
            var historia = Historia.Ler(ServicoPerfil.LerTexto(Historia.Caminho(juiz.Id)), Opcoes.Idioma);
            Aberto = true;
            _relogio = 0f;
            _nome.text = juiz.Nome;
            _titulo.text = historia.Titulo;
            _juiz.VestirPersonagem(juiz.Id, "calmo");
            _paragrafos.Clear();
            _linhas.Clear();
            foreach (var texto in historia.Texto)
            {
                var linha = new Label(texto) { pickingMode = PickingMode.Ignore, usageHints = UsageHints.DynamicTransform };
                linha.AddToClassList("historia-paragrafo");
                _paragrafos.Add(linha);
                _linhas.Add(linha);
            }
            _fundo.style.display = DisplayStyle.Flex;
            Animar(0f); // o primeiro quadro já sai fora do lugar, sem piscar
            return _voltar;
        }

        public void Fechar()
        {
            if (!Aberto) return;
            Aberto = false;
            _aoFechar();
            _fundo.style.display = DisplayStyle.None;
        }

        public void Animar(float segundos)
        {
            if (!Aberto) return;
            _relogio += segundos;
            _fundo.style.opacity = Animacao.Parte(_relogio, 0f, 0.15f);

            // O retrato cai pendurado e balança até parar quase de todo; a folha entra por baixo dele.
            var queda = Animacao.Mola(Animacao.Parte(_relogio, 0.05f, 0.45f));
            var embalo = 7f * Mathf.Exp(-1.6f * _relogio);
            _retrato.Mover(0f, -900f * (1f - queda));
            _retrato.Girar(MenosMovimento.Ligado ? 0f : (0.9f + embalo) * Mathf.Sin(_relogio * 2.6f));
            var chegada = Animacao.Mola(Animacao.Parte(_relogio, 0.2f, 0.5f));
            _folha.Mover(1300f * (1f - chegada), 0f);

            for (var i = 0; i < _linhas.Count; i++)
            {
                var parte = Animacao.Parte(_relogio, InicioDoTexto + i * EntreParagrafos, 0.4f);
                _linhas[i].style.opacity = parte;
                _linhas[i].Mover(0f, 18f * (1f - Animacao.Suave(Animacao.Salto(parte))));
            }

            _juiz.Abrir(_relogio > InicioDoTexto && _relogio < InicioDoTexto + DuracaoDaFala ? AberturaDaBoca.NoTempo(_relogio) : TamanhoDaBoca.Fechada);
            _juiz.Mexer(_relogio);
        }
    }
}
