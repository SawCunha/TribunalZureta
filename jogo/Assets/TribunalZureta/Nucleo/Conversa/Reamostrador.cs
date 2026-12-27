namespace TribunalZureta
{
    /// <summary>Troca a taxa do áudio aos pedaços, sem emenda audível entre eles. Para microfones que não gravam na taxa pedida.</summary>
    public sealed class Reamostrador
    {
        private readonly double _passo;
        private double _posicao = 1;
        private float _anterior;

        public Reamostrador(int taxaDeEntrada, int taxaDeSaida) => _passo = taxaDeEntrada / (double)taxaDeSaida;

        public float[] Converter(float[] entrada)
        {
            // A posição 0 é a última amostra do pedaço anterior; a posição 1 é a primeira deste.
            var quantidade = 0;
            for (var p = _posicao; p <= entrada.Length; p += _passo) quantidade++;
            var saida = new float[quantidade];
            for (var i = 0; i < quantidade; i++)
            {
                var indice = (int)_posicao;
                var antes = indice == 0 ? _anterior : entrada[indice - 1];
                var depois = indice < entrada.Length ? entrada[indice] : antes;
                saida[i] = antes + (depois - antes) * (float)(_posicao - indice);
                _posicao += _passo;
            }
            _posicao -= entrada.Length;
            if (entrada.Length > 0) _anterior = entrada[entrada.Length - 1];
            return saida;
        }
    }
}
