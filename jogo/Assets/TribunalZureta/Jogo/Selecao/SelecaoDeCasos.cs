using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UIElements;

namespace TribunalZureta
{
    /// <summary>Mural com um retrato por caso, ligados por um fio na ordem em que abrem, e a pasta do caso escolhido.</summary>
    public sealed class SelecaoDeCasos : TelaDeCena
    {
        private const int Colunas = 5, Lugares = 20; // como em arte/casos/gerar_casos.py
        private const float InicioDasFotos = 0.45f, EntreFotos = 0.045f, QuedaDaFoto = 0.35f, FimDaEntrada = 2.4f;

        private sealed class Foto
        {
            public Caso Caso;
            public bool Aberta;
            public VisualElement Lugar, Corpo, Alfinete, Fio;
            public float Balanco; // quando levou o último empurrão
        }

        private readonly List<Foto> _fotos = new List<Foto>();
        private Dictionary<string, CenaDoCaso> _cenas;
        private Perfil _perfil;
        private EstatisticasPapel _estatisticas;
        private VisualElement _pasta, _retrato, _lacrado, _objetoNoRetrato, _testemunhaNoRetrato, _resultado;
        private Boneco _objeto, _testemunha;
        private PecinhasDoCenario _vida;
        private Button _jogar, _voltar, _abrirLivro, _lerHistoria;
        private VisualElement _livrinho, _mural;
        private LivroDoRegulamento _livro;
        private QuadroDaHistoria _historia;
        private FaixaDeJuizes _juizes;
        private int _escolhida;
        private float _trocou;
        private bool _entrou;
        private float _ar; // relógio das pecinhas do retrato: para enquanto o livro as tapa
        private readonly RostosNaMemoria _rostos = new RostosNaMemoria();

        protected override void Montar()
        {
            _perfil = ServicoPerfil.Atual ?? ServicoPerfil.Abrir(Opcoes.UltimoPerfil);
            var catalogo = ServicoPerfil.LerCatalogo();
            _cenas = CenaDoCaso.LerTodas(ServicoPerfil.LerTexto("Dados/cenas"));
            _estatisticas = _perfil.Estatisticas(Partida.Papel);
            _entrou = false;

            _pasta = Tela.Q("pasta");
            _retrato = Tela.Q("retrato");
            _lacrado = Tela.Q("retrato-lacrado");
            _resultado = Tela.Q("resultado");
            _objetoNoRetrato = Tela.Q("retrato-objeto");
            _testemunhaNoRetrato = Tela.Q("retrato-testemunha");
            _objeto = new Boneco(_objetoNoRetrato);
            _testemunha = new Boneco(_testemunhaNoRetrato);
            _vida = new PecinhasDoCenario(Tela.Q("retrato-vida"), 384f, 296f, 34f, 4);
            _pasta.usageHints = _retrato.usageHints = UsageHints.DynamicTransform;

            _voltar = Tela.Q<Button>("voltar");
            _jogar = Tela.Q<Button>("jogar");
            _voltar.clicked += AoCancelar;
            _jogar.clicked += Jogar;
            LigarFoco(_voltar);
            LigarFoco(_jogar);

            _mural = Tela.Q("fotos");
            _livrinho = Tela.Q("livrinho");
            _livrinho.usageHints = UsageHints.DynamicTransform;
            _livro = new LivroDoRegulamento(Tela.Q("regulamento"), LigarFoco, () => FecharPainel(_abrirLivro));
            _abrirLivro = Tela.Q<Button>("abrir-regulamento");
            _abrirLivro.clicked += AbrirLivro;
            LigarFoco(_abrirLivro);
            _lerHistoria = Tela.Q<Button>("ler-historia");
            _historia = new QuadroDaHistoria(Tela.Q("historia"), LigarFoco, () => FecharPainel(_lerHistoria));
            _lerHistoria.clicked += AbrirHistoria;
            LigarFoco(_lerHistoria);

            CriarFotos(catalogo.Casos);
            _juizes = new FaixaDeJuizes(_pasta, _perfil, LigarFoco, SairDosJuizes);
            _juizes.Escolheu += AoEscolherJuiz;
            Navegacao.Guiar(_voltar, d => d == NavigationMoveEvent.Direction.Left ? _fotos[_escolhida].Corpo : d == NavigationMoveEvent.Direction.Up ? _juizes.Selecionavel ?? _abrirLivro : DaDireita(d));
            Navegacao.Guiar(_jogar, d => d == NavigationMoveEvent.Direction.Left ? _voltar : d == NavigationMoveEvent.Direction.Up ? _juizes.TemHistoria ? _lerHistoria : _juizes.Selecionavel : null);
            Navegacao.Guiar(_lerHistoria, d => d == NavigationMoveEvent.Direction.Down ? _jogar : d == NavigationMoveEvent.Direction.Up || d == NavigationMoveEvent.Direction.Left ? _juizes.Selecionavel : null);
            Navegacao.Guiar(_abrirLivro, d => d == NavigationMoveEvent.Direction.Left ? _fotos[_escolhida].Corpo : d == NavigationMoveEvent.Direction.Down ? _juizes.Selecionavel ?? _voltar : null);

            var inicial = _fotos.FindIndex(f => f.Caso.Id == Partida.CasoId);
            if (inicial < 0) inicial = Mathf.Max(0, _fotos.FindLastIndex(f => f.Aberta)); // o caso mais novo que dá para jogar
            Escolher(inicial);
            // Os da primeira foto já vieram; os das outras chegam aos poucos, para passear pelo mural não engasgar.
            foreach (var foto in _fotos)
                foreach (var juiz in _perfil.OponentesDisponiveis(Partida.Papel, foto.Caso.Id)) _rostos.Preparar(juiz.Id, "calmo");
            FocarSemSom(_fotos[inicial].Corpo);
        }

