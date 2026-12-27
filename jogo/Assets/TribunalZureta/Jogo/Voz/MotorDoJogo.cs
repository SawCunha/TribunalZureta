using System;
using System.IO;
using System.Threading;
using System.Threading.Tasks;
using UnityEngine;

namespace TribunalZureta
{
    /// <summary>Dono do motor de IA na cena: liga no carregamento e garante que nenhum servidor fique aberto depois do jogo.</summary>
    [RequireComponent(typeof(SaidaDeVoz))]
    public sealed class MotorDoJogo : MonoBehaviour, IMotorDaPartida
    {
        private SaidaDeVoz _saida;

        /// <summary>Null até <see cref="LigarAsync"/> terminar.</summary>
        public MotorDeIA Motor { get; private set; }

        /// <summary>Quem lê a narração. Null se a voz falhou.</summary>
        public Locutor Locutor { get; private set; }

        public ILinguagem Llm => Motor?.Llm;
        public IReconhecimentoDeVoz Ouvido => Motor?.Ouvido;
        public float Nivel => _saida.Nivel;

        /// <summary>Leva alguns segundos: chame na tela de carregamento. Trocar de idioma é só chamar de novo.</summary>
        /// <param name="idioma">Das opções: <c>Idiomas.DoCodigo(Opcoes.Idioma)</c>.</param>
        public async Task LigarAsync(Idioma idioma, CancellationToken cancelar = default)
        {
            Desligar();
            var motor = new MotorDeIA(new ArquivosDeIA(), idioma, Path.Combine(Application.persistentDataPath, "servidores"));
            using (var parar = CancellationTokenSource.CreateLinkedTokenSource(cancelar, destroyCancellationToken))
                await motor.LigarAsync(parar.Token);

            if (this == null)
            {
                motor.Dispose();
                throw new OperationCanceledException();
            }
            if (motor.ErroDaVoz != null) Debug.LogWarning("Sem voz da IA: " + motor.ErroDaVoz.Message);
            if (motor.ErroDoOuvido != null) Debug.LogWarning("Sem reconhecimento de voz: " + motor.ErroDoOuvido.Message);
            Motor = motor;
            Locutor = motor.Voz == null ? null : new Locutor(motor.Voz, _saida);
        }

        public Conversa NovaConversa(Interprete interprete)
        {
            if (Motor == null) throw new InvalidOperationException("Chame LigarAsync antes.");
            return new Conversa(Motor.Llm, interprete, Locutor);
        }

        public void Desligar()
        {
            Motor?.Dispose();
            Motor = null;
            Locutor = null;
        }

        private void Awake() => _saida = GetComponent<SaidaDeVoz>();

        private void OnDestroy() => Desligar();
    }
}
