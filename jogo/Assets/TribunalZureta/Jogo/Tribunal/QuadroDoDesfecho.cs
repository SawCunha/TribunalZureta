using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UIElements;

namespace TribunalZureta
{
    /// <summary>A cena do que aconteceu depois da sentença: o cenário do caso, sem o tribunal, com os desenhos do desfecho.</summary>
    internal sealed class QuadroDoDesfecho
    {
        private const float Espera = 0.35f, EntreCamadas = 0.16f, Entrada = 0.6f;

        private readonly struct Camada
        {
            public readonly VisualElement Lugar, Corpo;
            public readonly Boneco Boneco;
            public readonly Movimento Movimento;

            public Camada(VisualElement lugar, VisualElement corpo, Boneco boneco, Movimento movimento)
            {
                Lugar = lugar;
                Corpo = corpo;
                Boneco = boneco;
                Movimento = movimento;
            }
        }

        private readonly VisualElement _raiz, _cenario, _tarde, _quadro;
        private readonly List<Camada> _camadas = new List<Camada>();
        private float _comecou;
        private bool _venceu;

        public QuadroDoDesfecho(VisualElement tela)
        {
            _raiz = tela.Q("desfecho");
            _cenario = tela.Q("desfecho-cenario");
            _tarde = tela.Q("desfecho-tarde");
            _quadro = tela.Q("desfecho-quadro");
            _cenario.usageHints = UsageHints.DynamicTransform;
        }

        /// <param name="desenhos">Caminho dos desenhos em Resources, sem o número da camada.</param>
        /// <param name="juiz">Quem deu a sentença, para as cenas em que ele aparece.</param>
        public void Mostrar(IReadOnlyList<CamadaDoDesfecho> camadas, string casoId, string desenhos, string juiz, bool venceu, bool noRecurso, float relogio)
        {
            _comecou = relogio;
            _venceu = venceu;
            _cenario.style.backgroundImage = Boneco.Imagem($"Casos/{casoId}/cenario");
            _tarde.style.display = noRecurso ? DisplayStyle.Flex : DisplayStyle.None; // o recurso termina no fim do dia
            _quadro.Clear();
            _camadas.Clear();
            for (var i = 0; i < camadas.Count; i++) _camadas.Add(Criar(camadas[i], casoId, $"{desenhos}-{i + 1}", juiz));
            _raiz.style.display = DisplayStyle.Flex;
            Animar(relogio);
        }

        public void Animar(float relogio)
        {
            if (_camadas.Count == 0) return;
            var t = relogio - _comecou;
            var perto = MenosMovimento.Ligado ? 1f : 1f + 0.05f * Animacao.Suave(Mathf.Clamp01(t / 12f));
            _cenario.Escalar(perto, perto);
            for (var i = 0; i < _camadas.Count; i++)
            {
                var camada = _camadas[i];
                var entrou = Animacao.Parte(t, Espera + i * EntreCamadas, Entrada);
                // Quem vence sobe; a pena cai em cima de quem perde.
                camada.Lugar.Mover(0f, _venceu ? 900f * (1f - Animacao.Mola(entrou)) : -1000f * (1f - Animacao.Quique(entrou)));
                if (camada.Boneco == null) Animacao.Mexer(camada.Corpo, camada.Movimento, t + i * 0.4f);
                else
                {
                    camada.Boneco.Mexer(t + i * 0.4f);
                    camada.Boneco.Piscar(t + i * 1.3f);
                }
            }
        }

        private Camada Criar(CamadaDoDesfecho camada, string casoId, string desenho, string juiz)
        {
            var lugar = Boneco.Camada(_quadro);
            lugar.usageHints = UsageHints.DynamicTransform;
            if (camada.Peca == null)
            {
                var corpo = Boneco.Camada(lugar);
                corpo.usageHints = UsageHints.DynamicTransform;
                corpo.style.backgroundImage = Boneco.Imagem(desenho);
                corpo.style.transformOrigin = new TransformOrigin(camada.X, camada.Y);
                return new Camada(lugar, corpo, null, camada.Movimento);
            }
            lugar.style.right = lugar.style.bottom = StyleKeyword.Auto;
            lugar.style.left = camada.X - camada.Lado / 2f;
            lugar.style.top = camada.Y - camada.Lado / 2f;
            lugar.style.width = lugar.style.height = camada.Lado;
            var boneco = new Boneco(lugar) { Movimento = camada.Movimento };
            if (camada.Peca == Peca.Juiz) boneco.VestirPersonagem(juiz, "calmo");
            else boneco.VestirCaso(casoId, camada.Peca == Peca.Objeto ? "objeto" : "testemunha");
            return new Camada(lugar, null, boneco, camada.Movimento);
        }
    }
}
