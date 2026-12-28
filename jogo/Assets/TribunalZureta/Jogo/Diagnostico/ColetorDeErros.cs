using System;
using Unity.Scripting.LifecycleManagement;
using UnityEngine;

namespace TribunalZureta
{
    /// <summary>Escuta os erros e avisos da Unity desde a abertura, para o diagnóstico.</summary>
    [AutoStaticsCleanup]
    public static partial class ColetorDeErros
    {
        private static UltimosErros _erros;

        public static UltimosErros Erros => _erros ??= new UltimosErros();

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
        private static void Comecar()
        {
            _erros = new UltimosErros();
            Application.logMessageReceivedThreaded -= Receber; // o Play Mode não recarrega o domínio
            Application.logMessageReceivedThreaded += Receber;
        }

        private static void Receber(string mensagem, string pilha, LogType tipo)
        {
            if (tipo == LogType.Log) return;
            Erros.Anotar(tipo == LogType.Warning ? "aviso" : tipo == LogType.Exception ? "exceção" : "erro", mensagem, pilha, tipo == LogType.Exception, DateTime.UtcNow);
        }
    }
}
