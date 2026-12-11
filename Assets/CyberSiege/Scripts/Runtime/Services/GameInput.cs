using UnityEngine;
using UnityEngine.InputSystem;

namespace CyberSiege
{
    /// <summary>
    /// Gameplay input defined in code with the Input System package (Unity 6 default):
    /// WASD + arrow keys (normalized, so diagonals are not faster), E to inspect.
    /// UI keys (Enter/Space/Tab/Esc) are handled by UIKeyboardRouter.
    /// </summary>
    public static class GameInput
    {
        static InputAction move;
        static InputAction interact;

        public static Vector2 Move
        {
            get
            {
                Ensure();
                var v = move.ReadValue<Vector2>();
                return v.sqrMagnitude > 1f ? v.normalized : v;
            }
        }

        public static bool InteractPressed
        {
            get
            {
                Ensure();
                return interact.WasPressedThisFrame();
            }
        }

        static void Ensure()
        {
            if (move != null) return;
            move = new InputAction("Move", InputActionType.Value, expectedControlType: "Vector2");
            move.AddCompositeBinding("2DVector(mode=2)")
                .With("Up", "<Keyboard>/w")
                .With("Down", "<Keyboard>/s")
                .With("Left", "<Keyboard>/a")
                .With("Right", "<Keyboard>/d");
            move.AddCompositeBinding("2DVector(mode=2)")
                .With("Up", "<Keyboard>/upArrow")
                .With("Down", "<Keyboard>/downArrow")
                .With("Left", "<Keyboard>/leftArrow")
                .With("Right", "<Keyboard>/rightArrow");
            move.AddBinding("<Gamepad>/leftStick");
            move.Enable();

            interact = new InputAction("Interact", InputActionType.Button, "<Keyboard>/e");
            interact.AddBinding("<Gamepad>/buttonWest");
            interact.Enable();
        }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void ResetStatics()
        {
            move?.Dispose();
            interact?.Dispose();
            move = null;
            interact = null;
        }
    }
}
