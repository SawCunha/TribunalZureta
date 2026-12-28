using System;
using System.Collections.Generic;
using UnityEngine.UIElements;

namespace TribunalZureta
{
    /// <summary>
    /// A legenda, no tamanho que o jogador escolheu. O que não cabe de uma vez passa em páginas, no tempo de quem lê ou de quem ouve.
    /// </summary>
    internal sealed class LegendaNaTela
    {
        // Medido com a fonte do jogo: enchem a caixa sem subir até o rosto do juiz. Ver Legenda.uss.
        private static readonly int[] LetrasPorTamanho = { 500, 240, 180 };

        private readonly VisualElement _caixa;
        private readonly Label _quem, _texto;
        private readonly int _limite;
        private string _inteiro;
        private List<int> _inicios;
        private int _pagina;
        private float _tempo, _porLetra;

        /// <param name="letras">O maior texto que a caixa de letra normal mostra.</param>
        public LegendaNaTela(VisualElement tela, int letras)
        {
            _caixa = tela.Q("legenda");
            _quem = tela.Q<Label>("legenda-quem");
            _texto = tela.Q<Label>("legenda-texto");
            _limite = Math.Min(letras, LetrasPorTamanho[(int)Opcoes.Legenda]);
            _caixa.EnableInClassList("legenda--grande", Opcoes.Legenda == TamanhoDaLegenda.Grande);
            _caixa.EnableInClassList("legenda--enorme", Opcoes.Legenda == TamanhoDaLegenda.Enorme);
        }

        /// <summary>O texto inteiro, mesmo que só uma parte esteja à vista.</summary>
        public (string Quem, string Texto) Atual { get; private set; }

        /// <summary>Mostra só o fim, se o texto não couber: é o que o jogador acabou de dizer, ou a pergunta que ele tem de responder.</summary>
        public void Mostrar(string quem, string texto)
        {
            _inicios = null;
            Preparar(quem, texto);
            _texto.text = texto != null && texto.Length > _limite ? "..." + texto.Substring(texto.Length - _limite) : texto;
        }

        /// <summary>Mostra desde o começo o que está sendo dito e passa as páginas.</summary>
        /// <param name="novo">Onde começa a parte que acabou de chegar; 0 é um texto novo.</param>
        /// <param name="ouvindo">A voz está nessa parte: a página vai junto. Sem voz, quem lê segue no ritmo dele.</param>
        /// <param name="porLetra">Segundos por letra em cada página.</param>
        public void Ler(string quem, string texto, int novo, bool ouvindo, float porLetra)
        {
            Preparar(quem, texto);
            _inteiro = texto;
            _porLetra = porLetra;
            _inicios = PaginasDaLegenda.Inicios(texto, _limite);
            var pagina = novo == 0 ? 0 : _pagina;
            if (novo == 0) _tempo = 0f;
            if (ouvindo)
                while (pagina + 1 < _inicios.Count && _inicios[pagina + 1] <= novo) pagina++;
            Virar(pagina);
        }

        public void Animar(float segundos)
        {
            if (_inicios == null || _pagina + 1 >= _inicios.Count) return;
            _tempo += segundos;
            if (_tempo >= (_inicios[_pagina + 1] - _inicios[_pagina]) * _porLetra) Virar(_pagina + 1);
        }

        /// <summary>Quem lê mais depressa passa a página antes do tempo.</summary>
        /// <returns>False se a última já está na tela.</returns>
        public bool VirarPagina()
        {
            if (_inicios == null || _pagina + 1 >= _inicios.Count) return false;
            Virar(_pagina + 1);
            return true;
        }

        private void Virar(int pagina)
        {
            if (pagina != _pagina) _tempo = 0f;
            _pagina = pagina;
            _texto.text = PaginasDaLegenda.Pagina(_inteiro, _inicios, pagina);
        }

        private void Preparar(string quem, string texto)
        {
            Atual = (quem, texto);
            _caixa.style.display = string.IsNullOrEmpty(texto) ? DisplayStyle.None : DisplayStyle.Flex;
            _quem.text = quem;
        }
    }
}
