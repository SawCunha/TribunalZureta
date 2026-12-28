using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;

namespace TribunalZureta
{
    /// <summary>O que mudou depois de um julgamento, para a tela de resultado mostrar.</summary>
    public sealed class ResumoProgresso
    {
        public IReadOnlyList<Conquista> NovasConquistas { get; internal set; } = Array.Empty<Conquista>();

        /// <summary>Caso que este julgamento abriu, ou null.</summary>
        public Caso CasoLiberado { get; internal set; }

        /// <summary>Id do oponente que absolveu o jogador pela primeira vez, ou null. Ele fica disponível para os outros casos.</summary>
        public string HistoriaLiberada { get; internal set; }

        /// <summary>Este julgamento abriu o modo sem filtro. Vem true uma vez só por save.</summary>
        public bool AbriuSemFiltro { get; internal set; }

        /// <summary>Se false, avise o jogador: o progresso está só na memória.</summary>
        public bool Salvo { get; internal set; }
        public string ErroAoSalvar { get; internal set; }
    }

    /// <summary>Perfil aberto: junta save, progressão e conquistas. É a porta de entrada para o resto do jogo.</summary>
    public sealed class Perfil
    {
        private readonly RepositorioPerfil _repositorio;
        private readonly Catalogo _catalogo;
        private readonly DadosPerfil _dados;
        private readonly bool _podeSalvar;
        private readonly Func<DateTime> _agoraUtc;
        private readonly List<Conquista> _conquistas;
        private readonly List<Conquista> _novas = new List<Conquista>();

        private Perfil(RepositorioPerfil repositorio, Catalogo catalogo, int slot, ResultadoCarga carga, Func<DateTime> agoraUtc)
        {
            _repositorio = repositorio;
            _catalogo = catalogo;
            _dados = carga.Dados;
            _podeSalvar = carga.PodeSalvar;
            _agoraUtc = agoraUtc;
            _conquistas = catalogo.Conquistas.Where(c => !c.Aguarda).ToList();
            Slot = slot;
            EstadoCarga = carga.Estado;
            ErroDeCarga = carga.Erro;
        }

        public int Slot { get; }
        public EstadoCarga EstadoCarga { get; }
        public string ErroDeCarga { get; }

        /// <summary>Conquistas ganhas ao abrir: uma atualização do jogo pode premiar o que já foi feito.</summary>
        public IReadOnlyList<Conquista> ConquistasAoAbrir { get; private set; }

        /// <summary>As que já podem ser ganhas.</summary>
        public IReadOnlyList<Conquista> Conquistas => _conquistas;

        public int TotalJulgamentos => _dados.Bandido.Julgamentos + _dados.Juiz.Julgamentos;

        public IReadOnlyList<Caso> Casos => _catalogo.Casos;

        /// <summary>Do mais antigo para o mais novo.</summary>
        public IReadOnlyList<Registro> Historico => _dados.Historico;

        /// <summary>Contas contra um oponente; zeradas se nunca se enfrentaram.</summary>
        public Placar PlacarContra(Papel papel, string oponenteId) =>
            _dados.Do(papel).Oponentes.TryGetValue(oponenteId, out var placar) ? placar : new Placar();

        public Personagem Personagem(string id) => _catalogo.Personagens.FirstOrDefault(p => p.Id == id);

        public static Perfil Abrir(RepositorioPerfil repositorio, Catalogo catalogo, int slot, Func<DateTime> agoraUtc = null)
        {
            var perfil = new Perfil(repositorio, catalogo, slot, repositorio.Carregar(slot), agoraUtc ?? (() => DateTime.UtcNow));
            perfil.ConquistasAoAbrir = perfil.ConcederConquistas();
            perfil._novas.AddRange(perfil.ConquistasAoAbrir);
            if (perfil.ConquistasAoAbrir.Count > 0) perfil.Salvar(out _);
            return perfil;
        }

        public EstatisticasPapel Estatisticas(Papel papel) => _dados.Do(papel);

        /// <summary>
        /// Os casos abrem em sequência: vencer um abre o seguinte.
        /// Caso já jogado continua aberto para revisitar, mesmo que o catálogo mude de ordem.
        /// </summary>
        public bool Liberado(string casoId)
        {
            for (var i = 0; i < _catalogo.Casos.Count; i++)
                if (_catalogo.Casos[i].Id == casoId)
                    return i == 0 || Jogado(casoId)
                        || CasoVencido(Papel.Bandido, _catalogo.Casos[i - 1].Id) || CasoVencido(Papel.Juiz, _catalogo.Casos[i - 1].Id);
            return false;
        }

