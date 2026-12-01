using System.Collections.Generic;
using System.Text;
using Deutschland.Core;
using UnityEngine;
using UnityEngine.UI;

namespace Deutschland.UI
{
    /// <summary>Was das HUD beim Fahren zeigt. Baut der PlayerDriver jedes Frame.</summary>
    public struct VehicleHud
    {
        public string name;
        public float speedKmh;
        /// <summary>Tempolimit in km/h, 0 = unbegrenzt, negativ = unbekannt.</summary>
        public float limit;
        public bool tooFast;
        public float fuel01;
        public string fuelText;
        public float zustand01;
        public bool insured;
        /// <summary>z. B. "TÖV noch 14 Monate", rot wenn <see cref="warnToev"/>.</summary>
        public string toevText;
        public bool warnToev;
        /// <summary>z. B. "Ohne gültige Fahrerlaubnis!"</summary>
        public string warning;
        public string road;
    }

    /// <summary>
    /// Bildschirmanzeige im flachen Stil (<see cref="UiStyle"/>):
    /// oben links Ressourcen mit kleinen Symbolen, oben Mitte Balken (Zustand als grünes Schild, Tank, Buffs),
    /// oben rechts Quest-Karte, unten Mitte Hinweis mit Tastenkappe, unten links Tastenbelegung,
    /// unten rechts Tacho, darüber Meldungen und das Dialogfenster.
    /// </summary>
    public class HUD : MonoBehaviour
    {
        public static HUD Instance { get; private set; }

        public Canvas Canvas { get; private set; }

        // Bereiche
        RectTransform _resources, _bars, _clock, _questPanel, _dialoguePanel, _promptPanel, _toastPanel, _vehiclePanel, _controls;
        // Ressourcen
        Counter _geld, _alman, _ruf, _punkte, _bussgeld, _uhr;
        Text _identity;
        // Balken
        Bar _zustandBar, _tankBar, _buffBar;
        // Quests, Hinweise, Meldungen
        Text _questText, _promptText, _promptKey, _toastText;
        GameObject _promptKeyCap;
        // Fahrzeug
        Text _speedText, _limitText, _vehicleInfo;
        GameObject _limitSign;
        // Dialog
        Text _dialogueSpeaker, _dialogueBody, _dialogueFooter;
        RectTransform _choiceColumn;
        System.Action _onDialogueClick;

        static readonly (string key, string label)[] WalkKeys =
        {
            ("WASD", "Laufen"), ("Shift", "Rennen"), ("E", "Sprechen, Einsteigen"), ("V", "Vape"),
            ("M", "Karte"), ("P", "Bußgelder zahlen"), ("Esc", "Menü")
        };
        static readonly (string key, string label)[] DriveKeys =
        {
            ("W/S", "Gas, Bremse"), ("A/D", "Lenken"), ("Leer", "Handbremse"), ("E", "Aussteigen"),
            ("T", "Tanken, TÖV"), ("R", "Pannenhilfe"), ("H", "Hupen"), ("Esc", "Menü")
        };

        bool _gameplayVisible;
        bool _driving;
        readonly Queue<string> _toasts = new Queue<string>();
        float _toastUntil;
        float _nextRefresh;

        void Awake()
        {
            Instance = this;
            Build();
        }

        void OnDestroy() { if (Instance == this) Instance = null; }

        void OnEnable()
        {
            GameEvents.StatsChanged += Refresh;
            GameEvents.QuestsChanged += Refresh;
            GameEvents.Toast += EnqueueToast;
            GameSettings.Changed += OnSettingsChanged;
        }

        void OnDisable()
        {
            GameEvents.StatsChanged -= Refresh;
            GameEvents.QuestsChanged -= Refresh;
            GameEvents.Toast -= EnqueueToast;
            GameSettings.Changed -= OnSettingsChanged;
        }

        void OnSettingsChanged()
        {
            if (_controls != null) _controls.gameObject.SetActive(_gameplayVisible && GameSettings.ShowControlHints);
        }

        // ---------- Aufbau ----------

