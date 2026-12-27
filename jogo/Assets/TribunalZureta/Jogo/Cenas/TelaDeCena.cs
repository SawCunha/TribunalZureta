using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UIElements;

namespace TribunalZureta
{
    /// <summary>Base das telas depois do menu: som, seleção por mouse, teclado e controle, e a cortina entre as cenas.</summary>
    [RequireComponent(typeof(PanelRenderer))]
    public abstract class TelaDeCena : MonoBehaviour
    {
        [SerializeField] private AudioClip musica, somDeFoco, somDeConfirmar, somDeVoltar;

        private AudioSource _musica, _efeitos;
        private PanelRenderer _painel;
        private Focusable _focoSemSom;
        private Cortina _cortina;
        private int _versaoDaTela;

        /// <summary>Raiz da tela atual, para testes.</summary>
        public VisualElement Tela { get; private set; }

        /// <summary>A cortina está fechando para outra cena: nenhum comando vale mais.</summary>
        public bool Saindo { get; private set; }

        /// <summary>Segundos desde que a tela apareceu.</summary>
        protected float Relogio { get; private set; }

        protected abstract void Montar();
        protected abstract void Animar(float relogio, float segundos);
        protected abstract void AoCancelar();

        private void Awake()
        {
            _musica = CriarFonte(Opcoes.VolumeMusica);
            _musica.clip = musica;
            _musica.loop = true;
            _musica.Play();
            _efeitos = CriarFonte(Opcoes.VolumeEfeitos);
            _painel = GetComponent<PanelRenderer>();
            _painel.RegisterUIReloadCallback(AoCriarTela);
        }

        private void OnDestroy() => _painel.UnregisterUIReloadCallback(AoCriarTela);

        private AudioSource CriarFonte(int volume)
        {
            var fonte = gameObject.AddComponent<AudioSource>();
            fonte.playOnAwake = false;
            fonte.spatialBlend = 0f;
            fonte.volume = Opcoes.Ganho(volume);
            return fonte;
        }

        private void AoCriarTela(PanelRenderer painel, VisualElement raiz, int versao)
        {
            if (versao == _versaoDaTela) return;
            _versaoDaTela = versao;
            Relogio = 0f;
            Tela = raiz.Q("tela");
            Montar();
            Textos.Traduzir(Tela);
            _cortina = new Cortina(Tela.Q("palco"), true);
            _cortina.Abrir();
            Tela.RegisterCallback<PointerDownEvent>(ManterFoco, TrickleDown.TrickleDown);
            Tela.RegisterCallback<NavigationCancelEvent>(_ => { if (!Saindo) AoCancelar(); }, TrickleDown.TrickleDown);
        }

        private void Update()
        {
            if (Tela == null) return;
            // Uma travada no carregamento conta como um quadro só: ela não pode pular a entrada.
            var segundos = Mathf.Min(Time.unscaledDeltaTime, 0.05f);
            Relogio += segundos;
            Animar(Relogio, segundos);
            _cortina.Atualizar(segundos);
        }

        protected void IrPara(string cena)
        {
            if (Saindo) return;
            Saindo = true;
            _cortina.Fechar(() => SceneManager.LoadSceneAsync(cena));
        }

        /// <summary>Fecha a cortina, muda a tela por trás dela e abre de novo.</summary>
        protected void PorTrasDaCortina(System.Action mudar)
        {
            if (Saindo) return;
            _cortina.Fechar(() =>
            {
                mudar();
                _cortina.Abrir();
            });
        }

        /// <summary>Abaixa a música para a voz ser entendida; 1 volta ao volume do jogador.</summary>
        protected void AbaixarMusica(float parte) => _musica.volume = Opcoes.Ganho(Opcoes.VolumeMusica) * parte;

        protected void TocarFoco() => _efeitos.PlayOneShot(somDeFoco);
        protected void TocarConfirmar() => _efeitos.PlayOneShot(somDeConfirmar);
        protected void TocarVoltar() => _efeitos.PlayOneShot(somDeVoltar);
        protected void Tocar(AudioClip som) { if (som != null) _efeitos.PlayOneShot(som); }

        /// <param name="mouseEscolhe">Passar o mouse já seleciona. Desligue onde a seleção troca o que a tela mostra.</param>
        protected void LigarFoco(VisualElement alvo, bool mouseEscolhe = true)
        {
            if (mouseEscolhe) alvo.RegisterCallback<PointerEnterEvent>(_ => alvo.Focus());
            alvo.RegisterCallback<FocusEvent>(_ =>
            {
                if (alvo != _focoSemSom) TocarFoco();
                _focoSemSom = null;
            });
        }

        protected void FocarSemSom(Focusable alvo)
        {
            _focoSemSom = alvo;
            alvo.Focus();
        }

        // Clicar no vazio não tira a seleção: sem ela, teclado e controle ficariam sem ponto de partida.
        private void ManterFoco(PointerDownEvent e)
        {
            for (var alvo = e.target as VisualElement; alvo != null; alvo = alvo.parent)
                if (alvo.canGrabFocus) return;
            Tela.focusController.IgnoreEvent(e);
        }
    }
}
