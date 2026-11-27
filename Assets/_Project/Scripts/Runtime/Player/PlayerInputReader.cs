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

            _jump = new InputAction("Jump", InputActionType.Button);
            _jump.AddBinding("<Keyboard>/space");
            _jump.AddBinding("<Keyboard>/z");
            _jump.AddBinding("<Keyboard>/w");
            _jump.AddBinding("<Keyboard>/upArrow");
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
        public bool JumpPressedThisFrame => _jump.WasPressedThisFrame();
        public bool JumpHeld => _jump.IsPressed();
        public bool DashPressedThisFrame => _dash.WasPressedThisFrame();

        public void Enable() { _move.Enable(); _jump.Enable(); _dash.Enable(); }
        public void Disable() { _move.Disable(); _jump.Disable(); _dash.Disable(); }

        public void Dispose()
        {
            _move.Dispose();
            _jump.Dispose();
            _dash.Dispose();
        }
    }
}
