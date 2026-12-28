using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Globalization;
using System.IO;
using System.Linq;
using Newtonsoft.Json;
using TribunalZureta;

/// <summary>
/// Simulador de equilíbrio: joga milhares de partidas com as regras do jogo e jogadores inventados (perfis.json).
///   dotnet run --project scripts/equilibrio                  penas, ritmo, paciência e recurso, por perfil
///   dotnet run --project scripts/equilibrio -- juizes        o mesmo, por juiz e por perfil
///   dotnet run --project scripts/equilibrio -- carreira      partidas até vencer cada caso
///   dotnet run --project scripts/equilibrio -- criterios     os "Pronto quando" do item 6 do plano da 1.1.0
///   dotnet run --project scripts/equilibrio -- artigos       em quantas partidas o juiz cita cada artigo por conta própria
///   dotnet run --project scripts/equilibrio -- tabelas       as tabelas do plano, ao lado do que está escrito nele
/// Opções:
///   --regras ARQUIVO   candidata; pode ter só o que muda (ver Candidata.cs e candidatas/)
///   --sem-trava        aceita jogada sobre o que ainda não apareceu, como até a 1.0.0
///   --perfil ID        só este perfil; pode repetir
///   --perfis ARQUIVO   outros jogadores, no formato de perfis.json
///   --semente N        padrão 1: a mesma semente repete o resultado
///   --partidas N       por juiz e perfil; padrão 400
/// Rode a partir da raiz do repositório.
/// </summary>
internal static class Program
{
    private const string Dados = "jogo/Assets/TribunalZureta/Resources/Dados/", Pasta = "scripts/equilibrio/";

    private static int Main(string[] args)
    {
        // Os números saem com ponto, para copiar para uma planilha, em qualquer computador.
        CultureInfo.CurrentCulture = CultureInfo.InvariantCulture;
        var relogio = Stopwatch.StartNew();
        try
        {
            string comando = null, regras = null, perfis = Pasta + "perfis.json";
            var (semente, partidas, trava) = (1, 400, true);
            var ids = new List<string>();
            for (var i = 0; i < args.Length; i++)
            {
                string Valor() => ++i < args.Length ? args[i] : throw new ArgumentException($"Falta o valor de {args[i - 1]}.");
                switch (args[i])
                {
                    case "--regras": regras = Valor(); break;
                    case "--perfis": perfis = Valor(); break;
                    case "--perfil": ids.Add(Valor()); break;
                    case "--semente": semente = int.Parse(Valor()); break;
                    case "--partidas": partidas = int.Parse(Valor()); break;
                    case "--sem-trava": trava = false; break;
                    default:
                        if (comando != null || args[i].StartsWith("-", StringComparison.Ordinal)) throw new ArgumentException($"Não entendi '{args[i]}'.");
                        comando = args[i];
                        break;
                }
            }
            if (partidas < 1) throw new ArgumentException("--partidas tem de ser pelo menos 1.");

            var todos = JsonConvert.DeserializeObject<List<Jogador>>(File.ReadAllText(perfis));
            foreach (var p in todos)
                if (string.IsNullOrEmpty(p.Id) || p.BoaJogada < 0 || p.BoaJogada > 1 || p.Agrada < 0 || p.Irrita < 0 || p.Agrada + p.Irrita > 1 || p.Verdadeiras < 0 || p.Verdadeiras > 2 || p.Resto == Jogada.CitarArtigo
                    || p.Resto == Jogada.DesmentirOculta || p.Resto == Jogada.UsarOculta)
                    throw new FormatException($"Perfil inválido: '{p.Id}'.");
            Jogador Perfil(string id) => todos.FirstOrDefault(p => p.Id == id) ?? throw new ArgumentException($"Não há perfil '{id}'.");

            var casos = Catalogo.Ler(File.ReadAllText(Dados + "conteudo.json"), File.ReadAllText(Dados + "conquistas.json")).Casos;
            Candidata Ler(string arquivo, bool comTrava) => Candidata.Ler(Dados + "regras-do-tribunal.json", arquivo, comTrava);
            var candidata = Ler(regras, trava);
            var estranho = candidata.Regras.Balanco.AbsolvePorCaso?.Keys.FirstOrDefault(id => casos.All(c => c.Id != id));
            if (estranho != null) throw new FormatException($"absolvePorCaso tem um caso que não existe: '{estranho}'.");

            var simulador = new Simulador(semente, partidas, casos);
            var relatorios = new Relatorios(simulador, Perfil, Console.Out);
            var escolhidos = ids.Count == 0 ? todos : ids.Select(Perfil).ToList();
            Console.WriteLine($"Regras: {candidata.Nome}{(trava ? "" : ", sem a trava")}. Semente {semente}, {partidas} partidas por juiz e perfil (margem de até {98 / Math.Sqrt(partidas):0.0} pontos por juiz e {98 / Math.Sqrt(partidas * casos.Count):0.0} no total).\n");
            var ok = true;
            switch (comando)
            {
                case null: relatorios.PorPerfil(candidata, escolhidos); break;
                case "juizes": relatorios.PorJuiz(candidata, escolhidos); break;
                case "carreira": relatorios.Carreira(candidata, ids.Count == 0 ? new List<Jogador> { Perfil("iniciante"), Perfil("atento"), Perfil("veterano") } : escolhidos); break;
                case "criterios": ok = relatorios.Criterios(candidata); break;
                case "artigos": relatorios.Artigos(candidata, ids.Count == 0 ? new List<Jogador> { Perfil("iniciante"), Perfil("atento"), Perfil("veterano") } : escolhidos); break;
                case "tabelas":
                    if (regras != null) throw new ArgumentException("\"tabelas\" usa as candidatas do plano, sem --regras.");
                    relatorios.TabelasDoPlano(Ler(Pasta + "candidatas/34-falas.json", false), Ler(Pasta + "candidatas/22-falas.json", false), Ler(Pasta + "candidatas/15-falas.json", false), Ler(null, true));
                    break;
                default: throw new ArgumentException($"Não entendi '{comando}'.");
            }
            Console.Error.WriteLine($"\n{relogio.Elapsed.TotalSeconds:0.0} s");
            return ok ? 0 : 1;
        }
        catch (Exception e) when (e is ArgumentException || e is FormatException || e is OverflowException || e is IOException || e is JsonException)
        {
            Console.Error.WriteLine(e.Message);
            return 2;
        }
    }
}
