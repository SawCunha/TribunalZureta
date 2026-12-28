using System;
using UnityEngine;
using UnityEngine.UIElements;

namespace TribunalZureta
{
    /// <summary>Quadros antes do vídeo de abertura: avisos e créditos, cada um apresentado por um personagem.
    /// Ficam na interface, e não no vídeo, para acompanhar o idioma do jogador.</summary>
    internal sealed class AvisosDaAbertura
    {
        private const float Entrada = 0.45f, Saida = 0.22f, TempoFalando = 1.6f;

        private sealed class Quadro
        {
            public VisualElement Raiz, Figura, Placa;
            public Boneco Boneco;
            public float Duracao;
        }

        private readonly VisualElement _raiz, _raios;
        private readonly Quadro[] _quadros;
        private readonly Action _aoMostrar;
        private int _atual = -1;
        private float _relogio, _saida = -1f; // _saida negativa: o quadro ainda está em cena
        private float _giro;

        /// <param name="aoMostrar">Chamado quando cada quadro entra, para o som.</param>
        public AvisosDaAbertura(VisualElement raiz, Action aoMostrar)
        {
            _raiz = raiz;
            _aoMostrar = aoMostrar;
            _raios = raiz.Q("avisos-raios");
            _raios.usageHints = UsageHints.DynamicTransform;
            _quadros = new[]
            {
                Montar("quadro-zueira", "narrador", "calmo", 5f),
                Montar("quadro-doida", "sortencio-dadivio", "calmo", 4.5f),
                Montar("quadro-ia", "automacio-parafuncio", "calmo", 6f),
                Montar("quadro-creditos", "estrelucia-palcovaz", "calmo", 4f)
            };
        }

        public bool Terminou { get; private set; }

        public void Atualizar(float segundos)
        {
            if (Terminou) return;
            if (_atual < 0) Mostrar(0);
            _giro += segundos * 4f;
            _raios.Girar(MenosMovimento.Ligado ? 0f : _giro);

            var quadro = _quadros[_atual];
            _relogio += segundos;
            if (_saida < 0f && _relogio >= quadro.Duracao) Avancar();
            if (_saida >= 0f) _saida += segundos;
            if (_saida >= Saida)
            {
                if (_atual + 1 < _quadros.Length) Mostrar(_atual + 1);
                else Terminar();
                return;
            }
            Animar(quadro);
        }

        /// <summary>Tira o quadro atual de cena; o seguinte entra logo depois.</summary>
        public void Avancar()
        {
            if (!Terminou && _atual >= 0 && _saida < 0f) _saida = 0f;
        }

        public void Terminar()
        {
            Terminou = true;
            _raiz.style.display = DisplayStyle.None;
        }

        private Quadro Montar(string nome, string personagem, string expressao, float duracao)
        {
            var raiz = _raiz.Q(nome);
            var quadro = new Quadro { Raiz = raiz, Figura = raiz.Q(className: "quadro-figura"), Placa = raiz.Q(className: "quadro-placa"), Duracao = duracao };
            quadro.Figura.usageHints = quadro.Placa.usageHints = UsageHints.DynamicTransform;
            quadro.Boneco = new Boneco(quadro.Figura) { Movimento = Movimento.Respira };
            quadro.Boneco.VestirPersonagem(personagem, expressao);
            return quadro;
        }

        private void Mostrar(int indice)
        {
            if (_atual >= 0) _quadros[_atual].Raiz.style.display = DisplayStyle.None;
            _atual = indice;
            _relogio = 0f;
            _saida = -1f;
            Animar(_quadros[indice]);
            _quadros[indice].Raiz.style.display = DisplayStyle.Flex;
            _aoMostrar();
        }

        private void Animar(Quadro quadro)
        {
            var some = Animacao.Suave(Animacao.Salto(Animacao.Parte(_saida, 0f, Saida)));
            var figura = Animacao.Mola(Animacao.Parte(_relogio, 0f, Entrada));
            var placa = Animacao.Mola(Animacao.Parte(_relogio, 0.12f, Entrada)) * (1f - some);
            // A folga de 40 px em Avisos.uss esconde o corte do desenho quando a mola passa do ponto.
            quadro.Figura.Mover(0f, 900f * (1f - figura + some));
            quadro.Placa.Escalar(placa, placa);
            quadro.Placa.Girar(-8f * (1f - placa));
            quadro.Boneco.Mexer(_relogio);
            quadro.Boneco.Abrir(_relogio < TempoFalando ? AberturaDaBoca.NoTempo(_relogio) : TamanhoDaBoca.Fechada);
        }
    }
}
