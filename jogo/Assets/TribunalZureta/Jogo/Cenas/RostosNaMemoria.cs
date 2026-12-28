using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UIElements;

namespace TribunalZureta
{
    /// <summary>Traz do disco, aos poucos, os rostos que um personagem vai usar: buscados só na hora da troca, engasgariam a cena.</summary>
    internal sealed class RostosNaMemoria
    {
        /// <summary>As camadas de cada expressão, pelo fim do nome; ver arte/personagens/gerar_personagens.py.</summary>
        public static readonly string[] Camadas = { "", "-fala", "-boca-meia", "-boca-aberta", "-piscando", "-pensando" };

        // Guardar o pedido segura o desenho: solto, a Unity poderia tirá-lo da memória.
        private readonly Dictionary<string, ResourceRequest> _pedidos = new Dictionary<string, ResourceRequest>();

        public void Preparar(string id, params string[] expressoes)
        {
            foreach (var expressao in expressoes)
                foreach (var camada in Camadas)
                {
                    var caminho = $"Personagens/{id}/{expressao}{camada}";
                    if (!_pedidos.ContainsKey(caminho)) _pedidos[caminho] = Resources.LoadAsync<VectorImage>(caminho);
                }
        }
    }
}