        void Build()
        {
            Canvas = UIFactory.CreateCanvas("HUD Canvas", 10);
            Canvas.transform.SetParent(transform, false);
            var root = Canvas.transform;

            // Oben links: Ressourcen in einer Reihe, darunter Figur und Fraktion.
            _resources = Box(root, "Ressourcen", new Vector2(0, 1), new Vector2(24, -22), new Vector2(900, 110));
            var row = Row(_resources, "Zähler", 10f);
            row.anchorMin = row.anchorMax = new Vector2(0, 1);
            row.pivot = new Vector2(0, 1);
            row.anchoredPosition = Vector2.zero;
            row.sizeDelta = new Vector2(0, 46);
            row.gameObject.AddComponent<ContentSizeFitter>().horizontalFit = ContentSizeFitter.FitMode.PreferredSize;
            _geld = new Counter(row, "muenze", UiStyle.Sun);
            _alman = new Counter(row, "krug", new Color(1f, 0.68f, 0.25f));
            _ruf = new Counter(row, "stern", UiStyle.Sky);
            _punkte = new Counter(row, "warnung", UiStyle.Coral);
            _bussgeld = new Counter(row, "ticket", UiStyle.Coral);
            var idBox = Box(_resources, "Figur", new Vector2(0, 1), new Vector2(6, -56), new Vector2(660, 56));
            // Kleines Papier-Etikett, damit die Zeile vor jedem Hintergrund lesbar bleibt.
            UiStyle.Pop(UiStyle.Shape(idBox.gameObject.AddComponent<Image>(), UiStyle.RoundedSmall, UiStyle.Card), 4f);
            idBox.GetComponent<Image>().raycastTarget = false;
            idBox.sizeDelta = new Vector2(660, 40);
            _identity = UIFactory.Label(idBox, "FigurText", 21, TextAnchor.MiddleLeft, UiStyle.Text, 0f);
            ((RectTransform)_identity.transform).offsetMin = new Vector2(14, 0);
            ((RectTransform)_identity.transform).offsetMax = new Vector2(-14, 0);

            // Oben Mitte: Balken.
            _bars = Box(root, "Balken", new Vector2(0.5f, 1), new Vector2(-220, -24), new Vector2(440, 110));
            var barCol = MenuKit.Column(_bars, "Balkenspalte", 8f);
            MenuKit.Stretch(barCol, 0, 0, 0, 0);
            _zustandBar = new Bar(barCol, "schild", UiStyle.Green, 26f);
            _tankBar = new Bar(barCol, "tropfen", UiStyle.Blue, 18f);
            _buffBar = new Bar(barCol, "blitz", UiStyle.Sun, 18f);

            // Oben rechts: Uhr, darunter die Quest-Karte.
            var clockRow = Row(root, "Uhr", 0f);
            clockRow.anchorMin = clockRow.anchorMax = clockRow.pivot = new Vector2(1, 1);
            clockRow.anchoredPosition = new Vector2(-24, -22);
            clockRow.sizeDelta = new Vector2(0, 46);
            clockRow.gameObject.AddComponent<ContentSizeFitter>().horizontalFit = ContentSizeFitter.FitMode.PreferredSize;
            _clock = clockRow;
            _uhr = new Counter(clockRow, "uhr", UiStyle.Sky);
            _questPanel = UIFactory.Panel(root, "Quests", new Vector2(1, 1), new Vector2(1, 1), new Vector2(1, 1), new Vector2(-24, -80), new Vector2(480, 230), UiStyle.Card);
            _questText = UIFactory.Label(_questPanel, "QuestText", 22, TextAnchor.UpperLeft, UiStyle.Text, 18);

            // Unten Mitte: Hinweis als Pille mit Tastenkappe.
            _promptPanel = UIFactory.Panel(root, "Prompt", new Vector2(0.5f, 0), new Vector2(0.5f, 0), new Vector2(0.5f, 0), new Vector2(0, 96), new Vector2(660, 58), UiStyle.CardStrong);
            UiStyle.Shape(_promptPanel.GetComponent<Image>(), UiStyle.Pill, UiStyle.CardStrong);
            _promptKeyCap = KeyCap(_promptPanel, "E", out _promptKey).gameObject;
            var kc = (RectTransform)_promptKeyCap.transform;
            kc.anchorMin = kc.anchorMax = new Vector2(0, 0.5f);
            kc.pivot = new Vector2(0, 0.5f);
            kc.anchoredPosition = new Vector2(12, 0);
            _promptText = UIFactory.Label(_promptPanel, "PromptText", 24, TextAnchor.MiddleLeft, UiStyle.Text, 0f);
            ((RectTransform)_promptText.transform).offsetMin = new Vector2(70, 0);
            ((RectTransform)_promptText.transform).offsetMax = new Vector2(-24, 0);

            // Meldungen: Pille oben Mitte unter den Balken.
            _toastPanel = UIFactory.Panel(root, "Toast", new Vector2(0.5f, 1), new Vector2(0.5f, 1), new Vector2(0.5f, 1), new Vector2(0, -150), new Vector2(860, 60), UiStyle.CardStrong);
            UiStyle.Shape(_toastPanel.GetComponent<Image>(), UiStyle.Pill, UiStyle.CardStrong);
            _toastText = UIFactory.Label(_toastPanel, "ToastText", 24, TextAnchor.MiddleCenter, UiStyle.Text, 10);
            ((RectTransform)_toastText.transform).offsetMin = new Vector2(30, 6);
            ((RectTransform)_toastText.transform).offsetMax = new Vector2(-30, -6);

            // Dialog: Karte unten, Sprecher als gelbe Pille, Antworten als Pillen darüber.
            _dialoguePanel = UIFactory.Panel(root, "Dialogue", new Vector2(0.5f, 0), new Vector2(0.5f, 0), new Vector2(0.5f, 0), new Vector2(0, 36), new Vector2(1160, 230), UiStyle.CardStrong);
            var speakerBox = UIFactory.Panel(_dialoguePanel, "Speaker", new Vector2(0, 1), new Vector2(0, 1), new Vector2(0, 0.5f), new Vector2(28, 0), new Vector2(420, 50), UiStyle.Sun);
            UiStyle.Shape(speakerBox.GetComponent<Image>(), UiStyle.Pill, UiStyle.Sun);
            speakerBox.localRotation = Quaternion.Euler(0f, 0f, 2f);
            _dialogueSpeaker = UIFactory.Label(speakerBox, "SpeakerText", 30, TextAnchor.MiddleLeft, UiStyle.Ink, 0f);
            ((RectTransform)_dialogueSpeaker.transform).offsetMin = new Vector2(22, 0);
            UiStyle.Title(_dialogueSpeaker, 0f);
            NoShadow(_dialogueSpeaker);
            _dialogueBody = UIFactory.Label(_dialoguePanel, "Body", 29, TextAnchor.UpperLeft, UiStyle.Text, 30);
            ((RectTransform)_dialogueBody.transform).offsetMax = new Vector2(-30, -40);
            _dialogueFooter = UIFactory.Label(_dialoguePanel, "Footer", 20, TextAnchor.LowerRight, UiStyle.TextMuted, 16);
            // Klick ins Dialogfenster = weiter.
            var advance = _dialoguePanel.gameObject.AddComponent<Button>();
            advance.transition = Selectable.Transition.None;
            advance.navigation = new Navigation { mode = Navigation.Mode.None };
            advance.onClick.AddListener(() =>
            {
                MenuKit.ClearSelection();
                _onDialogueClick?.Invoke();
            });
            _choiceColumn = MenuKit.Column(_dialoguePanel, "Antworten", 8f);
            _choiceColumn.anchorMin = _choiceColumn.anchorMax = new Vector2(1, 1);
            _choiceColumn.pivot = new Vector2(1, 0);
            _choiceColumn.anchoredPosition = new Vector2(-24, 34);
            _choiceColumn.sizeDelta = new Vector2(600, 0);
            _choiceColumn.gameObject.AddComponent<ContentSizeFitter>().verticalFit = ContentSizeFitter.FitMode.PreferredSize;

            // Unten links: Tastenbelegung als Liste mit Tastenkappen.
            _controls = MenuKit.Column(root, "Steuerung", 6f);
            _controls.anchorMin = _controls.anchorMax = Vector2.zero;
            _controls.pivot = Vector2.zero;
            _controls.anchoredPosition = new Vector2(24, 24);
            _controls.sizeDelta = new Vector2(300, 0);
            _controls.gameObject.AddComponent<ContentSizeFitter>().verticalFit = ContentSizeFitter.FitMode.PreferredSize;
            ShowKeys(WalkKeys);

            // Unten rechts: Tacho.
            _vehiclePanel = UIFactory.Panel(root, "Fahrzeug", new Vector2(1, 0), new Vector2(1, 0), new Vector2(1, 0), new Vector2(-24, 24), new Vector2(380, 200), UiStyle.Card);
            _speedText = UIFactory.Label(_vehiclePanel, "Tempo", 72, TextAnchor.UpperLeft, UiStyle.Text, 18);
            UiStyle.Title(_speedText, 0f);
            _vehicleInfo = UIFactory.Label(_vehiclePanel, "Info", 20, TextAnchor.LowerLeft, UiStyle.TextMuted, 18);
            // Tempolimit wie ein Verkehrsschild: weißer Kreis mit rotem Rand.
            var sign = new GameObject("Tempolimit", typeof(RectTransform), typeof(Image));
            sign.transform.SetParent(_vehiclePanel, false);
            var srt = (RectTransform)sign.transform;
            srt.anchorMin = srt.anchorMax = srt.pivot = new Vector2(1, 1);
            srt.anchoredPosition = new Vector2(-18, -16);
            srt.sizeDelta = new Vector2(76, 76);
            UiStyle.Shape(sign.GetComponent<Image>(), UiStyle.Circle, new Color(0.9f, 0.18f, 0.16f));
            var inner = new GameObject("Innen", typeof(RectTransform), typeof(Image));
            inner.transform.SetParent(sign.transform, false);
            var irt = (RectTransform)inner.transform;
            irt.anchorMin = Vector2.zero;
            irt.anchorMax = Vector2.one;
            irt.offsetMin = new Vector2(9, 9);
            irt.offsetMax = new Vector2(-9, -9);
            UiStyle.Shape(inner.GetComponent<Image>(), UiStyle.Circle, Color.white);
            _limitText = UIFactory.Label(sign.transform, "Zahl", 26, TextAnchor.MiddleCenter, UiStyle.Ink, 0f);
            _limitText.fontStyle = FontStyle.Bold;
            NoShadow(_limitText);
            _limitSign = sign;
            _vehiclePanel.gameObject.SetActive(false);

            _dialoguePanel.gameObject.SetActive(false);
            _promptPanel.gameObject.SetActive(false);
            _toastPanel.gameObject.SetActive(false);
            _zustandBar.Show(false);
            _tankBar.Show(false);
            _buffBar.Show(false);
            SetGameplayVisible(false);
        }