        private Focusable DaDireita(NavigationMoveEvent.Direction direcao) =>
            direcao == NavigationMoveEvent.Direction.Right && _jogar.enabledSelf ? _jogar : null;

        private Focusable SairDosJuizes(NavigationMoveEvent.Direction direcao) =>
            direcao == NavigationMoveEvent.Direction.Down ? _juizes.TemHistoria ? _lerHistoria : _jogar
            : direcao == NavigationMoveEvent.Direction.Up ? _abrirLivro
            : direcao == NavigationMoveEvent.Direction.Left ? _fotos[_escolhida].Corpo : null;

        // ---- Mural ----

        private void CriarFotos(IReadOnlyList<Caso> casos)
        {
            var mural = _mural;
            _fotos.Clear();
            var quantas = Mathf.Min(casos.Count, Lugares);
            for (var i = 0; i < quantas; i++) _fotos.Add(new Foto { Caso = casos[i], Aberta = _perfil.Liberado(casos[i].Id), Balanco = -10f });

            // Os fios que descem de fileira passam por trás das fotos; os outros, pela frente.
            for (var i = 0; i < quantas - 1; i++) if ((i + 1) % Colunas == 0) CriarFio(i, mural);
            for (var i = 0; i < quantas; i++) CriarFoto(i, mural);
            for (var i = 0; i < quantas - 1; i++) if ((i + 1) % Colunas != 0) CriarFio(i, mural);
            for (var i = 0; i < quantas; i++)
            {
                _fotos[i].Alfinete = Peca($"alfinete-{i + 1:00}", mural, "alfinete");
                _fotos[i].Alfinete.Escalar(0f, 0f);
            }
        }

        private void CriarFio(int i, VisualElement mural)
        {
            if (!_fotos[i + 1].Aberta) return; // o fio só chega aonde o jogador já pode ir
            var fio = Boneco.Camada(Peca($"fio-{i + 1:00}", mural, null));
            fio.AddToClassList("fio-linha");
            fio.Escalar(0f, 1f);
            _fotos[i].Fio = fio;
        }

