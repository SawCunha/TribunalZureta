using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;
using UnityEngine.UIElements;

namespace TribunalZureta.Testes
{
    /// <summary>A ata na tela do resultado. A partida entra pela sentença, para não jogar as falas todas.</summary>
    public class AtaEmCenaTestes
    {
        private sealed class MotorMudo : IMotorDaPartida, ILinguagem
        {
            public Task LigarAsync(Idioma idioma, bool comOuvido, CancellationToken cancelar) => Task.CompletedTask;
            public Task PedirOuvidoAsync(bool ligado, CancellationToken cancelar) => Task.CompletedTask;
            public ILinguagem Llm => this;
            public Locutor Locutor => null;
            public IReconhecimentoDeVoz Ouvido => null;
            public float Nivel => 0f;
            public void Calar() { }

            public Task GerarAsync(IReadOnlyList<Mensagem> mensagens, OpcoesDeGeracao opcoes, Func<string, bool> aoReceber, CancellationToken cancelar)
            {
                aoReceber(opcoes.Gramatica == null ? "Prossiga." : "C");
                return Task.CompletedTask;
            }
        }

        private sealed class SemMicrofone : IMicrofone
        {
            public bool TemAparelho => false;
            public bool Perdido => false;
            public bool Comecar(IEscuta escuta, string aparelho = null) => false;
            public void Parar() { }
        }

        private static readonly Dictionary<string, (string Fala, string Resposta)> Falas = new Dictionary<string, (string, string)>
        {
            ["pt-BR"] = ("Excelência, a sua peruca é tão nobre que até as minhas tias pediram o endereço do salão. ", "Lisonja é imposto que não se devolve, réu, e a minha peruca não dá entrevista. "),
            ["en"] = ("Your Honor, that wig is so noble my aunts asked for the name of your salon. ", "Flattery is a tax with no refunds, and my wig gives no interviews. "),
            ["es"] = ("Su Señoría, su peluca es tan noble que mis tías pidieron la dirección del salón. ", "La lisonja es un impuesto que no se devuelve, y mi peluca no da entrevistas. ")
        };

        private string _pasta, _idiomaDoJogador;
        private FormaDeResposta _respostaDoJogador;
        private TribunalEmCena _cena;
        private string _naoCoube;

        [SetUp]
        public void Preparar()
        {
            _pasta = Path.Combine(Application.temporaryCachePath, "testes-ata-" + Guid.NewGuid());
            Directory.CreateDirectory(_pasta);
            ServicoPerfil.Pasta = _pasta;
            _idiomaDoJogador = PlayerPrefs.HasKey("idioma") ? Opcoes.Idioma : null;
            _respostaDoJogador = Opcoes.Resposta;
            Opcoes.Resposta = FormaDeResposta.Texto;
            JulgamentoEmCena.CriarMotor = _ => new MotorMudo();
            JulgamentoEmCena.CriarMicrofone = _ => new SemMicrofone();
            JulgamentoEmCena.Leitura = 0f;
            _naoCoube = null;
            Application.logMessageReceived += Anotar;
        }

        [TearDown]
        public void Limpar()
        {
            Application.logMessageReceived -= Anotar;
            JulgamentoEmCena.CriarMotor = null;
            JulgamentoEmCena.CriarMicrofone = null;
            JulgamentoEmCena.Leitura = 1f;
            Opcoes.Resposta = _respostaDoJogador;
            if (_idiomaDoJogador == null) PlayerPrefs.DeleteKey("idioma");
            else Opcoes.Idioma = _idiomaDoJogador;
            ServicoPerfil.Apagar(1, out _);
            ServicoPerfil.Pasta = null;
            Partida.CasoId = Partida.OponenteId = null;
            Partida.Depoimento = null;
            Directory.Delete(_pasta, true);
        }

        private void Anotar(string texto, string pilha, LogType tipo)
        {
            if (texto.StartsWith("A ata não coube", StringComparison.Ordinal)) _naoCoube = texto;
        }

        private VisualElement Peca(string nome) => _cena.Tela.Q(nome);
        private string Texto(string nome) => _cena.Tela.Q<Label>(nome).text;
        private Focusable Foco => _cena.Tela.focusController.focusedElement;
        private bool Aberta => Peca("ata-fundo").resolvedStyle.display == DisplayStyle.Flex;
        private bool PlacaAberta => Peca("papel").ClassListContains("aviso--aberto");
        private string[] Arquivos => Directory.Exists(Path.Combine(_pasta, "atas")) ? Directory.GetFiles(Path.Combine(_pasta, "atas")) : new string[0];

        private static IEnumerator Ate(Func<bool> pronto, string oQue, float segundos = 15f)
        {
            for (var limite = Time.realtimeSinceStartup + segundos; !pronto(); )
            {
                Assert.Less(Time.realtimeSinceStartup, limite, "Demorou para " + oQue + ".");
                yield return null;
            }
        }

