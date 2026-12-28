using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Globalization;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using UnityEngine;
using Debug = UnityEngine.Debug;

namespace TribunalZureta
{
    /// <summary>
    /// Anota o que só a cena vê e grava o <see cref="RegistroDaPartida"/> nos mesmos pontos do save. Montar, ler e gravar rodam fora
    /// da thread principal, um por vez. Nenhuma falha daqui chega à partida: no máximo, falta o registro.
    /// </summary>
    public sealed class GravadorDoRegistro
    {
        /// <summary>A fila é uma só para o jogo: quem sai e volta logo não grava por cima da gravação que ainda não acabou.</summary>
        private static Task _fila = Task.CompletedTask;

        private readonly PastaDeRegistros _pasta;
        private readonly RegrasDoTribunal _regras;
        private readonly TextosDoCaso _caso;
        private readonly Anotacoes _dados;
        private readonly List<VezDoReu> _reu = new List<VezDoReu>();
        private readonly List<FalaDoJuiz> _juiz = new List<FalaDoJuiz>();
        private readonly string _inicio = DateTime.UtcNow.ToString("yyyy-MM-dd'T'HH:mm:ss'Z'", CultureInfo.InvariantCulture);
        private readonly Stopwatch _relogio = Stopwatch.StartNew();
        private RegistroDaPartida _anterior; // só a fila mexe
        private int _acoesAoContinuar;

        /// <param name="dados">Sem as listas: quem as preenche é esta classe.</param>
        public GravadorDoRegistro(RegrasDoTribunal regras, TextosDoCaso caso, Anotacoes dados)
        {
            _pasta = new PastaDeRegistros(RegistrosDaPartida.Pasta);
            (_regras, _caso, _dados) = (regras, caso, dados);
        }

        /// <summary>Termina quando tudo o que foi pedido até agora já está no disco. Para os testes.</summary>
        public static Task Fila => _fila;

        /// <summary>A partida vem de outro dia: o que o registro dela já tinha continua valendo.</summary>
        public void Continuar(Julgamento julgamento, string id)
        {
            _acoesAoContinuar = julgamento.Acoes;
            Enfileirar(() => _anterior = _pasta.Achar(id));
        }

        public void ReuRespondeu(int acao, double segundos, FormaDeResposta por, string texto) =>
            _reu.Add(new VezDoReu { Acao = acao, Segundos = Math.Round(segundos, 1), Por = por, Texto = texto });

        public void JuizFalou(int acao, bool responde, string texto, double? ateComecar, double segundos, bool falhou)
        {
            if (texto.Length == 0 && !falhou) return; // desistiu de inventar uma regra
            _juiz.Add(new FalaDoJuiz
            {
                Acao = acao, Responde = responde, Texto = texto.Length == 0 ? null : texto, Falhou = falhou,
                AteComecar = ateComecar == null ? (double?)null : Math.Round(ateComecar.Value, 1), Segundos = Math.Round(segundos, 1)
            });
        }

        /// <param name="diario">Uma cópia, como a de <see cref="Julgamento.Diario"/>.</param>
        public void Gravar(DiarioDoJulgamento diario)
        {
            var anotacoes = new Anotacoes
            {
                VersaoDoJogo = _dados.VersaoDoJogo, Idioma = _dados.Idioma, NomeDoCaso = _dados.NomeDoCaso, Nomes = _dados.Nomes,
                PartidasAntes = _dados.PartidasAntes, JaVencido = _dados.JaVencido,
                Sessoes = { new SessaoJogada { Inicio = _inicio, Segundos = Math.Round(_relogio.Elapsed.TotalSeconds) } },
                Reu = _reu.ToList(), Juiz = _juiz.ToList()
            };
            Enfileirar(() =>
            {
                _anterior?.Lembrar(anotacoes, _acoesAoContinuar);
                _pasta.Guardar(RegistroDaPartida.Montar(_regras, diario, _caso, anotacoes));
            });
        }

        private static void Enfileirar(Action fazer) => _fila = _fila.ContinueWith(_ =>
        {
            try { fazer(); }
            // Seja qual for a falha, a partida não pode parar por causa de um registro.
            catch (Exception e) { Debug.LogWarning("O registro da partida não foi gravado: " + e.Message); }
        }, CancellationToken.None, TaskContinuationOptions.None, TaskScheduler.Default);
    }
}