        private void CriarFoto(int i, VisualElement mural)
        {
            var foto = _fotos[i];
            foto.Lugar = Peca($"foto-{i + 1:00}", mural, null);
            foto.Corpo = new VisualElement { name = foto.Caso.Id, focusable = true, usageHints = UsageHints.DynamicTransform };
            foto.Corpo.AddToClassList("foto");
            foto.Corpo.EnableInClassList("foto--lacrada", !foto.Aberta);
            foto.Corpo.style.opacity = 0f;
            foto.Lugar.Add(foto.Corpo);

            Peca(null, foto.Corpo, "foto-foco");
            Boneco.Camada(foto.Corpo).AddToClassList("foto-papel");
            if (foto.Aberta) Peca(null, foto.Corpo, "foto-capa").style.backgroundImage = Boneco.Imagem($"Casos/{foto.Caso.Id}/capa");
            var numero = new Label((i + 1).ToString()) { pickingMode = PickingMode.Ignore };
            numero.AddToClassList("foto-numero");
            foto.Corpo.Add(numero);
            var carimbo = Carimbo(foto.Caso.Id);
            if (carimbo != null) Peca(null, foto.Corpo, "foto-carimbo").AddToClassList(carimbo);

            LigarFoco(foto.Corpo, false); // passar o mouse a caminho da pasta não pode trocar o caso
            foto.Corpo.RegisterCallback<FocusEvent>(_ => Escolher(i));
            foto.Corpo.RegisterCallback<NavigationSubmitEvent>(_ => Confirmar(i));
            foto.Corpo.RegisterCallback<ClickEvent>(_ => { if (!foto.Aberta) Recusar(i); });
            Navegacao.Guiar(foto.Corpo, direcao => Vizinho(i, direcao));
        }

        private static VisualElement Peca(string nome, VisualElement pai, string classe)
        {
            var peca = new VisualElement { name = nome, pickingMode = PickingMode.Ignore };
            if (classe != null) peca.AddToClassList(classe);
            pai.Add(peca);
            return peca;
        }

        // Absolvição de outro juiz não vence o caso, mas também não é condenação: fica sem carimbo.
        private string Carimbo(string casoId) =>
            _perfil.CasoVencido(Partida.Papel, casoId) ? "carimbo--absolvido"
            : _estatisticas.Casos.TryGetValue(casoId, out var placar) && placar.Absolvicoes == 0 ? "carimbo--condenado" : null;

        // As fileiras ímpares andam da direita para a esquerda, como num jogo de tabuleiro.
        private Focusable Vizinho(int i, NavigationMoveEvent.Direction direcao)
        {
            var linha = i / Colunas;
            var coluna = linha % 2 == 0 ? i % Colunas : Colunas - 1 - i % Colunas;
            switch (direcao)
            {
                case NavigationMoveEvent.Direction.Left: coluna--; break;
                case NavigationMoveEvent.Direction.Right: coluna++; break;
                case NavigationMoveEvent.Direction.Up: linha--; break;
                case NavigationMoveEvent.Direction.Down: linha++; break;
            }
            if (coluna == Colunas) return _jogar.enabledSelf ? _jogar : _voltar;
            if (coluna < 0 || linha < 0) return null;
            var vizinho = linha * Colunas + (linha % 2 == 0 ? coluna : Colunas - 1 - coluna);
            return vizinho < _fotos.Count ? _fotos[vizinho].Corpo : null;
        }

        private void Confirmar(int i)
        {
            if (Saindo) return;
            if (_fotos[i].Aberta) _jogar.Focus();
            else Recusar(i);
        }

        private void Recusar(int i)
        {
            _fotos[i].Balanco = Relogio;
            TocarVoltar();
        }

        // ---- Pasta ----

