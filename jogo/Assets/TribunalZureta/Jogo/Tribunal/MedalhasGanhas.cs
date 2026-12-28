using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using UnityEngine.UIElements;

namespace TribunalZureta
{
    /// <summary>As conquistas de um julgamento, que caem uma a uma na placa do resultado.</summary>
    internal sealed class MedalhasGanhas
    {
        /// <summary>Cabem numa fileira da placa. As outras ficam escritas no texto do resultado.</summary>
        internal const int Maximo = 5;

        private const float Espera = 0.4f, Entre = 0.4f, Queda = 0.55f, Altura = 620f;
        private const float Batida = 0.6f; // parte da queda em que ela toca a placa: ver Animacao.Quique

        private readonly VisualElement _fileira;
        private readonly Action _aoBater;
        private int _bateram;
        private float _comecou;

        /// <param name="aoBater">Uma vez para cada medalha, quando ela toca a placa.</param>
        public MedalhasGanhas(VisualElement fileira, Action aoBater)
        {
            _fileira = fileira;
            _aoBater = aoBater;
        }

        /// <summary>Só aparecem na placa aberta com medalhas: ver <see cref="QuadroDoJulgamento.Mostrar"/>.</summary>
        /// <param name="conquistas">As que passam de <see cref="Maximo"/> ficam de fora.</param>
        public void Mostrar(IEnumerable<Conquista> conquistas, float relogio)
        {
            _fileira.Clear();
            _bateram = 0;
            _comecou = relogio + Espera;
            foreach (var conquista in conquistas.Take(Maximo))
            {
                var medalha = new VisualElement { name = conquista.Id, pickingMode = PickingMode.Ignore, usageHints = UsageHints.DynamicTransform };
                medalha.AddToClassList("medalha-ganha");
                medalha.Add(TelaDeConquistas.CriarSimbolo(conquista.Id));
                var nome = new Label(TelaDeConquistas.Nome(conquista)) { pickingMode = PickingMode.Ignore };
                nome.AddToClassList("medalha-nome");
                medalha.Add(nome);
                medalha.style.visibility = Visibility.Hidden;
                _fileira.Add(medalha);
            }
        }

        public void Animar(float relogio)
        {
            for (var i = 0; i < _fileira.childCount; i++)
            {
                var parte = Animacao.Parte(relogio, _comecou + i * Entre, Queda);
                if (parte <= 0f) return;
                var medalha = _fileira[i];
                medalha.style.visibility = Visibility.Visible;
                medalha.Mover(0f, -Altura * (1f - Animacao.Quique(parte)));
                if (parte < Batida || i < _bateram) continue;
                _bateram = i + 1;
                _aoBater();
            }
        }
    }
}
