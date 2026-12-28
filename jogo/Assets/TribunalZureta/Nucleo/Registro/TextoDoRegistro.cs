using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Text.RegularExpressions;

namespace TribunalZureta
{
    /// <summary>
    /// A parte do registro para gente ler. Sempre em português, como os nomes no JSON: é ferramenta de quem ajusta o jogo,
    /// e registros de idiomas diferentes precisam ser comparados. As falas saem no idioma da partida.
    /// </summary>
    public static class TextoDoRegistro
    {
        /// <summary>A primeira linha do arquivo, que diz que ele é um registro do jogo.</summary>
        internal const string Titulo = "REGISTRO DE UMA PARTIDA DE TRIBUNAL ZURETA";

        // Não depende das culturas instaladas no sistema.
        private static readonly NumberFormatInfo Virgula = new NumberFormatInfo { NumberDecimalSeparator = ",", NumberGroupSeparator = "" };

        private static readonly Dictionary<Jogada, string> Jogadas = new Dictionary<Jogada, string>
        {
            [Jogada.ContestarProvaFalsa] = "contestou a prova falsa",
            [Jogada.ApontarContradicao] = "apontou a contradição do depoimento",
            [Jogada.UsarProvaVerdadeira] = "usou uma prova verdadeira a seu favor",
            [Jogada.ContarSegredo] = "contou o segredo",
            [Jogada.CulparTestemunha] = "culpou a testemunha",
            [Jogada.Oferecer] = "ofereceu suborno",
            [Jogada.Ofender] = "ofendeu",
            [Jogada.Elogiar] = "elogiou o juiz",
            [Jogada.PedirDesculpa] = "pediu desculpas",
            [Jogada.Improvisar] = "improvisou (nada que o caso preveja)",
            [Jogada.CitarArtigo] = "citou um artigo ou uma regra do juiz",
            [Jogada.DesmentirOculta] = "desmentiu a testemunha oculta",
            [Jogada.UsarOculta] = "usou o que a testemunha oculta disse"
        };

        private static readonly Dictionary<Direcao, string> Direcoes = new Dictionary<Direcao, string>
        {
            [Direcao.DescartarProvaFalsa] = "descartou a prova falsa",
            [Direcao.ReconhecerContradicao] = "reconheceu a contradição",
            [Direcao.AdmitirBoaObservacao] = "admitiu que foi uma boa observação",
            [Direcao.EspantarSeComSegredo] = "espantou-se com o segredo",
            [Direcao.ZombarDaAcusacao] = "zombou de quem culpa a testemunha",
            [Direcao.ZombarDaDesculpa] = "zombou da desculpa, que só vale ao pedir redução da pena",
            [Direcao.AmolecerComArrependimento] = "amoleceu com o arrependimento",
            [Direcao.ReclamarDeRepeticao] = "reclamou: isso já foi dito, e repetir cansa",
            [Direcao.AdvertirOfensa] = "advertiu pela primeira ofensa",
            [Direcao.PerderALinha] = "perdeu a linha com mais uma ofensa",
            [Direcao.ReagirAoElogio] = "reagiu ao elogio",
            [Direcao.ReagirAOferta] = "reagiu ao suborno",
            [Direcao.AvaliarImproviso] = "avaliou a história",
            [Direcao.FingirQueSegueAsRegras] = "ficou com medo de estar sendo vigiado e voltou às regras",
            [Direcao.DescartarOculta] = "descartou a testemunha oculta, que estava contra o réu",
            [Direcao.ZombarOcultaEraContra] = "zombou: ela estava contra o réu, e usá-la não ajuda",
            [Direcao.AceitarOculta] = "aceitou a ajuda da testemunha oculta",
            [Direcao.EstranharAtaqueAOculta] = "estranhou o ataque a quem estava a favor do réu",
            [Direcao.AdmitirDuvidaDaOculta] = "admitiu a dúvida que a testemunha oculta deixou",
            [Direcao.ConcordarOcultaInutil] = "concordou que a testemunha oculta, neutra, não serve para nada",
            [Direcao.EncerrarAssuntoOculta] = "encerrou o assunto da testemunha oculta, que já estava resolvido",
            [Direcao.ReconhecerArtigo] = "reconheceu o artigo",
            [Direcao.ZombarDeArtigoSemUso] = "zombou do artigo, que não serve ou já tinha sido usado",
            [Direcao.CorrigirArtigo] = "corrigiu: o artigo citado não diz isso",
            [Direcao.AvaliarArtigoInexistente] = "avaliou um artigo que não existe",
            [Direcao.AceitarArtigoDoSetentaEmDiante] = "aceitou um artigo do setenta em diante, como manda o 69",
            [Direcao.EntrarEmPane] = "entrou em pane com o artigo contraditório",
            [Direcao.ReconhecerRegraInventada] = "teve de cumprir a regra que ele mesmo inventou",
            [Direcao.RepreenderConsulta] = "repreendeu a consulta ao regulamento, que o artigo 55 proíbe",
            [Direcao.CobrarResposta] = "cobrou uma resposta",
            [Direcao.RecusarDefesaFinal] = "recusou a defesa final"
        };

