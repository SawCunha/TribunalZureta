using System;
using UnityEngine.InputSystem;

namespace TribunalZureta.Testes
{
    /// <summary>Teclado e controle de mentira. Os testes rodam sem janela em foco, e o Input System ignoraria os botões.</summary>
    public sealed class BotoesFalsos : IDisposable
    {
        private readonly InputSettings.BackgroundBehavior _semFoco = InputSystem.settings.backgroundBehavior;
        private readonly InputSettings.EditorInputBehaviorInPlayMode _noEditor = InputSystem.settings.editorInputBehaviorInPlayMode;

        public BotoesFalsos()
        {
            InputSystem.settings.backgroundBehavior = InputSettings.BackgroundBehavior.IgnoreFocus;
            InputSystem.settings.editorInputBehaviorInPlayMode = InputSettings.EditorInputBehaviorInPlayMode.AllDeviceInputAlwaysGoesToGameView;
            Teclado = InputSystem.AddDevice<Keyboard>();
            Controle = InputSystem.AddDevice<Gamepad>();
            Teclado.MakeCurrent();
            Controle.MakeCurrent();
        }

        public Keyboard Teclado { get; }
        public Gamepad Controle { get; }

        public void Dispose()
        {
            InputSystem.RemoveDevice(Teclado);
            InputSystem.RemoveDevice(Controle);
            InputSystem.settings.backgroundBehavior = _semFoco;
            InputSystem.settings.editorInputBehaviorInPlayMode = _noEditor;
        }
    }
}
