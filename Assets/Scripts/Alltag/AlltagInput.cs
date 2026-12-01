using System.Collections.Generic;
using UnityEngine;
#if ENABLE_INPUT_SYSTEM
using UnityEngine.InputSystem;
#endif

namespace Deutschland.Alltag
{
    /// <summary>
    /// Tasten und Maus für die Alltags-Systeme, für altes und neues Input System.
    /// Eigene Klasse, damit InputReader für die Alltags-Tasten nicht wachsen muss.
    /// Tastennamen wie bei KeyCode: "Tab", "G", "Space", "Return", "Escape", "LeftArrow", "Alpha1".
    /// </summary>
    public static class AlltagInput
    {
#if ENABLE_INPUT_SYSTEM
        static readonly Dictionary<string, Key> _keys = new Dictionary<string, Key>();

        static bool TryKey(string name, out Key key)
        {
            if (_keys.TryGetValue(name, out key)) return key != Key.None;
            string n = name == "Return" ? "Enter" : name.StartsWith("Alpha") ? "Digit" + name.Substring(5) : name;
            if (!System.Enum.TryParse(n, out key)) key = Key.None;
            _keys[name] = key;
            return key != Key.None;
        }

        public static bool Down(string name)
        {
            var k = Keyboard.current;
            return k != null && TryKey(name, out var key) && k[key].wasPressedThisFrame;
        }

        public static bool Held(string name)
        {
            var k = Keyboard.current;
            return k != null && TryKey(name, out var key) && k[key].isPressed;
        }

        public static bool MouseDown => Mouse.current != null && Mouse.current.leftButton.wasPressedThisFrame;
        public static bool MouseHeld => Mouse.current != null && Mouse.current.leftButton.isPressed;
        public static Vector2 MousePosition => Mouse.current != null ? Mouse.current.position.ReadValue() : Vector2.zero;
#else
        static readonly Dictionary<string, KeyCode> _keys = new Dictionary<string, KeyCode>();

        static bool TryKey(string name, out KeyCode key)
        {
            if (_keys.TryGetValue(name, out key)) return key != KeyCode.None;
            if (!System.Enum.TryParse(name, out key)) key = KeyCode.None;
            _keys[name] = key;
            return key != KeyCode.None;
        }

        public static bool Down(string name) => TryKey(name, out var key) && Input.GetKeyDown(key);
        public static bool Held(string name) => TryKey(name, out var key) && Input.GetKey(key);
        public static bool MouseDown => Input.GetMouseButtonDown(0);
        public static bool MouseHeld => Input.GetMouseButton(0);
        public static Vector2 MousePosition => Input.mousePosition;
#endif
    }
}
