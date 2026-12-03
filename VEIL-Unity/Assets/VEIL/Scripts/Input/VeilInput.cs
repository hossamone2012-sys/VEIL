using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;

namespace VEIL.Input
{
    /// <summary>
    /// Static input facade over the Input System. Loads Controls.inputactions at runtime
    /// (no generated class dependency), supports gamepad, keyboard and touch overlays.
    /// </summary>
    public static class VeilInput
    {
        private const string AssetJsonPath = "Controls";

        private static InputActionAsset _asset;
        private static InputActionMap _gameplay;
        private static bool _initialized;

        public static Vector2 Move { get; private set; }
        public static bool JumpPressed { get; private set; }
        public static bool JumpHeld { get; private set; }
        public static bool AttackPressed { get; private set; }
        public static bool DashPressed { get; private set; }
        public static bool InteractPressed { get; private set; }
        public static bool PausePressed { get; private set; }
        public static bool AbilityPressed { get; private set; }

        public static void Initialize()
        {
            if (_initialized) return;
            var text = Resources.Load<TextAsset>(AssetJsonPath);
            if (text == null)
            {
                Debug.LogError($"VeilInput: Controls asset not found at Resources/{AssetJsonPath}");
                return;
            }
            _asset = InputActionAsset.FromJson(text.text);
            _gameplay = _asset.FindActionMap("Gameplay", true);
            _gameplay.Enable();
            _initialized = true;
        }

        public static void Tick()
        {
            if (!_initialized) Initialize();
            if (!_initialized) return;
            Move = _gameplay.FindAction("move").ReadValue<Vector2>();
            JumpPressed = _gameplay.FindAction("jump").WasPressedThisFrame();
            JumpHeld = _gameplay.FindAction("jump").IsPressed();
            AttackPressed = _gameplay.FindAction("attack").WasPressedThisFrame();
            DashPressed = _gameplay.FindAction("dash").WasPressedThisFrame();
            InteractPressed = _gameplay.FindAction("interact").WasPressedThisFrame();
            PausePressed = _gameplay.FindAction("pause").WasPressedThisFrame();
            AbilityPressed = _gameplay.FindAction("ability").WasPressedThisFrame();

            if (!_touchEnabled) return;
            Move = Vector2.ClampMagnitude(Move + _touchMove, 1f);
            if (_touchHeld.Contains("jump")) JumpHeld = true;
            if (_touchPresses.Remove("jump")) JumpPressed = true;
            if (_touchPresses.Remove("attack")) AttackPressed = true;
            if (_touchPresses.Remove("dash")) DashPressed = true;
            if (_touchPresses.Remove("ability")) AbilityPressed = true;
            if (_touchPresses.Remove("interact")) InteractPressed = true;
        }

        private static bool _touchEnabled;
        private static Vector2 _touchMove;
        private static readonly HashSet<string> _touchPresses = new HashSet<string>();
        private static readonly HashSet<string> _touchHeld = new HashSet<string>();

        /// <summary>Activates touch-overlay injection (called by TouchControls).</summary>
        public static void EnableTouchInjection() => _touchEnabled = true;

        /// <summary>Per-frame analog move and held-jump from the touch overlay.</summary>
        public static void PushTouchFrame(Vector2 move, bool jumpHeld)
        {
            _touchMove = move;
            if (jumpHeld) _touchHeld.Add("jump");
            else _touchHeld.Remove("jump");
        }

        /// <summary>One-shot button press from the touch overlay.</summary>
        public static void PushTouchPress(string action) => _touchPresses.Add(action);

        public static void Shutdown()
        {
            if (_gameplay != null) _gameplay.Disable();
            _initialized = false;
        }
    }
}
