using System;
using System.Collections.Generic;
using System.Linq;

namespace TribunalZureta
{
    /// <summary>O monitor em que o jogo está e as resoluções que ele oferece ao jogador.</summary>
    public sealed class MonitorDoPc
    {
        /// <summary>Abaixo disso, a legenda fica pequena demais para ler.</summary>
        public static readonly Tamanho Minimo = new Tamanho(1280, 720);

        // O jogo é desenhado em 16:9: nesse formato não sobra faixa.
        private static readonly Tamanho FormatoDoJogo = new Tamanho(16, 9);

        // Usados quando o sistema não informa a lista e, em janela, para completar a dele.
        private static readonly Tamanho[] Comuns =
        {
            new Tamanho(3840, 2160), new Tamanho(3200, 1800), new Tamanho(2560, 1440), new Tamanho(1920, 1080), new Tamanho(1600, 900), new Tamanho(1366, 768), new Tamanho(1280, 720), // 16:9
            new Tamanho(2560, 1600), new Tamanho(1920, 1200), new Tamanho(1680, 1050), new Tamanho(1440, 900), new Tamanho(1280, 800), // 16:10
            new Tamanho(3440, 1440), new Tamanho(2560, 1080) // 21:9
        };

        private readonly Tamanho[] _aceitas;

        /// <param name="areaUtil">O que sobra para uma janela, já sem a barra do sistema e a do título.</param>
        /// <param name="aceitas">O que o sistema informou: pode ser null, vazia ou ter repetidas.</param>
        public MonitorDoPc(Tamanho tela, Tamanho areaUtil, IEnumerable<Tamanho> aceitas)
        {
            Tela = tela;
            AreaUtil = areaUtil.Vazio ? tela : areaUtil;
            _aceitas = (aceitas ?? Array.Empty<Tamanho>()).ToArray();
        }

        public Tamanho Tela { get; }
        public Tamanho AreaUtil { get; }

        /// <summary>Sem repetidas, da maior para a menor. Nunca vazia, e sempre com a recomendada.</summary>
        public IReadOnlyList<Tamanho> Resolucoes(bool emJanela)
        {
            var teto = emJanela ? AreaUtil : Tela;
            IEnumerable<Tamanho> Servem(IEnumerable<Tamanho> lista) => lista.Where(t => Minimo.CabeEm(t) && t.CabeEm(teto));

            var servem = Servem(_aceitas).ToList();
            // Pelo Wayland, a lista costuma vir só com a resolução do monitor. Em janela, ela não diz nada sobre o que cabe.
            if (emJanela || servem.All(t => t == Tela)) servem.AddRange(Servem(Comuns.Where(t => t.MesmoFormato(Tela) || t.MesmoFormato(FormatoDoJogo))));
            if (!emJanela) servem.Add(Tela);
            // Num monitor de 1366x768, nem a menor cabe com as barras: melhor uma janela um pouco maior que nenhuma.
            else if (servem.Count == 0) servem.Add(Minimo.CabeEm(Tela) ? Minimo : AreaUtil);
            return servem.Distinct().OrderByDescending(t => (long)t.Largura * t.Altura).ThenByDescending(t => t.Largura).ToList();
        }

        /// <summary>Em tela cheia, a do monitor; em janela, a maior que cabe sem deixar faixa.</summary>
        public Tamanho Recomendada(bool emJanela)
        {
            if (!emJanela) return Tela;
            var lista = Resolucoes(true);
            foreach (var tamanho in lista)
                if (tamanho.MesmoFormato(FormatoDoJogo)) return tamanho;
            return lista[0];
        }

        /// <summary>O tamanho que vale neste monitor: o escolhido ou, se ele não serve aqui, o recomendado.</summary>
        public Tamanho Efetivo(EscolhaDeTela escolha) =>
            !escolha.Tamanho.Vazio && Resolucoes(escolha.EmJanela).Contains(escolha.Tamanho) ? escolha.Tamanho : Recomendada(escolha.EmJanela);
    }
}