        static void NoShadow(Text t)
        {
            var sh = t.GetComponent<Shadow>();
            if (sh != null) Destroy(sh);
        }

        /// <summary>Unsichtbarer Bereich mit Anker an einer Ecke.</summary>
        static RectTransform Box(Transform parent, string name, Vector2 anchor, Vector2 pos, Vector2 size)
        {
            var go = new GameObject(name, typeof(RectTransform));
            go.transform.SetParent(parent, false);
            var rt = (RectTransform)go.transform;
            rt.anchorMin = rt.anchorMax = anchor;
            rt.pivot = new Vector2(0, 1);
            rt.anchoredPosition = pos;
            rt.sizeDelta = size;
            return rt;
        }

        static RectTransform Row(Transform parent, string name, float spacing)
        {
            var go = new GameObject(name, typeof(RectTransform), typeof(HorizontalLayoutGroup));
            go.transform.SetParent(parent, false);
            var h = go.GetComponent<HorizontalLayoutGroup>();
            h.spacing = spacing;
            h.childAlignment = TextAnchor.MiddleLeft;
            h.childControlWidth = true;
            h.childControlHeight = true;
            h.childForceExpandWidth = false;
            h.childForceExpandHeight = false;
            return (RectTransform)go.transform;
        }

        /// <summary>Helle Tastenkappe mit dunkler Beschriftung.</summary>
        static Image KeyCap(Transform parent, string key, out Text label)
        {
            var go = new GameObject("Taste " + key, typeof(RectTransform), typeof(Image), typeof(LayoutElement));
            go.transform.SetParent(parent, false);
            var img = UiStyle.Shape(go.GetComponent<Image>(), UiStyle.RoundedSmall, UiStyle.ButtonNormal);
            img.raycastTarget = false;
            UiStyle.Pop(img, 3f);
            float w = Mathf.Max(40f, 16f + key.Length * 13f);
            ((RectTransform)go.transform).sizeDelta = new Vector2(w, 40f);
            var le = go.GetComponent<LayoutElement>();
            le.preferredWidth = le.minWidth = w;
            le.preferredHeight = le.minHeight = 40f;
            label = UIFactory.Label(go.transform, "Taste", 20, TextAnchor.MiddleCenter, UiStyle.Ink, 0f);
            label.fontStyle = FontStyle.Bold;
            label.text = key;
            NoShadow(label);
            return img;
        }

