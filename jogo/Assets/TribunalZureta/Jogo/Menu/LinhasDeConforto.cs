using System;
using UnityEngine.UIElements;

namespace TribunalZureta
{
    /// <summary>A aba Conforto das Opções: tamanho e velocidade da legenda e menos movimento.</summary>
    internal sealed class LinhasDeConforto
    {
        private readonly Seletor _tamanho, _ritmo, _movimento;
        private readonly Label _amostra;

        /// <param name="aoMudar">Dá um retorno sonoro.</param>
        public LinhasDeConforto(VisualElement opcoes, Action aoMudar)
        {
            _tamanho = opcoes.Q<Seletor>("legenda-tamanho");
            _ritmo = opcoes.Q<Seletor>("legenda-ritmo");
            _movimento = opcoes.Q<Seletor>("menos-movimento");
            _amostra = opcoes.Q<Label>("conforto-amostra");
            _tamanho.Mudou += i =>
            {
                Opcoes.Legenda = (TamanhoDaLegenda)i;
                MostrarAmostra();
                aoMudar();
            };
            _ritmo.Mudou += i =>
            {
                Opcoes.RitmoDaLegenda = (RitmoDaLegenda)i;
                aoMudar();
            };
            _movimento.Mudou += i =>
            {
                Opcoes.MenosMovimento = i == 1;
                aoMudar();
            };
            Traduzir();
        }

        /// <summary>Refaz os valores; os rótulos são traduzidos por <see cref="Textos.Traduzir"/>.</summary>
        public void Traduzir()
        {
            _tamanho.Definir(new[] { Textos.De("opcoes.legenda.normal"), Textos.De("opcoes.legenda.grande"), Textos.De("opcoes.legenda.enorme") }, (int)Opcoes.Legenda);
            _ritmo.Definir(new[] { Textos.De("opcoes.ritmo.lento"), Textos.De("opcoes.ritmo.normal"), Textos.De("opcoes.ritmo.rapido") }, (int)Opcoes.RitmoDaLegenda);
            _movimento.Definir(new[] { Textos.De("opcoes.registro.desligado"), Textos.De("opcoes.registro.ligado") }, Opcoes.MenosMovimento ? 1 : 0);
            MostrarAmostra();
        }

        private void MostrarAmostra()
        {
            _amostra.EnableInClassList("conforto-amostra--grande", Opcoes.Legenda == TamanhoDaLegenda.Grande);
            _amostra.EnableInClassList("conforto-amostra--enorme", Opcoes.Legenda == TamanhoDaLegenda.Enorme);
        }
    }
}