        private void Escolher(int i)
        {
            _fotos[_escolhida].Corpo.RemoveFromClassList("foto--escolhida");
            _escolhida = i;
            var foto = _fotos[i];
            foto.Corpo.AddToClassList("foto--escolhida");
            _trocou = Relogio;

            Tela.Q<Label>("numero").text = string.Format(Textos.De("casos.numero"), i + 1);
            Tela.Q<Label>("nome").text = Textos.De(foto.Aberta ? $"caso.{foto.Caso.Id}.nome" : "casos.lacrado");
            var carimbo = Carimbo(foto.Caso.Id);
            _resultado.EnableInClassList("carimbo--absolvido", carimbo == "carimbo--absolvido");
            _resultado.EnableInClassList("carimbo--condenado", carimbo == "carimbo--condenado");
            _retrato.style.display = foto.Aberta ? DisplayStyle.Flex : DisplayStyle.None;
            _lacrado.style.display = foto.Aberta ? DisplayStyle.None : DisplayStyle.Flex;
            _jogar.SetEnabled(foto.Aberta);
            _juizes.Mostrar(foto.Caso.Id, foto.Aberta, foto.Caso.Id == Partida.CasoId ? Partida.OponenteId : _perfil.Andamento(foto.Caso.Id)?.Diario.JuizId);
            MostrarSituacao();
            if (!foto.Aberta) return;

            var cena = _cenas[foto.Caso.Id];
            Tela.Q("retrato-cenario").style.backgroundImage = Boneco.Imagem($"Casos/{foto.Caso.Id}/cenario");
            _objeto.VestirCaso(foto.Caso.Id, "objeto");
            _objeto.Movimento = cena.Objeto;
            _testemunha.VestirTestemunha(foto.Caso.Id);
            _testemunha.Movimento = cena.Testemunha;
            _vida.Vestir(foto.Caso.Id, cena.Vida);
        }

        private void MostrarSituacao()
        {
            var foto = _fotos[_escolhida];
            var andamento = foto.Aberta ? _perfil.Andamento(foto.Caso.Id) : null;
            var continua = andamento != null && andamento.Diario.JuizId == _juizes.Escolhido.Id;
            _jogar.text = Textos.De(continua ? "casos.continuar" : "menu.jogar");
            Tela.Q<Label>("situacao").text =
                !foto.Aberta ? string.Format(Textos.De("casos.lacrado.dica"), _escolhida)
                : andamento != null ? Textos.De(continua ? "casos.pela-metade" : "casos.recomeca")
                : _juizes.Escolhido.Id != foto.Caso.Juiz && !_perfil.CasoVencido(Partida.Papel, foto.Caso.Id) ? Textos.De("casos.outro-juiz")
                : _estatisticas.Casos.TryGetValue(foto.Caso.Id, out var placar) ? string.Format(Textos.De("casos.placar"), placar.Julgamentos, placar.Absolvicoes)
                : Textos.De("casos.novo");
        }

        private void AoEscolherJuiz(bool seguir)
        {
            if (Saindo) return;
            MostrarSituacao();
            TocarConfirmar();
            if (seguir) _jogar.Focus();
        }

        private void Jogar()
        {
            if (Saindo) return;
            Partida.CasoId = _fotos[_escolhida].Caso.Id;
            Partida.OponenteId = _juizes.Escolhido.Id;
            Partida.Depoimento = _perfil.SortearDepoimento(Partida.CasoId, new System.Random());
            TocarConfirmar();
            IrPara(Partida.CenaTribunal);
        }

        protected override void AoCancelar()
        {
            if (Saindo) return;
            if (_livro.Aberto)
            {
                _livro.Fechar();
                return;
            }
            if (_historia.Aberto)
            {
                _historia.Fechar();
                return;
            }
            TocarVoltar();
            IrPara(Partida.CenaMenu);
        }

        private void AbrirLivro()
        {
            if (Saindo) return;
            AbrirPainel(_livro.Abrir(_perfil));
        }

        private void AbrirHistoria()
        {
            if (Saindo) return;
            AbrirPainel(_historia.Abrir(_juizes.Escolhido));
        }

        private void AbrirPainel(VisualElement primeiro)
        {
            TocarConfirmar();
            FocarSemSom(primeiro);
            _mural.SetEnabled(false); // nem a tecla Tab chega ao que ficou atrás
            _pasta.SetEnabled(false);
        }

