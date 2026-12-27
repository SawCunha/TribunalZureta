using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;

namespace TribunalZureta
{
    public static class Microfones
    {
        public static List<string> Listar() => Filtrar(Microphone.devices);

        /// <summary>Tira o que não é microfone: o item "padrão" do Linux e os "Monitor of", que gravam o som das caixas.</summary>
        public static List<string> Filtrar(IEnumerable<string> aparelhos) => aparelhos
            .Where(a => a != "Default Input Device" && !a.StartsWith("Monitor of ", StringComparison.Ordinal))
            .Distinct()
            .ToList();

        /// <summary>Nome para Microphone.Start: null usa o padrão, também quando o escolhido foi desligado.</summary>
        public static string ParaGravar()
        {
            var escolhido = Opcoes.Microfone;
            return escolhido != "" && Microphone.devices.Contains(escolhido) ? escolhido : null;
        }
    }
}
