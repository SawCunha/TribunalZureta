using System;

namespace TribunalZureta
{
    /// <summary>
    /// O quanto falta para abrir o modo sem filtro: vencer e também perder todos os casos da carreira.
    /// As contas são as das conquistas <see cref="Metrica.CasosDiferentesComAbsolvicao"/> e <see cref="Metrica.CasosDiferentesComCondenacao"/>.
    /// </summary>
    public readonly struct ModoSemFiltro
    {
        public ModoSemFiltro(int vencidos, int perdidos, int total) =>
            (Vencidos, Perdidos, Total) = (Math.Min(vencidos, total), Math.Min(perdidos, total), total);

        public int Vencidos { get; }
        public int Perdidos { get; }
        public int Total { get; }

        public bool Aberto => Total > 0 && Vencidos == Total && Perdidos == Total;
    }
}
