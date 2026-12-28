using UnityEngine;
using UnityEngine.UIElements;

namespace TribunalZureta
{
    /// <summary>O medidor do painel que piorou pulsa e ganha uma seta, para o jogador ligar o que disse ao que perdeu.</summary>
    internal sealed class PiscaDosMedidores
    {
        // Duas piscadas por segundo: até três é seguro para quem tem fotossensibilidade.
        private const float Piscada = 0.5f, Pisca = 1.5f, Dura = 3f; // s
        private const float Estica = 0.45f;

        private sealed class Medidor
        {
            public VisualElement Barra, Seta;
            public int Valor;
            public float Desde = Dura;
        }

        private readonly Medidor _paciencia, _regras, _irritacao;
        private readonly Medidor[] _todos;
        private string _juiz;

        public PiscaDosMedidores(VisualElement tela)
        {
            Medidor Achar(string nome) => new Medidor { Barra = tela.Q(nome).parent, Seta = tela.Q(nome + "-seta") };
            _todos = new[] { _paciencia = Achar("paciencia"), _regras = Achar("regras"), _irritacao = Achar("irritacao") };
            foreach (var medidor in _todos) medidor.Seta.style.display = DisplayStyle.None;
        }

        /// <param name="avisar">False depois de uma jogada com a testemunha oculta: a pisca diria se o réu errou o lado dela.</param>
        public void Conferir(Julgamento j, bool avisar)
        {
            avisar &= _juiz == j.Juiz.Id; // outro juiz começa com os medidores dele
            _juiz = j.Juiz.Id;
            Conferir(_paciencia, j.Paciencia, avisar && j.Paciencia < _paciencia.Valor);
            Conferir(_regras, j.Nivel, avisar && j.Nivel < _regras.Valor);
            Conferir(_irritacao, j.Irritacao, avisar && j.Irritacao > _irritacao.Valor);
        }

        private static void Conferir(Medidor medidor, int valor, bool piorou)
        {
            medidor.Valor = valor;
            if (piorou) medidor.Desde = 0f;
        }

        public void Animar(float segundos)
        {
            foreach (var medidor in _todos)
            {
                if (medidor.Desde >= Dura) continue;
                var parado = MenosMovimento.Ligado || medidor.Desde >= Pisca;
                var acesa = parado || Mathf.Repeat(medidor.Desde, Piscada) < Piscada * 0.6f;
                medidor.Barra.Escalar(1f, parado ? 1f : 1f + Estica * Mathf.Abs(Mathf.Sin(medidor.Desde / Piscada * Mathf.PI)));
                medidor.Desde += segundos;
                medidor.Seta.style.display = acesa && medidor.Desde < Dura ? DisplayStyle.Flex : DisplayStyle.None;
            }
        }
    }
}
