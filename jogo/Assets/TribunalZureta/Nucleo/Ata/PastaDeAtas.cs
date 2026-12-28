using System;
using System.Globalization;
using System.IO;
using System.Text.RegularExpressions;

namespace TribunalZureta
{
    /// <summary>As imagens das atas, uma por arquivo. Nunca apaga nem troca uma que já está lá.</summary>
    public sealed class PastaDeAtas
    {
        private const int MaximoNoMesmoMinuto = 1000;
        private static readonly Regex Id = new Regex("^[a-z0-9-]{1,60}$", RegexOptions.CultureInvariant);

        private readonly string _pasta;

        public PastaDeAtas(string pasta)
        {
            if (string.IsNullOrWhiteSpace(pasta)) throw new ArgumentException("Pasta de atas vazia.", nameof(pasta));
            _pasta = pasta;
        }

        /// <param name="agora">Na hora do jogador: vai no nome, como em "ata_2026-12-28_14-30_02-pombo-aluguel.png".</param>
        /// <returns>O caminho do arquivo.</returns>
        /// <exception cref="IOException">Disco cheio ou pasta que não aceita gravação; também pode vir <see cref="UnauthorizedAccessException"/>.</exception>
        public string Guardar(byte[] png, DateTime agora, string casoId)
        {
            if (png == null || png.Length == 0) throw new ArgumentException("Imagem vazia.", nameof(png));
            Directory.CreateDirectory(_pasta);
            var nome = $"ata_{agora.ToString("yyyy-MM-dd_HH-mm", CultureInfo.InvariantCulture)}{(Id.IsMatch(casoId ?? "") ? "_" + casoId : "")}";
            // Só ganha o nome final depois de inteira: um disco cheio não deixa uma imagem pela metade.
            var temporario = Path.Combine(_pasta, Guid.NewGuid().ToString("N") + ".tmp");
            try
            {
                File.WriteAllBytes(temporario, png);
                for (var n = 1; n <= MaximoNoMesmoMinuto; n++)
                {
                    var destino = Path.Combine(_pasta, n == 1 ? nome + ".png" : $"{nome}_{n}.png");
                    if (File.Exists(destino)) continue;
                    try
                    {
                        File.Move(temporario, destino); // recusa se o arquivo surgiu neste instante
                        return destino;
                    }
                    catch (IOException) when (File.Exists(destino)) { }
                }
                throw new IOException("Já há atas demais deste minuto.");
            }
            finally
            {
                try { File.Delete(temporario); }
                catch (Exception e) when (e is IOException || e is UnauthorizedAccessException) { }
            }
        }
    }
}