        private void FecharPainel(VisualElement quemAbriu)
        {
            TocarVoltar();
            _mural.SetEnabled(true);
            _pasta.SetEnabled(true);
            FocarSemSom(quemAbriu);
        }

        // ---- Animação ----

        protected override void Animar(float relogio, float segundos)
        {
            if (!_entrou) Entrar(relogio);
            for (var i = 0; i < _fotos.Count; i++) BalancarFoto(i, relogio);
            AnimarRetrato(relogio, segundos);
            _livro.Animar(segundos);
            _livrinho.Girar(MenosMovimento.Ligado ? 0f : 4f * Mathf.Sin(relogio * 1.8f));
            _juizes.Animar(relogio, segundos);
            _historia.Animar(segundos);
        }

        // As fotos caem uma a uma, o alfinete prende cada uma e o fio vai de uma à outra.
        private void Entrar(float relogio)
        {
            for (var i = 0; i < _fotos.Count; i++)
            {
                var foto = _fotos[i];
                var inicio = InicioDasFotos + i * EntreFotos;
                foto.Corpo.style.opacity = Animacao.Parte(relogio, inicio, 0.12f);
                var alfinete = Animacao.Mola(Animacao.Parte(relogio, inicio + QuedaDaFoto * 0.7f, 0.2f));
                foto.Alfinete.Escalar(alfinete, alfinete);
                foto.Fio?.Escalar(Animacao.Suave(Animacao.Salto(Animacao.Parte(relogio, inicio + QuedaDaFoto + 0.1f, 0.25f))), 1f);
            }
            _pasta.Mover(640f * (1f - Animacao.Mola(Animacao.Parte(relogio, 0.55f, 0.5f))), 0f);
            _entrou = relogio > FimDaEntrada;
        }

        private void BalancarFoto(int i, float relogio)
        {
            var foto = _fotos[i];
            var queda = Animacao.Parte(relogio, InicioDasFotos + i * EntreFotos, QuedaDaFoto);
            var tamanho = 1f + 0.7f * (1f - Animacao.Suave(Animacao.Salto(queda)));
            var giro = 0.9f * Mathf.Sin(relogio * 1.1f + i * 1.7f);
            if (i == _escolhida)
            {
                tamanho += 0.07f * Animacao.Mola(Animacao.Parte(relogio, _trocou, 0.2f));
                giro *= 2f;
            }
            var tranco = relogio - foto.Balanco;
            if (tranco < 0.6f) giro += 9f * (1f - tranco / 0.6f) * Mathf.Sin(tranco * 34f);
            foto.Corpo.Escalar(tamanho, tamanho);
            foto.Corpo.Girar(MenosMovimento.Ligado ? 0f : giro);
        }

        private void AnimarRetrato(float relogio, float segundos)
        {
            var desde = relogio - Mathf.Max(_trocou, InicioDasFotos); // na entrada, espera a cortina
            var carimbo = Animacao.Salto(Animacao.Parte(desde, 0.3f, 0.18f));
            _resultado.Escalar(2.2f - 1.2f * carimbo, 2.2f - 1.2f * carimbo);
            _resultado.style.opacity = carimbo;
            if (!_fotos[_escolhida].Aberta)
            {
                _lacrado.Girar(desde < 0.5f && !MenosMovimento.Ligado ? 5f * (1f - desde * 2f) * Mathf.Sin(desde * 30f) : 0f);
                return;
            }
            var chegada = Animacao.Mola(Animacao.Parte(desde, 0f, 0.3f));
            _objetoNoRetrato.Escalar(0.6f + 0.4f * chegada, 0.6f + 0.4f * chegada);
            _testemunhaNoRetrato.Mover(0f, 190f * (1f - Animacao.Mola(Animacao.Parte(desde, 0.35f, 0.4f)))); // espia por último
            _objeto.Mexer(relogio);
            _objeto.Piscar(relogio);
            _testemunha.Mexer(relogio + 1f);
            _testemunha.Piscar(relogio + 1.9f);
            if (_livro.Aberto) return;
            _ar += segundos;
            _vida.Animar(_ar);
        }
    }
}
