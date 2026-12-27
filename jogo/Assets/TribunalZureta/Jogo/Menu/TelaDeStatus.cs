using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using UnityEngine.UIElements;

namespace TribunalZureta
{
    /// <summary>A carreira do jogador: como está, em números, e como foi, julgamento por julgamento.</summary>
    internal sealed class TelaDeStatus
    {
        private const int Linhas = 6; // cabem na placa, em Menu.uss

        private readonly VisualElement _raiz, _lista, _linhas, _trilho, _marca, _acima, _abaixo;
        private readonly Button _voltar;
        private readonly List<Registro> _registros = new List<Registro>();
        private Perfil _perfil;
        private int _primeira;

        /// <param name="ligarFoco">O mesmo comportamento de seleção dos botões do menu.</param>
        public TelaDeStatus(VisualElement raiz, Action<VisualElement> ligarFoco)
        {
            _raiz = raiz;
            _lista = raiz.Q("status-lista");
            _linhas = raiz.Q("status-linhas");
            _trilho = raiz.Q("status-trilho");
            _marca = raiz.Q("status-marca");
            _acima = raiz.Q("status-acima");
            _abaixo = raiz.Q("status-abaixo");
            _voltar = raiz.Q<Button>("status-voltar");
            ligarFoco(_lista);
            // Um único ponto de seleção rola a lista; no fim dela, a seleção segue para Voltar.
            Navegacao.Guiar(_lista, d =>
            {
                if (d == NavigationMoveEvent.Direction.Up) Rolar(-1);
                return d == NavigationMoveEvent.Direction.Down && !Rolar(1) ? _voltar : null;
            });
            Navegacao.Guiar(_voltar, d => d == NavigationMoveEvent.Direction.Up && _lista.focusable ? _lista : null);
            _lista.RegisterCallback<WheelEvent>(e => Rolar(e.delta.y > 0 ? 1 : -1));
            _acima.RegisterCallback<ClickEvent>(_ => Rolar(-Linhas));
            _abaixo.RegisterCallback<ClickEvent>(_ => Rolar(Linhas));
        }

        private int Ultima => Mathf.Max(0, _registros.Count - Linhas);

        /// <returns>O que deve receber a seleção.</returns>
        public Focusable Mostrar(Perfil perfil)
        {
            _perfil = perfil;
            _raiz.Q<Label>("status-save").text = string.Format(Textos.De("perfis.nome"), perfil.Slot);
            MostrarNumeros();

            _registros.Clear();
            _registros.AddRange(perfil.Historico.Where(r => r.Papel == Partida.Papel && perfil.Personagem(r.OponenteId) != null && perfil.Casos.Any(c => c.Id == r.CasoId)));
            _registros.Reverse(); // o mais novo primeiro
            var total = perfil.Estatisticas(Partida.Papel).Julgamentos;
            var antigos = total - _registros.Count;
            var nota = _raiz.Q<Label>("status-nota");
            nota.text = total == 0 ? Textos.De("status.vazio") : antigos > 0 ? string.Format(Textos.De("status.antigos"), antigos) : "";
            nota.EnableInClassList("status-nota--vazio", _registros.Count == 0);

            var rola = _registros.Count > Linhas;
            _lista.focusable = rola;
            _trilho.style.display = rola ? DisplayStyle.Flex : DisplayStyle.None;
            _primeira = 0;
            Listar();
            return rola ? (Focusable)_lista : _voltar;
        }

        private void MostrarNumeros()
        {
            var e = _perfil.Estatisticas(Partida.Papel);
            Escrever("status-julgamentos", e.Julgamentos);
            Escrever("status-absolvicoes", e.Absolvicoes);
            Escrever("status-condenacoes", e.Condenacoes);
            Escrever("status-supremas", e.PenasSupremas);
            Escrever("status-falsas", e.ProvasFalsasDerrubadas);
            Escrever("status-aceitos", e.SubornosAceitos);
            Escrever("status-recusados", e.SubornosRecusados);
            Barra("status-casos", _perfil.Casos.Count(c => _perfil.CasoVencido(Partida.Papel, c.Id)), _perfil.Casos.Count);
            Barra("status-juizes", _perfil.Casos.Count(c => _perfil.Venceu(Papel.Bandido, c.Juiz)), _perfil.Casos.Count);
            Barra("status-artigos", _perfil.ArtigosDescobertos, Regulamento.Artigos);
            Barra("status-conquistas", _perfil.Conquistas.Count(c => _perfil.Conquistou(c.Id)), _perfil.Conquistas.Count);
        }

        private void Escrever(string nome, int valor) => _raiz.Q(nome).Q<Label>(className: "status-valor").text = valor.ToString();

        private void Barra(string nome, int valor, int meta)
        {
            var barra = _raiz.Q(nome);
            barra.Q<Label>(className: "status-valor").text = string.Format(Textos.De("conquistas.total"), valor, meta);
            barra.Q(className: "barra-cheia").style.width = Length.Percent(100f * valor / meta);
        }

        /// <returns>False se já estava na ponta.</returns>
        private bool Rolar(int linhas)
        {
            var nova = Mathf.Clamp(_primeira + linhas, 0, Ultima);
            if (nova == _primeira) return false;
            _primeira = nova;
            Listar();
            return true;
        }

        private void Listar()
        {
            _linhas.Clear();
            for (var i = _primeira; i < Mathf.Min(_primeira + Linhas, _registros.Count); i++) _linhas.Add(CriarLinha(_registros[i]));
            _acima.EnableInClassList("status-seta--fim", _primeira == 0);
            _abaixo.EnableInClassList("status-seta--fim", _primeira == Ultima);
            if (_registros.Count <= Linhas) return;
            _marca.style.height = Length.Percent(100f * Linhas / _registros.Count);
            _marca.style.top = Length.Percent(100f * _primeira / _registros.Count);
        }

        private VisualElement CriarLinha(Registro r)
        {
            var veredito = r.Veredito == Veredito.Absolvido ? "absolvido" : r.Veredito == Veredito.PenaSuprema ? "suprema" : "condenado";
            var linha = new VisualElement { pickingMode = PickingMode.Ignore };
            linha.AddToClassList("status-linha");
            var simbolo = new VisualElement { pickingMode = PickingMode.Ignore };
            simbolo.AddToClassList("status-simbolo");
            simbolo.AddToClassList("status-simbolo--" + veredito);
            linha.Add(simbolo);

            var textos = new VisualElement { pickingMode = PickingMode.Ignore };
            textos.AddToClassList("status-textos");
            linha.Add(textos);
            textos.Add(Texto(Textos.De($"caso.{r.CasoId}.nome"), "status-caso"));
            var recurso = r.JuizDoRecursoId == null ? null : _perfil.Personagem(r.JuizDoRecursoId);
            var juiz = _perfil.Personagem(r.OponenteId).Nome;
            textos.Add(Texto(recurso == null ? juiz : string.Format(Textos.De("status.recurso"), juiz, recurso.Nome.Split(' ')[0]), "status-juiz"));

            var fim = new VisualElement { pickingMode = PickingMode.Ignore };
            fim.AddToClassList("status-fim");
            linha.Add(fim);
            fim.Add(Texto(Textos.De("status." + veredito), "status-veredito"));
            var data = Perfil.LerData(r.Data);
            fim.Add(Texto(data == null ? "" : Textos.Data(data.Value), "status-juiz"));
            return linha;
        }

        private static Label Texto(string texto, string classe)
        {
            var label = new Label(texto) { pickingMode = PickingMode.Ignore };
            label.AddToClassList(classe);
            return label;
        }
    }
}
