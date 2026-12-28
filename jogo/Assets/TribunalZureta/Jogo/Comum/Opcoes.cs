using System;
using UnityEngine;

namespace TribunalZureta
{
    public enum TamanhoDaLegenda { Normal, Grande, Enorme }

    /// <summary>Quanto a legenda espera quem joga sem voz.</summary>
    public enum RitmoDaLegenda { Lento, Normal, Rapido }

    /// <summary>Opções deste computador. Ficam fora do save: valem para todos os perfis.</summary>
    public static class Opcoes
    {
        /// <summary>Volumes vão de 0 (mudo) até este valor.</summary>
        public const int VolumeMaximo = 10;

        private const string ChaveMusica = "volume.musica";
        private const string ChaveEfeitos = "volume.efeitos";
        private const string ChaveVoz = "volume.voz";
        private const string ChaveIdioma = "idioma";
        private const string ChaveMicrofone = "microfone";
        private const string ChaveSaida = "saida";
        private const string ChavePerfil = "ultimo-perfil";
        private const string ChaveResposta = "resposta";
        private const string ChavePalavrao = "palavrao-livre";
        private const string ChaveRegistro = "guardar-registro";
        private const string ChaveLegenda = "legenda";
        private const string ChaveRitmo = "legenda.ritmo";
        private const string ChaveMovimento = "menos-movimento";
        private const string ChaveConferencia = "conferencia-do-pc";
        private const string ChaveTela = "tela";
        private const string ChaveVSync = "vsync";

        public static int VolumeMusica
        {
            get => LerVolume(ChaveMusica);
            set => GravarVolume(ChaveMusica, value);
        }

        public static int VolumeEfeitos
        {
            get => LerVolume(ChaveEfeitos);
            set => GravarVolume(ChaveEfeitos, value);
        }

        /// <summary>Volume da fala dos personagens e do narrador.</summary>
        public static int VolumeVoz
        {
            get => LerVolume(ChaveVoz);
            set => GravarVolume(ChaveVoz, value);
        }

        /// <summary>Um dos códigos de <see cref="Textos.Idiomas"/>. Sem escolha do jogador, segue o sistema.</summary>
        public static string Idioma
        {
            get
            {
                var salvo = PlayerPrefs.GetString(ChaveIdioma, "");
                return Array.IndexOf(Textos.Idiomas, salvo) >= 0 ? salvo : IdiomaDoSistema(Application.systemLanguage);
            }
            set => PlayerPrefs.SetString(ChaveIdioma, value);
        }

        /// <summary>Vale para o próximo julgamento que começar; o que está pela metade segue como começou.</summary>
        public static FormaDeResposta Resposta
        {
            get => PlayerPrefs.GetInt(ChaveResposta, 0) == 1 ? FormaDeResposta.Texto : FormaDeResposta.Voz;
            set => PlayerPrefs.SetInt(ChaveResposta, value == FormaDeResposta.Texto ? 1 : 0);
        }

        /// <summary>A IA pode falar palavrão. Desligado até o jogador escolher; ver <see cref="FiltroDePalavrao"/>.</summary>
        public static bool PalavraoLivre
        {
            get => PlayerPrefs.GetInt(ChavePalavrao, 0) == 1;
            set => PlayerPrefs.SetInt(ChavePalavrao, value ? 1 : 0);
        }

        /// <summary>Guarda um arquivo por partida, só neste computador; ver <see cref="RegistrosDaPartida"/>. Vale para o próximo julgamento que abrir.</summary>
        public static bool GuardarRegistro
        {
            get => PlayerPrefs.GetInt(ChaveRegistro, 0) == 1;
            set => PlayerPrefs.SetInt(ChaveRegistro, value ? 1 : 0);
        }

        public static TamanhoDaLegenda Legenda
        {
            get => (TamanhoDaLegenda)Mathf.Clamp(PlayerPrefs.GetInt(ChaveLegenda, 0), 0, 2);
            set => PlayerPrefs.SetInt(ChaveLegenda, (int)value);
        }

