using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Text;
using System.Text.RegularExpressions;

namespace TribunalZureta
{
    /// <summary>Os arquivos de registro, um por partida. Guarda só os últimos e nunca toca em arquivo que não seja um deles.</summary>
    public sealed class PastaDeRegistros
    {
        public const int Maximo = 20;

        // partida_2026-12-28_14-30_01-nuvem-vaga-idoso_1a2b3c4d.txt
        private static readonly Regex Nome = new Regex(@"^partida_\d{4}-\d{2}-\d{2}_\d{2}-\d{2}_[a-z0-9-]+_[0-9a-f]{8}\.txt$", RegexOptions.CultureInvariant);

        private readonly string _pasta;

        public PastaDeRegistros(string pasta)
        {
            if (string.IsNullOrWhiteSpace(pasta)) throw new ArgumentException("Pasta de registros vazia.", nameof(pasta));
            _pasta = pasta;
        }

        /// <summary>O registro de uma partida, ou null se ela não tem um que dê para ler.</summary>
        public RegistroDaPartida Achar(string id)
        {
            var arquivo = Registros().FirstOrDefault(a => a.EndsWith(Final(id), StringComparison.Ordinal));
            if (arquivo == null) return null;
            try
            {
                var registro = RegistroDaPartida.Ler(File.ReadAllText(arquivo));
                return registro.Id == id ? registro : null;
            }
            catch (FormatException) { return null; } // o jogador mexeu nele: a partida começa outro
        }

        /// <summary>Grava por cima do registro da mesma partida e apaga os mais antigos que sobrarem.</summary>
        /// <returns>O caminho do arquivo.</returns>
        /// <exception cref="FormatException">O id da partida ou do caso não serve para nome de arquivo: o save foi editado.</exception>
        public string Guardar(RegistroDaPartida registro)
        {
            Directory.CreateDirectory(_pasta);
            // Quem continua outro dia segue no mesmo arquivo, com a data em que começou.
            var destino = Registros().FirstOrDefault(a => a.EndsWith(Final(registro.Id), StringComparison.Ordinal))
                ?? Path.Combine(_pasta, $"partida_{Inicio(registro)}_{registro.CasoId}{Final(registro.Id)}");
            if (!Nome.IsMatch(Path.GetFileName(destino)) || Path.GetDirectoryName(destino) != Path.GetDirectoryName(Path.Combine(_pasta, "x")))
                throw new FormatException("Id que não serve para nome de arquivo.");
            // Um nome só: se o jogo cair no meio, a próxima gravação o reaproveita.
            var temporario = Path.Combine(_pasta, "registro.tmp");
            File.WriteAllText(temporario, registro.Escrever(), new UTF8Encoding(false));
            if (File.Exists(destino)) File.Replace(temporario, destino, null);
            else File.Move(temporario, destino);
            Limpar(destino);
            return destino;
        }

        private void Limpar(string novo)
        {
            var antigos = Registros().Where(a => a != novo).OrderByDescending(File.GetLastWriteTimeUtc).ThenByDescending(a => a, StringComparer.Ordinal);
            foreach (var arquivo in antigos.Skip(Maximo - 1).Where(EhRegistro)) File.Delete(arquivo);
        }

        private IEnumerable<string> Registros() =>
            Directory.Exists(_pasta) ? Directory.GetFiles(_pasta, "partida_*.txt").Where(a => Nome.IsMatch(Path.GetFileName(a))) : Enumerable.Empty<string>();

        /// <summary>O nome já bate; confere também o começo, antes de apagar.</summary>
        private static bool EhRegistro(string arquivo)
        {
            using (var leitor = new StreamReader(arquivo)) return leitor.ReadLine() == TextoDoRegistro.Titulo;
        }

        private static string Final(string id) => $"_{(id.Length > 8 ? id.Substring(0, 8) : id)}.txt";

        private static string Inicio(RegistroDaPartida registro) =>
            (Perfil.LerData(registro.Sessoes[0].Inicio) ?? DateTime.UtcNow).ToLocalTime().ToString("yyyy-MM-dd_HH-mm", CultureInfo.InvariantCulture);
    }
}
