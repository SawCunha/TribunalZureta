using System.Collections.Generic;
using Newtonsoft.Json;
using Newtonsoft.Json.Converters;
using Newtonsoft.Json.Linq;
using Newtonsoft.Json.Serialization;

namespace TribunalZureta
{
    /// <summary>Configuração única de JSON. Sem nomes de tipo no arquivo: um save nunca cria objetos arbitrários.</summary>
    internal static class Json
    {
        // Reutilizado: guarda em cache a estrutura das classes. Propriedades em camelCase; chaves de dicionário (ids) ficam como estão.
        private static readonly DefaultContractResolver Nomes = new DefaultContractResolver
        {
            NamingStrategy = new CamelCaseNamingStrategy(processDictionaryKeys: false, overrideSpecifiedNames: true)
        };

        private static JsonSerializerSettings Opcoes() => new JsonSerializerSettings
        {
            Formatting = Formatting.Indented,
            DateParseHandling = DateParseHandling.None,
            TypeNameHandling = TypeNameHandling.None,
            ContractResolver = Nomes,
            Converters = new List<JsonConverter> { new StringEnumConverter { AllowIntegerValues = false } }
        };

        public static string Escrever(object valor) => JsonConvert.SerializeObject(valor, Opcoes());

        /// <summary>Numa linha só e sem os campos vazios, para arquivos com um objeto por linha.</summary>
        public static string EscreverLinha(object valor)
        {
            var opcoes = Opcoes();
            opcoes.Formatting = Formatting.None;
            opcoes.NullValueHandling = NullValueHandling.Ignore;
            return JsonConvert.SerializeObject(valor, opcoes);
        }

        public static T Ler<T>(string texto) => JsonConvert.DeserializeObject<T>(texto, Opcoes());

        public static JObject LerArvore(string texto) => JsonConvert.DeserializeObject<JObject>(texto, Opcoes());

        public static T Converter<T>(JObject arvore) => arvore.ToObject<T>(JsonSerializer.Create(Opcoes()));
    }
}
