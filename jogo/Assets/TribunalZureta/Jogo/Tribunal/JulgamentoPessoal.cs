using System.Collections.Generic;
using System.Linq;

namespace TribunalZureta
{
    // O que o juiz sabe do réu além desta conversa. Quem decide o que dizer com isto é SessaoPessoal.cs.
    public sealed partial class JulgamentoEmCena
    {
        private IReadOnlyList<FalaMarcante> ListarFalas() => FalasMarcantes.Listar(_regras, J.Diario(), _sessao.Respostas);

        /// <summary>Tudo no idioma do julgamento. Null se este juiz nunca julgou o réu, ou se o caso não existe mais.</summary>
        private (MemoriaDoJuiz, string, TextosDoCaso)? LembrarDoReu(string juizId)
        {
            var memoria = MemoriaDoJuiz.De(_perfil.Historico, Partida.Papel, juizId);
            if (memoria == null || _catalogo.Casos.All(c => c.Id != memoria.CasoId)) return null;
            var caso = memoria.CasoId == Partida.CasoId ? _caso : TextosDoCaso.Ler(ServicoPerfil.LerTexto(TextosDoCaso.Caminho(memoria.CasoId, _idioma)), _regras);
            return (memoria, Textos.De($"caso.{memoria.CasoId}.nome", _idioma), caso);
        }
    }
}
