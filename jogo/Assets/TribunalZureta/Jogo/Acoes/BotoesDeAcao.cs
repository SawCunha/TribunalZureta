using System;
using System.Collections.Generic;
using Unity.Scripting.LifecycleManagement;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.Controls;

namespace TribunalZureta
{
    /// <summary>O que o jogador faz na partida com um botão só. O nome em minúsculas dá o símbolo e o texto "acao.nome".</summary>
    public enum AcaoRapida { Falar, Escrever, Artigos, Provas, Depoimento, Segredo, Conversa }

    public enum Aparelho { Teclado, Controle }

    /// <summary>
    /// Botões das ações rápidas, escolhidos em Opções. Valem para todos os perfis.
    /// Os que movem a seleção, confirmam e voltam são fixos: com eles, dá para usar qualquer tela sem mouse.
    /// </summary>
    public static partial class BotoesDeAcao
    {
        public static readonly IReadOnlyList<AcaoRapida> Acoes = (AcaoRapida[])Enum.GetValues(typeof(AcaoRapida));

        // Nomes do Input System. No teclado, valem pela posição da tecla: "r" é a mesma tecla em qualquer país.
        private static readonly string[] PadraoDoTeclado = { "v", "t", "r", "p", "c", "g", "h" };
        private static readonly string[] PadraoDoControle = { "rightTrigger", "buttonNorth", "leftShoulder", "rightShoulder", "buttonWest", "leftTrigger", "leftStickPress" };

        // A interface já usa estes para navegar, confirmar e voltar.
        private static readonly HashSet<string> FixosDoTeclado = new HashSet<string>
        {
            "w", "a", "s", "d", "upArrow", "downArrow", "leftArrow", "rightArrow", "enter", "numpadEnter", "space", "tab", "escape",
            "anyKey", "leftMeta", "rightMeta", "contextMenu", "printScreen"
        };
        private static readonly HashSet<string> FixosDoControle = new HashSet<string> { "buttonSouth", "buttonEast" };

        // A partida pergunta a cada quadro, e ler do PlayerPrefs cria textos novos.
        [AutoStaticsCleanup] private static string[] _emUso;

        /// <summary>Aumenta a cada troca, para quem mostra os botões saber quando refazer os textos.</summary>
        [field: AutoStaticsCleanup] internal static int Versao { get; private set; }

        /// <summary>Nome do botão no Input System, como "r" ou "leftShoulder".</summary>
        public static string De(AcaoRapida acao, Aparelho aparelho)
        {
            _emUso ??= new string[Acoes.Count * 2];
            return _emUso[(int)acao * 2 + (int)aparelho] ??= Ler(acao, aparelho);
        }

        private static string Ler(AcaoRapida acao, Aparelho aparelho)
        {
            var salvo = PlayerPrefs.GetString(Chave(acao, aparelho), "");
            if (PodeUsar(salvo, aparelho)) return salvo;
            var padrao = Padrao(aparelho)[(int)acao];
            if (acao != AcaoRapida.Conversa) return padrao;
            // Ela chegou depois: o botão dela pode já ter dono neste computador.
            foreach (var botao in aparelho == Aparelho.Teclado ? new[] { padrao, "j", "k", "l", "u", "i", "o" } : BotoesDoControle)
                if (PodeUsar(botao, aparelho) && (aparelho == Aparelho.Teclado || botao.EndsWith("StickPress", StringComparison.Ordinal)) && !TemDono(botao, aparelho)) return botao;
            return padrao;
        }

        private static bool TemDono(string botao, Aparelho aparelho)
        {
            foreach (var acao in Acoes)
                if (PlayerPrefs.GetString(Chave(acao, aparelho), "") == botao) return true;
            return false;
        }

