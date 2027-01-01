using System;
using UnityEngine;
#if ENABLE_INPUT_SYSTEM
using UnityEngine.InputSystem;
using BindingKey = UnityEngine.InputSystem.Key;
#else
using BindingKey = UnityEngine.KeyCode;
#endif

namespace Deutschland.Core
{
    internal enum GameKey
    {
        Forward, Left, Backward, Right, Sprint, Jump, Interact, Refuel, BreakdownHelp,
        Horn, Quests, Map, Factions, Property, PayFines, Vape, Photo, Save, Load, Radio
    }

    internal static class KeyBindings
    {
        static readonly BindingKey[] Defaults =
        {
            BindingKey.W, BindingKey.A, BindingKey.S, BindingKey.D, BindingKey.LeftShift,
            BindingKey.Space, BindingKey.E, BindingKey.T, BindingKey.R, BindingKey.H,
            BindingKey.Q, BindingKey.M, BindingKey.F, BindingKey.B, BindingKey.P,
            BindingKey.V, BindingKey.C, BindingKey.F5, BindingKey.F9, BindingKey.N
        };

#if !ENABLE_INPUT_SYSTEM
        static readonly BindingKey[] KeyboardKeys = (BindingKey[])Enum.GetValues(typeof(BindingKey));
#endif
        static readonly BindingKey[] Bindings = Load();
        internal static event Action Changed;
        internal static bool Capturing { get; set; }
        internal static int CaptureEndedFrame { get; set; } = -1;
        internal static bool SuppressInput => Capturing || CaptureEndedFrame == Time.frameCount;

        static string Pref(GameKey action) => "steuerung.taste." + action;
        static BindingKey Get(GameKey action) => Bindings[(int)action];

        static BindingKey[] Load()
        {
            var keys = (BindingKey[])Defaults.Clone();
            for (int i = 0; i < keys.Length; i++)
            {
                string saved = PlayerPrefs.GetString(Pref((GameKey)i));
                if (Enum.TryParse(saved, out BindingKey key) && Enum.IsDefined(typeof(BindingKey), key) && IsAssignable((GameKey)i, key))
                    keys[i] = key;
            }
            return keys;
        }

        static bool IsAssignable(GameKey action, BindingKey key)
        {
            // Menünavigation und fest belegte Tastenkürzel müssen erreichbar bleiben.
#if ENABLE_INPUT_SYSTEM
            bool digit = key >= BindingKey.Digit1 && key <= BindingKey.Digit9 ||
                         key >= BindingKey.Numpad1 && key <= BindingKey.Numpad9;
            if (key == BindingKey.Enter || key == BindingKey.NumpadEnter) return false;
#else
            bool digit = key >= BindingKey.Alpha1 && key <= BindingKey.Alpha9 ||
                         key >= BindingKey.Keypad1 && key <= BindingKey.Keypad9;
            if (key >= BindingKey.Mouse0 || key == BindingKey.Return || key == BindingKey.KeypadEnter) return false;
#endif
            return !digit && (key != BindingKey.Space || action == GameKey.Jump) && key != BindingKey.None && key != BindingKey.Escape &&
                   key != BindingKey.Backspace && key != BindingKey.Tab && key != BindingKey.F8 &&
                   key != BindingKey.LeftAlt && key != BindingKey.RightShift && key != BindingKey.G &&
                   key != BindingKey.UpArrow && key != BindingKey.DownArrow &&
                   key != BindingKey.LeftArrow && key != BindingKey.RightArrow;
        }

        internal static bool TryRead(out BindingKey key)
        {
#if ENABLE_INPUT_SYSTEM
            if (Keyboard.current != null)
                foreach (var control in Keyboard.current.allKeys)
                    if (!control.synthetic && control.wasPressedThisFrame)
                    {
                        key = control.keyCode;
                        return true;
                    }
#else
            foreach (var candidate in KeyboardKeys)
                if (candidate > BindingKey.None && candidate < BindingKey.Mouse0 && Input.GetKeyDown(candidate))
                {
                    key = candidate;
                    return true;
                }
#endif
            key = BindingKey.None;
            return false;
        }

        internal static bool IsCancelKey(BindingKey key) => key == BindingKey.Escape;

        internal static string Assign(GameKey action, BindingKey key)
        {
            if (!IsAssignable(action, key)) return "Diese Taste gehört zu einer festen Funktion.";
            int used = Array.IndexOf(Bindings, key);
            if (used >= 0 && used != (int)action) return "Diese Taste ist schon belegt.";

            Bindings[(int)action] = key;
            if (key == Defaults[(int)action])
                PlayerPrefs.DeleteKey(Pref(action));
            else
                PlayerPrefs.SetString(Pref(action), key.ToString());
            PlayerPrefs.Save();
            Changed?.Invoke();
            return null;
        }

        internal static void Reset()
        {
            for (int i = 0; i < Defaults.Length; i++)
            {
                Bindings[i] = Defaults[i];
                PlayerPrefs.DeleteKey(Pref((GameKey)i));
            }
            PlayerPrefs.Save();
            Changed?.Invoke();
        }

        internal static string Label(GameKey action)
        {
            var key = Get(action);
            switch (key)
            {
                case BindingKey.Space: return "Leertaste";
                case BindingKey.LeftShift: return "Umschalt";
#if ENABLE_INPUT_SYSTEM
                case BindingKey.LeftCtrl: return "Strg links";
                case BindingKey.RightCtrl: return "Strg rechts";
#else
                case BindingKey.LeftControl: return "Strg links";
                case BindingKey.RightControl: return "Strg rechts";
#endif
                case BindingKey.Delete: return "Entf";
            }
#if ENABLE_INPUT_SYSTEM
            string label = Keyboard.current?[key]?.displayName ?? key.ToString();
            switch (label)
            {
                case "[": return "Klammer links";
                case "]": return "Klammer rechts";
                case "<": return "Kleiner als";
                case ">": return "Größer als";
                default: return label;
            }
#else
            return key.ToString();
#endif
        }

        internal static bool Pressed(GameKey action) =>
#if ENABLE_INPUT_SYSTEM
            Keyboard.current?[Get(action)].wasPressedThisFrame == true;
#else
            Input.GetKeyDown(Get(action));
#endif

        internal static bool Held(GameKey action) =>
#if ENABLE_INPUT_SYSTEM
            Keyboard.current?[Get(action)].isPressed == true;
#else
            Input.GetKey(Get(action));
#endif
    }
}
