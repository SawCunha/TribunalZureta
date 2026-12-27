using System;
using System.IO;
using System.Linq;
using System.Text;
using Newtonsoft.Json;

namespace TribunalZureta
{
    public enum EstadoCarga
    {
        Novo,
        Carregado,
        /// <summary>O arquivo principal falhou; os dados vieram da cópia anterior.</summary>
        RecuperadoDoBackup,
        /// <summary>Nada legível. Os arquivos ruins foram guardados com final ".corrompido-*".</summary>
        Corrompido,
        /// <summary>Save de um jogo mais novo. Não pode ser sobrescrito.</summary>
        VersaoMaisNova,
        /// <summary>O disco não deixou ler. Não pode ser sobrescrito.</summary>
        ErroDeLeitura
    }

    public sealed class ResultadoCarga
    {
        public ResultadoCarga(EstadoCarga estado, DadosPerfil dados, string erro = null)
        {
            Estado = estado;
            Dados = dados;
            Erro = erro;
        }

        public EstadoCarga Estado { get; }
        public DadosPerfil Dados { get; }
        public string Erro { get; }
        public bool PodeSalvar => Estado != EstadoCarga.VersaoMaisNova && Estado != EstadoCarga.ErroDeLeitura;
    }

    /// <summary>O que a lista de saves mostra de um slot.</summary>
    public sealed class ResumoSlot
    {
        public int Slot { get; internal set; }
        public EstadoCarga Estado { get; internal set; }
        public int Julgamentos { get; internal set; }
        public int CasosTerminados { get; internal set; }
        public int Conquistas { get; internal set; }

        /// <summary>Última gravação, em UTC, ou null se não há save legível.</summary>
        public DateTime? SalvoEm { get; internal set; }

        public bool PodeAbrir => Estado != EstadoCarga.VersaoMaisNova && Estado != EstadoCarga.ErroDeLeitura;
    }

    /// <summary>Lê e grava um perfil por slot, sem nunca escrever direto em cima do save bom.</summary>
    public sealed class RepositorioPerfil
    {
        public const int QuantidadeSlots = 3;

        private enum Leitura { Ausente, Ok, Corrompido, MaisNova, Erro }

        private readonly string _pasta;

        public RepositorioPerfil(string pasta)
        {
            if (string.IsNullOrWhiteSpace(pasta)) throw new ArgumentException("Pasta de save vazia.", nameof(pasta));
            _pasta = pasta;
        }

        public string Caminho(int slot)
        {
            if (slot < 1 || slot > QuantidadeSlots) throw new ArgumentOutOfRangeException(nameof(slot));
            return Path.Combine(_pasta, $"perfil_{slot}.json");
        }

        /// <summary>Olha o save sem mexer em nenhum arquivo, nem nos danificados.</summary>
        public ResumoSlot Resumir(int slot)
        {
            var carga = Carregar(slot, false);
            var resumo = new ResumoSlot { Slot = slot, Estado = carga.Estado };
            if (carga.Estado != EstadoCarga.Carregado && carga.Estado != EstadoCarga.RecuperadoDoBackup) return resumo;

            resumo.Julgamentos = carga.Dados.Bandido.Julgamentos + carga.Dados.Juiz.Julgamentos;
            resumo.CasosTerminados = carga.Dados.Bandido.Casos.Keys.Union(carga.Dados.Juiz.Casos.Keys).Count();
            resumo.Conquistas = carga.Dados.Conquistas.Count;
            var arquivo = Caminho(slot) + (carga.Estado == EstadoCarga.RecuperadoDoBackup ? ".bak" : "");
            resumo.SalvoEm = File.GetLastWriteTimeUtc(arquivo);
            return resumo;
        }

        /// <summary>Apaga o save e a cópia dele. Em caso de falha devolve false.</summary>
        public bool Apagar(int slot, out string erro)
        {
            var principal = Caminho(slot);
            try
            {
                // A cópia vai primeiro: se a luz cair no meio, o save continua inteiro em vez de voltar velho.
                foreach (var arquivo in new[] { principal + ".tmp", principal + ".bak", principal })
                    if (File.Exists(arquivo)) File.Delete(arquivo);
                erro = null;
                return true;
            }
            catch (Exception e) when (ErroDeDisco(e))
            {
                erro = e.Message;
                return false;
            }
        }

