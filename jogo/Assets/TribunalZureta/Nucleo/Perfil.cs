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

        private Perfil(RepositorioPerfil repositorio, Catalogo catalogo, int slot, ResultadoCarga carga, Func<DateTime> agoraUtc)
        {
            _repositorio = repositorio;
            _catalogo = catalogo;
            _dados = carga.Dados;
            _podeSalvar = carga.PodeSalvar;
            _agoraUtc = agoraUtc;
            Slot = slot;
            EstadoCarga = carga.Estado;
            ErroDeCarga = carga.Erro;
        }

        public int Slot { get; }
        public EstadoCarga EstadoCarga { get; }
        public string ErroDeCarga { get; }

        /// <summary>Conquistas ganhas ao abrir: uma atualização do jogo pode premiar o que já foi feito.</summary>
        public IReadOnlyList<Conquista> ConquistasAoAbrir { get; private set; }

        public IReadOnlyList<Conquista> Conquistas => _catalogo.Conquistas;

        public int TotalJulgamentos => _dados.Bandido.Julgamentos + _dados.Juiz.Julgamentos;

        public static Perfil Abrir(RepositorioPerfil repositorio, Catalogo catalogo, int slot, Func<DateTime> agoraUtc = null)
        {
            var perfil = new Perfil(repositorio, catalogo, slot, repositorio.Carregar(slot), agoraUtc ?? (() => DateTime.UtcNow));
            perfil.ConquistasAoAbrir = perfil.ConcederConquistas();
            if (perfil.ConquistasAoAbrir.Count > 0) perfil.Salvar(out _);
            return perfil;
        }

        public EstatisticasPapel Estatisticas(Papel papel) => _dados.Do(papel);

        /// <summary>
        /// Os casos abrem em sequência: terminar um, ganhando ou perdendo, abre o seguinte.
        /// Caso já jogado continua aberto para revisitar, mesmo que o catálogo mude de ordem.
        /// </summary>
        public bool Liberado(string casoId)
        {
            for (var i = 0; i < _catalogo.Casos.Count; i++)
                if (_catalogo.Casos[i].Id == casoId)
                    return i == 0 || Jogado(casoId) || Jogado(_catalogo.Casos[i - 1].Id);
            return false;
        }

        /// <summary>Escolher quem julga (ou quem é julgado) é prêmio da primeira absolvição no papel. Até lá, o jogo sorteia.</summary>
        public bool PodeEscolherOponente(Papel papel) => _dados.Do(papel).Absolvicoes > 0;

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
            return _dados.Artigos.Add(artigo);
        }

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

        public bool Conquistou(string conquistaId) => _dados.Conquistas.ContainsKey(conquistaId);

        /// <summary>Quando ganhou, em UTC, ou null.</summary>
        public DateTime? GanhaEm(string conquistaId) =>
            _dados.Conquistas.TryGetValue(conquistaId, out var data)
            && DateTime.TryParse(data, CultureInfo.InvariantCulture, DateTimeStyles.AdjustToUniversal | DateTimeStyles.AssumeUniversal, out var quando)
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

                Somar(r);

                resumo.NovasConquistas = ConcederConquistas();
                resumo.CasoLiberado = fechados.FirstOrDefault(c => Liberado(c.Id));
            }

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
            if (r.ProvasFalsasDerrubadas < 0 || r.SubornosAceitos < 0 || r.SubornosRecusados < 0)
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
            SomarPlacar(e.Oponentes, r.OponenteId, absolvido);
            _dados.UltimoJulgamentoId = r.Id;
        }

        private static void SomarPlacar(Dictionary<string, Placar> placares, string id, bool absolvido)
        {
            if (!placares.TryGetValue(id, out var placar)) placares[id] = placar = new Placar();
            placar.Julgamentos++;
            if (absolvido) placar.Absolvicoes++;
        }

        private List<Conquista> ConcederConquistas()
        {
            var novas = _catalogo.Conquistas.Where(c => !Conquistou(c.Id) && Medir(c) >= c.Meta).ToList();
            var data = _agoraUtc().ToString("yyyy-MM-dd'T'HH:mm:ss'Z'", CultureInfo.InvariantCulture);
            foreach (var c in novas) _dados.Conquistas[c.Id] = data;
            return novas;
        }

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
                case Metrica.CasosDiferentesComAbsolvicao: return e.Casos.Values.Count(p => p.Absolvicoes > 0);
                case Metrica.CasosDiferentesComCondenacao: return e.Casos.Values.Count(p => p.Julgamentos > p.Absolvicoes);
                case Metrica.OponentesDiferentesComAbsolvicao: return e.Oponentes.Values.Count(p => p.Absolvicoes > 0);
                default: throw new ArgumentOutOfRangeException(nameof(c), c.Metrica, "Métrica sem cálculo.");
            }
        }
    }
}
