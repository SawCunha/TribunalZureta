using System;
using System.Linq;
using UnityEditor;
using UnityEditor.Build;
using UnityEditor.Build.Reporting;
using UnityEngine;

namespace TribunalZureta.Compilacao
{
    /// <summary>Gera o jogo pela linha de comando. Usado por scripts/compilar.sh e pelo GitHub Actions.</summary>
    public static class Compilador
    {
        // A plataforma vem de -buildTarget: em modo batch não dá para trocá-la por código.
        public static void Compilar()
        {
            var argumentos = Environment.GetCommandLineArgs();

            // A CLI da Unity passa -buildOutput; a GameCI, -customBuildPath.
            var destino = Valor(argumentos, "-buildOutput") ?? Valor(argumentos, "-customBuildPath");
            if (destino == null) throw new BuildFailedException("Falta o destino: use -buildOutput <arquivo>.");

            var cenas = EditorBuildSettings.scenes.Where(cena => cena.enabled).Select(cena => cena.path).ToArray();
            if (cenas.Length == 0) throw new BuildFailedException("Nenhuma cena ligada em Build Profiles > Scene List.");

            var versaoDoProjeto = PlayerSettings.bundleVersion;
            BuildReport relatorio;
            try
            {
                PlayerSettings.bundleVersion = Valor(argumentos, "-versaoDoJogo") ?? versaoDoProjeto;
                relatorio = BuildPipeline.BuildPlayer(new BuildPlayerOptions
                {
                    scenes = cenas,
                    locationPathName = destino,
                    target = EditorUserBuildSettings.activeBuildTarget,
                    options = argumentos.Contains("-desenvolvimento") ? BuildOptions.Development : BuildOptions.None,
                });
            }
            finally
            {
                PlayerSettings.bundleVersion = versaoDoProjeto;
            }

            var resumo = relatorio.summary;
            if (resumo.result != BuildResult.Succeeded)
                throw new BuildFailedException($"Compilação {resumo.result}, com {resumo.totalErrors} erro(s).");
            Debug.Log($"Compilação pronta: {destino} ({resumo.totalSize / 1048576} MB, {resumo.totalTime:mm\\:ss})");
        }

        private static string Valor(string[] argumentos, string nome)
        {
            var posicao = Array.IndexOf(argumentos, nome);
            return posicao >= 0 && posicao + 1 < argumentos.Length ? argumentos[posicao + 1] : null;
        }
    }
}
