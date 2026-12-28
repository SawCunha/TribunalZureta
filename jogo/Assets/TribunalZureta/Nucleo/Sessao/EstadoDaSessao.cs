using System.Collections.Generic;

namespace TribunalZureta
{
    /// <summary>O que a <see cref="SessaoDoTribunal"/> sabe além das regras, para o juiz continuar de onde parou.</summary>
    public sealed class EstadoDaSessao
    {
        public List<Mensagem> Conversa { get; set; } = new List<Mensagem>();

        /// <summary>O que o juiz do recurso sabe da primeira instância, ou null.</summary>
        public string Recurso { get; set; }
        public bool DepoimentoLido { get; set; }
        public int SemPalavras { get; set; }

        /// <summary>O que o juiz respondeu a cada fala do réu, também antes do recurso. Vazio nos julgamentos guardados antes da ata.</summary>
        public List<RespostaDoJuiz> Respostas { get; set; } = new List<RespostaDoJuiz>();
    }
}