        void ShowKeys((string key, string label)[] keys)
        {
            for (int i = _controls.childCount - 1; i >= 0; i--)
            {
                var child = _controls.GetChild(i).gameObject;
                child.transform.SetParent(null);
                Destroy(child);
            }
            foreach (var (key, label) in keys)
            {
                var r = Row(_controls, key, 10f);
                r.gameObject.AddComponent<LayoutElement>().preferredHeight = 40f;
                KeyCap(r, key, out _);
                // Steht frei über der Welt: helle Schrift mit Tinten-Umriss wie Comic-Lettern.
                var t = UIFactory.Label(r, "Text", 22, TextAnchor.MiddleLeft, UiStyle.TextOnDark, 0f);
                t.text = label;
                var le = t.gameObject.AddComponent<LayoutElement>();
                le.preferredWidth = 220f;
                le.preferredHeight = 40f;
            }
        }

        // ---------- Bausteine ----------

        /// <summary>Symbol plus Zahl auf einer kleinen Pille.</summary>
        class Counter
        {
            readonly GameObject _root;
            readonly Text _text;

            public Counter(Transform parent, string iconName, Color color)
            {
                _root = new GameObject("Zähler " + iconName, typeof(RectTransform), typeof(Image), typeof(HorizontalLayoutGroup));
                _root.transform.SetParent(parent, false);
                var bg = UiStyle.Shape(_root.GetComponent<Image>(), UiStyle.Pill, UiStyle.Card);
                bg.raycastTarget = false;
                UiStyle.Pop(bg, 4f);
                var h = _root.GetComponent<HorizontalLayoutGroup>();
                h.padding = new RectOffset(10, 16, 6, 6);
                h.spacing = 8f;
                h.childAlignment = TextAnchor.MiddleLeft;
                h.childControlWidth = true;
                h.childControlHeight = true;
                h.childForceExpandWidth = false;
                h.childForceExpandHeight = false;
                UIFactory.Icon(_root.transform, iconName, color, 30f);
                _text = UIFactory.Label(_root.transform, "Wert", 24, TextAnchor.MiddleLeft, UiStyle.Text, 0f);
                _text.fontStyle = FontStyle.Bold;
                _text.horizontalOverflow = HorizontalWrapMode.Overflow;
                _text.gameObject.AddComponent<LayoutElement>().preferredHeight = 34f;
            }

