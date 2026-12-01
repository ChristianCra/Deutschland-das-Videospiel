using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;
#if ENABLE_INPUT_SYSTEM
using UnityEngine.InputSystem;
#endif

namespace Deutschland.Core
{
    /// <summary>
    /// Kleine Eingabe-Schicht. Nutzt das neue Input System, wenn es aktiv ist,
    /// sonst den alten Input Manager. So läuft das Projekt mit beiden Einstellungen.
    /// Tastatur: WASD/Pfeile, Shift, E, Leertaste, 1-8, Enter, Esc, F5, F9, P.
    /// Im Auto: WASD fahren, Leertaste Handbremse, E aussteigen, T tanken, R Pannenhilfe.
    /// </summary>
    public static class InputReader
    {
        /// <summary>True, solange in ein Textfeld getippt wird. Dann lösen Tasten keine Spielaktionen aus.</summary>
        public static bool Typing
        {
            get
            {
                var es = EventSystem.current;
                var go = es != null ? es.currentSelectedGameObject : null;
                var field = go != null ? go.GetComponent<InputField>() : null;
                return field != null && field.isFocused;
            }
        }

        public static Vector2 Move
        {
            get
            {
#if ENABLE_INPUT_SYSTEM
                Vector2 v = Vector2.zero;
                var k = Keyboard.current;
                if (k != null)
                {
                    if (k.aKey.isPressed || k.leftArrowKey.isPressed) v.x -= 1;
                    if (k.dKey.isPressed || k.rightArrowKey.isPressed) v.x += 1;
                    if (k.sKey.isPressed || k.downArrowKey.isPressed) v.y -= 1;
                    if (k.wKey.isPressed || k.upArrowKey.isPressed) v.y += 1;
                }
                var g = Gamepad.current;
                if (g != null) v += g.leftStick.ReadValue();
                return Vector2.ClampMagnitude(v, 1f);
#else
                return Vector2.ClampMagnitude(new Vector2(Input.GetAxisRaw("Horizontal"), Input.GetAxisRaw("Vertical")), 1f);
#endif
            }
        }

        public static bool SprintHeld
        {
            get
            {
#if ENABLE_INPUT_SYSTEM
                var k = Keyboard.current;
                var g = Gamepad.current;
                return (k != null && k.leftShiftKey.isPressed) || (g != null && g.leftStickButton.isPressed);
#else
                return Input.GetKey(KeyCode.LeftShift);
#endif
            }
        }

        /// <summary>E oder Gamepad-A: interagieren.</summary>
        public static bool InteractPressed
        {
            get
            {
                if (Typing) return false;
#if ENABLE_INPUT_SYSTEM
                var k = Keyboard.current;
                var g = Gamepad.current;
                return (k != null && k.eKey.wasPressedThisFrame) || (g != null && g.buttonSouth.wasPressedThisFrame);
#else
                return Input.GetKeyDown(KeyCode.E);
#endif
            }
        }

        /// <summary>E, Leertaste, Enter oder Gamepad-A: Dialog weiter.</summary>
        public static bool AdvancePressed
        {
            get
            {
                if (Typing) return false;
#if ENABLE_INPUT_SYSTEM
                var k = Keyboard.current;
                var g = Gamepad.current;
                return (k != null && (k.eKey.wasPressedThisFrame || k.spaceKey.wasPressedThisFrame || k.enterKey.wasPressedThisFrame))
                       || (g != null && g.buttonSouth.wasPressedThisFrame);
#else
                return Input.GetKeyDown(KeyCode.E) || Input.GetKeyDown(KeyCode.Space) || Input.GetKeyDown(KeyCode.Return);
#endif
            }
        }

        public static bool ConfirmPressed
        {
            get
            {
                if (Typing) return false;
#if ENABLE_INPUT_SYSTEM
                var k = Keyboard.current;
                var g = Gamepad.current;
                return (k != null && (k.enterKey.wasPressedThisFrame || k.spaceKey.wasPressedThisFrame)) || (g != null && g.buttonSouth.wasPressedThisFrame);
#else
                return Input.GetKeyDown(KeyCode.Return) || Input.GetKeyDown(KeyCode.Space);
#endif
            }
        }

        /// <summary>-1 links, +1 rechts, 0 nichts (für Auswahlmenüs).</summary>
        public static int HorizontalStep
        {
            get
            {
                if (Typing) return 0;
#if ENABLE_INPUT_SYSTEM
                var k = Keyboard.current;
                var g = Gamepad.current;
                if ((k != null && (k.leftArrowKey.wasPressedThisFrame || k.aKey.wasPressedThisFrame)) || (g != null && g.dpad.left.wasPressedThisFrame)) return -1;
                if ((k != null && (k.rightArrowKey.wasPressedThisFrame || k.dKey.wasPressedThisFrame)) || (g != null && g.dpad.right.wasPressedThisFrame)) return 1;
                return 0;
#else
                if (Input.GetKeyDown(KeyCode.LeftArrow) || Input.GetKeyDown(KeyCode.A)) return -1;
                if (Input.GetKeyDown(KeyCode.RightArrow) || Input.GetKeyDown(KeyCode.D)) return 1;
                return 0;
#endif
            }
        }

        /// <summary>-1 hoch, +1 runter, 0 nichts (für Listen).</summary>
        public static int VerticalStep
        {
            get
            {
                if (Typing) return 0;
#if ENABLE_INPUT_SYSTEM
                var k = Keyboard.current;
                var g = Gamepad.current;
                if ((k != null && (k.upArrowKey.wasPressedThisFrame || k.wKey.wasPressedThisFrame)) || (g != null && g.dpad.up.wasPressedThisFrame)) return -1;
                if ((k != null && (k.downArrowKey.wasPressedThisFrame || k.sKey.wasPressedThisFrame)) || (g != null && g.dpad.down.wasPressedThisFrame)) return 1;
                return 0;
#else
                if (Input.GetKeyDown(KeyCode.UpArrow) || Input.GetKeyDown(KeyCode.W)) return -1;
                if (Input.GetKeyDown(KeyCode.DownArrow) || Input.GetKeyDown(KeyCode.S)) return 1;
                return 0;
#endif
            }
        }