        public static RitmoDaLegenda RitmoDaLegenda
        {
            get => (RitmoDaLegenda)Mathf.Clamp(PlayerPrefs.GetInt(ChaveRitmo, (int)TribunalZureta.RitmoDaLegenda.Normal), 0, 2);
            set => PlayerPrefs.SetInt(ChaveRitmo, (int)value);
        }

        /// <summary>Quem anima consulta <see cref="TribunalZureta.MenosMovimento.Ligado"/>, que segue esta opção.</summary>
        public static bool MenosMovimento
        {
            get => PlayerPrefs.GetInt(ChaveMovimento, 0) == 1;
            set
            {
                PlayerPrefs.SetInt(ChaveMovimento, value ? 1 : 0);
                TribunalZureta.MenosMovimento.Ligado = value;
            }
        }

        /// <summary>O resultado da última conferência deste PC, ou vazio. Quem lê e escreve é <see cref="PcDoJogador"/>.</summary>
        public static string ConferenciaDoPc
        {
            get => PlayerPrefs.GetString(ChaveConferencia, "");
            set => PlayerPrefs.SetString(ChaveConferencia, value);
        }

        /// <summary>O modo de tela e as resoluções, ou vazio para o padrão. Quem lê e escreve é <see cref="TelaDoJogo"/>.</summary>
        public static string Tela
        {
            get => PlayerPrefs.GetString(ChaveTela, "");
            set => PlayerPrefs.SetString(ChaveTela, value);
        }

        /// <summary>Mostra os quadros junto com o monitor, para a imagem não sair cortada. Muda na hora; ver <see cref="RitmoDeQuadros"/>.</summary>
        public static bool VSync
        {
            get => PlayerPrefs.GetInt(ChaveVSync, 1) == 1;
            set
            {
                PlayerPrefs.SetInt(ChaveVSync, value ? 1 : 0);
                RitmoDeQuadros.Recalcular();
            }
        }

        /// <summary>Nome do microfone, ou vazio para o padrão do sistema. Para gravar, use <see cref="Microfones.ParaGravar"/>.</summary>
        public static string Microfone
        {
            get => PlayerPrefs.GetString(ChaveMicrofone, "");
            set => PlayerPrefs.SetString(ChaveMicrofone, value);
        }

        /// <summary>Id da saída em <see cref="SaidaDeAudio"/>, ou vazio para a padrão do sistema.</summary>
        public static string Saida
        {
            get => PlayerPrefs.GetString(ChaveSaida, "");
            set => PlayerPrefs.SetString(ChaveSaida, value);
        }

        /// <summary>Slot do último save aberto; o primeiro, se nenhum foi.</summary>
        public static int UltimoPerfil
        {
            get => Mathf.Clamp(PlayerPrefs.GetInt(ChavePerfil, 1), 1, RepositorioPerfil.QuantidadeSlots);
            set => PlayerPrefs.SetInt(ChavePerfil, value);
        }

        public static string IdiomaDoSistema(SystemLanguage sistema) => sistema switch
        {
            SystemLanguage.Portuguese => "pt-BR",
            SystemLanguage.Spanish => "es",
            _ => "en"
        };

        /// <summary>Volume para um AudioSource. Ao quadrado, porque o ouvido não percebe amplitude de forma linear.</summary>
        public static float Ganho(int volume)
        {
            var parte = Mathf.Clamp01((float)volume / VolumeMaximo);
            return parte * parte;
        }

        /// <summary>Leva ao disco; sem isso, só seria gravado ao fechar o jogo.</summary>
        public static void Salvar() => PlayerPrefs.Save();

        private static int LerVolume(string chave) => Mathf.Clamp(PlayerPrefs.GetInt(chave, VolumeMaximo), 0, VolumeMaximo);
        private static void GravarVolume(string chave, int valor) => PlayerPrefs.SetInt(chave, Mathf.Clamp(valor, 0, VolumeMaximo));
    }
}
