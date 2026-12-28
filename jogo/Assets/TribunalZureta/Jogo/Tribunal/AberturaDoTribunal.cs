using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UIElements;

namespace TribunalZureta
{
    /// <summary>
    /// A câmera da abertura: passeia de perto pelo tribunal, uma parada por vez, e recua até a sala inteira.
    /// Também mostra as tarjas de cinema e o cartaz com o nome do caso.
    /// </summary>
    internal sealed class AberturaDoTribunal
    {
        private const float Parada = 1.7f, Percurso = 0.7f, Recuo = 1f, Final = 1.1f, Aproxima = 0.05f;
        private const float Fundura = 0.15f; // o fundo acompanha a câmera nesta parte: parece mais longe que os móveis
        private const float MeiaLargura = 960f, MeiaAltura = 540f, Tarja = 96f, FugaDoCartaz = 1100f;

        private struct Pose { public float X, Y, Zoom; }

        private static readonly Pose Inteira = new Pose { X = MeiaLargura, Y = MeiaAltura, Zoom = 1f };

        private readonly VisualElement _raiz, _cima, _baixo, _cartaz;
        private readonly Label _numero, _nome, _linha;
        private readonly List<Pose> _paradas = new List<Pose>();
        private Pose _camera = Inteira, _deOndeRecua;
        private float _comecou, _recuou, _ritmo;
        private Action _aoAcabar;

        public AberturaDoTribunal(VisualElement tela)
        {
            _raiz = tela.Q("abertura");
            _cima = tela.Q("tarja-cima");
            _baixo = tela.Q("tarja-baixo");
            _cartaz = tela.Q("cartaz");
            _numero = tela.Q<Label>("cartaz-numero");
            _nome = tela.Q<Label>("cartaz-nome");
            _linha = tela.Q<Label>("cartaz-linha");
        }

        public bool Aberta { get; private set; }

        /// <summary>Quando a câmera chega a cada parada; a última é a sala inteira.</summary>
        public float Chegada(int parada) => _comecou + parada * Parada * _ritmo;

        /// <param name="ritmo">Multiplica a duração.</param>
        public void Comecar(IReadOnlyList<Enquadramento> quadros, string numero, string nome, string linha, float relogio, float ritmo, Action aoAcabar)
        {
            _paradas.Clear();
            foreach (var quadro in quadros) _paradas.Add(PoseDe(quadro));
            _numero.text = numero;
            _nome.text = nome;
            _linha.text = linha;
            _comecou = relogio;
            _ritmo = ritmo;
            _recuou = Chegada(_paradas.Count);
            _aoAcabar = aoAcabar;
            _camera = _paradas[0];
            _deOndeRecua = Vista(_paradas.Count - 1, Parada);
            Aberta = true;
            _raiz.style.display = DisplayStyle.Flex;
        }

        /// <summary>Recua já, de onde a câmera estiver.</summary>
        public void Pular(float relogio)
        {
            if (!Aberta || relogio >= _recuou) return;
            _deOndeRecua = _camera;
            _recuou = relogio;
        }

        public void Animar(float relogio)
        {
            if (!Aberta) return;
            var saida = Animacao.Suave(Animacao.Salto(Animacao.Parte(relogio, _recuou, Recuo)));
            if (MenosMovimento.Ligado) _camera = Inteira;
            else if (relogio >= _recuou) _camera = Entre(_deOndeRecua, Inteira, saida);
            else
            {
                var passado = (relogio - _comecou) / _ritmo;
                var parada = Mathf.Clamp((int)(passado / Parada), 0, _paradas.Count - 1);
                var agora = passado - parada * Parada;
                _camera = Vista(parada, agora);
                if (parada > 0) _camera = Entre(Vista(parada - 1, Parada), _camera, Animacao.Suave(Mathf.Clamp01(agora / Percurso)));
            }
            _cima.Mover(0f, -Tarja * saida);
            _baixo.Mover(0f, Tarja * saida);
            var chegou = Animacao.Mola(Animacao.Parte(relogio, _comecou + 0.7f, 0.5f));
            _cartaz.Mover(-FugaDoCartaz * (1f - chegou + Animacao.Suave(Animacao.Salto(Animacao.Parte(relogio, _recuou + Recuo * 0.6f, 0.4f)))), 0f);
            if (relogio >= _recuou + Recuo + Final) Acabar();
        }

        /// <param name="fundo">O que fica atrás de todos: anda mais devagar que o resto.</param>
        /// <param name="balanco">Quanto a sala treme com o martelo.</param>
        public void Filmar(VisualElement sala, VisualElement[] fundo, float balanco)
        {
            float z = _camera.Zoom, folgaX = MeiaLargura * (z - 1f), folgaY = MeiaAltura * (z - 1f);
            sala.Escalar(z, z);
            // Nunca mostra o que fica fora da sala.
            float x = Mathf.Clamp((MeiaLargura - _camera.X) * z, -folgaX, folgaX), y = Mathf.Clamp((MeiaAltura - _camera.Y) * z, -folgaY, folgaY);
            sala.Mover(x, y + balanco);
            // Vai para o lado da câmera e, por isso, nunca descobre a borda. Só para os lados: para cima, a bambolina taparia o céu.
            foreach (var camada in fundo) camada.Mover(-x / z * Fundura, 0f);
        }

        private void Acabar()
        {
            Aberta = false;
            _camera = Inteira;
            _raiz.style.display = DisplayStyle.None;
            _aoAcabar();
        }

        // Parada, a câmera ainda chega um pouco mais perto.
        private Pose Vista(int parada, float agora)
        {
            var pose = _paradas[parada];
            pose.Zoom *= 1f + Aproxima * agora / Parada;
            return pose;
        }

        private static Pose Entre(Pose a, Pose b, float p) =>
            new Pose { X = Mathf.Lerp(a.X, b.X, p), Y = Mathf.Lerp(a.Y, b.Y, p), Zoom = Mathf.Lerp(a.Zoom, b.Zoom, p) };

        // Os mesmos lugares de Posicoes.uss, com espaço para a peça e o móvel dela.
        private static Pose PoseDe(Enquadramento quadro) => quadro.Peca switch
        {
            Peca.Testemunha => new Pose { X = 420f, Y = 560f, Zoom = 1.9f },
            Peca.Objeto => new Pose { X = 1500f, Y = 600f, Zoom = 1.9f },
            Peca.Juiz => new Pose { X = 960f, Y = 350f, Zoom = 1.9f },
            // Mira um ponto do fundo, que também anda.
            _ => new Pose { X = NoFundo(quadro.X), Y = quadro.Y, Zoom = quadro.Zoom }
        };

        private static float NoFundo(float x) => MeiaLargura + (x - MeiaLargura) / (1f - Fundura);
    }
}