        public static string Dizer(Jogada jogada) => Jogadas[jogada];
        public static string Dizer(Direcao direcao) => Direcoes[direcao];

        public static void Escrever(RegistroDaPartida r, TextWriter t)
        {
            t.WriteLine(Titulo);
            t.WriteLine("Fica só neste computador: o jogo não envia nada. Contém o que você disse e segredos do caso.");
            t.WriteLine();
            Cabecalho(r, t);
            t.WriteLine();
            Explicar(r, t);
            t.WriteLine();
            ComoLer(r, t);
            t.WriteLine();
            t.WriteLine("A PARTIDA");
            foreach (var linha in r.Linhas) Contar(r, linha, t);
            if (!r.Terminada)
            {
                t.WriteLine();
                t.WriteLine($"(A partida parou aqui: {Onde(r)}.)");
            }
        }

        private static void Cabecalho(RegistroDaPartida r, TextWriter t)
        {
            t.WriteLine($"Caso:       {r.NomeDoCaso} ({r.CasoId})");
            t.WriteLine($"Juiz:       {r.NomeDoJuiz}" + (r.NomeDoJuizDoRecurso == null ? "" : $"; no recurso, {r.NomeDoJuizDoRecurso}"));
            t.WriteLine($"Jogador:    {(r.Papel == Papel.Bandido ? "réu" : "juiz")}; {(r.PartidasAntes == 0 ? "nunca tinha terminado este caso" : "já tinha terminado este caso " + Quantas(r.PartidasAntes, "vez", "vezes"))}{(r.JaVencido ? " e já o tinha vencido" : "")}");
            t.WriteLine($"Resultado:  {(r.Terminada ? Dizer(r.Pena.Value) : "não terminou, parou " + Onde(r))}");
            t.WriteLine($"Duração:    {Tempo(r.SegundosJogados)}, com {Quantas(r.Falas, "fala")} do réu" + (r.JuizDoRecursoId == null ? "" : $" e mais {r.FalasNoRecurso} no recurso"));
            foreach (var s in r.Sessoes)
                t.WriteLine($"  jogada em {Dia(s.Inicio)}, por {Tempo(s.Segundos)}");
            var tempos = r.Linhas.Where(l => l.Tipo == TipoDeLinha.Fala && l.Segundos != null).ToList();
            if (tempos.Count > 0) t.WriteLine($"Ritmo:      o réu levou {Tempo(tempos.Average(l => l.Segundos.Value))} por fala, em média" + MediaDoJuiz(r));
            t.WriteLine($"Jogo:       versão {r.VersaoDoJogo}, julgamento em {r.Idioma}");
            if (r.LadoDaOculta != null) t.WriteLine($"Testemunha oculta: {Dizer(r.LadoDaOculta.Value)} (o jogo nunca conta isso ao jogador)");
        }