            public void Set(string value, bool visible = true)
            {
                if (_root.activeSelf != visible) _root.SetActive(visible);
                if (visible) _text.text = value;
            }
        }

        /// <summary>Symbol links, Balken mit runder Füllung, Wert im Balken.</summary>
        class Bar
        {
            readonly GameObject _root;
            readonly RectTransform _fill;
            readonly Image _fillImage;
            readonly Image _icon;
            readonly Text _label;
            readonly Color _color;

            public Bar(Transform parent, string iconName, Color color, float height)
            {
                _color = color;
                _root = new GameObject("Balken " + iconName, typeof(RectTransform), typeof(LayoutElement));
                _root.transform.SetParent(parent, false);
                _root.GetComponent<LayoutElement>().preferredHeight = height + 6f;
                _icon = UIFactory.Icon(_root.transform, iconName, color, height + 6f);
                var irt = (RectTransform)_icon.transform;
                irt.anchorMin = irt.anchorMax = new Vector2(0, 0.5f);
                irt.pivot = new Vector2(0, 0.5f);
                irt.anchoredPosition = Vector2.zero;

                var back = new GameObject("Hintergrund", typeof(RectTransform), typeof(Image));
                back.transform.SetParent(_root.transform, false);
                var brt = (RectTransform)back.transform;
                brt.anchorMin = new Vector2(0, 0.5f);
                brt.anchorMax = new Vector2(1, 0.5f);
                brt.offsetMin = new Vector2(height + 16f, -height / 2f);
                brt.offsetMax = new Vector2(0, height / 2f);
                var backImage = UiStyle.Shape(back.GetComponent<Image>(), UiStyle.Pill, UiStyle.BarBack);
                backImage.raycastTarget = false;
                UiStyle.Pop(backImage, 3f);

                var fill = new GameObject("Füllung", typeof(RectTransform), typeof(Image));
                fill.transform.SetParent(back.transform, false);
                _fill = (RectTransform)fill.transform;
                _fill.anchorMin = Vector2.zero;
                _fill.anchorMax = Vector2.one;
                _fill.offsetMin = new Vector2(UiStyle.Line, UiStyle.Line);
                _fill.offsetMax = new Vector2(-UiStyle.Line, -UiStyle.Line);
                _fillImage = UiStyle.Shape(fill.GetComponent<Image>(), UiStyle.PillPlain, color);
                _fillImage.raycastTarget = false;

                _label = UIFactory.Label(back.transform, "Wert", Mathf.RoundToInt(height * 0.72f), TextAnchor.MiddleCenter, UiStyle.Text, 0f);
                _label.fontStyle = FontStyle.Bold;
            }

