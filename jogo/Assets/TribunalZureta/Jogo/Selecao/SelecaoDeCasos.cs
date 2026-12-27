using System.Collections.Generic;
using System.Linq;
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
        private readonly List<(Personagem quem, VisualElement moldura, Boneco rosto)> _oponentes = new List<(Personagem, VisualElement, Boneco)>();
        private Dictionary<string, CenaDoCaso> _cenas;
        private EstatisticasPapel _estatisticas;
        private VisualElement _pasta, _retrato, _lacrado, _objetoNoRetrato, _testemunhaNoRetrato, _resultado;
        private Boneco _objeto, _testemunha;
        private PecinhasDoCenario _vida;
        private Button _jogar, _voltar, _abrirLivro;
        private VisualElement _livrinho, _mural;
        private LivroDoRegulamento _livro;
        private int _escolhida, _oponente;
        private float _trocou, _trocouOponente;
        private bool _entrou, _podeEscolher;
        private int _recusado;
        private float _recusou;

        protected override void Montar()
        {
            var perfil = ServicoPerfil.Atual ?? ServicoPerfil.Abrir(Opcoes.UltimoPerfil);
            var catalogo = ServicoPerfil.LerCatalogo();
            _cenas = CenaDoCaso.LerTodas(ServicoPerfil.LerTexto("Dados/cenas"));
            _estatisticas = perfil.Estatisticas(Partida.Papel);
            _podeEscolher = perfil.PodeEscolherOponente(Partida.Papel);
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
            _livro = new LivroDoRegulamento(Tela.Q("regulamento"), LigarFoco, FecharLivro);
            _abrirLivro = Tela.Q<Button>("abrir-regulamento");
            _abrirLivro.clicked += AbrirLivro;
            LigarFoco(_abrirLivro);

            CriarFotos(perfil, catalogo.Casos);
            CriarOponentes(catalogo.Personagens.Where(p => p.Papel != Partida.Papel));
            Navegacao.Guiar(_voltar, d => d == NavigationMoveEvent.Direction.Left ? _fotos[_escolhida].Corpo : d == NavigationMoveEvent.Direction.Up ? OponenteAtual ?? _abrirLivro : DaDireita(d));
            Navegacao.Guiar(_jogar, d => d == NavigationMoveEvent.Direction.Left ? _voltar : d == NavigationMoveEvent.Direction.Up ? OponenteAtual : null);
            Navegacao.Guiar(_abrirLivro, d => d == NavigationMoveEvent.Direction.Left ? _fotos[_escolhida].Corpo : d == NavigationMoveEvent.Direction.Down ? OponenteAtual ?? _voltar : null);

            var inicial = _fotos.FindIndex(f => f.Caso.Id == Partida.CasoId);
            if (inicial < 0) inicial = Mathf.Max(0, _fotos.FindLastIndex(f => f.Aberta)); // o caso mais novo que dá para jogar
            Escolher(inicial);
            FocarSemSom(_fotos[inicial].Corpo);
        }

        private Focusable DaDireita(NavigationMoveEvent.Direction direcao) =>
            direcao == NavigationMoveEvent.Direction.Right && _jogar.enabledSelf ? _jogar : null;

        private Focusable OponenteAtual => _oponentes[_oponente].moldura.enabledInHierarchy ? _oponentes[_oponente].moldura : null;

        // ---- Mural ----

        private void CriarFotos(Perfil perfil, IReadOnlyList<Caso> casos)
        {
            var mural = _mural;
            _fotos.Clear();
            var quantas = Mathf.Min(casos.Count, Lugares);
            for (var i = 0; i < quantas; i++) _fotos.Add(new Foto { Caso = casos[i], Aberta = perfil.Liberado(casos[i].Id), Balanco = -10f });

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
            if (_estatisticas.Casos.TryGetValue(foto.Caso.Id, out var placar))
                Peca(null, foto.Corpo, "foto-carimbo").AddToClassList(Carimbo(placar));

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

        private static string Carimbo(Placar placar) => placar.Absolvicoes > 0 ? "carimbo--absolvido" : "carimbo--condenado";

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
            var jogado = _estatisticas.Casos.TryGetValue(foto.Caso.Id, out var placar);
            Tela.Q<Label>("situacao").text =
                !foto.Aberta ? string.Format(Textos.De("casos.lacrado.dica"), i)
                : jogado ? string.Format(Textos.De("casos.placar"), placar.Julgamentos, placar.Absolvicoes)
                : Textos.De("casos.novo");

            _resultado.EnableInClassList("carimbo--absolvido", jogado && placar.Absolvicoes > 0);
            _resultado.EnableInClassList("carimbo--condenado", jogado && placar.Absolvicoes == 0);
            _retrato.style.display = foto.Aberta ? DisplayStyle.Flex : DisplayStyle.None;
            _lacrado.style.display = foto.Aberta ? DisplayStyle.None : DisplayStyle.Flex;
            _jogar.SetEnabled(foto.Aberta);
            foreach (var (_, moldura, _) in _oponentes) moldura.SetEnabled(foto.Aberta);
            if (!foto.Aberta) return;

            var cena = _cenas[foto.Caso.Id];
            Tela.Q("retrato-cenario").style.backgroundImage = Boneco.Imagem($"Casos/{foto.Caso.Id}/cenario");
            _objeto.VestirCaso(foto.Caso.Id, "objeto");
            _objeto.Movimento = cena.Objeto;
            _testemunha.VestirCaso(foto.Caso.Id, "testemunha");
            _testemunha.Movimento = cena.Testemunha;
            _vida.Vestir(foto.Caso.Id, cena.Vida);
        }

        private void CriarOponentes(IEnumerable<Personagem> personagens)
        {
            var fila = Tela.Q("oponentes");
            _oponentes.Clear();
            foreach (var quem in personagens)
            {
                var i = _oponentes.Count;
                var moldura = new VisualElement { name = quem.Id, focusable = true };
                moldura.AddToClassList("oponente");
                fila.Add(moldura);
                var rosto = new Boneco(Peca(null, moldura, "oponente-rosto"));
                rosto.Vestir($"Personagens/{quem.Id}-calmo", $"Personagens/{quem.Id}-calmo-fala");
                if (!_podeEscolher)
                {
                    moldura.AddToClassList("oponente--travado");
                    Peca(null, moldura, "oponente-lacre");
                }
                _oponentes.Add((quem, moldura, rosto));

                LigarFoco(moldura);
                moldura.RegisterCallback<FocusEvent>(_ => MostrarNome(i));
                moldura.RegisterCallback<BlurEvent>(_ => MostrarNome(_oponente));
                moldura.RegisterCallback<ClickEvent>(_ => EscolherOponente(i));
                moldura.RegisterCallback<NavigationSubmitEvent>(_ =>
                {
                    EscolherOponente(i);
                    if (_podeEscolher) _jogar.Focus();
                });
                Navegacao.Guiar(moldura, d =>
                    d == NavigationMoveEvent.Direction.Down ? _jogar
                    : d == NavigationMoveEvent.Direction.Up ? _abrirLivro
                    : d == NavigationMoveEvent.Direction.Left ? i > 0 ? _oponentes[i - 1].moldura : _fotos[_escolhida].Corpo
                    : d == NavigationMoveEvent.Direction.Right && i + 1 < _oponentes.Count ? _oponentes[i + 1].moldura : null);
            }
            _trocouOponente = _recusou = -10f;
            _oponente = Mathf.Max(0, _oponentes.FindIndex(o => o.quem.Id == Partida.OponenteId));
            if (_podeEscolher) _oponentes[_oponente].moldura.AddToClassList("oponente--escolhido");
            Tela.Q("oponente-nome").EnableInClassList("oponente-nome--travado", !_podeEscolher);
            MostrarNome(_oponente);
        }

        private void MostrarNome(int i) => Tela.Q<Label>("oponente-nome").text = _podeEscolher ? _oponentes[i].quem.Nome : Textos.De("casos.oponente-travado");

        private void EscolherOponente(int i)
        {
            if (Saindo) return;
            if (!_podeEscolher)
            {
                _oponentes[_recusado].moldura.Girar(0f);
                _recusado = i;
                _recusou = Relogio;
                TocarVoltar();
                return;
            }
            _oponentes[_oponente].moldura.RemoveFromClassList("oponente--escolhido");
            _oponente = i;
            _oponentes[i].moldura.AddToClassList("oponente--escolhido");
            _trocouOponente = Relogio;
            MostrarNome(i);
            TocarConfirmar();
        }

        private void Jogar()
        {
            if (Saindo) return;
            Partida.CasoId = _fotos[_escolhida].Caso.Id;
            var sorteio = new System.Random();
            Partida.OponenteId = _oponentes[_podeEscolher ? _oponente : sorteio.Next(_oponentes.Count)].quem.Id;
            Partida.Testemunha = Testemunha.Sortear(sorteio);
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
            TocarVoltar();
            IrPara(Partida.CenaMenu);
        }

        private void AbrirLivro()
        {
            if (Saindo) return;
            TocarConfirmar();
            FocarSemSom(_livro.Abrir(ServicoPerfil.Atual));
            _mural.SetEnabled(false); // nem a tecla Tab chega ao que ficou atrás
            _pasta.SetEnabled(false);
        }

        private void FecharLivro()
        {
            TocarVoltar();
            _mural.SetEnabled(true);
            _pasta.SetEnabled(true);
            FocarSemSom(_abrirLivro);
        }

        // ---- Animação ----

        protected override void Animar(float relogio, float segundos)
        {
            if (!_entrou) Entrar(relogio);
            for (var i = 0; i < _fotos.Count; i++) BalancarFoto(i, relogio);
            AnimarRetrato(relogio);
            _livro.Animar(segundos);
            _livrinho.Girar(4f * Mathf.Sin(relogio * 1.8f));

            if (!_podeEscolher)
            {
                var tranco = relogio - _recusou;
                _oponentes[_recusado].moldura.Girar(tranco < 0.5f ? 8f * (1f - tranco * 2f) * Mathf.Sin(tranco * 34f) : 0f);
                return;
            }
            for (var i = 0; i < _oponentes.Count; i++)
            {
                var rosto = _oponentes[i].rosto;
                var falando = i == _oponente && relogio - _trocouOponente < 1.1f;
                rosto.Trocar(falando && Mathf.Repeat(relogio, 0.24f) < 0.13f);
                if (i == _oponente) rosto.Mexer(relogio);
            }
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
                foto.Fio?.Escalar(Animacao.Suave(Animacao.Parte(relogio, inicio + QuedaDaFoto + 0.1f, 0.25f)), 1f);
            }
            _pasta.Mover(640f * (1f - Animacao.Mola(Animacao.Parte(relogio, 0.55f, 0.5f))), 0f);
            _entrou = relogio > FimDaEntrada;
        }

        private void BalancarFoto(int i, float relogio)
        {
            var foto = _fotos[i];
            var queda = Animacao.Parte(relogio, InicioDasFotos + i * EntreFotos, QuedaDaFoto);
            var tamanho = 1f + 0.7f * (1f - Animacao.Suave(queda));
            var giro = 0.9f * Mathf.Sin(relogio * 1.1f + i * 1.7f);
            if (i == _escolhida)
            {
                tamanho += 0.07f * Animacao.Mola(Animacao.Parte(relogio, _trocou, 0.2f));
                giro *= 2f;
            }
            var tranco = relogio - foto.Balanco;
            if (tranco < 0.6f) giro += 9f * (1f - tranco / 0.6f) * Mathf.Sin(tranco * 34f);
            foto.Corpo.Escalar(tamanho, tamanho);
            foto.Corpo.Girar(giro);
        }

        private void AnimarRetrato(float relogio)
        {
            var desde = relogio - Mathf.Max(_trocou, InicioDasFotos); // na entrada, espera a cortina
            var carimbo = Animacao.Parte(desde, 0.3f, 0.18f);
            _resultado.Escalar(2.2f - 1.2f * carimbo, 2.2f - 1.2f * carimbo);
            _resultado.style.opacity = carimbo;
            if (!_fotos[_escolhida].Aberta)
            {
                _lacrado.Girar(desde < 0.5f ? 5f * (1f - desde * 2f) * Mathf.Sin(desde * 30f) : 0f);
                return;
            }
            var chegada = Animacao.Mola(Animacao.Parte(desde, 0f, 0.3f));
            _objetoNoRetrato.Escalar(0.6f + 0.4f * chegada, 0.6f + 0.4f * chegada);
            _testemunhaNoRetrato.Mover(0f, 190f * (1f - Animacao.Mola(Animacao.Parte(desde, 0.35f, 0.4f)))); // espia por último
            _objeto.Mexer(relogio);
            _objeto.Piscar(relogio);
            _testemunha.Mexer(relogio + 1f);
            _testemunha.Piscar(relogio + 1.9f);
            _vida.Animar(relogio);
        }
    }
}