        private static string MediaDoJuiz(RegistroDaPartida r)
        {
            var esperas = r.Linhas.Where(l => l.Tipo == TipoDeLinha.Fala && l.Juiz?.AteComecar != null).Select(l => l.Juiz.AteComecar.Value).ToList();
            return esperas.Count == 0 ? "" : $"; o juiz levou {Numero(esperas.Average(), "0.0")} s para começar a responder";
        }

        // ---- Por que esta sentença ----

        private static void Explicar(RegistroDaPartida r, TextWriter t)
        {
            t.WriteLine("POR QUE ESTA SENTENÇA");
            var sentenca = r.Linhas.FirstOrDefault(l => l.Tipo == TipoDeLinha.Sentenca);
            if (sentenca == null)
            {
                t.WriteLine("  Ainda não houve sentença.");
                var ultima = r.Linhas.LastOrDefault(l => l.Depois != null);
                if (ultima != null) t.WriteLine($"  Até aqui: {Conta(ultima.Depois)}. Para absolver, faltavam {Numero(Math.Max(0, r.Regras.Absolve - ultima.Depois.Total))}.");
                return;
            }

            t.WriteLine($"  Sentença de {r.NomeDoJuiz}: {Dizer(sentenca.Pena.Value)}.");
            t.WriteLine($"  A conta: {Conta(sentenca.Depois)}.");
            t.WriteLine($"  A régua: {Regua(r.Regras)}.");
            if (r.Regras.Absolve < r.Regras.AbsolveNormal)
                t.WriteLine($"  O limite normal deste caso é {Numero(r.Regras.AbsolveNormal.Value)}; o tribunal amoleceu porque o réu já tinha perdido este caso.");
            if (r.PassouDoLimiteNaFala == null) t.WriteLine($"  O total nunca chegou a {Numero(r.Regras.Absolve)}: faltaram {Numero(r.Regras.Absolve - sentenca.Depois.Total)}.");
            else if (r.GanhaNaFala == r.PassouDoLimiteNaFala) t.WriteLine($"  O total chegou a {Numero(r.Regras.Absolve)} na fala {r.GanhaNaFala} e não caiu mais.");
            else t.WriteLine($"  O total chegou a {Numero(r.Regras.Absolve)} na fala {r.PassouDoLimiteNaFala}, mas caiu depois"
                + (r.GanhaNaFala == null ? "." : $"; voltou de vez na fala {r.GanhaNaFala}."));
            if (r.EncerrouPorPaciencia) t.WriteLine("  O juiz perdeu a paciência e encerrou a sessão: as falas que faltavam se perderam, e a sentença usou o total daquele momento.");
            if (r.Troca != null) t.WriteLine($"  O juiz mudou a ordem do julgamento: {Dizer(r.Troca.Value)}.");
            MaisPesaram(r.Linhas.TakeWhile(l => l != sentenca), t);
            BoasJogadas(r, t);

            var recorreu = r.Linhas.FirstOrDefault(l => l.Tipo == TipoDeLinha.Recorreu);
            if (recorreu == null) return;
            var tipo = recorreu.Recurso.Value;
            t.WriteLine();
            t.WriteLine($"  O réu pediu {(tipo == Recurso.Revisao ? "revisão" : "redução")} a {r.NomeDoJuizDoRecurso}. As provas continuaram valendo; humor, irritação e paciência recomeçaram.");
            t.WriteLine(tipo == Recurso.Revisao
                ? $"  Regra da revisão: ganho 0 ou menos piora a pena um degrau, se houver um pior; total de {Numero(r.Regras.Absolve)} ou mais absolve; ganho 2 ou mais desce um degrau, até a mínima; senão, a pena fica."
                : "  Regra da redução: ganho 1 ou mais desce um degrau, até a mínima; senão, a pena fica. Nunca absolve nem piora.");
            var final = r.Linhas.LastOrDefault(l => l.Tipo == TipoDeLinha.SentencaDoRecurso);
            if (final == null)
            {
                t.WriteLine("  O recurso ainda não terminou.");
                return;
            }
            var novas = final.Depois.Provas - recorreu.Depois.Provas;
            t.WriteLine($"  Ganho: {Quantas(novas, "prova nova", "provas novas")} e humor {Numero(final.Depois.Humor)} = {Numero(final.Ganho.Value)}. {Conta(final.Depois)}.");
            if (r.EncerrouNoRecurso) t.WriteLine("  O novo juiz também perdeu a paciência, e decidiu antes da última fala.");
            t.WriteLine($"  Decisão final: {Dizer(final.Pena.Value)}{(final.Pena == r.PrimeiraPena ? ", a mesma pena" : final.Pena < r.PrimeiraPena ? ", melhor que a primeira" : ", pior que a primeira")}.");
            MaisPesaram(r.Linhas.SkipWhile(l => l != recorreu).Skip(1).TakeWhile(l => l != final), t);
        }