        /// <summary>Zifferntaste 1-9, die in diesem Frame gedrückt wurde, sonst 0.</summary>
        public static int NumberPressed
        {
            get
            {
                for (int i = 1; i <= 9; i++)
                    if (DigitDown(i)) return i;
                return 0;
            }
        }

        static bool DigitDown(int digit)
        {
            if (Typing) return false;
#if ENABLE_INPUT_SYSTEM
            var k = Keyboard.current;
            if (k == null) return false;
            Key key = (Key)((int)Key.Digit1 + digit - 1);
            Key numpad = (Key)((int)Key.Numpad1 + digit - 1);
            return k[key].wasPressedThisFrame || k[numpad].wasPressedThisFrame;
#else
            return Input.GetKeyDown(KeyCode.Alpha0 + digit) || Input.GetKeyDown(KeyCode.Keypad0 + digit);
#endif
        }

        public static bool SavePressed => KeyDown(
#if ENABLE_INPUT_SYSTEM
            Key.F5
#else
            KeyCode.F5
#endif
        );

        public static bool LoadPressed => KeyDown(
#if ENABLE_INPUT_SYSTEM
            Key.F9
#else
            KeyCode.F9
#endif
        );

        /// <summary>P: offene Bußgelder bezahlen.</summary>
        public static bool PayFinesPressed => KeyDown(
#if ENABLE_INPUT_SYSTEM
            Key.P
#else
            KeyCode.P
#endif
        );

        /// <summary>T: an der Tankstelle volltanken.</summary>
        public static bool RefuelPressed => KeyDown(
#if ENABLE_INPUT_SYSTEM
            Key.T
#else
            KeyCode.T
#endif
        );

        /// <summary>R: Pannenhilfe rufen, wenn der Tank leer ist.</summary>
        public static bool BreakdownHelpPressed => KeyDown(
#if ENABLE_INPUT_SYSTEM
            Key.R
#else
            KeyCode.R
#endif
        );

        /// <summary>H: hupen (im Auto).</summary>
        public static bool HornPressed => KeyDown(
#if ENABLE_INPUT_SYSTEM
            Key.H
#else
            KeyCode.H
#endif
        );

        /// <summary>M: Stadtkarte öffnen und schließen.</summary>
        public static bool MapPressed => KeyDown(
#if ENABLE_INPUT_SYSTEM
            Key.M
#else
            KeyCode.M
#endif
        );

        /// <summary>F: Fraktionsübersicht.</summary>
        public static bool FactionsPressed => KeyDown(
#if ENABLE_INPUT_SYSTEM
            Key.F
#else
            KeyCode.F
#endif
        );

        /// <summary>B: Besitzübersicht (Immobilien, Unternehmen).</summary>
        public static bool BesitzPressed => KeyDown(
#if ENABLE_INPUT_SYSTEM
            Key.B
#else
            KeyCode.B
#endif
        );

        /// <summary>V: einen Zug von der Vape nehmen (wenn man eine hat).</summary>
        /// <summary>F8: Fehler melden.</summary>
        public static bool BugReportPressed => KeyDown(
#if ENABLE_INPUT_SYSTEM
            Key.F8
#else
            KeyCode.F8
#endif
        );

        public static bool VapePressed => KeyDown(
#if ENABLE_INPUT_SYSTEM
            Key.V
#else
            KeyCode.V
#endif
        );

        /// <summary>Esc oder Gamepad-Start: Pausenmenü.</summary>
        public static bool PausePressed
        {
            get
            {
                if (Typing) return false;
#if ENABLE_INPUT_SYSTEM
                var k = Keyboard.current;
                var g = Gamepad.current;
                return (k != null && k.escapeKey.wasPressedThisFrame) || (g != null && g.startButton.wasPressedThisFrame);
#else
                return Input.GetKeyDown(KeyCode.Escape);
#endif
            }
        }

        /// <summary>Esc, Rücktaste oder Gamepad-B: im Menü eine Ebene zurück.</summary>
        public static bool BackPressed
        {
            get
            {
                if (Typing) return false;
#if ENABLE_INPUT_SYSTEM
                var k = Keyboard.current;
                var g = Gamepad.current;
                return (k != null && (k.escapeKey.wasPressedThisFrame || k.backspaceKey.wasPressedThisFrame)) || (g != null && g.buttonEast.wasPressedThisFrame);
#else
                return Input.GetKeyDown(KeyCode.Escape) || Input.GetKeyDown(KeyCode.Backspace);
#endif
            }
        }

        /// <summary>Leertaste oder Gamepad-B: Handbremse.</summary>
        public static bool HandbrakeHeld
        {
            get
            {
#if ENABLE_INPUT_SYSTEM
                var k = Keyboard.current;
                var g = Gamepad.current;
                return (k != null && k.spaceKey.isPressed) || (g != null && g.buttonEast.isPressed);
#else
                return Input.GetKey(KeyCode.Space);
#endif
            }
        }

#if ENABLE_INPUT_SYSTEM
        static bool KeyDown(Key key)
        {
            if (Typing) return false;
            var k = Keyboard.current;
            return k != null && k[key].wasPressedThisFrame;
        }
#else
        static bool KeyDown(KeyCode key) => !Typing && Input.GetKeyDown(key);
#endif
    }
}
