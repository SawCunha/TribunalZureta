using System;
using System.Collections.Generic;
using System.Threading;
using UnityEngine;
using UnityEngine.UIElements;

namespace TribunalZureta
{
    /// <summary>
    /// Placa "Testar som e microfone", das Opções e do tribunal: toca um trecho de cada som e grava até 5 segundos do jogador, com barra,
    /// transcrição ao vivo e a gravação de volta. O microfone só liga entre Gravar e o fim, e nada vai para o disco.
    /// </summary>
    public sealed class TesteDeSom : IDisposable
    {
        public const float SegundosDeGravacao = 5f;
        private const float SegundosDeMusica = 5f;
        private const float SumicoDaMusica = 0.3f; // s
        private const float QuedaDaBarra = 2.5f; // por segundo: sobe na hora e desce devagar, para dar tempo de ver
        private const string Narrador = "partida.narrador", Voce = "partida.voce";

        /// <summary>O que muda entre o menu e o tribunal.</summary>
        public sealed class Lugar
        {
            public GameObject Dono;
            public IMicrofone Microfone;
            /// <summary>Consultado a cada quadro: a IA pode ficar pronta com a placa aberta.</summary>
            public Func<(EstadoDoOuvido Estado, IReconhecimentoDeVoz Ouvido)> Ouvido;
            /// <summary>Idioma em que a IA escuta.</summary>
            public Func<string> Idioma;
            /// <summary>Muda a música de fundo; recebe a parte do volume do jogador, de 0 a 1.</summary>
            public Action<float> Musica;
            /// <summary>Parte em que a música fica sem a placa.</summary>
            public float MusicaDeSempre = 1f;
            /// <summary>Toca um efeito de amostra.</summary>
            public Action Efeito;
            /// <summary>Retorno sonoro de quando um aparelho muda.</summary>
            public Action AoMudar;
            public Action AoVoltar;
        }

        private enum Passo { Parado, Gravando, Entendendo }

        private readonly Lugar _lugar;
        private readonly VisualElement _placa, _barra;
        private readonly Label _quem, _recado, _nota;
        private readonly Button _musica, _gravar;
        private readonly AparelhosDeSom _aparelhos;
        private readonly Boneco _boneco;
        private readonly AberturaDaBoca _boca = new AberturaDaBoca();
        private readonly AudioSource _som;
        private readonly float[] _tocando = new float[256];

        private Passo _passo;
        private EscutaDeTeste _escuta;
        private CancellationTokenSource _cancelar;
        private AudioClip _voz, _gravacao;
        private string _parcial;
        private EstadoDoOuvido? _estado;
        private float _relogio, _tempo, _nivel, _parteDaMusica, _musicaAte;

        public TesteDeSom(VisualElement placa, Lugar lugar)
        {
            _placa = placa;
            _lugar = lugar;
            _parteDaMusica = lugar.MusicaDeSempre;
            _barra = placa.Q("teste-barra");
            _barra.usageHints = UsageHints.DynamicTransform;
            _quem = placa.Q<Label>("teste-quem");
            _recado = placa.Q<Label>("teste-recado");
            _nota = placa.Q<Label>("teste-nota");
            _boneco = new Boneco(placa.Q("teste-narrador")) { Movimento = Movimento.Respira };
            _boneco.VestirPersonagem("narrador", "calmo");

            var objeto = new GameObject("teste de som");
            objeto.transform.SetParent(lugar.Dono.transform);
            _som = objeto.AddComponent<AudioSource>();
            _som.playOnAwake = false;
            _som.spatialBlend = 0f;

            var saida = placa.Q<Seletor>("teste-saida");
            var microfone = placa.Q<Seletor>("teste-microfone");
            _aparelhos = new AparelhosDeSom(saida, microfone, lugar.AoMudar, () =>
            {
                if (_passo != Passo.Parado) Recomecar(); // o que se ouvia era do outro aparelho
                lugar.AoMudar();
            });

            _musica = placa.Q<Button>("teste-musica");
            var efeitos = placa.Q<Button>("teste-efeitos");
            var voz = placa.Q<Button>("teste-voz");
            _gravar = placa.Q<Button>("teste-gravar");
            var voltar = placa.Q<Button>("teste-voltar");
            _musica.clicked += TocarMusica;
            efeitos.clicked += TocarEfeito;
            voz.clicked += TocarVoz;
            _gravar.clicked += AoApertarGravar;
            voltar.clicked += () => _lugar.AoVoltar();

            Navegacao.CimaVaiPara(saida, () => saida); // senão a Unity dá a volta até Voltar
            Navegacao.BaixoVaiPara(saida, () => _musica);
            Navegacao.BaixoVaiPara(microfone, () => _gravar);
            Navegacao.CimaVaiPara(microfone, () => _musica);
            Navegacao.Guiar(_musica, d => Vizinho(d, saida, microfone, null, efeitos));
            Navegacao.Guiar(efeitos, d => Vizinho(d, saida, microfone, _musica, voz));
            Navegacao.Guiar(voz, d => Vizinho(d, saida, microfone, efeitos, null));
            Navegacao.Guiar(_gravar, d => Vizinho(d, microfone, voltar, null, null));
            Navegacao.Guiar(voltar, d => Vizinho(d, _gravar, null, null, null));
        }

