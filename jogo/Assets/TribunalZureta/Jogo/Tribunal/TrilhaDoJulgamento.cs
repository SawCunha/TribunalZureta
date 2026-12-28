using UnityEngine;

namespace TribunalZureta
{
    /// <summary>
    /// A música do julgamento. A versão calma e a tensa tocam juntas, no mesmo compasso, e o volume passa de uma para a outra sem corte.
    /// Tudo o que sai daqui, inclusive a plateia, abaixa enquanto alguém fala.
    /// </summary>
    internal sealed class TrilhaDoJulgamento
    {
        private const float Livre = 0.5f, SobAVoz = 0.2f, ComMicrofone = 0.06f, NaPausa = 0.12f; // partes do volume do jogador
        private const float Abaixar = 0.15f, Voltar = 0.9f, Sumir = 0.4f; // s para percorrer a escala inteira
        private const float Demora = 0.7f; // s sem voz antes de voltar: a pausa entre duas frases não conta
        private const float Passagem = 5f; // s do calmo ao mais tenso

        private readonly AudioSource _calma, _tensa, _peca, _plateia;
        private float _parte = Livre, _laco, _tensao, _silencio = Demora, _pecaAte;
        private double _proximaTentativa;
        private float? _fixa;

        public TrilhaDoJulgamento(GameObject dono, AudioClip calma, AudioClip tensa)
        {
            _calma = Criar(dono, calma);
            _tensa = Criar(dono, tensa);
            _peca = Criar(dono, null);
            _plateia = Criar(dono, null);
            Comecar();
        }

        /// <summary>De 0 a 1; ver <see cref="TensaoDoJulgamento"/>. A música chega lá aos poucos.</summary>
        public float Tensao { get; set; }

        /// <summary>A IA está falando agora.</summary>
        public bool Voz { get; set; }

        /// <summary>O jogador está gravando: o que sai da caixa de som entraria no microfone.</summary>
        public bool Microfone { get; set; }

        public bool Pausa { get; set; }

        /// <summary>Parte do volume do jogador em que tudo está agora, para testes.</summary>
        internal float Parte => _parte;

        /// <summary>Quanto se ouve de cada versão, para testes.</summary>
        internal (float Calma, float Tensa) Volumes => (_calma.volume, _tensa.volume);

        /// <param name="parte">Volume escolhido por quem testa o som. Null devolve o controle à trilha.</param>
        public void Fixar(float? parte) => _fixa = parte;

        /// <summary>A música se cala para outro som ser ouvido.</summary>
        public void DarLugar(AudioClip som)
        {
            if (som == null) return;
            _peca.Stop();
            _pecaAte = Time.realtimeSinceStartup + som.length;
        }

        /// <summary>Uma música curta no lugar da que toca.</summary>
        public void Passar(AudioClip musica)
        {
            if (musica == null) return;
            DarLugar(musica);
            _peca.clip = musica;
            _peca.Play();
        }

        public void Reagir(AudioClip plateia)
        {
            if (plateia == null) return;
            _plateia.clip = plateia;
            _plateia.Play();
        }

        public void Atualizar(float segundos)
        {
            _silencio = Voz ? 0f : _silencio + segundos;
            var alvo = _fixa ?? (Microfone ? ComMicrofone : Pausa ? NaPausa : _silencio < Demora ? SobAVoz : Livre);
            _parte = Mathf.MoveTowards(_parte, alvo, segundos / (alvo < _parte ? Abaixar : Voltar));
            _laco = Mathf.MoveTowards(_laco, Time.realtimeSinceStartup < _pecaAte && _fixa == null ? 0f : 1f, segundos / Sumir);
            _tensao = Mathf.MoveTowards(_tensao, Tensao, segundos / Passagem);

            var musica = Opcoes.Ganho(Opcoes.VolumeMusica) * _parte;
            // Seno e cosseno: no meio da passagem, a soma das duas continua com a mesma força.
            _calma.volume = musica * _laco * Mathf.Cos(_tensao * Mathf.PI / 2f);
            _tensa.volume = musica * _laco * Mathf.Sin(_tensao * Mathf.PI / 2f);
            _peca.volume = _fixa == null ? musica : 0f;
            _plateia.volume = Opcoes.Ganho(Opcoes.VolumeEfeitos) * Mathf.Min(1f, _parte / Livre);

            // Trocar a saída de som para todas as fontes.
            if (!_calma.isPlaying && AudioSettings.dspTime > _proximaTentativa) Comecar();
        }

        private void Comecar()
        {
            var quando = AudioSettings.dspTime + 0.1;
            _proximaTentativa = quando + 1;
            foreach (var fonte in new[] { _calma, _tensa })
            {
                fonte.Stop();
                fonte.PlayScheduled(quando);
            }
        }

        private static AudioSource Criar(GameObject dono, AudioClip clipe)
        {
            var fonte = dono.AddComponent<AudioSource>();
            fonte.playOnAwake = false;
            fonte.spatialBlend = 0f;
            fonte.volume = 0f;
            fonte.clip = clipe;
            fonte.loop = clipe != null;
            return fonte;
        }
    }
}
