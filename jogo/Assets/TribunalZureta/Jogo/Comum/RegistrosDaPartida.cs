using System;
using System.IO;
using UnityEngine;

namespace TribunalZureta
{
    /// <summary>Onde ficam os registros das partidas: ao lado dos saves, na pasta de dados do usuário.</summary>
    public static class RegistrosDaPartida
    {
        /// <summary>Mostra a pasta no sistema. Só os testes trocam, para não abrir janelas.</summary>
        public static Action<string> Mostrar { get; set; } = MostrarNoSistema;

        public static string Pasta => Path.Combine(ServicoPerfil.Pasta, "registros");

        public static void AbrirPasta()
        {
            var pasta = Pasta;
            try { Directory.CreateDirectory(pasta); } // antes do primeiro registro ela ainda não existe
            catch (Exception e) when (e is IOException || e is UnauthorizedAccessException)
            {
                Debug.LogWarning("A pasta dos registros não pôde ser criada: " + e.Message);
                return;
            }
            Mostrar(pasta);
        }

        // O Windows abre o caminho direto; como endereço, ele erra os acentos do nome de usuário. O Linux só aceita endereço.
        private static void MostrarNoSistema(string pasta) =>
            Application.OpenURL(Application.platform == RuntimePlatform.WindowsPlayer || Application.platform == RuntimePlatform.WindowsEditor
                ? Path.GetFullPath(pasta) : new Uri(pasta).AbsoluteUri);
    }
}
