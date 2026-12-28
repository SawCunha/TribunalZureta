using System;
using UnityEngine.UIElements;

namespace TribunalZureta
{
    /// <summary>
    /// "Tribunal sem filtro", na aba Jogo das Opções. Fechado, a linha mostra o cadeado e o que falta, e confirmar explica como abrir.
    /// É do save em uso, e não do PC: por isso fica fora de <see cref="Opcoes"/>.
    /// </summary>
    internal sealed class LinhaSemFiltro
    {
        private readonly Seletor _linha;
        private readonly VisualElement _cadeado;
        private readonly Func<Perfil> _perfil;
        private readonly Action<string, string, Focusable> _avisar;

        /// <param name="perfil">O save em uso.</param>
        /// <param name="aoMudar">Chamado quando o jogador liga ou desliga, para dar um retorno sonoro.</param>
        /// <param name="avisar">Abre uma placa com título e texto e, ao fechar, devolve a seleção ao último.</param>
        public LinhaSemFiltro(VisualElement opcoes, Func<Perfil> perfil, Action aoMudar, Action<string, string, Focusable> avisar)
        {
            _perfil = perfil;
            _avisar = avisar;
            _linha = opcoes.Q<Seletor>("sem-filtro");
            _cadeado = CriarCadeado();
            _linha.Insert(1, _cadeado); // entre o nome e o valor
            _linha.Mudou += i =>
            {
                aoMudar();
                Ligar(i == 1);
            };
        }

        /// <summary>Refaz a linha pelo save em uso e pelo idioma. Chame ao abrir as Opções.</summary>
        public void Mostrar()
        {
            var perfil = _perfil();
            var modo = perfil.ModoSemFiltro;
            _cadeado.style.display = modo.Aberto ? DisplayStyle.None : DisplayStyle.Flex;
            if (modo.Aberto) _linha.Definir(new[] { Textos.De("opcoes.registro.desligado"), Textos.De("opcoes.registro.ligado") }, perfil.SemFiltro ? 1 : 0);
            else _linha.DefinirAcao(string.Format(Textos.De("opcoes.semfiltro.contas"), modo.Vencidos, modo.Perdidos, modo.Total), Explicar);
        }

        private void Explicar()
        {
            var perfil = _perfil();
            var modo = perfil.ModoSemFiltro;
            _avisar(Textos.De("opcoes.semfiltro"), string.Format(Textos.De("opcoes.semfiltro.como"), modo.Vencidos, modo.Perdidos, modo.Total, perfil.Slot), _linha);
        }

        // O modo só abre num save com julgamentos: gravar aqui nunca cria um arquivo que ninguém pediu.
        private void Ligar(bool ligado)
        {
            var perfil = _perfil();
            perfil.LigarSemFiltro(ligado);
            if (perfil.Salvar(out _)) return;
            perfil.LigarSemFiltro(!ligado);
            Mostrar();
            _avisar(string.Format(Textos.De("perfis.nome"), perfil.Slot), Textos.De("perfis.erro-gravar"), _linha);
        }

        private static VisualElement CriarCadeado()
        {
            var cadeado = new VisualElement { name = "sem-filtro-cadeado", pickingMode = PickingMode.Ignore };
            cadeado.AddToClassList("cadeado");
            foreach (var parte in new[] { "cadeado-arco", "cadeado-corpo" })
            {
                var peca = new VisualElement { pickingMode = PickingMode.Ignore };
                peca.AddToClassList(parte);
                cadeado.Add(peca);
            }
            return cadeado;
        }
    }
}