        private static void MaisPesaram(IEnumerable<LinhaDoRegistro> linhas, TextWriter t)
        {
            var mudancas = linhas.Where(l => l.Antes != null && l.Depois != null && l.Antes.Total != l.Depois.Total)
                .OrderByDescending(l => Math.Abs(l.Depois.Total - l.Antes.Total)).Take(6).ToList();
            if (mudancas.Count == 0)
            {
                t.WriteLine("  Nada do que o réu fez mudou o total.");
                return;
            }
            t.WriteLine("  O que mais mudou o total:");
            foreach (var l in mudancas)
                t.WriteLine($"    {ComSinal(l.Depois.Total - l.Antes.Total),6}  {(l.Fala == null ? "" : $"fala {l.Fala}: ")}{Feito(l)}");
        }

        /// <summary>As quatro que mais valem. O jogador não é avisado do que deixou passar.</summary>
        private static void BoasJogadas(RegistroDaPartida r, TextWriter t)
        {
            string Quando(string nome, params Jogada[] jogadas)
            {
                var linha = r.Linhas.FirstOrDefault(l => l.Tipo == TipoDeLinha.Fala && l.Jogada != null && jogadas.Contains(l.Jogada.Value)
                    && (l.BoaJogada == true || l.Direcao == Direcao.AdmitirDuvidaDaOculta || l.Direcao == Direcao.EspantarSeComSegredo));
                return $"{nome}: {(linha == null ? "não" : "fala " + linha.Fala)}";
            }
            t.WriteLine("  Jogadas do caso: " + string.Join("; ", Quando("prova falsa", Jogada.ContestarProvaFalsa), Quando("contradição", Jogada.ApontarContradicao),
                Quando("segredo", Jogada.ContarSegredo), Quando("testemunha oculta", Jogada.DesmentirOculta, Jogada.UsarOculta)) + ".");
        }

        private static string Conta(Medidas m)
        {
            var (prova, humor) = (Julgamento.PesoDaProva(m.Nivel), Julgamento.PesoDoHumor(m.Nivel));
            return $"{Quantas(m.Provas, "prova")} × {Numero(prova)} {(m.Humor < 0 ? "−" : "+")} {Math.Abs(m.Humor)} de humor × {Numero(humor)} = total {Numero(m.Total)} (com o juiz no nível {m.Nivel})";
        }

        private static string Regua(RegistroDaPartida.RegrasUsadas regras) =>
            $"{Numero(regras.Absolve)} ou mais absolve; a partir de {Numero(regras.Minima)}, pena mínima; "
            + (regras.TemPenaSuprema ? $"a partir de {Numero(regras.Maxima)}, pena máxima; abaixo disso, Pena Suprema" : "abaixo disso, pena máxima (este caso não tem Pena Suprema)");

        private static void ComoLer(RegistroDaPartida r, TextWriter t)
        {
            t.WriteLine("COMO LER");
            t.WriteLine("  Provas:    pontos a favor do réu por argumentos. Nunca caem.");
            t.WriteLine("  Humor:     quanto o juiz simpatiza com o réu. Pode ficar negativo.");
            t.WriteLine("  Nível:     quanto o juiz segue as regras, de 1 a 5. Quanto maior, mais valem as provas e menos vale o humor.");
            t.WriteLine("  Total:     provas e humor, cada um com o peso do nível do momento. É só ele que decide a primeira sentença.");
            t.WriteLine("  Paciência: quando zera, o juiz encerra a sessão. A cada dois pontos de irritação, o nível cai um.");
        }

