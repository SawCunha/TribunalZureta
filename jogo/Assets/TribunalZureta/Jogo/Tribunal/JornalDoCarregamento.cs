using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UIElements;

namespace TribunalZureta
{
    /// <summary>A tela de carregamento de cada caso: um jornal que cobre o tribunal e troca de manchete.</summary>
    internal sealed class JornalDoCarregamento
    {
        private const float Virada = 0.35f, Saida = 0.45f, Altura = 1080f;

        private readonly VisualElement _raiz, _folha, _noticia;
        private readonly Label _titulo, _linha, _espera;
        private readonly Queue<Manchete> _fila = new Queue<Manchete>();
        private readonly List<Manchete> _lidas = new List<Manchete>();
        private Manchete _atual;
        private float _relogio, _publicou, _fechou;
        private bool _fechando, _ultima;

        public JornalDoCarregamento(VisualElement tela)
        {
            _raiz = tela.Q("jornal");
            _folha = tela.Q("jornal-folha");
            _noticia = tela.Q("jornal-noticia");
            _titulo = tela.Q<Label>("jornal-titulo");
            _linha = tela.Q<Label>("jornal-linha");
            _espera = tela.Q<Label>("jornal-espera");
            foreach (var peca in new[] { _raiz, _folha, _noticia }) peca.usageHints = UsageHints.DynamicTransform;
        }

        public bool Aberto { get; private set; }
        public bool TemNoticia => _atual != null;
        /// <summary>A manchete na tela já ficou o bastante para ser lida.</summary>
        public bool Lida => _atual != null && _relogio - _publicou >= Virada + 1.2f + 0.035f * (_atual.Titulo.Length + _atual.Linha.Length);

        public void Abrir(string casoId, int numero)
        {
            _raiz.Q<Label>("jornal-edicao").text = string.Format(Textos.De("jornal.edicao"), numero);
            _raiz.Q("jornal-foto-cena").style.backgroundImage = Boneco.Imagem($"Casos/{casoId}/cenario");
            _raiz.Q("jornal-foto-objeto").style.backgroundImage = Boneco.Imagem($"Casos/{casoId}/objeto");
            Aberto = true;
            _raiz.style.display = DisplayStyle.Flex;
            Avisar("jornal.escrevendo");
            _noticia.style.visibility = Visibility.Hidden;
        }

        public void Avisar(string chave)
        {
            _espera.userData = chave;
            _espera.text = Textos.De(chave);
        }

        /// <summary>Põe na fila. A primeira aparece na hora; as outras, quando a anterior já foi lida.</summary>
        public void Publicar(Manchete noticia)
        {
            _fila.Enqueue(noticia);
            if (_atual == null) Virar();
        }

        /// <summary>A manchete na tela é a última, ou a próxima se ainda não há nenhuma: depois dela, o jornal pode fechar.</summary>
        public void UltimaManchete()
        {
            _fila.Clear();
            _ultima = true;
        }

        /// <summary>Sobe e mostra o tribunal.</summary>
        /// <param name="jaSumido">Sem animação.</param>
        public void Fechar(bool jaSumido)
        {
            if (!Aberto) return;
            Aberto = false;
            _fechando = !jaSumido;
            _fechou = _relogio;
            if (jaSumido) _raiz.style.display = DisplayStyle.None;
        }

        public void Animar(float segundos)
        {
            if (!Aberto && !_fechando) return;
            _relogio += segundos;
            if (Aberto && Lida && !_ultima)
            {
                if (_fila.Count == 0 && _lidas.Count > 1) // carregamento longo: repete na mesma ordem
                {
                    foreach (var lida in _lidas) _fila.Enqueue(lida);
                    _lidas.Clear();
                }
                if (_fila.Count > 0) Virar();
            }
            var virou = Animacao.Mola(Animacao.Parte(_relogio, _publicou, Virada));
            _noticia.Escalar(0.9f + 0.1f * virou, 0.9f + 0.1f * virou);
            _folha.Girar(MenosMovimento.Ligado ? -0.8f : -0.8f + 0.25f * Mathf.Sin(_relogio * 0.8f));
            if (!_fechando) return;
            var saiu = Animacao.Parte(_relogio, _fechou, Saida);
            _raiz.Mover(0f, -Altura * Animacao.Suave(Animacao.Salto(saiu)));
            if (saiu < 1f) return;
            _fechando = false;
            _raiz.style.display = DisplayStyle.None;
        }

        private void Virar()
        {
            _atual = _fila.Dequeue();
            _lidas.Add(_atual);
            _titulo.text = _atual.Titulo;
            _linha.text = _atual.Linha;
            _noticia.style.visibility = Visibility.Visible;
            _publicou = _relogio;
        }
    }
}