        private IEnumerator Mandar(EventBase evento, VisualElement alvo)
        {
            using (evento)
            {
                evento.target = alvo;
                alvo.SendEvent(evento);
            }
            yield return null;
        }

        private IEnumerator Confirmar(string nome) => Mandar(NavigationSubmitEvent.GetPooled(), Peca(nome));
        private IEnumerator Cancelar() => Mandar(NavigationCancelEvent.GetPooled(), (VisualElement)Foco);
        private IEnumerator Mover(NavigationMoveEvent.Direction direcao) => Mandar(NavigationMoveEvent.GetPooled(direcao), (VisualElement)Foco);

        /// <summary>Abre um julgamento já condenado, num caso sem Pena Suprema, com falas do tamanho máximo, aceita a pena e chega ao resultado.</summary>
        private IEnumerator Resultado(string idioma, string casoId = "19-folga-ferro")
        {
            Opcoes.Idioma = idioma;
            var perfil = ServicoPerfil.Abrir(1);
            var casos = ServicoPerfil.LerCatalogo().Casos;
            var caso = casos.First(c => c.Id == casoId);
            foreach (var antes in casos.TakeWhile(c => c != caso).Where(c => !perfil.CasoVencido(Papel.Bandido, c.Id))) // cada caso só abre com o anterior vencido
                perfil.RegistrarJulgamento(new ResultadoJulgamento { CasoId = antes.Id, OponenteId = antes.Juiz, Papel = Papel.Bandido, Veredito = Veredito.Absolvido });
            var (fala, resposta) = Falas[idioma.Split('-')[0] == "es" ? "es" : idioma];
            var regras = RegrasDoTribunal.Ler(Resources.Load<TextAsset>("Dados/regras-do-tribunal").text);
            var j = Julgamento.Abrir(regras, new DiarioDoJulgamento { CasoId = casoId, JuizId = caso.Juiz, Papel = Papel.Bandido, Depoimento = "Contra 1", Semente = 1 });
            var respostas = new List<RespostaDoJuiz>();
            while (j.Fase != Fase.Sentenca)
            {
                if (j.Fase == Fase.DefesaRecusada)
                {
                    j.RecusarDefesa();
                    continue;
                }
                respostas.Add(new RespostaDoJuiz { Acao = j.Acoes, Texto = string.Concat(Enumerable.Repeat(resposta, 9)) });
                if (j.Jogar(string.Concat(Enumerable.Repeat(fala, 9)), Jogada.Improvisar).PedeReacao) j.Reagir(ReacaoDoJuiz.Indiferente);
            }
            ServicoPerfil.Atual.GuardarAndamento(new PartidaSalva { Diario = j.Diario(), Sessao = new EstadoDaSessao { Respostas = respostas }, Idioma = idioma });
            Partida.CasoId = casoId;
            Partida.OponenteId = caso.Juiz;
            Partida.Depoimento = DepoimentoOculto.Todos[0];

            yield return Ate(() => UnityEngine.Object.FindObjectsByType<TelaDeCena>().All(c => !c.Saindo), "a cena anterior sair");
            yield return SceneManager.LoadSceneAsync(Partida.CenaTribunal);
            yield return Ate(() => (_cena = UnityEngine.Object.FindAnyObjectByType<TribunalEmCena>()) != null && _cena.Tela != null, "a cena abrir");
            yield return Ate(() => PlacaAberta, "perguntar se continua");
            yield return Confirmar("escolha-0");
            yield return Ate(() => PlacaAberta && Texto("papel-titulo") == Textos.De("partida.recurso"), "a sentença");
            yield return Confirmar("escolha-0");
            yield return Ate(() => PlacaAberta && Peca("escolha-1") != null, "o resultado");
        }

        /// <summary>Largura e altura, lidas do cabeçalho.</summary>
        private static (int, int) Tamanho(byte[] png)
        {
            CollectionAssert.AreEqual(new byte[] { 0x89, (byte)'P', (byte)'N', (byte)'G' }, png.Take(4));
            int Ler(int i) => png[i] << 24 | png[i + 1] << 16 | png[i + 2] << 8 | png[i + 3];
            return (Ler(16), Ler(20));
        }

