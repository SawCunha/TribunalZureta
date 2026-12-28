using System;
using System.Collections.Generic;
using Newtonsoft.Json;
using Newtonsoft.Json.Linq;

namespace TribunalZureta
{
    public sealed class VersaoMaisNovaException : Exception
    {
        public VersaoMaisNovaException(long versao) : base($"O save é da versão {versao}, mais nova que este jogo.") { }
    }

    /// <summary>Leva um save antigo até a versão atual, um passo por vez. Nunca apague uma migração.</summary>
    public static class Migracoes
    {
        /// <summary>Chave N: transforma a versão N na N+1.</summary>
        private static readonly IReadOnlyDictionary<int, Func<JObject, JObject>> Passos =
            new Dictionary<int, Func<JObject, JObject>>
            {
                [1] = save => { save["artigos"] = new JArray(); return save; }, // artigos descobertos
                [2] = save => { save["depoimentosOuvidos"] = new JObject(); return save; }, // testemunhas ocultas, por caso
                [3] = save => save, // caso vencido: as absolvições antigas não diziam se eram do juiz responsável
                [4] = save => { save["historico"] = new JArray(); return save; }, // partida por partida; as antigas não têm data
                [5] = save => { save["andamentos"] = new JObject(); return save; }, // julgamentos pela metade
                [6] = save => save, // trocas de fase e regras inventadas: os julgamentos guardados antes seguem sem elas
                [7] = save => { save["guiaVisto"] = GuiaDeQuemJaJogava(save); save["semFiltro"] = false; return save; } // e contagens das conquistas; os julgamentos guardados antes não dizem como o jogador respondia
            };

        /// <summary>Quem já terminou um julgamento sabe jogar: começa com todos os avisos vistos.</summary>
        private static JArray GuiaDeQuemJaJogava(JObject save)
        {
            var julgamentos = (save["bandido"] as JObject)?["julgamentos"];
            return julgamentos?.Type == JTokenType.Integer && (long)julgamentos > 0 ? new JArray(GuiaDaPartida.Avisos) : new JArray();
        }

        public static JObject Atualizar(JObject save) => Atualizar(save, DadosPerfil.VersaoAtual, Passos);

        public static JObject Atualizar(JObject save, int versaoAtual, IReadOnlyDictionary<int, Func<JObject, JObject>> passos)
        {
            var campo = save?["versao"];
            if (campo == null || campo.Type != JTokenType.Integer)
                throw new JsonException("Save sem versão.");

            var lida = (long)campo;
            if (lida > versaoAtual) throw new VersaoMaisNovaException(lida);
            if (lida < 1) throw new JsonException($"Versão de save inválida: {lida}.");

            for (var v = (int)lida; v < versaoAtual; v++)
            {
                save = passos[v](save);
                save["versao"] = v + 1;
            }
            return save;
        }
    }
}