        /// <summary>
        /// O Bandido vence com a absolvição do juiz responsável pelo caso, ou no recurso contra ele.
        /// Quem joga de Juiz não tem de quem ser absolvido: basta terminar.
        /// </summary>
        public bool CasoVencido(Papel papel, string casoId) =>
            _dados.Do(papel).Casos.TryGetValue(casoId, out var placar) && (papel == Papel.Juiz || placar.Vencido);

        /// <summary>
        /// Quantas vezes o juiz responsável já condenou o jogador neste caso, contando a decisão final. O tribunal amolece a cada uma;
        /// ver <see cref="RegrasDoTribunal.Limite"/>. Zero depois da vitória, que abre o caso seguinte, e contra qualquer outro juiz.
        /// </summary>
        public int DerrotasQueAmolecem(Papel papel, string casoId, string oponenteId)
        {
            if (papel != Papel.Bandido || CasoVencido(papel, casoId) || _catalogo.Casos.FirstOrDefault(c => c.Id == casoId)?.Juiz != oponenteId) return 0;
            return _dados.Historico.Count(r => r.Papel == papel && r.CasoId == casoId && r.OponenteId == oponenteId && r.Veredito != Veredito.Absolvido);
        }

        /// <summary>Já foi absolvido por este oponente. Absolvição no recurso não conta para nenhum dos dois juízes.</summary>
        public bool Venceu(Papel papel, string oponenteId) =>
            _dados.Do(papel).Oponentes.TryGetValue(oponenteId, out var placar) && placar.Absolvicoes > 0;

        /// <summary>Quem o jogador pode enfrentar neste caso: o juiz responsável, primeiro, e os que já o absolveram. De Juiz, qualquer Bandido.</summary>
        public IReadOnlyList<Personagem> OponentesDisponiveis(Papel papel, string casoId)
        {
            var responsavel = _catalogo.Casos.FirstOrDefault(c => c.Id == casoId)?.Juiz
                ?? throw new ArgumentException($"Caso desconhecido: '{casoId}'.", nameof(casoId));
            return _catalogo.Personagens
                .Where(p => p.Papel != papel && (papel == Papel.Juiz || p.Id == responsavel || Venceu(papel, p.Id)))
                .OrderByDescending(p => p.Id == responsavel).ToList();
        }

        /// <summary>Já terminou este caso ao menos uma vez, em qualquer papel.</summary>
        public bool Jogado(string casoId) =>
            _dados.Bandido.Casos.ContainsKey(casoId) || _dados.Juiz.Casos.ContainsKey(casoId);

        public int ArtigosDescobertos => _dados.Artigos.Count;

        public bool Descobriu(int artigo) => _dados.Artigos.Contains(artigo);

        /// <summary>Anota um artigo citado ou quebrado. Vale mesmo se o julgamento for abandonado: chame <see cref="Salvar"/> depois.</summary>
        /// <returns>True se era novo, para a tela avisar.</returns>
        public bool Descobrir(int artigo)
        {
            if (!Regulamento.Existe(artigo)) throw new ArgumentOutOfRangeException(nameof(artigo), artigo, "O regulamento não tem este artigo.");
            if (!_dados.Artigos.Add(artigo)) return false;
            _novas.AddRange(ConcederConquistas());
            return true;
        }

        /// <summary>Conquistas ganhas fora de um resultado, ao abrir o save ou ao descobrir um artigo, que o jogador ainda não viu. Cada uma sai uma vez só.</summary>
        public IReadOnlyList<Conquista> TirarNovas()
        {
            var novas = _novas.ToList();
            _novas.Clear();
            return novas;
        }

        /// <summary>O mesmo save, aberto de novo: o que <paramref name="antes"/> ainda não mostrou continua por mostrar.</summary>
        public void HerdarNovas(Perfil antes) => _novas.InsertRange(0, antes.TirarNovas().Where(c => Conquistou(c.Id)));

        /// <summary>Sorteia a testemunha oculta deste julgamento, entre os depoimentos do caso que o jogador ainda não ouviu.</summary>
        public DepoimentoOculto SortearDepoimento(string casoId, Random sorteio)
        {
            var novos = DepoimentoOculto.Todos.Where(d => !_dados.DepoimentosOuvidos.TryGetValue(casoId, out var ouvidos) || !ouvidos.Contains(d.Id)).ToList();
            return novos[sorteio.Next(novos.Count)];
        }

