using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine.UIElements;

namespace TribunalZureta
{
    /// <summary>Os dois seletores de aparelho, saída e microfone, nas Opções e na placa de teste. A escolha vale na hora.</summary>
    internal sealed class AparelhosDeSom
    {
        private readonly Seletor _saida, _microfone;
        private readonly Action _aoMudarSaida;
        private bool _trocandoSaida;
        private IReadOnlyList<string> _microfones = Array.Empty<string>();
        private IReadOnlyList<DispositivoDeSom> _saidas = Array.Empty<DispositivoDeSom>();

        /// <param name="aoMudarSaida">Só depois que o som já sai no aparelho novo.</param>
        public AparelhosDeSom(Seletor saida, Seletor microfone, Action aoMudarSaida, Action aoMudarMicrofone)
        {
            _saida = saida;
            _microfone = microfone;
            _aoMudarSaida = aoMudarSaida;
            _saida.Mudou += MudarSaida;
            _microfone.Mudou += i =>
            {
                Opcoes.Microfone = i == 0 ? "" : _microfones[i - 1];
                aoMudarMicrofone();
            };
            Mostrar();
        }

        /// <summary>Procura os aparelhos ligados agora. Chame ao abrir a tela.</summary>
        public async void Procurar()
        {
            _microfones = Microfones.Listar();
            Mostrar();
            if (!SaidaDeAudio.EscolheNoJogo) return;
            var saidas = await SaidaDeAudio.Listar();
            if (_saida.panel == null) return; // a cena mudou enquanto o sistema respondia
            _saidas = saidas;
            Mostrar();
        }

        /// <summary>Refaz os textos. Um aparelho escolhido e desligado aparece como padrão, mas continua guardado para quando voltar.</summary>
        public void Mostrar()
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
            if (_saida.panel != null) _aoMudarSaida();
        }
    }
}
