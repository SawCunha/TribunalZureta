using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Diagnostics;
using System.Threading.Tasks;
using UnityEngine;

namespace TribunalZureta
{
    /// <summary>
    /// Escolhe por qual aparelho sai o som do jogo. A Unity não oferece isso: no Linux o pactl move só o som
    /// deste processo; no Windows, que não tem função pública para isso, abrimos a tela do próprio sistema.
    /// </summary>
    public static class SaidaDeAudio
    {
        private const string PadraoDoSistema = "@DEFAULT_SINK@";
        private const int LimiteDeEspera = 3000; // ms

        public static bool EscolheNoJogo =>
            Application.platform == RuntimePlatform.LinuxPlayer || Application.platform == RuntimePlatform.LinuxEditor;

        public static void AbrirNoSistema() => Application.OpenURL("ms-settings:apps-volume");

        public static async Task<List<DispositivoDeSom>> Listar() => SaidasDoLinux.LerSaidas(await Pactl("-f json list sinks"));

        /// <param name="id">Vazio volta para a saída padrão.</param>
        /// <returns>False se o som do jogo não foi encontrado ou o aparelho não existe.</returns>
        public static async Task<bool> Aplicar(string id)
        {
            if (!EscolheNoJogo) return false;
            // O id vai para uma linha de comando: só passa o que o sistema acabou de listar.
            if (!string.IsNullOrEmpty(id) && !(await Listar()).Exists(s => s.Id == id)) return false;
            var destino = string.IsNullOrEmpty(id) ? PadraoDoSistema : id;
            var sons = SaidasDoLinux.LerSonsDoProcesso(await Pactl("-f json list sink-inputs"), Process.GetCurrentProcess().Id);
            foreach (var som in sons) await Pactl($"move-sink-input {som} {destino}");
            return sons.Count > 0;
        }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        private static async void AplicarAoAbrir()
        {
            if (!EscolheNoJogo || Opcoes.Saida == "") return;
            // O som do jogo pode levar um instante para aparecer no sistema.
            for (var i = 0; i < 5; i++)
            {
                if (await Aplicar(Opcoes.Saida)) return;
                await Task.Delay(500);
            }
        }

        private static Task<string> Pactl(string argumentos) => Task.Run(() =>
        {
            try
            {
                var inicio = new ProcessStartInfo("pactl", argumentos) { UseShellExecute = false, RedirectStandardOutput = true, CreateNoWindow = true };
                inicio.EnvironmentVariables["LC_ALL"] = "C.UTF-8";
                using var processo = Process.Start(inicio);
                var texto = processo.StandardOutput.ReadToEndAsync();
                if (!processo.WaitForExit(LimiteDeEspera))
                {
                    processo.Kill();
                    return "";
                }
                return texto.Result;
            }
            catch (Exception e) when (e is Win32Exception || e is InvalidOperationException)
            {
                return ""; // sem pactl neste sistema: fica só a saída padrão
            }
        });
    }
}
