using System;
using UnityEngine.InputSystem;

namespace Game.Player
{
    /// <summary>
    /// Lecture des entrées clavier/manette. Les actions sont créées en code pour que le template
    /// fonctionne sans asset ; on pourra migrer vers un fichier .inputactions plus tard.
    /// </summary>
    public sealed class PlayerInputReader : IDisposable
    {
        readonly InputAction _move;
        readonly InputAction _vertical;
        readonly InputAction _jump;
        readonly InputAction _dash;

        public PlayerInputReader()
        {
            _move = new InputAction("Move", InputActionType.Value);
            AddAxis(_move, "<Keyboard>/q", "<Keyboard>/d");
            AddAxis(_move, "<Keyboard>/a", "<Keyboard>/d");
            AddAxis(_move, "<Keyboard>/leftArrow", "<Keyboard>/rightArrow");
            _move.AddBinding("<Gamepad>/leftStick/x");
            _move.AddBinding("<Gamepad>/dpad/x");

            // Haut/bas : sert à orienter le dash directionnel.
            _vertical = new InputAction("Vertical", InputActionType.Value);
            AddAxis(_vertical, "<Keyboard>/s", "<Keyboard>/z");
            AddAxis(_vertical, "<Keyboard>/s", "<Keyboard>/w");
            AddAxis(_vertical, "<Keyboard>/downArrow", "<Keyboard>/upArrow");
            _vertical.AddBinding("<Gamepad>/leftStick/y");
            _vertical.AddBinding("<Gamepad>/dpad/y");

            // Saut sur Espace uniquement au clavier : Haut sert à viser le dash.
            _jump = new InputAction("Jump", InputActionType.Button);
            _jump.AddBinding("<Keyboard>/space");
            _jump.AddBinding("<Gamepad>/buttonSouth");

            _dash = new InputAction("Dash", InputActionType.Button);
            _dash.AddBinding("<Keyboard>/leftShift");
            _dash.AddBinding("<Keyboard>/x");
            _dash.AddBinding("<Gamepad>/buttonWest");
            _dash.AddBinding("<Gamepad>/rightTrigger");
        }

        static void AddAxis(InputAction action, string negative, string positive) =>
            action.AddCompositeBinding("1DAxis").With("Negative", negative).With("Positive", positive);

        public float MoveX => _move.ReadValue<float>();
        public float MoveY => _vertical.ReadValue<float>();
        public bool JumpPressedThisFrame => _jump.WasPressedThisFrame();
        public bool JumpHeld => _jump.IsPressed();
        public bool DashPressedThisFrame => _dash.WasPressedThisFrame();

        public void Enable() { _move.Enable(); _vertical.Enable(); _jump.Enable(); _dash.Enable(); }
        public void Disable() { _move.Disable(); _vertical.Disable(); _jump.Disable(); _dash.Disable(); }

        public void Dispose()
        {
            _move.Dispose();
            _vertical.Dispose();
            _jump.Dispose();
            _dash.Dispose();
        }
    }
}
