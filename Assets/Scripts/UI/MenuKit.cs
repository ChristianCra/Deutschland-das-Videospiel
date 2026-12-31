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

        /// <summary>Waagerechte Reihe in einer Spalte, die Knöpfe darin teilen sich die Breite.</summary>
        public static RectTransform Row(Transform parent, string name, float height, float spacing = 10f)
        {
            var go = new GameObject(name, typeof(RectTransform), typeof(HorizontalLayoutGroup), typeof(LayoutElement));
            go.transform.SetParent(parent, false);
            var le = go.GetComponent<LayoutElement>();
            le.minHeight = height;
            le.preferredHeight = height;
            var layout = go.GetComponent<HorizontalLayoutGroup>();
            layout.spacing = spacing;
            layout.childControlWidth = true;
            layout.childControlHeight = true;
            layout.childForceExpandWidth = true;
            layout.childForceExpandHeight = true;
            return (RectTransform)go.transform;
        }

        /// <summary>
        /// Mehrzeiliges Textfeld als Papierkarte mit Tintenrand. <paramref name="onEndEdit"/> bekommt true,
        /// wenn mit Esc abgebrochen wurde (Unity setzt den Text dann zurück, das fängt der Aufrufer ab).
        /// </summary>
        public static InputField TextBox(Transform parent, string placeholder, string value, float height, int limit, Action<string> changed, Action<bool> onEndEdit)
        {
            var go = new GameObject("Textfeld", typeof(RectTransform), typeof(Image), typeof(InputField), typeof(LayoutElement));
            go.transform.SetParent(parent, false);
            var le = go.GetComponent<LayoutElement>();
            le.minHeight = height;
            le.preferredHeight = height;
            var bg = UiStyle.Shape(go.GetComponent<Image>(), UiStyle.Rounded, Color.white);
            UiStyle.Pop(bg, 4f);

            var text = UIFactory.Label(go.transform, "Text", 24, TextAnchor.UpperLeft, UiStyle.Text, 18f);
            text.supportRichText = false;
            text.verticalOverflow = VerticalWrapMode.Truncate;
            var hint = UIFactory.Label(go.transform, "Hinweis", 24, TextAnchor.UpperLeft, Muted, 18f);
            hint.supportRichText = false;
            hint.fontStyle = FontStyle.Italic;
            hint.text = placeholder;

            var field = go.GetComponent<InputField>();
            field.textComponent = text;
            field.placeholder = hint;
            field.targetGraphic = bg;
            field.lineType = InputField.LineType.MultiLineNewline;
            field.characterLimit = limit;
            field.caretColor = UiStyle.Ink;
            field.caretWidth = 2;
            field.customCaretColor = true;
            field.selectionColor = new Color(UiStyle.Accent.r, UiStyle.Accent.g, UiStyle.Accent.b, 0.35f);
            var colors = field.colors;
            colors.normalColor = Color.white;
            colors.highlightedColor = new Color(1f, 0.98f, 0.9f);
            colors.selectedColor = new Color(1f, 0.97f, 0.85f);
            colors.pressedColor = colors.selectedColor;
            field.colors = colors;
            field.navigation = new Navigation { mode = Navigation.Mode.Vertical };
            field.SetTextWithoutNotify(value ?? "");
            field.onValueChanged.AddListener(v => { if (!field.wasCanceled) changed?.Invoke(v); });
            field.onEndEdit.AddListener(_ => onEndEdit?.Invoke(field.wasCanceled));
            return field;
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

        /// <summary>
        /// Comic-Knopf mit Tiefe: unten eine dunkle Kante, darauf die Fläche mit Umriss.
        /// Maus drüber hebt die Fläche an, Klick drückt sie auf die Kante. Text sitzt auf der Fläche.
        /// </summary>
        public static Button AddButton(Transform parent, string label, Action onClick, float height = 58f, int fontSize = 28)
        {
            var go = new GameObject(label, typeof(RectTransform), typeof(Image), typeof(Button), typeof(LayoutElement));
            go.transform.SetParent(parent, false);
            var le = go.GetComponent<LayoutElement>();
            float depth = Mathf.Clamp(height * 0.18f, 7f, 12f);
            // Die Kante gehört zur Höhe, damit bestehende Layouts nicht wachsen.
            le.minHeight = height;
            le.preferredHeight = height;
            // Unsichtbare Trefferfläche über den ganzen Knopf, Kante eingeschlossen.
            var hit = go.GetComponent<Image>();
            hit.color = new Color(1f, 1f, 1f, 0f);

            var lip = Part(go.transform, "Kante");
            lip.offsetMin = Vector2.zero;
            lip.offsetMax = new Vector2(0f, -depth);
            var lipImage = UiStyle.Shape(lip.GetComponent<Image>(), UiStyle.Rounded, Color.white);
            UiStyle.Pop(lipImage, 4f);
            var face = Part(go.transform, "Fläche");
            // Weiß, damit die Farben des Knopfs (ColorBlock) unverfälscht ankommen.
            var faceImage = UiStyle.Shape(face.GetComponent<Image>(), UiStyle.Rounded, Color.white);

            var b = go.GetComponent<Button>();
            b.targetGraphic = faceImage;
            var colors = b.colors;
            colors.normalColor = ButtonNormal;
            colors.highlightedColor = ButtonHover;
            colors.selectedColor = ButtonSelected;
            colors.pressedColor = ButtonPressed;
            colors.disabledColor = ButtonDisabled;
            colors.colorMultiplier = 1f;
            colors.fadeDuration = 0.06f;
            b.colors = colors;
            b.navigation = new Navigation { mode = Navigation.Mode.Vertical };
            if (onClick != null) b.onClick.AddListener(() => onClick());

            go.AddComponent<ComicButton>().Init(b, face, faceImage, lipImage, depth);

            var text = UIFactory.Label(face, "Text", fontSize, TextAnchor.MiddleLeft, UiStyle.Text, 0f);
            MenuKit.Stretch(text.rectTransform, 22f, 0f, 22f, 0f);
            text.text = label;
            return b;
        }

        static RectTransform Part(Transform parent, string name)
        {
            var go = new GameObject(name, typeof(RectTransform), typeof(Image));
            go.transform.SetParent(parent, false);
            var rt = (RectTransform)go.transform;
            rt.anchorMin = Vector2.zero;
            rt.anchorMax = Vector2.one;
            rt.pivot = new Vector2(0.5f, 0.5f);
            go.GetComponent<Image>().raycastTarget = false;
            return rt;
        }

        /// <summary>Fläche des Knopfs: hier gehören Texte und Symbole hin, damit sie beim Drücken mitgehen.</summary>
        public static RectTransform FaceOf(Button b)
        {
            var c = b != null ? b.GetComponent<ComicButton>() : null;
            return c != null ? c.Face : (RectTransform)b.transform;
        }

        /// <summary>Andere Form für Fläche und Kante, z. B. <see cref="UiStyle.Pill"/> für Antworten im Dialog.</summary>
        public static void SetShape(Button b, Sprite sprite)
        {
            var c = b != null ? b.GetComponent<ComicButton>() : null;
            if (c == null) return;
            UiStyle.Shape(c.FaceImage, sprite, c.FaceImage.color);
            UiStyle.Shape(c.LipImage, sprite, c.LipImage.color);
        }

        /// <summary>Text des Knopfs (erstes Text-Kind).</summary>
        public static Text LabelOf(Button b) => b.GetComponentInChildren<Text>();

        /// <summary>
        /// Einstellungszeile: Name links, Wert rechts. Links/Rechts (oder A/D, Steuerkreuz) ändern den Wert,
        /// Klick oder Enter schaltet weiter.
        /// </summary>
        public static Slider Volume(Transform parent, string name, int value, Action<int> change)
        {
            var row = Row(parent, name, 32f, 10f);
            row.GetComponent<HorizontalLayoutGroup>().childForceExpandWidth = false;
            var title = Heading(row, name, 23, UiStyle.Text, 32f);
            title.transform.parent.GetComponent<LayoutElement>().preferredWidth = 250f;
            var track = new GameObject("Lautstärke", typeof(RectTransform), typeof(Image), typeof(Slider), typeof(LayoutElement));
            track.transform.SetParent(row, false);
            track.GetComponent<Image>().color = Color.clear;
            track.GetComponent<LayoutElement>().flexibleWidth = 1f;
            var background = Part(track.transform, "Spur");
            Stretch(background, 9f, 10f, 9f, 10f);
            UiStyle.Shape(background.GetComponent<Image>(), UiStyle.Rounded, UiStyle.BarBack);
            var bounds = new GameObject("Reglerbereich", typeof(RectTransform)).GetComponent<RectTransform>();
            bounds.SetParent(track.transform, false);
            Stretch(bounds, 10f, 0f, 10f, 0f);
            var thumb = Part(bounds, "Griff");
            thumb.sizeDelta = new Vector2(20f, -6f);
            var handle = UiStyle.Shape(thumb.GetComponent<Image>(), UiStyle.Pill, UiStyle.Sun);
            var slider = track.GetComponent<Slider>();
            slider.targetGraphic = handle;
            slider.handleRect = thumb;
            slider.maxValue = 100f;
            slider.wholeNumbers = true;
            slider.SetValueWithoutNotify(value);
            var label = Heading(row, "", 21, UiStyle.Text, 32f, TextAnchor.MiddleRight);
            label.transform.parent.GetComponent<LayoutElement>().preferredWidth = 88f;
            void Show(int level) => label.text = level == 0 ? "Aus" : level + " %";
            Show(value);
            slider.onValueChanged.AddListener(v => { change((int)v); Show((int)v); });
            return slider;
        }

        public static MenuOptionRow Option(Transform parent, string name, Func<string> value, Action<int> change, float height = 38f)
        {
            var b = AddButton(parent, name, null, height, 24);
            var valueText = UIFactory.Label(FaceOf(b), "Wert", 24, TextAnchor.MiddleRight, UIFactory.Gold, 22f);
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

    /// <summary>
    /// Bewegt die Fläche eines Comic-Knopfs: normal liegt sie um "depth" über der Kante,
    /// bei Maus drüber oder Auswahl etwas höher (gerade, nicht gekippt), beim Drücken ganz unten.
    /// Die Kante nimmt die Farbe der Fläche an, nur dunkler.
    /// </summary>
    public class ComicButton : MonoBehaviour, IPointerDownHandler, IPointerUpHandler, IPointerEnterHandler, IPointerExitHandler, ISubmitHandler
    {
        Button _button;
        float _depth, _y;
        bool _down, _hover;
        float _submitUntil;

        public RectTransform Face { get; private set; }
        public Image FaceImage { get; private set; }
        public Image LipImage { get; private set; }

        public void Init(Button button, RectTransform face, Image faceImage, Image lipImage, float depth)
        {
            _button = button;
            Face = face;
            FaceImage = faceImage;
            LipImage = lipImage;
            _depth = depth;
            _y = depth;
            Apply();
        }

        public void OnPointerDown(PointerEventData e)
        {
            if (e.button != PointerEventData.InputButton.Left) return;
            _down = true;
            if (_button == null || _button.IsInteractable()) Audio.Sfx.Play("ui_klick", 0.8f);
        }
        public void OnPointerUp(PointerEventData e) { _down = false; }
        public void OnPointerEnter(PointerEventData e)
        {
            _hover = true;
            if (_button == null || _button.IsInteractable()) Audio.Sfx.Play("ui_hover", 0.5f, 0.06f);
        }
        public void OnPointerExit(PointerEventData e) { _hover = false; _down = false; }
        // Enter oder Gamepad-A: kurz sichtbar eindrücken.
        public void OnSubmit(BaseEventData e)
        {
            _submitUntil = Time.unscaledTime + 0.12f;
            Audio.Sfx.Play("ui_klick", 0.8f);
        }

        void OnDisable()
        {
            _down = _hover = false;
            _y = _depth;
            Apply();
        }

        void Update()
        {
            if (Face == null) return;
            bool interactable = _button == null || _button.IsInteractable();
            var es = EventSystem.current;
            bool selected = es != null && es.currentSelectedGameObject == gameObject;
            bool pressed = interactable && (_down || Time.unscaledTime < _submitUntil);
            bool lifted = interactable && (_hover || selected);
            float target = pressed ? 0f : lifted ? _depth + 3f : _depth;
            _y = Mathf.MoveTowards(_y, target, Time.unscaledDeltaTime * 260f);
            Apply();

            if (LipImage != null && FaceImage != null)
            {
                Color c = FaceImage.color * FaceImage.canvasRenderer.GetColor();
                LipImage.color = new Color(c.r * 0.68f, c.g * 0.6f, c.b * 0.55f, 1f);
            }
        }

        void Apply()
        {
            if (Face == null) return;
            Face.offsetMin = new Vector2(0f, _y);
            Face.offsetMax = new Vector2(0f, _y - _depth);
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
