using System;
using UnityEngine.UIElements;

namespace TribunalZureta
{
    /// <summary>"Rever dicas", nas Opções, ao lado de "Botões da partida": as duas dividem uma linha, porque a aba Jogo está cheia.</summary>
    internal static class LinhaDoGuia
    {
        /// <param name="perfil">O save em uso: o guia é de cada um.</param>
        /// <param name="avisar">Abre uma placa com título e texto e, ao fechar, devolve a seleção ao último.</param>
        public static void Ligar(VisualElement opcoes, Func<Perfil> perfil, Action<string, string, Focusable> avisar)
        {
            Button rever = opcoes.Q<Button>("rever-guia"), botoes = opcoes.Q<Button>("botoes-da-partida"), pasta = opcoes.Q<Button>("abrir-registros"), voltar = opcoes.Q<Button>("opcoes-voltar");
            rever.clicked += () =>
            {
                var emUso = perfil();
                var deu = Rever(emUso);
                avisar(string.Format(Textos.De("perfis.nome"), emUso.Slot), Textos.De(deu ? "opcoes.guia.pronto" : "perfis.erro-gravar"), rever);
            };

            // Com dois botões na mesma linha, a busca automática escolheria um deles pela posição.
            Navegacao.BaixoVaiPara(pasta, () => botoes);
            Navegacao.Guiar(botoes, direcao => Vizinho(direcao, NavigationMoveEvent.Direction.Right, rever));
            Navegacao.Guiar(rever, direcao => Vizinho(direcao, NavigationMoveEvent.Direction.Left, botoes));
            voltar.RegisterCallback<NavigationMoveEvent>(e =>
            {
                if (e.direction != NavigationMoveEvent.Direction.Up || opcoes.Q("painel-jogo").resolvedStyle.display == DisplayStyle.None) return;
                botoes.Focus();
                e.StopPropagation();
                voltar.focusController.IgnoreEvent(e);
            });

            Focusable Vizinho(NavigationMoveEvent.Direction direcao, NavigationMoveEvent.Direction lado, Focusable outro) =>
                direcao == lado ? outro : direcao == NavigationMoveEvent.Direction.Up ? pasta : direcao == NavigationMoveEvent.Direction.Down ? voltar : null;
        }

        /// <returns>False se o save não pôde ser gravado.</returns>
        private static bool Rever(Perfil perfil)
        {
            perfil.ReverGuia();
            // Save que ainda não existe já começa com o guia: gravar aqui criaria um que ninguém pediu.
            return ServicoPerfil.Resumir(perfil.Slot).Estado == EstadoCarga.Novo || perfil.Salvar(out _);
        }
    }
}
