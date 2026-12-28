using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine.UIElements;

namespace TribunalZureta
{
    /// <summary>Liga os controles da placa de opções a <see cref="Opcoes"/>.</summary>
    public sealed class TelaDeOpcoes
    {
        private readonly VisualElement _raiz;
        private readonly Action _aoMudarVolume;
        private readonly Action _aoMudarIdioma, _aoMudarResposta;
        private readonly Seletor _resposta, _palavrao, _microfone, _saida;
        private bool _trocandoSaida;
        private IReadOnlyList<string> _microfones = Array.Empty<string>();
        private IReadOnlyList<DispositivoDeSom> _saidas = Array.Empty<DispositivoDeSom>();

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
            _microfone = raiz.Q<Seletor>("microfone");
            _microfone.Mudou += i =>
            {
                Opcoes.Microfone = i == 0 ? "" : _microfones[i - 1];
                _aoMudarVolume();
            };
            _saida = raiz.Q<Seletor>("saida");
            _saida.Mudou += MudarSaida;
            Traduzir();
        }

        /// <summary>Procura os aparelhos de som ligados agora. Chame ao abrir a tela.</summary>
        public async void ProcurarAparelhos()
        {
            _microfones = Microfones.Listar();
            MostrarAparelhos();
            if (!SaidaDeAudio.EscolheNoJogo) return;
            var saidas = await SaidaDeAudio.Listar();
            if (_raiz.panel == null) return; // a cena mudou enquanto o sistema respondia
            _saidas = saidas;
            MostrarAparelhos();
        }

        private async void MudarSaida(int i)
        {
            Opcoes.Saida = i == 0 ? "" : _saidas[i - 1].Id;
            if (_trocandoSaida) return; // a troca em curso repete até chegar na última escolha
            _trocandoSaida = true;
            string aplicada;
            do
            {
                aplicada = Opcoes.Saida;
                await SaidaDeAudio.Aplicar(aplicada);
            } while (aplicada != Opcoes.Saida);
            _trocandoSaida = false;
            if (_raiz.panel != null) _aoMudarVolume(); // o som de amostra já sai no aparelho novo
        }

        // Um aparelho escolhido e desligado aparece como padrão, mas continua guardado para quando voltar.
        private void MostrarAparelhos()
        {
            var padrao = Textos.De("opcoes.padrao");
            var microfone = _microfones.ToList().IndexOf(Opcoes.Microfone);
            _microfone.Definir(_microfones.Prepend(padrao).ToArray(), microfone + 1);

            if (!SaidaDeAudio.EscolheNoJogo)
            {
                _saida.DefinirAcao(Textos.De("opcoes.saida.windows"), SaidaDeAudio.AbrirNoSistema);
                return;
            }
            var saida = _saidas.ToList().FindIndex(s => s.Id == Opcoes.Saida);
            _saida.Definir(_saidas.Select(s => s.Nome).Prepend(padrao).ToArray(), saida + 1);
        }

        /// <summary>Refaz os textos que dependem do valor; os fixos são traduzidos por <see cref="Textos.Traduzir"/>.</summary>
        public void Traduzir()
        {
            _resposta.Definir(new[] { Textos.De("opcoes.resposta.voz"), Textos.De("opcoes.resposta.texto") }, (int)Opcoes.Resposta);
            _palavrao.Definir(new[] { Textos.De("opcoes.palavrao.bloqueado"), Textos.De("opcoes.palavrao.livre") }, Opcoes.PalavraoLivre ? 1 : 0);
            foreach (var nome in new[] { "volume-musica", "volume-efeitos", "volume-voz" }) MostrarVolume(nome);
            MostrarAparelhos();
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
