using System;
using System.Globalization;

namespace TribunalZureta
{
    /// <summary>Largura e altura em pixels. Vazio quer dizer "o recomendado para o monitor".</summary>
    public readonly struct Tamanho : IEquatable<Tamanho>
    {
        public Tamanho(int largura, int altura)
        {
            Largura = largura;
            Altura = altura;
        }

        public int Largura { get; }
        public int Altura { get; }
        public bool Vazio => Largura <= 0 || Altura <= 0;

        public bool CabeEm(Tamanho outro) => Largura <= outro.Largura && Altura <= outro.Altura;

        /// <summary>Tolera o arredondamento de tamanhos como 1366x768.</summary>
        public bool MesmoFormato(Tamanho outro) => !Vazio && !outro.Vazio && Math.Abs((double)Largura / Altura - (double)outro.Largura / outro.Altura) < 0.02;

        public bool Equals(Tamanho outro) => Largura == outro.Largura && Altura == outro.Altura;
        public override bool Equals(object obj) => obj is Tamanho outro && Equals(outro);
        public override int GetHashCode() => Largura * 397 ^ Altura;
        public static bool operator ==(Tamanho a, Tamanho b) => a.Equals(b);
        public static bool operator !=(Tamanho a, Tamanho b) => !a.Equals(b);
        public override string ToString() => string.Format(CultureInfo.InvariantCulture, "{0}x{1}", Largura, Altura);

        internal static bool Ler(string texto, out Tamanho tamanho)
        {
            var partes = (texto ?? "").Split('x');
            var largura = 0;
            var altura = 0;
            var leu = partes.Length == 2
                && int.TryParse(partes[0], NumberStyles.None, CultureInfo.InvariantCulture, out largura)
                && int.TryParse(partes[1], NumberStyles.None, CultureInfo.InvariantCulture, out altura);
            tamanho = leu ? new Tamanho(largura, altura) : default;
            return leu;
        }
    }

    /// <summary>
    /// O que o jogador quer da tela. Cada modo lembra o seu tamanho, para Alt+Enter ir e voltar sem perder nenhum.
    /// O valor padrão é tela cheia na resolução do monitor.
    /// </summary>
    public readonly struct EscolhaDeTela : IEquatable<EscolhaDeTela>
    {
        private readonly Tamanho _cheia, _janela;

        private EscolhaDeTela(bool emJanela, Tamanho cheia, Tamanho janela)
        {
            EmJanela = emJanela;
            _cheia = cheia;
            _janela = janela;
        }

        public bool EmJanela { get; }

        /// <summary>O tamanho pedido no modo atual, ou vazio para o recomendado.</summary>
        public Tamanho Tamanho => EmJanela ? _janela : _cheia;

        public EscolhaDeTela ComModo(bool emJanela) => new EscolhaDeTela(emJanela, _cheia, _janela);

        /// <summary>Muda só o tamanho do modo atual.</summary>
        public EscolhaDeTela ComTamanho(Tamanho tamanho) => EmJanela ? new EscolhaDeTela(true, _cheia, tamanho) : new EscolhaDeTela(false, tamanho, _janela);

        public string Escrever() => $"{(EmJanela ? "janela" : "cheia")};{_cheia};{_janela}";

        /// <summary>Texto vazio ou estragado vira o padrão.</summary>
        public static EscolhaDeTela Ler(string texto)
        {
            var partes = (texto ?? "").Split(';');
            if (partes.Length != 3 || partes[0] != "janela" && partes[0] != "cheia") return default;
            if (!Tamanho.Ler(partes[1], out var cheia) || !Tamanho.Ler(partes[2], out var janela)) return default;
            return new EscolhaDeTela(partes[0] == "janela", cheia, janela);
        }

        public bool Equals(EscolhaDeTela outra) => EmJanela == outra.EmJanela && _cheia == outra._cheia && _janela == outra._janela;
        public override bool Equals(object obj) => obj is EscolhaDeTela outra && Equals(outra);
        public override int GetHashCode() => (_cheia.GetHashCode() * 397 ^ _janela.GetHashCode()) * 2 + (EmJanela ? 1 : 0);
    }
}