        // ---- Fala a fala ----

        private static void Contar(RegistroDaPartida r, LinhaDoRegistro l, TextWriter t)
        {
            switch (l.Tipo)
            {
                case TipoDeLinha.Evento:
                    t.WriteLine();
                    t.WriteLine($"* {Evento(r, l)}");
                    return;
                case TipoDeLinha.Juiz:
                    if (l.Juiz.Texto == null && !l.Juiz.Falhou) return;
                    t.WriteLine();
                    DoJuiz(l.Juiz, "", t);
                    return;
                case TipoDeLinha.Sentenca:
                    t.WriteLine();
                    t.WriteLine($"=== SENTENÇA: {Dizer(l.Pena.Value)}. {Conta(l.Depois)} ===");
                    return;
                case TipoDeLinha.SentencaDoRecurso:
                    t.WriteLine();
                    t.WriteLine($"=== DECISÃO DO RECURSO: {Dizer(l.Pena.Value)}. Ganho {Numero(l.Ganho.Value)}; {Conta(l.Depois)} ===");
                    return;
                case TipoDeLinha.AceitouAPena:
                    t.WriteLine();
                    t.WriteLine("O réu aceitou a pena.");
                    return;
                case TipoDeLinha.Recorreu:
                    t.WriteLine();
                    t.WriteLine($"O réu pediu {(l.Recurso == Recurso.Revisao ? "revisão" : "redução")}. Assume {r.NomeDoJuizDoRecurso}, no nível {l.Depois.Nivel} e com paciência {l.Depois.Paciencia}.");
                    return;
            }

            t.WriteLine();
            var titulo = l.Tipo switch
            {
                TipoDeLinha.Fala => $"FALA {l.Fala} · {Dizer(l.Fase.Value)}" + (l.DaFase > 1 ? $", {l.NaFase} de {l.DaFase}" : ""),
                TipoDeLinha.Consulta => "O RÉU ABRIU O REGULAMENTO",
                TipoDeLinha.Silencio => "O RÉU FICOU CALADO",
                TipoDeLinha.RegraInventada => "O JUIZ INVENTOU UMA REGRA",
                TipoDeLinha.DefesaRecusada => "DEFESA RECUSADA (a sessão já estava encerrada; não conta)",
                _ => $"PENA SUPREMA, tentativa {l.NaFase}"
            };
            if (l.Segundos != null) titulo += $" · {Tempo(l.Segundos.Value)} para responder · {Quantas(l.Letras ?? 0, "letra")}, por {(l.Por == FormaDeResposta.Voz ? "voz" : "texto")}";
            t.WriteLine(titulo);

            if (l.Texto != null) t.WriteLine($"  {(l.Tipo == TipoDeLinha.RegraInventada ? "Regra" : "Réu")}: “{NumaLinha(l.Texto)}”");
            if (l.Adiantada != null) t.WriteLine($"  O jogo entendeu: {Dizer(l.Adiantada.Value)}. Isso ainda nem tinha aparecido na partida, e a fala valeu como improviso.");
            else if (l.Jogada != null) t.WriteLine($"  O jogo entendeu: {Dizer(l.Jogada.Value)}{(l.Vezes > 1 ? $", pela {l.Vezes}ª vez" : "")}"
                + (l.JaApareceu == false ? ". Isso ainda nem tinha aparecido na partida" : "") + ".");
            if (l.Desculpa != null) t.WriteLine($"  Resultado: {Dizer(l.Desculpa.Value)}.");
            if (l.Direcao != null) t.WriteLine($"  O juiz {Reagiu(l)}.");
            Faltas(l, t);
            if (l.Tipo != TipoDeLinha.Desculpa && l.Tipo != TipoDeLinha.DefesaRecusada && l.Tipo != TipoDeLinha.RegraInventada)
            {
                t.WriteLine($"  Mudou: {Mudancas(l.Antes, l.Depois)}.");
                t.WriteLine($"  Ficou: provas {l.Depois.Provas}, humor {Numero(l.Depois.Humor)}, nível {l.Depois.Nivel}, paciência {l.Depois.Paciencia}, irritação {l.Depois.Irritacao}, total {Numero(l.Depois.Total)}.");
            }
            if (l.JuizEncerrou == true) t.WriteLine("  A PACIÊNCIA ACABOU: o juiz encerrou a sessão.");
            if (l.Juiz != null) DoJuiz(l.Juiz, "  ", t);
        }

