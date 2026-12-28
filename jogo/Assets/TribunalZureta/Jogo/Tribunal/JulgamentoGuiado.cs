using System.Threading.Tasks;
using UnityEngine;

namespace TribunalZureta
{
    // A primeira partida guiada. Quem decide qual aviso serve é GuiaDaPartida; aqui o Microfônio só o lê.
    public sealed partial class JulgamentoEmCena
    {
        private readonly GuiaDaPartida _guia = new GuiaDaPartida();

        /// <summary>
        /// Lê o aviso que serve agora, se houver. Chame só entre falas, com a vez do réu fechada: assim ele não corta ninguém, não gasta
        /// fala nem conta silêncio.
        /// </summary>
        private async Task GuiarAsync()
        {
            if (Partida.Papel != Papel.Bandido) return; // os avisos são para o réu
            var aviso = _guia.Proximo(J, _perfil.ViuAviso);
            if (aviso == null) return;
            // Quem está lendo o regulamento ou um papel não veria a legenda.
            while (_cena.LivroAberto || _quadro.TemPlaca) await Awaitable.NextFrameAsync(Sinal);

            var antes = _quadro.Legenda;
            var chave = aviso == GuiaDaPartida.Resposta ? (_resposta == FormaDeResposta.Voz ? "guia.resposta.voz" : "guia.resposta.texto") : "guia." + aviso;
            _quadro.RotularPular("guia.pular");
            var leu = await LerAsync("partida.narrador", new[] { Textos.De(chave, _idioma) }, VozDe("narrador"), true, "calmo");
            if (Saiu) return; // não terminou de ouvir: na volta, ouve de novo
            _quadro.RotularPular(null);
            _quadro.Legendar(antes.Quem, antes.Texto); // a pergunta do juiz volta para a tela
            if (leu) _perfil.AnotarAviso(aviso);
            else _perfil.EncerrarGuia();
            Salvar();
        }
    }
}
