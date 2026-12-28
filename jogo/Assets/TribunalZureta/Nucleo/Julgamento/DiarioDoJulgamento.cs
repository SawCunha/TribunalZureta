using System;
using System.Collections.Generic;
using Newtonsoft.Json;

namespace TribunalZureta
{
    /// <summary>Um acontecimento do julgamento. Os nomes vão para o save: não mude.</summary>
    public enum TipoDePasso { Jogar, Reagir, Consultar, Silenciar, OuvirJuiz, RecusarDefesa, AceitarPena, Recorrer, PedirDesculpa, InventarRegra }

    [JsonObject(ItemNullValueHandling = NullValueHandling.Ignore)]
    public sealed class Passo
    {
        public TipoDePasso Tipo { get; set; }
        public string Fala { get; set; }
        public Jogada? Jogada { get; set; }
        public Citacao Citacao { get; set; }
        public ReacaoDoJuiz? Reacao { get; set; }
        public Recurso? Recurso { get; set; }

        /// <summary>Número da regra inventada que a fala quebrou.</summary>
        public int? RegraQuebrada { get; set; }
    }

    /// <summary>
    /// Tudo o que o julgamento precisa para ser refeito: com a mesma semente e os mesmos passos, as regras chegam ao mesmo ponto.
    /// Para continuar um, passe-o a <see cref="Julgamento.Abrir"/>.
    /// </summary>
    public sealed class DiarioDoJulgamento
    {
        public string Id { get; set; } = Guid.NewGuid().ToString("N");
        public string CasoId { get; set; }

        /// <summary>Quem julga a primeira instância. O do recurso sai do sorteio.</summary>
        public string JuizId { get; set; }
        public Papel Papel { get; set; }
        public Idioma Idioma { get; set; }

        /// <summary>Id do <see cref="DepoimentoOculto"/>, ou null se o caso não tem.</summary>
        public string Depoimento { get; set; }
        public int Semente { get; set; }

        /// <summary>O juiz pode trocar fases e inventar regras. Falso nos julgamentos guardados antes disso, que sorteavam menos coisas.</summary>
        public bool Desvios { get; set; }

        /// <summary>
        /// Total mínimo para absolver, fixado quando o julgamento começa: perder ou vencer o caso depois não muda este.
        /// Null usa o normal do caso, de <see cref="RegrasDoTribunal.Limite"/>. Com passos e sem limite, é de um jogo mais antigo.
        /// </summary>
        public double? Absolve { get; set; }

        /// <summary>
        /// Número da prova falsa; ver <see cref="TextosDoCaso.NumeroDaFalsa"/>. Com ele, só vale jogada sobre o que já apareceu.
        /// Null deixa jogar antes da hora: a cena sempre o preenche.
        /// </summary>
        public int? ProvaFalsa { get; set; }
        public List<Passo> Passos { get; set; } = new List<Passo>();

        /// <summary>Onde o julgamento estava, para notar se as regras do jogo mudaram desde então.</summary>
        public Fase Fase { get; set; }
        public int Fala { get; set; } = 1;

        /// <summary>As provas, os assuntos e as testemunhas que já tinham aparecido, pelo mesmo motivo. Null nos julgamentos guardados antes do roteiro de 22 falas.</summary>
        public string Mostrado { get; set; }
    }
}
