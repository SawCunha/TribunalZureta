using System;
using System.IO;
using System.Threading;
using System.Threading.Tasks;
using UnityEngine;
using UnityEngine.UIElements;

namespace TribunalZureta
{
    /// <summary>A ata por cima da tela, com o botão que guarda a imagem. O que aparece aqui é a mesma imagem do arquivo.</summary>
    internal sealed class QuadroDaAta : IDisposable
    {
        private readonly VisualElement _fundo, _previa;
        private readonly Label _recado;
        private readonly Button _guardar, _pasta, _voltar;
        private readonly Func<ConteudoDaAta, Task<(Texture2D, byte[])>> _desenhar;
        private readonly CancellationToken _sinal;
        private ConteudoDaAta _conteudo;
        private Texture2D _imagem;
        private Task<byte[]> _png;
        private TaskCompletionSource<bool> _fechou;
        private string _arquivo; // null até guardar
        private bool _guardando;

        /// <param name="desenhar">Ver <see cref="FolhaDaAta.DesenharAsync"/>.</param>
        public QuadroDaAta(VisualElement raiz, Action<VisualElement, bool> ligarFoco, Action confirmou, Func<ConteudoDaAta, Task<(Texture2D, byte[])>> desenhar, CancellationToken sinal)
        {
            _desenhar = desenhar;
            _sinal = sinal;
            _fundo = raiz.Q("ata-fundo");
            _previa = raiz.Q("ata-previa");
            _recado = raiz.Q<Label>("ata-recado");
            _guardar = raiz.Q<Button>("ata-guardar");
            _pasta = raiz.Q<Button>("ata-pasta");
            _voltar = raiz.Q<Button>("ata-voltar");
            var botoes = new[] { _guardar, _pasta, _voltar };
            for (var i = 0; i < botoes.Length; i++)
            {
                var (acima, abaixo) = (i > 0 ? botoes[i - 1] : null, i + 1 < botoes.Length ? botoes[i + 1] : null);
                ligarFoco(botoes[i], true);
                Navegacao.Guiar(botoes[i], d => d == NavigationMoveEvent.Direction.Up ? acima : d == NavigationMoveEvent.Direction.Down ? abaixo : null);
            }
            _guardar.clicked += () =>
            {
                confirmou();
                Guardar();
            };
            _pasta.clicked += () =>
            {
                confirmou();
                if (!RegistrosDaPartida.AbrirPasta(Pasta)) Avisar("ata.falhou");
            };
            _voltar.clicked += Fechar;
        }

        public bool Aberto { get; private set; }

        internal static string Pasta => Path.Combine(ServicoPerfil.Pasta, "atas");

        /// <summary>O botão que deve receber a seleção ao abrir.</summary>
        public VisualElement Primeiro => _guardar;

        /// <returns>Termina quando o jogador fecha.</returns>
        public Task AbrirAsync(ConteudoDaAta conteudo)
        {
            _conteudo = conteudo;
            Aberto = true;
            _fechou = new TaskCompletionSource<bool>();
            _fundo.style.display = DisplayStyle.Flex;
            if (_arquivo == null) Avisar("ata.convite");
            if (Falhou) _png = PrepararAsync();
            return _fechou.Task;
        }

        public void Fechar()
        {
            if (!Aberto) return;
            Aberto = false;
            _fundo.style.display = DisplayStyle.None;
            _fechou.TrySetResult(true);
        }

        public void Dispose()
        {
            _fechou?.TrySetCanceled();
            if (_imagem != null) UnityEngine.Object.Destroy(_imagem);
        }

        private bool Falhou => _png == null || _png.IsFaulted || _png.IsCanceled;

        private async Task<byte[]> PrepararAsync()
        {
            try
            {
                var (imagem, pontos) = await _desenhar(_conteudo);
                if (_sinal.IsCancellationRequested)
                {
                    UnityEngine.Object.Destroy(imagem);
                    throw new OperationCanceledException(_sinal);
                }
                _imagem = imagem;
                _previa.style.backgroundImage = Background.FromTexture2D(imagem);
                return await Task.Run(() => FolhaDaAta.ParaPng(pontos));
            }
            catch (Exception e) when (!(e is OperationCanceledException))
            {
                Debug.LogWarning("A ata não pôde ser desenhada: " + e.Message);
                Avisar("ata.falhou");
                throw;
            }
        }

        private async void Guardar()
        {
            if (_guardando) return;
            if (_arquivo != null)
            {
                Avisar("ata.ja-guardada", _arquivo);
                return;
            }
            _guardando = true;
            try
            {
                Avisar("ata.guardando");
                if (Falhou) _png = PrepararAsync();
                var png = await _png;
                var (pasta, caso, agora) = (Pasta, _conteudo.CasoId, DateTime.Now);
                var caminho = await Task.Run(() => new PastaDeAtas(pasta).Guardar(png, agora, caso));
                if (_sinal.IsCancellationRequested) return;
                // Só o nome: o caminho inteiro traz o nome de usuário, e quem grava a tela o mostraria.
                _arquivo = Path.GetFileName(pasta) + "/" + Path.GetFileName(caminho);
                Avisar("ata.guardada", _arquivo);
            }
            catch (OperationCanceledException) { /* O jogador saiu da cena. */ }
            catch (Exception e)
            {
                if (_sinal.IsCancellationRequested) return;
                Debug.LogWarning("A ata não foi guardada: " + e.Message);
                Avisar("ata.falhou");
            }
            finally { _guardando = false; }
        }

        private void Avisar(string chave, string arquivo = null) => _recado.text = string.Format(Textos.De(chave), arquivo);
    }
}