            public void Show(bool on)
            {
                if (_root.activeSelf != on) _root.SetActive(on);
            }

            /// <param name="warn">Unter dieser Schwelle wird der Balken korallenrot.</param>
            public void Set(float value01, string label, float warn = 0.2f)
            {
                Show(true);
                value01 = Mathf.Clamp01(value01);
                _fill.anchorMax = new Vector2(Mathf.Max(0.001f, value01), 1f);
                _fillImage.enabled = value01 > 0.01f;
                Color c = value01 < warn ? UiStyle.Coral : _color;
                _fillImage.color = c;
                _icon.color = c;
                _label.text = label;
            }
        }

        // ---------- Sichtbarkeit und Aktualisierung ----------

        /// <summary>Ressourcen, Balken und Quest-Karte aus, solange Hauptmenü oder Charakterauswahl offen sind.</summary>
        public void SetGameplayVisible(bool visible)
        {
            _resources.gameObject.SetActive(visible);
            _bars.gameObject.SetActive(visible);
            _clock.gameObject.SetActive(visible);
            _questPanel.gameObject.SetActive(visible);
            _gameplayVisible = visible;
            _controls.gameObject.SetActive(visible && GameSettings.ShowControlHints);
            if (!visible) SetDriving(false);
            if (visible) Refresh();
        }

        void Update()
        {
            // Countdowns (Fahrverbot, Sperrfrist, Uhr) laufen auch ohne StatsChanged weiter.
            if (_resources.gameObject.activeSelf && Time.unscaledTime >= _nextRefresh)
            {
                _nextRefresh = Time.unscaledTime + 1f;
                Refresh();
            }
            if (_gameplayVisible && !_driving) UpdateBuffBar();

            if (_toastPanel.gameObject.activeSelf && Time.unscaledTime > _toastUntil)
                _toastPanel.gameObject.SetActive(false);
            if (!_toastPanel.gameObject.activeSelf && _toasts.Count > 0)
            {
                _toastText.text = _toasts.Dequeue();
                _toastPanel.gameObject.SetActive(true);
                _toastUntil = Time.unscaledTime + (_toasts.Count > 0 ? 1.8f : 3f);
            }
        }

        void UpdateBuffBar()
        {
            var gm = GameManager.Instance;
            var pc = gm != null ? gm.player : null;
            string buff = pc != null ? pc.ActiveBuffName : null;
            if (string.IsNullOrEmpty(buff)) _buffBar.Show(false);
            else _buffBar.Set(pc.BuffRemaining01, buff, 0f);
        }