        public ResultadoCarga Carregar(int slot) => Carregar(slot, true);

        private ResultadoCarga Carregar(int slot, bool isolarDanificados)
        {
            var principal = Caminho(slot);
            var backup = principal + ".bak";

            var a = Ler(principal, out var dados, out var erro);
            if (a == Leitura.Ok) return new ResultadoCarga(EstadoCarga.Carregado, dados);
            if (Bloqueia(a, erro, out var bloqueio)) return bloqueio;

            var b = Ler(backup, out dados, out var erroBackup);
            if (Bloqueia(b, erroBackup, out bloqueio)) return bloqueio;

            // Tira os arquivos ruins do caminho; senão o próximo save trocaria o backup bom pelo principal ruim.
            try
            {
                if (isolarDanificados && a == Leitura.Corrompido) Isolar(principal);
                if (isolarDanificados && b == Leitura.Corrompido) Isolar(backup);
            }
            catch (Exception e) when (ErroDeDisco(e))
            {
                return new ResultadoCarga(EstadoCarga.ErroDeLeitura, new DadosPerfil(), e.Message);
            }

            if (b == Leitura.Ok) return new ResultadoCarga(EstadoCarga.RecuperadoDoBackup, dados, erro);
            return a == Leitura.Ausente && b == Leitura.Ausente
                ? new ResultadoCarga(EstadoCarga.Novo, new DadosPerfil())
                : new ResultadoCarga(EstadoCarga.Corrompido, new DadosPerfil(), erro ?? erroBackup);
        }

        /// <summary>Grava o perfil. Em caso de falha devolve false e o save anterior continua valendo.</summary>
        public bool Salvar(int slot, DadosPerfil dados, out string erro)
        {
            var principal = Caminho(slot);
            var temporario = principal + ".tmp";
            try
            {
                Directory.CreateDirectory(_pasta);
                var bytes = new UTF8Encoding(false).GetBytes(Json.Escrever(dados));
                using (var arquivo = new FileStream(temporario, FileMode.Create, FileAccess.Write, FileShare.None))
                {
                    arquivo.Write(bytes, 0, bytes.Length);
                    arquivo.Flush(true);
                }

                if (File.Exists(principal)) File.Replace(temporario, principal, principal + ".bak");
                else File.Move(temporario, principal);

                erro = null;
                return true;
            }
            catch (Exception e) when (ErroDeDisco(e))
            {
                erro = e.Message;
                return false;
            }
        }

        private static Leitura Ler(string caminho, out DadosPerfil dados, out string erro)
        {
            dados = null;
            erro = null;
            try
            {
                dados = Json.Converter<DadosPerfil>(Migracoes.Atualizar(Json.LerArvore(File.ReadAllText(caminho))));
                dados.Normalizar();
                return Leitura.Ok;
            }
            catch (Exception e) when (e is FileNotFoundException || e is DirectoryNotFoundException)
            {
                return Leitura.Ausente;
            }
            catch (VersaoMaisNovaException e)
            {
                erro = e.Message;
                return Leitura.MaisNova;
            }
            catch (Exception e) when (ErroDeDisco(e))
            {
                erro = e.Message;
                return Leitura.Erro;
            }
            catch (Exception e) when (e is JsonException || e is FormatException || e is OverflowException
                                      || e is ArgumentException || e is InvalidCastException)
            {
                erro = e.Message;
                return Leitura.Corrompido;
            }
        }

        private static bool Bloqueia(Leitura leitura, string erro, out ResultadoCarga carga)
        {
            carga = leitura == Leitura.MaisNova ? new ResultadoCarga(EstadoCarga.VersaoMaisNova, new DadosPerfil(), erro)
                : leitura == Leitura.Erro ? new ResultadoCarga(EstadoCarga.ErroDeLeitura, new DadosPerfil(), erro)
                : null;
            return carga != null;
        }

        private static void Isolar(string caminho) =>
            File.Move(caminho, $"{caminho}.corrompido-{Guid.NewGuid():N}");

        private static bool ErroDeDisco(Exception e) => e is IOException || e is UnauthorizedAccessException;
    }
}
