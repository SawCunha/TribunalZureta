using System;
using Unity.Scripting.LifecycleManagement;
using UnityEngine;

namespace TribunalZureta
{
    [Flags]
    public enum MotivoDoSegundoPlano
    {
        Nenhum = 0,
        /// <summary>A IA está abrindo.</summary>
        Carregando = 1,
        /// <summary>O jogador ainda não confirmou a resolução nova.</summary>
        TestandoATela = 2,
        /// <summary>Ver <see cref="MedicaoDoDesenho"/>.</summary>
        Medindo = 4
    }

    /// <summary>
    /// Mantém o jogo andando sem foco só enquanto alguém precisa. Fora disso ele para, e a partida pausa. Vários motivos podem valer
    /// juntos: por isso ninguém mais mexe em <see cref="Application.runInBackground"/>.
    /// </summary>
    public static partial class SegundoPlano
    {
        [AutoStaticsCleanup] private static MotivoDoSegundoPlano _motivos;
        [AutoStaticsCleanup] private static bool _deAntes;

        /// <summary>Pode ser chamado a cada quadro.</summary>
        public static void Manter(MotivoDoSegundoPlano motivo, bool precisa)
        {
            var motivos = precisa ? _motivos | motivo : _motivos & ~motivo;
            if (motivos == _motivos) return;
            if (_motivos == MotivoDoSegundoPlano.Nenhum) _deAntes = Application.runInBackground;
            _motivos = motivos;
            Application.runInBackground = motivos != MotivoDoSegundoPlano.Nenhum || _deAntes;
        }
    }
}