        void EnqueueToast(string message)
        {
            if (_toasts.Count > 6) _toasts.Dequeue();
            _toasts.Enqueue(message);
        }

        public void Refresh()
        {
            var gm = GameManager.Instance;
            if (gm == null || gm.Stats == null) return;
            var s = gm.Stats;
            string sun = UIFactory.Hex(UiStyle.Accent);
            string coral = UIFactory.Hex(UiStyle.Coral);
            string muted = UIFactory.Hex(UiStyle.TextMuted);

            _geld.Set($"{s.kontostand:N0} €");
            _alman.Set(s.almanLevel.ToString());
            _ruf.Set(s.ruf.ToString());
            _punkte.Set(s.flensburgPunkte.ToString(), s.flensburgPunkte > 0);
            _bussgeld.Set($"{s.bussgelder:N0} €", s.bussgelder > 0);
            var dn = World.DayNightCycle.Instance;
            _uhr.Set(dn != null ? dn.ClockText : "", dn != null);

            // Zweite Zeile: wer man ist und was man darf.
            var id = new StringBuilder();
            if (gm.PlayerCharacter != null)
                id.Append($"<b>{gm.PlayerCharacter.name}</b> · {gm.Database.FactionName(gm.PlayerCharacter.faction)}");
            if (!string.IsNullOrEmpty(s.playerFaction) && gm.Factions != null)
                id.Append($" ({gm.Factions.RankTitle(s.playerFaction)}, {s.GetFactionRep(s.playerFaction)})");
            string rang = gm.Database.Ordnung.Rang(s.almanLevel);
            if (!string.IsNullOrEmpty(rang)) id.Append($" · Alman: {rang}");
            var amt = gm.Ordnung;
            if (amt != null)
            {
                bool ok = !amt.Record.entzogen && !amt.Record.HatFahrverbot && amt.Record.klassen.Count > 0;
                id.Append(ok ? $" · Führerschein {amt.FuehrerscheinStatus}" : $" · <color=#{coral}>Führerschein {amt.FuehrerscheinStatus}</color>");
                if (s.flensburgPunkte > 0 && !string.IsNullOrEmpty(amt.StufeName)) id.Append($" · <color=#{coral}>{amt.StufeName}</color>");
            }
            _identity.text = id.ToString();

            var qb = new StringBuilder();
            qb.AppendLine($"<size=17><color=#{muted}>QUESTS</color></size>");
            int count = 0;
            foreach (var q in gm.Quests.ActiveQuests)
            {
                count++;
                var obj = gm.Quests.CurrentObjective(q);
                var state = gm.Quests.GetState(q.id);
                qb.AppendLine($"<b>{q.title}</b>");
                if (obj != null)
                {
                    qb.AppendLine(obj.count > 1
                        ? $"<color=#{sun}>●</color> {obj.description} ({state.progress}/{obj.count})"
                        : $"<color=#{sun}>●</color> {obj.description}");
                    // Richtung zum Ziel, die Stadt ist groß.
                    var fokus = World.WorldStreamer.FocusPosition();
                    if (World.QuestLocator.TryFind(obj, fokus, out var target))
                        qb.AppendLine($"<size=19><color=#{muted}>    {World.QuestLocator.Describe(fokus, target)}</color></size>");
                }
            }
            if (count == 0) qb.AppendLine($"<color=#{muted}>Keine aktive Quest. Sprich mit Leuten.</color>");
            _questText.text = qb.ToString();
        }

        // ---------- Hinweis ----------

        /// <summary>Hinweis unten. "[E] Sprechen" wird zu Tastenkappe E plus Text.</summary>
        public void SetPrompt(string text)
        {
            bool show = !string.IsNullOrEmpty(text) && !_dialoguePanel.gameObject.activeSelf;
            if (_promptPanel.gameObject.activeSelf != show) _promptPanel.gameObject.SetActive(show);
            if (!show) return;

            string key = null;
            int end = text.IndexOf(']');
            if (text.StartsWith("[") && end > 1 && end < 8)
            {
                key = text.Substring(1, end - 1);
                text = text.Substring(end + 1).TrimStart();
            }
            _promptKeyCap.SetActive(key != null);
            if (key != null) _promptKey.text = key;
            ((RectTransform)_promptText.transform).offsetMin = new Vector2(key != null ? 70 : 24, 0);
            _promptText.alignment = key != null ? TextAnchor.MiddleLeft : TextAnchor.MiddleCenter;
            _promptText.text = text;
        }