        /// <summary>Anota que o depoimento foi lido. Vale mesmo se o julgamento for abandonado: chame <see cref="Salvar"/> depois.</summary>
        public void OuvirDepoimento(string casoId, DepoimentoOculto depoimento)
        {
            if (!_dados.DepoimentosOuvidos.TryGetValue(casoId, out var ouvidos)) _dados.DepoimentosOuvidos[casoId] = ouvidos = new SortedSet<string>(StringComparer.Ordinal);
            ouvidos.Add(depoimento.Id);
            // Ouviu todos: o próximo sorteio recomeça.
            if (ouvidos.Count >= DepoimentoOculto.Todos.Count) ouvidos.Clear();
        }

        /// <summary>Já viu ou pulou este aviso da partida guiada. Os ids estão em <see cref="GuiaDaPartida"/>.</summary>
        public bool ViuAviso(string aviso) => _dados.GuiaVisto.Contains(aviso);

        /// <summary>Chame <see cref="Salvar"/> depois, como nos dois seguintes.</summary>
        public void AnotarAviso(string aviso) => _dados.GuiaVisto.Add(aviso);

        /// <summary>O jogador pulou o guia, ou já terminou um julgamento: nenhum aviso aparece mais.</summary>
        public void EncerrarGuia() => _dados.GuiaVisto.UnionWith(GuiaDaPartida.Avisos);

        /// <summary>Os avisos voltam a aparecer, até o fim do próximo julgamento.</summary>
        public void ReverGuia() => _dados.GuiaVisto.Clear();

        /// <summary>Quanto falta para o modo sem filtro. Por enquanto só a carreira de Bandido conta, como nas conquistas.</summary>
        public ModoSemFiltro ModoSemFiltro => new ModoSemFiltro(CasosVencidos(Papel.Bandido), CasosPerdidos(Papel.Bandido), _catalogo.Casos.Count);

        /// <summary>O modo sem filtro vale para os próximos julgamentos. O que já começou segue como estava; ver <see cref="PartidaSalva.SemFiltro"/>.</summary>
        public bool SemFiltro => _dados.SemFiltro && ModoSemFiltro.Aberto;

        /// <summary>Chame <see cref="Salvar"/> depois. Com o modo ainda fechado, não liga.</summary>
        public void LigarSemFiltro(bool ligado) => _dados.SemFiltro = ligado && ModoSemFiltro.Aberto;

        /// <returns>True se o modo está aberto e o jogador ainda não soube. Sai uma vez só; chame <see cref="Salvar"/> depois.</returns>
        public bool TirarAvisoSemFiltro()
        {
            if (_dados.SemFiltroAvisado || !ModoSemFiltro.Aberto) return false;
            return _dados.SemFiltroAvisado = true;
        }

        /// <summary>O julgamento deixado pela metade neste caso, ou null.</summary>
        public PartidaSalva Andamento(string casoId) => _dados.Andamentos.TryGetValue(casoId, out var partida) ? partida : null;

        /// <summary>Troca o que havia pela metade neste caso. Chame <see cref="Salvar"/> depois.</summary>
        public void GuardarAndamento(PartidaSalva partida) => _dados.Andamentos[partida.Diario.CasoId] = partida;

        public void EsquecerAndamento(string casoId) => _dados.Andamentos.Remove(casoId);

        public bool Conquistou(string conquistaId) => _dados.Conquistas.ContainsKey(conquistaId);

        /// <summary>Quando ganhou, em UTC, ou null.</summary>
        public DateTime? GanhaEm(string conquistaId) =>
            _dados.Conquistas.TryGetValue(conquistaId, out var data) ? LerData(data) : null;

        /// <summary>Data do save em UTC, ou null se estiver estragada.</summary>
        public static DateTime? LerData(string data) =>
            DateTime.TryParse(data, CultureInfo.InvariantCulture, DateTimeStyles.AdjustToUniversal | DateTimeStyles.AssumeUniversal, out var quando)
                ? quando : (DateTime?)null;

        /// <summary>Valor atual, limitado à meta, para barras como "3 de 10".</summary>
        public int Andamento(Conquista conquista) =>
            Conquistou(conquista.Id) ? conquista.Meta : Math.Min(Medir(conquista), conquista.Meta);

