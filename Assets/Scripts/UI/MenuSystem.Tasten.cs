using Deutschland.Core;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace Deutschland.UI
{
    public partial class MenuSystem
    {
        static readonly (GameKey action, string label)[] Controls =
        {
            (GameKey.Forward, "Vorwärts / Gas"), (GameKey.Interact, "Interagieren / Aussteigen"),
            (GameKey.Left, "Links / Lenken"), (GameKey.Refuel, "Tanken / Werkstatt / TÖV"),
            (GameKey.Backward, "Rückwärts / Bremsen"), (GameKey.BreakdownHelp, "Pannenhilfe"),
            (GameKey.Right, "Rechts / Lenken"), (GameKey.Horn, "Hupen"),
            (GameKey.Sprint, "Rennen / Fahrzeug-Boost"), (GameKey.Photo, "Questfoto"),
            (GameKey.Jump, "Springen / Handbremse"), (GameKey.Vape, "Vape"),
            (GameKey.Map, "Stadtkarte"), (GameKey.Quests, "Questübersicht"),
            (GameKey.Factions, "Fraktionen"), (GameKey.Property, "Besitz"),
            (GameKey.Save, "Schnellspeichern"), (GameKey.Load, "Schnellladen"),
            (GameKey.PayFines, "Bußgelder bezahlen"), (GameKey.Radio, "Autoradio"),
        };

        const string BindingHelp = "Wähle eine Aktion, um ihre Taste zu ändern.";
        GameKey? _bindingAction;
        Text _bindingStatus, _bindingLabel;
        string _bindingActionLabel;
        EventSystem _bindingEventSystem;
        bool _bindingNavigation;
        int _bindingStartFrame;

        void BuildControls()
        {
            var col = SubFrame("Tastenbelegung", 1060f, 850f, 7f);
            _bindingStatus = MenuKit.Heading(col, BindingHelp, 22, UiStyle.Text, 36f);
            Button first = null;
            RectTransform row = null;
            for (int i = 0; i < Controls.Length; i++)
            {
                if (i % 2 == 0) row = MenuKit.Row(col, "Tasten", 42f, 12f);
                var (action, label) = Controls[i];
                var button = MenuKit.AddButton(row, BindingText(action, label), null, 42f, 20);
                var text = MenuKit.FaceOf(button).GetComponentInChildren<Text>();
                button.onClick.AddListener(() => StartBinding(action, label, text));
                button.navigation = new Navigation { mode = Navigation.Mode.Automatic };
                if (first == null) first = button;
            }

            MenuKit.Heading(col, "Pfeile · Bewegung    |    Maus · Kamera    |    Alt · Mauszeiger", 19, MenuKit.Muted, 26f);
            MenuKit.Heading(col, "1–9 · Dialogantwort    |    Esc · Pause / zurück    |    F8 · Fehler melden", 19, MenuKit.Muted, 26f);
            MenuKit.Heading(col, "Gamepad · Linker Stick bewegen, A interagieren, X springen, B zurück / Handbremse, Start Pause", 18, MenuKit.Muted, 28f);
            var bottom = MenuKit.Row(col, "Aktionen", 48f, 12f);
            var reset = MenuKit.ConfirmButton(bottom, "Standardbelegung", "Zum Zurücksetzen erneut drücken", () =>
            {
                KeyBindings.Reset();
                Open(Screen.Controls, remember: false);
                _bindingStatus.text = "Standardbelegung wiederhergestellt.";
            }, 48f);
            reset.navigation = new Navigation { mode = Navigation.Mode.Automatic };
            var back = MenuKit.AddButton(bottom, "Zurück", Back, 48f, 24);
            back.navigation = new Navigation { mode = Navigation.Mode.Automatic };
            MenuKit.Select(first);
        }

        static string BindingText(GameKey action, string label) =>
            $"{label}  ·  <b>{KeyBindings.Label(action)}</b>";

        void StartBinding(GameKey action, string label, Text text)
        {
            CancelBinding();
            _bindingAction = action;
            _bindingLabel = text;
            _bindingActionLabel = label;
            _bindingStartFrame = Time.frameCount;
            _bindingStatus.text = $"Neue Taste für „{label}“ drücken · Esc bricht ab";
            KeyBindings.Capturing = true;
            _bindingEventSystem = EventSystem.current;
            if (_bindingEventSystem != null)
            {
                _bindingNavigation = _bindingEventSystem.sendNavigationEvents;
                _bindingEventSystem.sendNavigationEvents = false;
            }
        }

        void ReadBinding()
        {
            if (Time.frameCount == _bindingStartFrame || !KeyBindings.TryRead(out var key)) return;
            if (KeyBindings.IsCancelKey(key))
            {
                EndBinding("Änderung abgebrochen.");
                return;
            }

            var action = _bindingAction.Value;
            string error = KeyBindings.Assign(action, key);
            if (error != null)
            {
                _bindingStatus.text = $"{error} Andere Taste drücken oder mit Esc abbrechen.";
                return;
            }

            _bindingLabel.text = BindingText(action, _bindingActionLabel);
            EndBinding("Belegung gespeichert.");
        }

        void EndBinding(string status)
        {
            _bindingAction = null;
            KeyBindings.Capturing = false;
            KeyBindings.CaptureEndedFrame = Time.frameCount;
            _bindingStatus.text = status;
        }

        void CancelBinding()
        {
            _bindingAction = null;
            KeyBindings.Capturing = false;
            RestoreBindingNavigation();
        }

        void OnDisable() => CancelBinding();

        void LateUpdate()
        {
            if (!_bindingAction.HasValue) RestoreBindingNavigation();
        }

        void RestoreBindingNavigation()
        {
            if (_bindingEventSystem != null)
                _bindingEventSystem.sendNavigationEvents = _bindingNavigation;
            _bindingEventSystem = null;
        }
    }
}