        public bool Aberto { get; private set; }

        /// <summary>A última gravação saiu boa e a IA entendeu as palavras: a voz funciona.</summary>
        public bool Entendeu { get; private set; }

        /// <param name="gravar">Quem veio por causa do microfone começa em Gravar.</param>
        /// <returns>O primeiro botão, para receber a seleção.</returns>
        public Focusable Abrir(bool gravar)
        {
            Aberto = true;
            Entendeu = false;
            _estado = null;
            _musicaAte = 0f;
            _aparelhos.Procurar();
            Recomecar();
            return gravar ? _gravar : _musica;
        }

        /// <summary>Solta o microfone, cala tudo e apaga a gravação. Quem abriu esconde a placa.</summary>
        public void Fechar()
        {
            if (!Aberto) return;
            Aberto = false;
            Parar();
            if (_voz != null) Resources.UnloadAsset(_voz);
            _voz = null;
            Opcoes.Salvar();
        }

        public void Dispose()
        {
            Fechar();
            if (_som != null) UnityEngine.Object.Destroy(_som.gameObject);
        }

        /// <summary>Uma vez por quadro, também com a placa fechada: é quando a música volta.</summary>
        public void Atualizar(float segundos)
        {
            _relogio += segundos;
            AcertarMusica(segundos);
            if (!Aberto) return;
            _boneco.Mexer(_relogio * 0.8f);
            _boneco.Abrir(_voz != null && _som.clip == _voz && _som.isPlaying ? _boca.Ouvir(NivelDoSom(), segundos) : _boca.Calar());
            MostrarEstado();
            if (_passo == Passo.Gravando) Acompanhar(segundos);
            var nivel = _passo == Passo.Gravando ? _escuta.Medidor.Barra : 0f;
            _nivel = Mathf.Max(nivel, _nivel - QuedaDaBarra * segundos);
            _barra.Escalar(_nivel, 1f);
        }

        // ---- Som ----

        private void TocarMusica()
        {
            Recomecar();
            if (Mudo(Opcoes.VolumeMusica)) return;
            _musicaAte = _relogio + SegundosDeMusica;
        }

        private void TocarEfeito()
        {
            Recomecar();
            if (!Mudo(Opcoes.VolumeEfeitos)) _lugar.Efeito();
        }

        // Já vem gravada: o teste não depende de a IA ter ligado.
        private void TocarVoz()
        {
            Recomecar();
            Dizer(Narrador, Textos.De("teste.fala"));
            if (Mudo(Opcoes.VolumeVoz)) return;
            if (_voz == null) _voz = Resources.Load<AudioClip>("Personagens/narrador/teste-" + Opcoes.Idioma);
            Tocar(_voz);
        }

        private bool Mudo(int volume)
        {
            if (volume > 0) return false;
            Dizer(Narrador, Textos.De("teste.mudo"));
            return true;
        }

        private void Tocar(AudioClip som)
        {
            _som.clip = som;
            _som.volume = Opcoes.Ganho(Opcoes.VolumeVoz);
            _som.Play();
        }

        // Com a placa aberta, a música some: ela esconderia os outros sons e entraria no microfone.
        private void AcertarMusica(float segundos)
        {
            var alvo = !Aberto ? _lugar.MusicaDeSempre : _relogio < _musicaAte ? 1f : 0f;
            if (_parteDaMusica == alvo) return;
            _parteDaMusica = Mathf.MoveTowards(_parteDaMusica, alvo, segundos / SumicoDaMusica);
            _lugar.Musica(_parteDaMusica);
        }

        private float NivelDoSom()
        {
            if (!_som.isPlaying) return 0f;
            // Do próprio arquivo: o volume do jogador não muda a boca.
            _som.clip.GetData(_tocando, _som.timeSamples);
            var energia = 0f;
            foreach (var amostra in _tocando) energia += amostra * amostra;
            return Mathf.Sqrt(energia / _tocando.Length);
        }

        // ---- Microfone ----

        private void AoApertarGravar()
        {
            if (_passo == Passo.Gravando) Terminar();
            else if (_passo == Passo.Parado) Gravar();
        }

        private void Gravar()
        {
            Parar();
            Entendeu = false;
            if (_parteDaMusica > 0f) _lugar.Musica(_parteDaMusica = 0f);
            _escuta = new EscutaDeTeste(AbrirOuvido(), SegundosDeGravacao);
            if (!_lugar.Microfone.Comecar(_escuta, Microfones.ParaGravar()))
            {
                SemMicrofone();
                return;
            }
            _cancelar = new CancellationTokenSource();
            _passo = Passo.Gravando;
            _tempo = 0f;
            _parcial = "";
            _gravar.text = Textos.De("teste.parar");
            Dizer(Voce, "…");
        }