        [UnityTest, Timeout(120000)]
        public IEnumerator Ata_AbreEGuardaSemMouse_ENaoRepeteOArquivo()
        {
            yield return Resultado("pt-BR");
            Assert.AreSame(Peca("escolha-0"), Foco, "Continuar segue sendo a primeira escolha.");
            yield return Mover(NavigationMoveEvent.Direction.Right);
            Assert.AreSame(Peca("escolha-1"), Foco);
            yield return Confirmar("escolha-1");
            yield return Ate(() => Aberta, "abrir a ata");
            Assert.AreSame(Peca("ata-guardar"), Foco);
            Assert.IsFalse(Peca("comandos").enabledSelf);

            yield return Confirmar("ata-guardar"); // antes de a imagem ficar pronta: espera por ela
            yield return Ate(() => Arquivos.Length == 1 && Texto("ata-recado").Contains(".png"), "guardar");
            var png = File.ReadAllBytes(Arquivos[0]);
            Assert.AreEqual((1600, 1200), Tamanho(png));
            Assert.Greater(png.Length, 60000, "A folha saiu vazia.");
            Assert.IsNotNull(Peca("ata-previa").resolvedStyle.backgroundImage.texture);
            StringAssert.DoesNotContain(_pasta, Texto("ata-recado"));
            StringAssert.DoesNotContain(Environment.UserName, Path.GetFileName(Arquivos[0]));
            Assert.IsNull(GameObject.Find("folha-da-ata"), "O painel da folha ficou para trás.");

            yield return Confirmar("ata-guardar");
            Assert.AreEqual(string.Format(Textos.De("ata.ja-guardada"), "atas/" + Path.GetFileName(Arquivos[0])), Texto("ata-recado"));
            Assert.AreEqual(1, Arquivos.Length);

            string mostrou = null;
            var antes = RegistrosDaPartida.Mostrar;
            RegistrosDaPartida.Mostrar = p => mostrou = p;
            yield return Mover(NavigationMoveEvent.Direction.Down);
            Assert.AreSame(Peca("ata-pasta"), Foco);
            yield return Confirmar("ata-pasta");
            RegistrosDaPartida.Mostrar = antes;
            Assert.AreEqual(Path.Combine(_pasta, "atas"), mostrou);

            yield return Cancelar();
            yield return Ate(() => PlacaAberta, "voltar ao resultado");
            Assert.IsFalse(Aberta);
            Assert.AreSame(Peca("escolha-1"), Foco);
            yield return Confirmar("escolha-0");
            yield return Ate(() => _cena.Saindo, "sair");
        }

        [UnityTest, Timeout(120000)]
        public IEnumerator PastaQueNaoGrava_Avisa_ENaoPrende()
        {
            File.WriteAllText(Path.Combine(_pasta, "atas"), "ocupado");
            yield return Resultado("pt-BR");
            yield return Confirmar("escolha-1");
            yield return Ate(() => Aberta, "abrir a ata");
            yield return Confirmar("ata-guardar");
            yield return Ate(() => Texto("ata-recado") == Textos.De("ata.falhou"), "avisar");
            yield return Confirmar("ata-voltar");
            yield return Ate(() => PlacaAberta, "voltar ao resultado");
        }

        [UnityTest, Timeout(240000)]
        public IEnumerator TelaEFolha_CabemNosQuatroIdiomas()
        {
            foreach (var idioma in Textos.Idiomas)
            {
                yield return Resultado(idioma);
                Assert.LessOrEqual(Peca("escolha-0").layout.width + Peca("escolha-1").layout.width, Peca("papel-escolhas").layout.width, idioma);
                yield return Confirmar("escolha-1");
                yield return Ate(() => Aberta, "abrir a ata");
                yield return Confirmar("ata-guardar");
                yield return Ate(() => Texto("ata-recado").Contains(".png"), "guardar");
                Assert.IsNull(_naoCoube, idioma);

                var palco = Peca("palco").worldBound;
                foreach (var nome in new[] { "ata-previa", "ata-recado", "ata-guardar", "ata-pasta", "ata-voltar" })
                {
                    var lugar = Peca(nome).worldBound;
                    Assert.IsTrue(lugar.xMin >= palco.xMin && lugar.xMax <= palco.xMax && lugar.yMin >= palco.yMin && lugar.yMax <= palco.yMax, $"{nome} ({idioma})");
                }
                var recado = (Label)Peca("ata-recado");
                float Altura(TextElement l, string t) => l.MeasureTextSize(t, l.contentRect.width, VisualElement.MeasureMode.Exactly, 0f, VisualElement.MeasureMode.Undefined).y;
                foreach (var chave in new[] { "ata.convite", "ata.guardando", "ata.guardada", "ata.ja-guardada", "ata.falhou" })
                    Assert.LessOrEqual(Altura(recado, string.Format(Textos.De(chave), "atas/ata_2026-12-28_14-30_08-silencio-contrabandeado_10.png")), recado.contentRect.height, $"{chave} ({idioma})");
                foreach (var nome in new[] { "ata-guardar", "ata-pasta", "ata-voltar" })
                {
                    var botao = (Button)Peca(nome);
                    Assert.LessOrEqual(botao.MeasureTextSize(botao.text, 0f, VisualElement.MeasureMode.Undefined, 0f, VisualElement.MeasureMode.Undefined).x, botao.contentRect.width, $"{nome} ({idioma})");
                }
                yield return Confirmar("ata-voltar");
                yield return Ate(() => PlacaAberta, "voltar ao resultado");
                yield return Confirmar("escolha-0");
            }
        }
    }
}
