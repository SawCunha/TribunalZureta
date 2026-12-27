using System;
using System.Collections.Generic;
using System.Linq;
using Newtonsoft.Json;
using Newtonsoft.Json.Linq;

namespace TribunalZureta
{
    public sealed class DispositivoDeSom
    {
        public DispositivoDeSom(string id, string nome)
        {
            Id = id;
            Nome = nome;
        }

        public string Id { get; }
        public string Nome { get; }
    }

    /// <summary>Lê as respostas em JSON do pactl, o comando de som do Linux (PulseAudio e PipeWire).</summary>
    public static class SaidasDoLinux
    {
        public static List<DispositivoDeSom> LerSaidas(string json) => Itens(json)
            .Where(s => s["name"] != null)
            .Select(s => new DispositivoDeSom((string)s["name"], (string)s["description"] ?? (string)s["name"]))
            .ToList();

        /// <summary>Números dos sons abertos por um processo.</summary>
        public static List<int> LerSonsDoProcesso(string json, int processo) => Itens(json)
            .Where(s => (string)s["properties"]?["application.process.id"] == processo.ToString())
            .Select(s => (int)s["index"])
            .ToList();

        private static IEnumerable<JObject> Itens(string json)
        {
            if (string.IsNullOrWhiteSpace(json)) return Array.Empty<JObject>();
            try
            {
                return Json.Ler<List<JObject>>(json) ?? new List<JObject>();
            }
            catch (JsonException)
            {
                return Array.Empty<JObject>(); // versão antiga do pactl, sem saída em JSON
            }
        }
    }
}
