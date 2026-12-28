using System;
using UnityEngine.UIElements;

namespace TribunalZureta
{
    /// <summary>Liga os controles da placa de opções a <see cref="Opcoes"/>.</summary>
    public sealed class TelaDeOpcoes
    {
        private readonly VisualElement _raiz;
        private readonly Action _aoMudarVolume;
        private readonly Action _aoMudarIdioma, _aoMudarResposta;
        private readonly Seletor _resposta, _palavrao, _registro;
        private readonly AparelhosDeSom _aparelhos;
        private readonly Abas _abas;

        /// <param name="aoMudarVolume">Também chamado quando outra opção muda, para dar um retorno sonoro.</param>
        public TelaDeOpcoes(VisualElement raiz, Action aoMudarVolume, Action aoMudarIdioma, Action aoMudarResposta)
        {
            _raiz = raiz;
            _aoMudarVolume = aoMudarVolume;
            _aoMudarIdioma = aoMudarIdioma;
            _aoMudarResposta = aoMudarResposta;

            LigarVolume("volume-musica", Opcoes.VolumeMusica, v => Opcoes.VolumeMusica = v);
            LigarVolume("volume-efeitos", Opcoes.VolumeEfeitos, v => Opcoes.VolumeEfeitos = v);
            LigarVolume("volume-voz", Opcoes.VolumeVoz, v => Opcoes.VolumeVoz = v);

            var idioma = raiz.Q<Seletor>("idioma");
            idioma.Definir(Textos.NomesDosIdiomas, Array.IndexOf(Textos.Idiomas, Opcoes.Idioma));
            idioma.Mudou += i =>
            {
                Opcoes.Idioma = Textos.Idiomas[i];
                _aoMudarIdioma();
            };

            _resposta = raiz.Q<Seletor>("resposta");
            _resposta.Mudou += i =>
            {
                Opcoes.Resposta = (FormaDeResposta)i;
                _aoMudarResposta();
                _aoMudarVolume();
            };
            _palavrao = raiz.Q<Seletor>("palavrao");
            _palavrao.Mudou += i =>
            {
                Opcoes.PalavraoLivre = i == 1;
                _aoMudarVolume();
            };
            _registro = raiz.Q<Seletor>("registro");
            _registro.Mudou += i =>
            {
                Opcoes.GuardarRegistro = i == 1;
                _aoMudarVolume();
            };
            raiz.Q<Button>("abrir-registros").clicked += RegistrosDaPartida.AbrirPasta;
            _aparelhos = new AparelhosDeSom(raiz.Q<Seletor>("saida"), raiz.Q<Seletor>("microfone"), aoMudarVolume, aoMudarVolume);
            _abas = new Abas(raiz.Q("opcoes-abas"), raiz.Q("opcoes-paineis"));
            Traduzir();
        }

        /// <summary>Prepara a placa para abrir, na primeira aba.</summary>
        /// <returns>A primeira linha, para receber a seleção.</returns>
        public Focusable Mostrar()
        {
            ProcurarAparelhos();
            return _abas.Abrir(0);
        }

        /// <summary>Mostra os aparelhos ligados agora e os escolhidos, que a placa de teste também muda.</summary>
        public void ProcurarAparelhos() => _aparelhos.Procurar();

        /// <summary>Refaz os textos que dependem do valor; os fixos são traduzidos por <see cref="Textos.Traduzir"/>.</summary>
        public void Traduzir()
        {
            _resposta.Definir(new[] { Textos.De("opcoes.resposta.voz"), Textos.De("opcoes.resposta.texto") }, (int)Opcoes.Resposta);
            _palavrao.Definir(new[] { Textos.De("opcoes.palavrao.bloqueado"), Textos.De("opcoes.palavrao.livre") }, Opcoes.PalavraoLivre ? 1 : 0);
            _registro.Definir(new[] { Textos.De("opcoes.registro.desligado"), Textos.De("opcoes.registro.ligado") }, Opcoes.GuardarRegistro ? 1 : 0);
            foreach (var nome in new[] { "volume-musica", "volume-efeitos", "volume-voz" }) MostrarVolume(nome);
            _aparelhos.Mostrar();
        }

        private void LigarVolume(string nome, int atual, Action<int> gravar)
        {
            var controle = _raiz.Q<SliderInt>(nome);
            controle.SetValueWithoutNotify(atual);
            controle.RegisterValueChangedCallback(e =>
            {
                gravar(e.newValue);
                MostrarVolume(nome);
                _aoMudarVolume();
            });
        }

        private void MostrarVolume(string nome)
        {
            var volume = _raiz.Q<SliderInt>(nome).value;
            _raiz.Q<Label>(nome + "-valor").text = volume == 0 ? Textos.De("opcoes.mudo") : volume * 100 / Opcoes.VolumeMaximo + "%";
        }
    }
}
