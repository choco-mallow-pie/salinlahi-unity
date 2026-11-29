using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;

namespace Salinlahi.Core
{
    /// Code-defined Input System actions (no asset to keep in sync). Mouse/keyboard and gamepad.
    /// "Act" is the single verb of the piece: look, then hold.
    public static class GameInput
    {
        public static InputAction Look, Act, Pause, FocusNext, FocusPrev, ToggleStance, SkipCue, Navigate, Submit, Cancel;
        static bool _made;

        public static void Ensure()
        {
            if (_made) return;
            _made = true;
            Look = new InputAction("Look", InputActionType.Value);
            Look.AddBinding("<Mouse>/delta");
            Look.AddBinding("<Gamepad>/rightStick").WithProcessor("scaleVector2(x=12,y=12)");
            Look.AddCompositeBinding("2DVector").With("Up", "<Keyboard>/upArrow").With("Down", "<Keyboard>/downArrow")
                .With("Left", "<Keyboard>/leftArrow").With("Right", "<Keyboard>/rightArrow");

            Act = new InputAction("Act", InputActionType.Button);
            Act.AddBinding("<Mouse>/leftButton");
            Act.AddBinding("<Keyboard>/space");
            Act.AddBinding("<Keyboard>/e");
            Act.AddBinding("<Keyboard>/enter");
            Act.AddBinding("<Gamepad>/buttonSouth");
            Act.AddBinding("<Gamepad>/rightTrigger");

            Pause = new InputAction("Pause", InputActionType.Button);
            Pause.AddBinding("<Keyboard>/escape");
            Pause.AddBinding("<Keyboard>/p");
            Pause.AddBinding("<Gamepad>/start");

            FocusNext = new InputAction("FocusNext", InputActionType.Button);
            FocusNext.AddBinding("<Keyboard>/tab");
            FocusNext.AddBinding("<Gamepad>/rightShoulder");
            FocusPrev = new InputAction("FocusPrev", InputActionType.Button);
            FocusPrev.AddBinding("<Keyboard>/q");
            FocusPrev.AddBinding("<Gamepad>/leftShoulder");

            ToggleStance = new InputAction("ToggleStance", InputActionType.Button);
            ToggleStance.AddBinding("<Keyboard>/g");
            ToggleStance.AddBinding("<Gamepad>/buttonNorth");

            SkipCue = new InputAction("SkipCue", InputActionType.Button);
            SkipCue.AddBinding("<Keyboard>/backspace");
            SkipCue.AddBinding("<Gamepad>/buttonEast");

            Navigate = new InputAction("Navigate", InputActionType.Value);
            Navigate.AddCompositeBinding("2DVector").With("Up", "<Keyboard>/upArrow").With("Down", "<Keyboard>/downArrow")
                .With("Left", "<Keyboard>/leftArrow").With("Right", "<Keyboard>/rightArrow");
            Navigate.AddBinding("<Gamepad>/leftStick");
            Navigate.AddBinding("<Gamepad>/dpad");
            Submit = new InputAction("Submit", InputActionType.Button);
            Submit.AddBinding("<Keyboard>/enter");
            Submit.AddBinding("<Keyboard>/space");
            Submit.AddBinding("<Gamepad>/buttonSouth");
            Cancel = new InputAction("Cancel", InputActionType.Button);
            Cancel.AddBinding("<Keyboard>/escape");
            Cancel.AddBinding("<Gamepad>/buttonEast");

            foreach (var a in All) a.Enable();
        }

        public static IEnumerable<InputAction> All => new[] { Look, Act, Pause, FocusNext, FocusPrev, ToggleStance, SkipCue, Navigate, Submit, Cancel };

        public static bool MouseLookActive => Mouse.current != null && Cursor.lockState == CursorLockMode.Locked;
    }

    /// Reasons that block starting a hold. Looking is always free (screenplay §2: the ring).
    public static class InputGate
    {
        static readonly HashSet<string> _blocks = new HashSet<string>();
        public static bool HoldBlocked => _blocks.Count > 0;
        public static bool LookBlocked => _blocks.Contains("transition") || _blocks.Contains("menu") || _blocks.Contains("cinematic");
        public static void Block(string reason) => _blocks.Add(reason);
        public static void Unblock(string reason) => _blocks.Remove(reason);
        public static bool Has(string reason) => _blocks.Contains(reason);
        public static void Clear() => _blocks.Clear();
        public static string Describe() => string.Join(",", _blocks);
    }
}
