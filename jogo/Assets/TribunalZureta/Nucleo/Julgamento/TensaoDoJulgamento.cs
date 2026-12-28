using System;

namespace TribunalZureta
{
    /// <summary>
    /// Quanto a música aperta, de 0 a 1. Segue só a paciência do juiz, que já está na tela: outra conta poderia revelar o que o jogo esconde,
    /// como o lado da testemunha oculta.
    /// </summary>
    public static class TensaoDoJulgamento
    {
        private const float Calmo = 0.6f, NoLimite = 0.2f; // partes da paciência inicial

        public static float De(int paciencia, int inicial) =>
            inicial <= 0 ? 0f : Math.Max(0f, Math.Min(1f, (Calmo - (float)paciencia / inicial) / (Calmo - NoLimite)));
    }
}