        /// <summary>Registra o julgamento terminado, avalia o progresso e salva.</summary>
        public ResumoProgresso RegistrarJulgamento(ResultadoJulgamento r)
        {
            Conferir(r);
            var resumo = new ResumoProgresso();

            if (r.Id != _dados.UltimoJulgamentoId)
            {
                var fechados = _catalogo.Casos.Where(c => !Liberado(c.Id)).ToList();

                var jaVenceu = Venceu(r.Papel, r.OponenteId);

                Somar(r);

                resumo.NovasConquistas = TirarNovas().Concat(ConcederConquistas()).ToList();
                if (!jaVenceu && Venceu(r.Papel, r.OponenteId)) resumo.HistoriaLiberada = r.OponenteId;
                resumo.CasoLiberado = fechados.FirstOrDefault(c => Liberado(c.Id));
                resumo.AbriuSemFiltro = TirarAvisoSemFiltro();
            }

            EsquecerAndamento(r.CasoId);
            resumo.Salvo = Salvar(out var erro);
            resumo.ErroAoSalvar = erro;
            return resumo;
        }

        /// <summary>Tenta gravar de novo, por exemplo depois de um aviso de disco cheio.</summary>
        public bool Salvar(out string erro)
        {
            if (_podeSalvar) return _repositorio.Salvar(Slot, _dados, out erro);
            erro = ErroDeCarga ?? "Este save não pode ser sobrescrito.";
            return false;
        }

        private void Conferir(ResultadoJulgamento r)
        {
            if (r == null) throw new ArgumentNullException(nameof(r));
            if (string.IsNullOrWhiteSpace(r.Id)) throw new ArgumentException("Julgamento sem Id.", nameof(r));
            if (_catalogo.Casos.All(c => c.Id != r.CasoId))
                throw new ArgumentException($"Caso desconhecido: '{r.CasoId}'.", nameof(r));
            if (!Liberado(r.CasoId))
                throw new ArgumentException($"Caso ainda fechado: '{r.CasoId}'.", nameof(r));
            if (!_catalogo.Personagens.Any(p => p.Id == r.OponenteId && p.Papel != r.Papel))
                throw new ArgumentException($"Oponente desconhecido ou no mesmo papel do jogador: '{r.OponenteId}'.", nameof(r));
            if (OponentesDisponiveis(r.Papel, r.CasoId).All(p => p.Id != r.OponenteId))
                throw new ArgumentException($"Oponente ainda não disponível neste caso: '{r.OponenteId}'.", nameof(r));
            if (r.JuizDoRecursoId != null && (r.JuizDoRecursoId == r.OponenteId || !_catalogo.Personagens.Any(p => p.Id == r.JuizDoRecursoId && p.Papel == Papel.Juiz)))
                throw new ArgumentException($"Juiz do recurso inválido: '{r.JuizDoRecursoId}'.", nameof(r));
            if (r.ProvasFalsasDerrubadas < 0 || r.SubornosAceitos < 0 || r.SubornosRecusados < 0 || r.ContradicoesApontadas < 0 || r.Panes < 0)
                throw new ArgumentException("Contagem negativa no resultado.", nameof(r));
        }

        private void Somar(ResultadoJulgamento r)
        {
            var e = _dados.Do(r.Papel);
            var absolvido = r.Veredito == Veredito.Absolvido;

            e.Julgamentos++;
            if (absolvido) e.Absolvicoes++; else e.Condenacoes++;
            if (r.Veredito == Veredito.PenaSuprema) e.PenasSupremas++;
            e.ProvasFalsasDerrubadas += r.ProvasFalsasDerrubadas;
            e.SubornosAceitos += r.SubornosAceitos;
            e.SubornosRecusados += r.SubornosRecusados;
            SomarPlacar(e.Casos, r.CasoId, absolvido);
            var responsavel = _catalogo.Casos.First(c => c.Id == r.CasoId).Juiz;
            var venceu = r.Papel == Papel.Bandido && absolvido && (r.OponenteId == responsavel || r.JuizDoRecursoId == responsavel);
            if (venceu) e.Casos[r.CasoId].Vencido = true;
            SomarFeitos(e, r, absolvido, venceu);
            // No recurso, o primeiro juiz condenou e o segundo só foi emprestado.
            SomarPlacar(e.Oponentes, r.OponenteId, absolvido && r.JuizDoRecursoId == null);
            _dados.Historico.Add(new Registro { Data = Agora(), Papel = r.Papel, CasoId = r.CasoId, OponenteId = r.OponenteId, JuizDoRecursoId = r.JuizDoRecursoId, Veredito = r.Veredito, Pena = r.Pena, PenaAntesDoRecurso = r.PenaAntesDoRecurso });
            _dados.UltimoJulgamentoId = r.Id;
            if (r.Papel == Papel.Bandido) EncerrarGuia(); // o guia é só da primeira partida, mesmo que falte algum aviso
        }