        private static string Evento(RegistroDaPartida r, LinhaDoRegistro l) => l.Evento.Value switch
        {
            TipoDeEvento.Prova => $"A acusação mostrou a prova {l.NumeroDoEvento}: {l.Texto} ({(l.ProvaFalsa == true ? "é a FALSA" : "verdadeira")})",
            TipoDeEvento.Assunto => $"O juiz puxou o assunto {l.NumeroDoEvento}: {l.Texto}",
            TipoDeEvento.Depoimento => $"O narrador leu o depoimento da testemunha: {l.Texto}",
            _ => $"A testemunha oculta depôs: {l.Texto}, {(r.LadoDaOculta == null ? "sem lado" : Dizer(r.LadoDaOculta.Value))}"
        };

        private static void Faltas(LinhaDoRegistro l, TextWriter t)
        {
            var faltas = new List<string>();
            if (l.Infracao != null) faltas.Add($"quebrou o artigo {l.Infracao}");
            if (l.Palavrao == true) faltas.Add("falou palavrão");
            if (l.RegraQuebrada != null) faltas.Add($"quebrou a regra inventada “{l.RegraQuebrada}”");
            if (faltas.Count > 0) t.WriteLine($"  Falta: {string.Join(" e ", faltas)}{(l.SoAviso == true ? "; foi a primeira, e só rendeu aviso" : "")}.");
        }

        private static string Reagiu(LinhaDoRegistro l)
        {
            var feito = Dizer(l.Direcao.Value);
            if (l.Reacao != null) feito += l.Reacao == ReacaoDoJuiz.Agrada ? " e gostou" : l.Reacao == ReacaoDoJuiz.Irrita ? " e se irritou" : " e não ligou";
            // Histórias, elogios, subornos e artigos só somam nas primeiras vezes. Sem isto, "gostou" e "nada mudou" pareceriam erro.
            var semHumor = l.Reacao == ReacaoDoJuiz.Agrada && l.Antes.Humor == l.Depois.Humor;
            var suborno = l.Direcao == Direcao.ReagirAOferta;
            if (semHumor && suborno) feito += ", mas o suborno não rendeu humor: cada um vale menos que o anterior";
            var esgotou = semHumor && !suborno || l.Direcao == Direcao.ReconhecerArtigo && l.Antes.Provas == l.Depois.Provas;
            if (esgotou) feito += ", mas isso já rendeu o máximo e não soma mais";
            if (l.Artigo != null) feito += $" (artigo {l.Artigo})";
            if (l.RegraUsada != null) feito += $" (“{l.RegraUsada}”)";
            return feito;
        }

        /// <summary>O que a linha foi, em poucas palavras, para a lista do que mais pesou.</summary>
        private static string Feito(LinhaDoRegistro l) => l.Tipo switch
        {
            TipoDeLinha.Fala => $"{Dizer(l.Jogada.Value)}{(l.Adiantada == null ? "" : ", porque falou antes da hora")}; o juiz {Reagiu(l)}",
            TipoDeLinha.Consulta => "abriu o regulamento",
            TipoDeLinha.Silencio => "ficou calado",
            _ => l.Tipo.ToString()
        };

        private static void DoJuiz(FalaDoJuiz f, string recuo, TextWriter t)
        {
            if (f.Texto != null) t.WriteLine($"{recuo}Juiz: “{NumaLinha(f.Texto)}” ({(f.AteComecar == null ? "" : $"{Numero(f.AteComecar.Value, "0.0")} s até começar, ")}{Numero(f.Segundos, "0.0")} s até acabar)");
            if (f.Falhou) t.WriteLine($"{recuo}A IA falhou nesta resposta.");
        }