        private IEscuta AbrirOuvido()
        {
            var ouvido = _lugar.Ouvido().Ouvido;
            if (ouvido == null) return null;
            try { return ouvido.Escutar(Idiomas.DoCodigo(_lugar.Idioma())); }
            // Seja qual for a falha, a barra e a gravação não dependem da IA.
            catch (Exception e)
            {
                Debug.LogWarning("O teste seguiu sem transcrição: " + e.Message);
                return null;
            }
        }

        private void Acompanhar(float segundos)
        {
            if (_lugar.Microfone.Perdido)
            {
                SemMicrofone();
                return;
            }
            _tempo += segundos;
            var parcial = _escuta.Parcial;
            if (parcial != _parcial)
            {
                _parcial = parcial;
                Dizer(Voce, parcial.Length == 0 ? "…" : parcial);
            }
            if (_tempo >= SegundosDeGravacao || _escuta.Cheia || _escuta.FimDaFala) Terminar();
        }

        private void SemMicrofone()
        {
            Parar();
            Dizer(Narrador, Textos.De(_lugar.Microfone.TemAparelho ? "teste.nao-abriu" : "teste.sem-microfone"));
        }

        private async void Terminar()
        {
            _lugar.Microfone.Parar(); // antes de soltar a escuta: ele ainda entrega o fim da fala
            var (escuta, cancelar) = (_escuta, _cancelar);
            _passo = Passo.Entendendo;
            _gravar.text = Textos.De("teste.gravar");
            var volume = escuta.Medidor.Volume;
            if (volume != VolumeDeEntrada.Nulo) Repetir(escuta.Copiar());
            if (escuta.ComOuvido) Dizer(Voce, Textos.De("partida.transcrevendo"));

            var texto = "";
            var comOuvido = escuta.ComOuvido;
            try { texto = (await escuta.TerminarAsync(cancelar.Token)).Trim(); }
            catch (OperationCanceledException) { return; }
            catch (Exception e)
            {
                Debug.LogWarning("O teste ficou sem transcrição: " + e.Message);
                comOuvido = false;
            }
            if (cancelar.IsCancellationRequested) return; // a placa fechou ou outra gravação começou

            _escuta = null;
            escuta.Dispose();
            _passo = Passo.Parado;
            Entendeu = texto.Length > 0 && volume != VolumeDeEntrada.Nulo;
            Dizer(Narrador, Resultado(volume, comOuvido, texto));
        }

        /// <summary>O volume errado vem primeiro: é o que o jogador pode consertar.</summary>
        private static string Resultado(VolumeDeEntrada volume, bool comOuvido, string texto)
        {
            if (volume == VolumeDeEntrada.Nulo) return Textos.De("teste.silencio");
            var linhas = new List<string>();
            if (volume == VolumeDeEntrada.Baixo) linhas.Add(Textos.De("teste.baixo"));
            if (volume == VolumeDeEntrada.Estourando) linhas.Add(Textos.De("teste.alto"));
            if (texto.Length > 0) linhas.Add(string.Format(Textos.De("teste.entendi"), texto));
            else if (linhas.Count == 0) linhas.Add(Textos.De(comOuvido ? "teste.sem-palavras" : "teste.funciona"));
            return string.Join("\n", linhas);
        }

        private void Repetir(float[] amostras)
        {
            _gravacao = AudioClip.Create("gravação", amostras.Length, 1, EscutaDeTeste.Taxa, false);
            _gravacao.SetData(amostras, 0);
            Tocar(_gravacao);
        }

        private void Recomecar()
        {
            Parar();
            Dizer(Narrador, Textos.De("teste.dica"));
        }

        private void Parar()
        {
            _cancelar?.Cancel();
            _cancelar = null;
            _lugar.Microfone.Parar();
            _escuta?.Dispose();
            _escuta = null;
            _musicaAte = 0f;
            if (_som != null) // a cena pode ter fechado antes
            {
                _som.Stop();
                _som.clip = null;
            }
            if (_gravacao != null) UnityEngine.Object.Destroy(_gravacao);
            _gravacao = null;
            _passo = Passo.Parado;
            if (_placa.panel != null) _gravar.text = Textos.De("teste.gravar");
        }

        // ---- Tela ----

        private void Dizer(string quem, string texto)
        {
            _quem.text = Textos.De(quem);
            _recado.text = texto;
        }

        private void MostrarEstado()
        {
            var estado = _lugar.Ouvido().Estado;
            if (estado == _estado) return;
            _estado = estado;
            _nota.style.visibility = estado == EstadoDoOuvido.Pronto ? Visibility.Hidden : Visibility.Visible;
            if (estado == EstadoDoOuvido.Pronto) return;
            _nota.text = Textos.De(estado == EstadoDoOuvido.PorTexto ? "teste.por-texto" : estado == EstadoDoOuvido.Acordando ? "teste.acordando" : "teste.sem-ouvido");
        }

        private static Focusable Vizinho(NavigationMoveEvent.Direction direcao, Focusable cima, Focusable baixo, Focusable esquerda, Focusable direita) => direcao switch
        {
            NavigationMoveEvent.Direction.Up => cima,
            NavigationMoveEvent.Direction.Down => baixo,
            NavigationMoveEvent.Direction.Left => esquerda,
            NavigationMoveEvent.Direction.Right => direita,
            _ => null
        };
    }
}