        // ---------- Dialog ----------

        /// <param name="choices">Antworten als klickbare Felder, oder null.</param>
        /// <param name="onChoice">Bekommt den Index der angeklickten Antwort.</param>
        /// <param name="onClick">Klick ins Dialogfenster (weiter).</param>
        public void ShowDialogue(string speaker, string body, string footer,
            IList<string> choices = null, System.Action<int> onChoice = null, System.Action onClick = null)
        {
            _dialoguePanel.gameObject.SetActive(true);
            _promptPanel.gameObject.SetActive(false);
            _dialogueSpeaker.text = speaker;
            _dialogueBody.text = body;
            _dialogueFooter.text = footer;
            _onDialogueClick = onClick;

            for (int i = _choiceColumn.childCount - 1; i >= 0; i--)
            {
                var child = _choiceColumn.GetChild(i).gameObject;
                child.transform.SetParent(null);
                Destroy(child);
            }
            if (choices == null) return;
            for (int i = 0; i < choices.Count; i++)
            {
                int index = i;
                var b = MenuKit.AddButton(_choiceColumn, choices[i], () =>
                {
                    MenuKit.ClearSelection();
                    onChoice?.Invoke(index);
                }, 54f, 24);
                b.navigation = new Navigation { mode = Navigation.Mode.None };
                MenuKit.SetShape(b, UiStyle.Pill);
            }
        }

        public void HideDialogue()
        {
            _onDialogueClick = null;
            _dialoguePanel.gameObject.SetActive(false);
        }

        // ---------- Fahrzeug ----------

        /// <summary>null blendet Tacho und Fahrzeug-Balken aus und stellt die Lauf-Steuerung wieder her.</summary>
        public void SetVehicleInfo(string text)
        {
            if (string.IsNullOrEmpty(text)) SetDriving(false);
        }

        void SetDriving(bool driving)
        {
            if (_driving == driving && _vehiclePanel.gameObject.activeSelf == driving) return;
            _driving = driving;
            _vehiclePanel.gameObject.SetActive(driving);
            _zustandBar.Show(driving);
            _tankBar.Show(driving);
            if (driving) _buffBar.Show(false);
            ShowKeys(driving ? DriveKeys : WalkKeys);
        }

        /// <summary>Tacho, Tempolimit-Schild, grüner Schild-Balken für den Zustand und blauer Tank-Balken.</summary>
        public void SetVehicle(VehicleHud v)
        {
            if (!_gameplayVisible) return;
            SetDriving(true);
            string coral = UIFactory.Hex(UiStyle.Coral);

            _speedText.text = v.tooFast
                ? $"<color=#{coral}>{v.speedKmh:0}</color><size=24> km/h</size>"
                : $"{v.speedKmh:0}<size=24> km/h</size>";
            _limitSign.SetActive(v.limit >= 0f);
            _limitText.text = v.limit > 0 ? v.limit.ToString("0") : "frei";
            _limitText.fontSize = v.limit > 0 ? 26 : 18;

            var sb = new StringBuilder();
            sb.Append($"<b>{v.name}</b>");
            if (!string.IsNullOrEmpty(v.road)) sb.Append($" · {v.road}");
            if (!v.insured) sb.Append($"\n<color=#{coral}>Unversichert</color>");
            if (!string.IsNullOrEmpty(v.toevText)) sb.Append(v.warnToev ? $"\n<color=#{coral}>{v.toevText}</color>" : $"\n{v.toevText}");
            if (!string.IsNullOrEmpty(v.warning)) sb.Append($"\n<color=#{coral}><b>{v.warning}</b></color>");
            _vehicleInfo.text = sb.ToString();

            _zustandBar.Set(v.zustand01, $"Zustand {v.zustand01 * 100f:0} %", 0.3f);
            _tankBar.Set(v.fuel01, v.fuelText, 0.15f);
        }
    }
}