        /// <summary>Troca o botão. Se outra ação já usava este, as duas trocam entre si: nenhuma fica sem botão.</summary>
        /// <returns>False se o botão é fixo da interface ou não existe no aparelho.</returns>
        public static bool Definir(AcaoRapida acao, Aparelho aparelho, string botao)
        {
            if (!PodeUsar(botao, aparelho)) return false;
            var anterior = De(acao, aparelho);
            foreach (var outra in Acoes)
                if (outra != acao && De(outra, aparelho) == botao) PlayerPrefs.SetString(Chave(outra, aparelho), anterior);
            PlayerPrefs.SetString(Chave(acao, aparelho), botao);
            Mudou();
            return true;
        }

        public static void Restaurar()
        {
            foreach (var acao in Acoes)
            {
                PlayerPrefs.DeleteKey(Chave(acao, Aparelho.Teclado));
                PlayerPrefs.DeleteKey(Chave(acao, Aparelho.Controle));
            }
            Mudou();
        }

        private static void Mudou()
        {
            _emUso = null;
            Versao++;
        }

        /// <summary>Texto curto para mostrar: "R", "LB". Segue o teclado e o controle ligados agora.</summary>
        public static string Nome(AcaoRapida acao, Aparelho aparelho)
        {
            var botao = De(acao, aparelho);
            var controle = Achar(botao, aparelho);
            var nome = controle == null ? botao : string.IsNullOrEmpty(controle.shortDisplayName) ? controle.displayName : controle.shortDisplayName;
            return nome.Length == 1 ? nome.ToUpperInvariant() : nome;
        }

        /// <summary>Apertou neste quadro, no teclado ou no controle. Não pergunte enquanto o jogador digita.</summary>
        public static bool Apertou(AcaoRapida acao) =>
            Achar(De(acao, Aparelho.Teclado), Aparelho.Teclado)?.wasPressedThisFrame == true
            || Achar(De(acao, Aparelho.Controle), Aparelho.Controle)?.wasPressedThisFrame == true;

        /// <summary>Continua apertado, para falar enquanto segura.</summary>
        public static bool Segurando(AcaoRapida acao) =>
            Achar(De(acao, Aparelho.Teclado), Aparelho.Teclado)?.isPressed == true
            || Achar(De(acao, Aparelho.Controle), Aparelho.Controle)?.isPressed == true;

        /// <summary>Botão apertado neste quadro que pode virar atalho, ou null. Para a tela que espera a escolha.</summary>
        public static string Escolhido(Aparelho aparelho)
        {
            var ligado = Ligado(aparelho);
            if (ligado == null) return null;
            foreach (var controle in ligado.allControls)
                if (controle is ButtonControl botao && botao.wasPressedThisFrame && PodeUsar(botao.name, aparelho)) return botao.name;
            return null;
        }

        public static bool PodeUsar(string botao, Aparelho aparelho)
        {
            if (string.IsNullOrEmpty(botao)) return false;
            if (aparelho == Aparelho.Controle)
                return !FixosDoControle.Contains(botao)
                    && Array.IndexOf(BotoesDoControle, botao) >= 0;
            return !FixosDoTeclado.Contains(botao) && (Keyboard.current == null || Achar(botao, aparelho) is KeyControl);
        }

        // Só os botões que todo controle tem. Direcional e alavancas movem a seleção; Start e Select ficam para o jogo.
        private static readonly string[] BotoesDoControle =
        {
            "buttonSouth", "buttonEast", "buttonNorth", "buttonWest", "leftShoulder", "rightShoulder", "leftTrigger", "rightTrigger",
            "leftStickPress", "rightStickPress"
        };

        private static InputDevice Ligado(Aparelho aparelho) => aparelho == Aparelho.Teclado ? (InputDevice)Keyboard.current : Gamepad.current;

        private static ButtonControl Achar(string botao, Aparelho aparelho) => Ligado(aparelho)?.TryGetChildControl<ButtonControl>(botao);

        private static string[] Padrao(Aparelho aparelho) => aparelho == Aparelho.Teclado ? PadraoDoTeclado : PadraoDoControle;

        private static string Chave(AcaoRapida acao, Aparelho aparelho) =>
            $"acao.{acao.ToString().ToLowerInvariant()}.{aparelho.ToString().ToLowerInvariant()}";
    }
}
