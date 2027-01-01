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
    /// Tastatur: WASD/Pfeile, Shift, E, Leertaste, 1-8, Enter, Esc, F5, F9, P, Q.
    /// Im Auto: WASD fahren, Leertaste Handbremse, E aussteigen, T tanken, R Pannenhilfe, N Radio.
    /// </summary>
    public static class InputReader
    {
        /// <summary>True, solange in ein Textfeld getippt wird. Dann lösen Tasten keine Spielaktionen aus.</summary>
        public static bool Typing
        {
            get
            {
                if (KeyBindings.SuppressInput) return true;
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
                if (KeyBindings.SuppressInput) return Vector2.zero;
#if ENABLE_INPUT_SYSTEM
                var keyboard = Keyboard.current;
                Vector2 v = Gamepad.current?.leftStick.ReadValue() ?? Vector2.zero;
                if (KeyBindings.Held(GameKey.Left) || keyboard?.leftArrowKey.isPressed == true) v.x -= 1;
                if (KeyBindings.Held(GameKey.Right) || keyboard?.rightArrowKey.isPressed == true) v.x += 1;
                if (KeyBindings.Held(GameKey.Backward) || keyboard?.downArrowKey.isPressed == true) v.y -= 1;
                if (KeyBindings.Held(GameKey.Forward) || keyboard?.upArrowKey.isPressed == true) v.y += 1;
#else
                Vector2 v = new Vector2(Input.GetAxisRaw("GamepadHorizontal"), Input.GetAxisRaw("GamepadVertical"));
                if (KeyBindings.Held(GameKey.Left) || Input.GetKey(KeyCode.LeftArrow)) v.x -= 1;
                if (KeyBindings.Held(GameKey.Right) || Input.GetKey(KeyCode.RightArrow)) v.x += 1;
                if (KeyBindings.Held(GameKey.Backward) || Input.GetKey(KeyCode.DownArrow)) v.y -= 1;
                if (KeyBindings.Held(GameKey.Forward) || Input.GetKey(KeyCode.UpArrow)) v.y += 1;
#endif
                return Vector2.ClampMagnitude(v, 1f);
            }
        }

        public static Vector2 OrbitDelta
        {
            get
            {
#if ENABLE_INPUT_SYSTEM
                return Mouse.current != null ? Mouse.current.delta.ReadValue() : Vector2.zero;
#else
                return new Vector2(Input.GetAxisRaw("Mouse X"), Input.GetAxisRaw("Mouse Y")) * 12f;
#endif
            }
        }

        public static bool SprintHeld =>
            !KeyBindings.SuppressInput && (KeyBindings.Held(GameKey.Sprint)
#if ENABLE_INPUT_SYSTEM
                || Gamepad.current?.leftStickButton.isPressed == true
#endif
            );

        public static bool VehicleBoostHeld =>
            !Typing && (KeyBindings.Held(GameKey.Sprint)
#if ENABLE_INPUT_SYSTEM
                || Keyboard.current?.rightShiftKey.isPressed == true
#else
                || Input.GetKey(KeyCode.RightShift)
#endif
            );

        public static bool QuestPhotoPressed => !Typing && KeyBindings.Pressed(GameKey.Photo);

        public static bool JumpPressed =>
            !Typing && (KeyBindings.Pressed(GameKey.Jump)
#if ENABLE_INPUT_SYSTEM
                || Gamepad.current?.buttonWest.wasPressedThisFrame == true
#endif
            );

        public static bool InteractPressed =>
            !Typing && (KeyBindings.Pressed(GameKey.Interact)
#if ENABLE_INPUT_SYSTEM
                || Gamepad.current?.buttonSouth.wasPressedThisFrame == true
#endif
            );

        public static bool AdvancePressed =>
            !Typing && (KeyBindings.Pressed(GameKey.Interact) || KeyBindings.Pressed(GameKey.Jump)
#if ENABLE_INPUT_SYSTEM
                || Keyboard.current?.enterKey.wasPressedThisFrame == true
                || Gamepad.current?.buttonSouth.wasPressedThisFrame == true
#else
                || Input.GetKeyDown(KeyCode.Return)
#endif
            );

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

        public static bool SavePressed => !Typing && KeyBindings.Pressed(GameKey.Save);

        public static bool LoadPressed => !Typing && KeyBindings.Pressed(GameKey.Load);

        /// <summary>P: offene Bußgelder bezahlen.</summary>
        public static bool PayFinesPressed => !Typing && KeyBindings.Pressed(GameKey.PayFines);

        /// <summary>T: an der Tankstelle volltanken.</summary>
        public static bool RefuelPressed => !Typing && KeyBindings.Pressed(GameKey.Refuel);

        /// <summary>R: Pannenhilfe rufen, wenn der Tank leer ist.</summary>
        public static bool BreakdownHelpPressed => !Typing && KeyBindings.Pressed(GameKey.BreakdownHelp);

        /// <summary>H: hupen (im Auto).</summary>
        public static bool HornPressed => !Typing && KeyBindings.Pressed(GameKey.Horn);

        /// <summary>N: Autoradio an und aus (im Auto).</summary>
        public static bool RadioPressed => !Typing && KeyBindings.Pressed(GameKey.Radio);

        /// <summary>Q: Questübersicht öffnen oder schließen.</summary>
        public static bool ToggleQuestsPressed => !Typing && KeyBindings.Pressed(GameKey.Quests);

        public static float ScrollWheel =>
#if ENABLE_INPUT_SYSTEM
            Mouse.current?.scroll.ReadValue().y ?? 0f;
#else
            Input.mouseScrollDelta.y;
#endif

        public static bool MapPointerHeld =>
#if ENABLE_INPUT_SYSTEM
            Keyboard.current?.leftAltKey.isPressed == true;
#else
            Input.GetKey(KeyCode.LeftAlt);
#endif

        /// <summary>M: Stadtkarte öffnen und schließen.</summary>
        public static bool MapPressed => !Typing && KeyBindings.Pressed(GameKey.Map);

        /// <summary>F: Fraktionsübersicht.</summary>
        public static bool FactionsPressed => !Typing && KeyBindings.Pressed(GameKey.Factions);

        /// <summary>B: Besitzübersicht (Immobilien, Unternehmen).</summary>
        public static bool BesitzPressed => !Typing && KeyBindings.Pressed(GameKey.Property);

        /// <summary>V: einen Zug von der Vape nehmen (wenn man eine hat).</summary>
        /// <summary>F8: Fehler melden.</summary>
        public static bool BugReportPressed => KeyDown(
#if ENABLE_INPUT_SYSTEM
            Key.F8
#else
            KeyCode.F8
#endif
        );

        public static bool VapePressed => !Typing && KeyBindings.Pressed(GameKey.Vape);

        public static bool EscapePressed =>
#if ENABLE_INPUT_SYSTEM
            KeyDown(Key.Escape);
#else
            KeyDown(KeyCode.Escape);
#endif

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

        public static bool HandbrakeHeld =>
            !KeyBindings.SuppressInput && (KeyBindings.Held(GameKey.Jump)
#if ENABLE_INPUT_SYSTEM
                || Gamepad.current?.buttonEast.isPressed == true
#endif
            );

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
