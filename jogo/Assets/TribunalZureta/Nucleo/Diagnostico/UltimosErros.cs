using System;
using System.Collections.Generic;

namespace TribunalZureta
{
    public sealed class ErroAnotado
    {
        public ErroAnotado(string tipo, string resumo, DateTime quando)
        {
            Tipo = tipo;
            Resumo = resumo;
            Quando = quando;
        }

        public string Tipo { get; }
        public string Resumo { get; }
        /// <summary>A última vez, em UTC.</summary>
        public DateTime Quando { get; internal set; }
        public int Vezes { get; internal set; } = 1;
    }

    /// <summary>Os últimos erros desta sessão, só na memória. A mensagem original nunca é guardada; ver <see cref="ErroSemConversa"/>.</summary>
    public sealed class UltimosErros
    {
        public const int Limite = 20;

        private readonly object _trava = new object(); // os avisos chegam de qualquer thread
        private readonly LinkedList<ErroAnotado> _erros = new LinkedList<ErroAnotado>();
        private int _marcaAnterior;

        /// <param name="excecao">Ver <see cref="ErroSemConversa.Resumir"/>.</param>
        public void Anotar(string tipo, string mensagem, string pilha, bool excecao, DateTime quando)
        {
            var marca = ((mensagem?.GetHashCode() ?? 0) * 397) ^ (pilha?.GetHashCode() ?? 0);
            lock (_trava)
            {
                // Um erro que se repete a cada quadro não paga o resumo de novo nem empurra os outros para fora.
                if (_erros.Count > 0 && marca == _marcaAnterior)
                {
                    Repetir(_erros.Last.Value, quando);
                    return;
                }
                _marcaAnterior = marca;
                var resumo = ErroSemConversa.Resumir(mensagem, pilha, excecao);
                for (var no = _erros.Last; no != null; no = no.Previous)
                {
                    if (no.Value.Tipo != tipo || no.Value.Resumo != resumo) continue;
                    _erros.Remove(no);
                    _erros.AddLast(no);
                    Repetir(no.Value, quando);
                    return;
                }
                _erros.AddLast(new ErroAnotado(tipo, resumo, quando));
                if (_erros.Count > Limite) _erros.RemoveFirst();
            }
        }

        /// <summary>Uma cópia, do mais novo para o mais antigo.</summary>
        public IReadOnlyList<ErroAnotado> Listar()
        {
            var lista = new List<ErroAnotado>();
            lock (_trava)
                for (var no = _erros.Last; no != null; no = no.Previous)
                    lista.Add(new ErroAnotado(no.Value.Tipo, no.Value.Resumo, no.Value.Quando) { Vezes = no.Value.Vezes });
            return lista;
        }

        private static void Repetir(ErroAnotado erro, DateTime quando)
        {
            erro.Vezes++;
            erro.Quando = quando;
        }
    }
}