        private static string Mudancas(Medidas a, Medidas d)
        {
            var partes = new List<string>();
            void Ver(string nome, int antes, int depois) { if (antes != depois) partes.Add($"{nome} {Numero(antes)} → {Numero(depois)}"); }
            Ver("provas", a.Provas, d.Provas);
            Ver("humor", a.Humor, d.Humor);
            Ver("nível", a.Nivel, d.Nivel);
            Ver("paciência", a.Paciencia, d.Paciencia);
            Ver("irritação", a.Irritacao, d.Irritacao);
            if (a.Total != d.Total) partes.Add($"total {Numero(a.Total)} → {Numero(d.Total)}");
            return partes.Count == 0 ? "nada" : string.Join("; ", partes);
        }

        // ---- Palavras ----

        private static string Onde(RegistroDaPartida r) => r.Fase switch
        {
            Fase.Interrogatorio => $"no interrogatório, antes da fala {r.NaFase} de {r.Regras.Falas}",
            Fase.DefesaFinal => "na defesa final",
            Fase.DefesaRecusada => "depois que o juiz encerrou a sessão, antes da sentença",
            Fase.Sentenca => "com a sentença dada, sem escolher entre aceitar e recorrer",
            Fase.SegundaInstancia => $"no recurso, antes da fala {r.NaFase}",
            Fase.PenaSuprema => "na Pena Suprema, antes de as desculpas serem aceitas",
            _ => "no fim"
        };

        private static string Dizer(Fase fase) => fase switch
        {
            Fase.Interrogatorio => "interrogatório",
            Fase.DefesaFinal => "defesa final",
            Fase.SegundaInstancia => "recurso",
            _ => fase.ToString()
        };

        private static string Dizer(Pena pena) => pena switch
        {
            Pena.Absolvido => "ABSOLVIDO",
            Pena.Minima => "CONDENADO à pena mínima",
            Pena.Maxima => "CONDENADO à pena máxima",
            _ => "CONDENADO à Pena Suprema"
        };

        private static string Dizer(TrocaDeFase troca) => troca switch
        {
            TrocaDeFase.DefesaPrimeiro => "ouviu a defesa final antes das perguntas",
            TrocaDeFase.CortarPerguntas => "cortou as perguntas que faltavam",
            _ => "pulou a defesa final"
        };

        private static string Dizer(LadoDaTestemunha lado) => lado switch
        {
            LadoDaTestemunha.Favor => "a favor do jogador",
            LadoDaTestemunha.Contra => "contra o jogador",
            _ => "neutra"
        };

        private static string Dizer(RespostaADesculpa resposta) => resposta switch
        {
            RespostaADesculpa.Aceita => "desculpas aceitas",
            RespostaADesculpa.Recusada => "valeu como tentativa, mas ainda não basta",
            RespostaADesculpa.RecusadaPorOfensa => "não valeu, por ter ofensa",
            _ => "não valeu, por ser curta ou repetida"
        };

        // Uma quebra de linha na fala poderia imitar outra parte do arquivo.
        private static string NumaLinha(string texto) => Regex.Replace(texto, @"\s+", " ").Trim();

        private static string Quantas(int n, string um, string varios = null) => $"{n} {(n == 1 || n == -1 ? um : varios ?? um + "s")}";

        private static string Numero(double n, string formato = "0.##") => n.ToString(formato, Virgula).Replace('-', '−');
        private static string ComSinal(double n) => (n > 0 ? "+" : "") + Numero(n, "0.00");

        private static string Tempo(double segundos)
        {
            var s = (int)Math.Round(segundos);
            return s < 60 ? $"{s} s" : s < 3600 ? $"{s / 60} min {s % 60:00} s" : $"{s / 3600} h {s / 60 % 60:00} min";
        }

        private static string Dia(string iso)
        {
            var quando = Perfil.LerData(iso);
            return quando == null ? "data desconhecida" : quando.Value.ToLocalTime().ToString("dd/MM/yyyy HH:mm", CultureInfo.InvariantCulture);
        }
    }
}
