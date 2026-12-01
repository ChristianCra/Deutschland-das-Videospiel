using System;
using Deutschland.Core;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace Deutschland.UI
{
    /// <summary>
    /// Bausteine für die Menüs: Knöpfe, Optionszeilen, Spalten und das EventSystem.
    /// Alles entsteht im Code, wie der Rest der Oberfläche. Maus, Tastatur und Gamepad gehen gleichermaßen.
    /// </summary>
    public static class MenuKit
    {
        public static readonly Color ButtonNormal = UiStyle.ButtonNormal;
        public static readonly Color ButtonHover = UiStyle.ButtonHover;
        public static readonly Color ButtonSelected = UiStyle.ButtonSelected;
        public static readonly Color ButtonPressed = UiStyle.ButtonPressed;
        public static readonly Color ButtonDisabled = UiStyle.ButtonDisabled;
        public static readonly Color Muted = UiStyle.TextMuted;

        /// <summary>Ohne EventSystem reagieren Knöpfe nicht. Ältere Szenen haben keins, also wird es hier angelegt.</summary>
        public static void EnsureEventSystem()
        {
            if (UnityEngine.Object.FindFirstObjectByType<EventSystem>() != null) return;
            var go = new GameObject("EventSystem", typeof(EventSystem));
#if ENABLE_INPUT_SYSTEM
            var module = go.AddComponent<UnityEngine.InputSystem.UI.InputSystemUIInputModule>();
            module.AssignDefaultActions();
#else
            go.AddComponent<StandaloneInputModule>();
#endif
        }

        public static void Select(Selectable s)
        {
            var es = EventSystem.current;
            if (es == null) return;
            es.SetSelectedGameObject(null);
            if (s != null && s.isActiveAndEnabled) es.SetSelectedGameObject(s.gameObject);
        }

        public static void ClearSelection()
        {
            var es = EventSystem.current;
            if (es != null) es.SetSelectedGameObject(null);
        }

        /// <summary>Unsichtbarer Behälter, der seine Kinder untereinander stapelt.</summary>
        public static RectTransform Column(Transform parent, string name, float spacing = 10f, int padding = 0)
        {
            var go = new GameObject(name, typeof(RectTransform), typeof(VerticalLayoutGroup));
            go.transform.SetParent(parent, false);
            var layout = go.GetComponent<VerticalLayoutGroup>();
            layout.spacing = spacing;
            layout.padding = new RectOffset(padding, padding, padding, padding);
            layout.childControlWidth = true;
            layout.childControlHeight = true;
            layout.childForceExpandWidth = true;
            layout.childForceExpandHeight = false;
            layout.childAlignment = TextAnchor.UpperCenter;
            return (RectTransform)go.transform;
        }

        /// <summary>Rechteck mit festen Rändern zum Eltern-Rechteck.</summary>
        public static RectTransform Stretch(RectTransform rt, float left, float top, float right, float bottom)
        {
            rt.anchorMin = Vector2.zero;
            rt.anchorMax = Vector2.one;
            rt.pivot = new Vector2(0.5f, 0.5f);
            rt.offsetMin = new Vector2(left, bottom);
            rt.offsetMax = new Vector2(-right, -top);
            return rt;
        }

        /// <summary>Textzeile mit fester Höhe, für Überschriften in einer Spalte.</summary>
        public static Text Heading(Transform parent, string text, int size, Color color, float height, TextAnchor anchor = TextAnchor.MiddleLeft)
        {
            var go = new GameObject("Überschrift", typeof(RectTransform), typeof(LayoutElement));
            go.transform.SetParent(parent, false);
            var le = go.GetComponent<LayoutElement>();
            le.minHeight = height;
            le.preferredHeight = height;
            var label = UIFactory.Label(go.transform, "Text", size, anchor, color, 4f);
            label.text = text;
            return label;
        }

        public static Button AddButton(Transform parent, string label, Action onClick, float height = 58f, int fontSize = 28)
        {
            var go = new GameObject(label, typeof(RectTransform), typeof(Image), typeof(Button), typeof(LayoutElement));
            go.transform.SetParent(parent, false);
            var le = go.GetComponent<LayoutElement>();
            le.minHeight = height;
            le.preferredHeight = height;
            // Weiß, damit die Farben des Knopfs (ColorBlock) unverfälscht ankommen.
            UiStyle.Shape(go.GetComponent<Image>(), UiStyle.Rounded, Color.white);

            var b = go.GetComponent<Button>();
            var colors = b.colors;
            colors.normalColor = ButtonNormal;
            colors.highlightedColor = ButtonHover;
            colors.selectedColor = ButtonSelected;
            colors.pressedColor = ButtonPressed;
            colors.disabledColor = ButtonDisabled;
            colors.colorMultiplier = 1f;
            colors.fadeDuration = 0.08f;
            b.colors = colors;
            b.navigation = new Navigation { mode = Navigation.Mode.Vertical };
            if (onClick != null) b.onClick.AddListener(() => onClick());

            var text = UIFactory.Label(go.transform, "Text", fontSize, TextAnchor.MiddleLeft, Color.white, 22f);
            text.text = label;
            return b;
        }

        /// <summary>Text des Knopfs (erstes Text-Kind).</summary>
        public static Text LabelOf(Button b) => b.GetComponentInChildren<Text>();

        /// <summary>
        /// Einstellungszeile: Name links, Wert rechts. Links/Rechts (oder A/D, Steuerkreuz) ändern den Wert,
        /// Klick oder Enter schaltet weiter.
        /// </summary>
        public static MenuOptionRow Option(Transform parent, string name, Func<string> value, Action<int> change, float height = 40f)
        {
            var b = AddButton(parent, name, null, height, 24);
            var valueText = UIFactory.Label(b.transform, "Wert", 24, TextAnchor.MiddleRight, UIFactory.Gold, 22f);
            var row = b.gameObject.AddComponent<MenuOptionRow>();
            row.Init(valueText, value, change);
            b.onClick.AddListener(() => row.Change(1));
            return row;
        }

        /// <summary>Knopf, der erst nach einem zweiten Druck auslöst (für Beenden, Überschreiben, Hauptmenü).</summary>
        public static Button ConfirmButton(Transform parent, string label, string confirmLabel, Action onConfirmed, float height = 58f)
        {
            var b = AddButton(parent, label, null, height);
            var confirm = b.gameObject.AddComponent<MenuConfirm>();
            confirm.Init(LabelOf(b), label, confirmLabel, onConfirmed);
            b.onClick.AddListener(confirm.Press);
            return b;
        }

        public static string OnOff(bool v) => v ? "An" : "Aus";

        public static string Duration(float seconds)
        {
            int min = Mathf.FloorToInt(seconds / 60f);
            return min >= 60 ? $"{min / 60} h {min % 60:00} min" : $"{min} min";
        }
    }

    /// <summary>Wert einer Optionszeile mit Pfeiltasten ändern, solange sie ausgewählt ist.</summary>
    public class MenuOptionRow : MonoBehaviour
    {
        Text _value;
        Func<string> _get;
        Action<int> _change;

        public void Init(Text value, Func<string> get, Action<int> change)
        {
            _value = value;
            _get = get;
            _change = change;
            Refresh();
        }

        public void Change(int dir)
        {
            _change?.Invoke(dir);
            Refresh();
        }

        public void Refresh()
        {
            if (_value != null && _get != null) _value.text = "◄  " + _get() + "  ►";
        }

        void Update()
        {
            var es = EventSystem.current;
            if (es == null || es.currentSelectedGameObject != gameObject) return;
            int step = InputReader.HorizontalStep;
            if (step != 0) Change(step);
        }
    }

    /// <summary>Zweistufiger Knopf: erster Druck fragt nach, zweiter innerhalb von 3 Sekunden löst aus.</summary>
    public class MenuConfirm : MonoBehaviour
    {
        Text _label;
        string _normal, _confirm;
        Action _action;
        float _armedUntil = -1f;

        public void Init(Text label, string normal, string confirm, Action action)
        {
            _label = label;
            _normal = normal;
            _confirm = confirm;
            _action = action;
        }

        public void Press()
        {
            if (Time.unscaledTime <= _armedUntil)
            {
                _armedUntil = -1f;
                _label.text = _normal;
                _action?.Invoke();
                return;
            }
            _armedUntil = Time.unscaledTime + 3f;
            _label.text = $"<color=#{UIFactory.Hex(UIFactory.Gold)}>{_confirm}</color>";
        }

        void Update()
        {
            if (_armedUntil > 0f && Time.unscaledTime > _armedUntil)
            {
                _armedUntil = -1f;
                _label.text = _normal;
            }
        }
    }
}