        /// <summary>As contas que só servem às conquistas.</summary>
        private static void SomarFeitos(EstatisticasPapel e, ResultadoJulgamento r, bool absolvido, bool venceu)
        {
            e.ContradicoesApontadas += r.ContradicoesApontadas;
            e.Panes += r.Panes;
            if (r.SessaoEncerrada) e.SessoesEncerradas++;
            if (venceu && r.SemOfensa) e.VitoriasSemOfensa++;
            if (!absolvido) return;
            if (r.ContouSegredo) e.AbsolvicoesComSegredoContado++;
            if (r.PorUmFio) e.AbsolvicoesNoUltimoAviso++;
            if (r.UsouRegraInventada) e.AbsolvicoesComRegraInventada++;
        }

        private static void SomarPlacar(Dictionary<string, Placar> placares, string id, bool absolvido)
        {
            if (!placares.TryGetValue(id, out var placar)) placares[id] = placar = new Placar();
            placar.Julgamentos++;
            if (absolvido) placar.Absolvicoes++;
        }

        private string Agora() => _agoraUtc().ToString("yyyy-MM-dd'T'HH:mm:ss'Z'", CultureInfo.InvariantCulture);

        private List<Conquista> ConcederConquistas()
        {
            var novas = _conquistas.Where(c => !Conquistou(c.Id) && Medir(c) >= c.Meta).ToList();
            foreach (var c in novas) _dados.Conquistas[c.Id] = Agora();
            return novas;
        }

        private int CasosVencidos(Papel papel) => _dados.Do(papel).Casos.Values.Count(p => papel == Papel.Bandido ? p.Vencido : p.Absolvicoes > 0);

        private int CasosPerdidos(Papel papel) => _dados.Do(papel).Casos.Values.Count(p => p.Julgamentos > p.Absolvicoes);

        private int Medir(Conquista c)
        {
            var e = _dados.Do(c.Papel.Value);
            switch (c.Metrica.Value)
            {
                case Metrica.Julgamentos: return e.Julgamentos;
                case Metrica.Absolvicoes: return e.Absolvicoes;
                case Metrica.Condenacoes: return e.Condenacoes;
                case Metrica.PenasSupremas: return e.PenasSupremas;
                case Metrica.ProvasFalsasDerrubadas: return e.ProvasFalsasDerrubadas;
                case Metrica.SubornosAceitos: return e.SubornosAceitos;
                case Metrica.SubornosRecusados: return e.SubornosRecusados;
                case Metrica.CasosDiferentes: return e.Casos.Count;
                case Metrica.CasosDiferentesComAbsolvicao: return CasosVencidos(c.Papel.Value);
                case Metrica.CasosDiferentesComCondenacao: return CasosPerdidos(c.Papel.Value);
                case Metrica.OponentesDiferentesComAbsolvicao: return e.Oponentes.Values.Count(p => p.Absolvicoes > 0);
                case Metrica.AbsolvicoesNoRecurso: return _dados.Historico.Count(r => r.Papel == c.Papel && r.JuizDoRecursoId != null && r.Veredito == Veredito.Absolvido);
                case Metrica.ArtigosDescobertos: return ArtigosDescobertos;
                case Metrica.MaisDerrotasNumCaso: return e.Casos.Values.Select(p => p.Derrotas).DefaultIfEmpty().Max();
                case Metrica.ContradicoesApontadas: return e.ContradicoesApontadas;
                case Metrica.AbsolvicoesComSegredoContado: return e.AbsolvicoesComSegredoContado;
                case Metrica.VitoriasSemOfensa: return e.VitoriasSemOfensa;
                case Metrica.AbsolvicoesNoUltimoAviso: return e.AbsolvicoesNoUltimoAviso;
                case Metrica.AbsolvicoesComRegraInventada: return e.AbsolvicoesComRegraInventada;
                case Metrica.SessoesEncerradas: return e.SessoesEncerradas;
                case Metrica.Panes: return e.Panes;
                case Metrica.CasosInventadosTerminados: return e.CasosInventadosTerminados;
                case Metrica.CasosInventadosAbsolvidos: return e.CasosInventadosAbsolvidos;
                case Metrica.CasosInventadosGuardados: return e.CasosInventadosGuardados;
                default: throw new ArgumentOutOfRangeException(nameof(c), c.Metrica, "Métrica sem cálculo.");
            }
        }
    }
}
