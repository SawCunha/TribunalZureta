namespace TribunalZureta
{
    /// <summary>O que o julgamento e a placa de teste usam do microfone. Os testes põem outro no lugar, para não gravar ninguém.</summary>
    public interface IMicrofone
    {
        /// <param name="aparelho">Null usa o microfone padrão.</param>
        /// <returns>Falso se não há microfone ou se ele não abriu.</returns>
        bool Comecar(IEscuta escuta, string aparelho = null);

        /// <summary>Há algum microfone ligado agora.</summary>
        bool TemAparelho { get; }

        /// <summary>O aparelho sumiu no meio da gravação.</summary>
        bool Perdido { get; }

        void Parar();
    }
}
