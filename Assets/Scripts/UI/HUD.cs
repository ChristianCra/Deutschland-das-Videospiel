using System.Collections.Generic;
using System.Text;
using Deutschland.Core;
using UnityEngine;
using UnityEngine.UI;

namespace Deutschland.UI
{
    /// <summary>
    /// Bildschirmanzeige: Stats oben links, Quest-Tracker oben rechts,
    /// Hinweise unten, Meldungen in der Mitte, Dialogfenster unten.
    /// </summary>
    public class HUD : MonoBehaviour
    {
        public static HUD Instance { get; private set; }

        public Canvas Canvas { get; private set; }

        RectTransform _statsPanel, _questPanel, _dialoguePanel, _promptPanel, _toastPanel, _vehiclePanel;
        Text _statsText, _questText, _promptText, _toastText, _controlsText, _vehicleText;

        const string WalkControls = "WASD bewegen · Shift rennen · E interagieren/einsteigen · V Vape · P Bußgelder zahlen · F5 speichern · F9 laden · Esc Menü";
        const string DriveControls = "W Gas · S Bremse/rückwärts · A/D lenken · Leertaste Handbremse · E aussteigen · T tanken · R Pannenhilfe · F5 speichern · Esc Menü";
        Text _dialogueSpeaker, _dialogueBody, _dialogueFooter;
        RectTransform _choiceColumn;
        System.Action _onDialogueClick;

        bool _gameplayVisible;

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

        void OnSettingsChanged()
        {
            if (_controlsText != null) _controlsText.gameObject.SetActive(_gameplayVisible && GameSettings.ShowControlHints);
        }

        void OnDisable()
        {
            GameEvents.StatsChanged -= Refresh;
            GameEvents.QuestsChanged -= Refresh;
            GameEvents.Toast -= EnqueueToast;
            GameSettings.Changed -= OnSettingsChanged;
        }

        void Build()
        {
            Canvas = UIFactory.CreateCanvas("HUD Canvas", 10);
            Canvas.transform.SetParent(transform, false);
            var root = Canvas.transform;

            _statsPanel = UIFactory.Panel(root, "Stats", new Vector2(0, 1), new Vector2(0, 1), new Vector2(0, 1), new Vector2(24, -24), new Vector2(460, 330), UIFactory.PanelColor);
            _statsText = UIFactory.Label(_statsPanel, "StatsText", 26, TextAnchor.UpperLeft, Color.white, 18);

            _questPanel = UIFactory.Panel(root, "Quests", new Vector2(1, 1), new Vector2(1, 1), new Vector2(1, 1), new Vector2(-24, -24), new Vector2(520, 260), UIFactory.PanelColor);
            _questText = UIFactory.Label(_questPanel, "QuestText", 24, TextAnchor.UpperLeft, Color.white, 18);

            _promptPanel = UIFactory.Panel(root, "Prompt", new Vector2(0.5f, 0), new Vector2(0.5f, 0), new Vector2(0.5f, 0), new Vector2(0, 90), new Vector2(640, 60), UIFactory.PanelColor);
            _promptText = UIFactory.Label(_promptPanel, "PromptText", 26, TextAnchor.MiddleCenter, UIFactory.Gold, 8);

            _toastPanel = UIFactory.Panel(root, "Toast", new Vector2(0.5f, 1), new Vector2(0.5f, 1), new Vector2(0.5f, 1), new Vector2(0, -24), new Vector2(820, 70), new Color(0.55f, 0.08f, 0.08f, 0.9f));
            _toastText = UIFactory.Label(_toastPanel, "ToastText", 26, TextAnchor.MiddleCenter, Color.white, 10);

            _dialoguePanel = UIFactory.Panel(root, "Dialogue", new Vector2(0.5f, 0), new Vector2(0.5f, 0), new Vector2(0.5f, 0), new Vector2(0, 40), new Vector2(1200, 260), new Color(0.04f, 0.04f, 0.05f, 0.94f));
            var speakerBox = UIFactory.Panel(_dialoguePanel, "Speaker", new Vector2(0, 1), new Vector2(0, 1), new Vector2(0, 0), new Vector2(24, -6), new Vector2(460, 54), UIFactory.Gold);
            _dialogueSpeaker = UIFactory.Label(speakerBox, "SpeakerText", 28, TextAnchor.MiddleLeft, Color.black, 10);
            _dialogueSpeaker.fontStyle = FontStyle.Bold;
            _dialogueBody = UIFactory.Label(_dialoguePanel, "Body", 32, TextAnchor.UpperLeft, Color.white, 28);
            _dialogueFooter = UIFactory.Label(_dialoguePanel, "Footer", 24, TextAnchor.LowerRight, UIFactory.Gold, 18);
            // Klick ins Dialogfenster = weiter.
            var advance = _dialoguePanel.gameObject.AddComponent<Button>();
            advance.transition = Selectable.Transition.None;
            advance.navigation = new Navigation { mode = Navigation.Mode.None };
            advance.onClick.AddListener(() =>
            {
                MenuKit.ClearSelection();
                _onDialogueClick?.Invoke();
            });
            // Antworten als klickbare Felder, rechts über dem Dialogfenster gestapelt.
            _choiceColumn = MenuKit.Column(_dialoguePanel, "Antworten", 8f);
            _choiceColumn.anchorMin = new Vector2(1, 1);
            _choiceColumn.anchorMax = new Vector2(1, 1);
            _choiceColumn.pivot = new Vector2(1, 0);
            _choiceColumn.anchoredPosition = new Vector2(-24, 12);
            _choiceColumn.sizeDelta = new Vector2(620, 0);
            var fitter = _choiceColumn.gameObject.AddComponent<ContentSizeFitter>();
            fitter.verticalFit = ContentSizeFitter.FitMode.PreferredSize;

            var controls = new GameObject("Controls", typeof(RectTransform));
            controls.transform.SetParent(root, false);
            var crt = (RectTransform)controls.transform;
            crt.anchorMin = new Vector2(0, 0);
            crt.anchorMax = new Vector2(0, 0);
            crt.pivot = new Vector2(0, 0);
            crt.anchoredPosition = new Vector2(12, 8);
            crt.sizeDelta = new Vector2(1100, 44);
            _controlsText = UIFactory.Label(controls.transform, "ControlsText", 20, TextAnchor.LowerLeft, new Color(1, 1, 1, 0.7f), 4);
            _controlsText.text = WalkControls;

            _vehiclePanel = UIFactory.Panel(root, "Fahrzeug", new Vector2(1, 0), new Vector2(1, 0), new Vector2(1, 0), new Vector2(-24, 60), new Vector2(420, 190), UIFactory.PanelColor);
            _vehicleText = UIFactory.Label(_vehiclePanel, "FahrzeugText", 24, TextAnchor.UpperLeft, Color.white, 16);
            _vehiclePanel.gameObject.SetActive(false);

            _dialoguePanel.gameObject.SetActive(false);
            _promptPanel.gameObject.SetActive(false);
            _toastPanel.gameObject.SetActive(false);
            SetGameplayVisible(false);
        }

        /// <summary>Stats und Quest-Tracker aus, solange die Charakterauswahl offen ist.</summary>
        public void SetGameplayVisible(bool visible)
        {
            _statsPanel.gameObject.SetActive(visible);
            _questPanel.gameObject.SetActive(visible);
            _gameplayVisible = visible;
            _controlsText.gameObject.SetActive(visible && GameSettings.ShowControlHints);
            if (!visible) _vehiclePanel.gameObject.SetActive(false);
            if (visible) Refresh();
        }

        void Update()
        {
            // Countdowns (Fahrverbot, Sperrfrist) laufen auch ohne StatsChanged weiter.
            if (_statsPanel.gameObject.activeSelf && Time.unscaledTime >= _nextRefresh)
            {
                _nextRefresh = Time.unscaledTime + 1f;
                Refresh();
            }

            if (_toastPanel.gameObject.activeSelf && Time.unscaledTime > _toastUntil)
                _toastPanel.gameObject.SetActive(false);
            if (!_toastPanel.gameObject.activeSelf && _toasts.Count > 0)
            {
                _toastText.text = _toasts.Dequeue();
                _toastPanel.gameObject.SetActive(true);
                _toastUntil = Time.unscaledTime + (_toasts.Count > 0 ? 1.8f : 3f);
            }
        }

        void EnqueueToast(string message)
        {
            if (_toasts.Count > 6) _toasts.Dequeue();
            _toasts.Enqueue(message);
        }

        /// <summary>Uhrzeit aus dem Tag-Nacht-Wechsel, falls vorhanden.</summary>
        static string Uhrzeit()
        {
            var dn = World.DayNightCycle.Instance;
            return dn != null ? $"   <size=20><color=#{UIFactory.Hex(new Color(0.75f, 0.78f, 0.82f))}>{dn.ClockText}</color></size>" : "";
        }

        public void Refresh()
        {
            var gm = GameManager.Instance;
            if (gm == null || gm.Stats == null) return;
            var s = gm.Stats;
            string gold = UIFactory.Hex(UIFactory.Gold);
            string red = UIFactory.Hex(UIFactory.Red);

            var sb = new StringBuilder();
            if (gm.PlayerCharacter != null)
                sb.AppendLine($"<b>{gm.PlayerCharacter.name}</b>  <color=#{gold}>{gm.Database.FactionName(gm.PlayerCharacter.faction)}</color>" + Uhrzeit());
            sb.AppendLine($"Kontostand: <b>{s.kontostand:N0} €</b>");
            var amt = gm.Ordnung;
            string rang = gm.Database.Ordnung.Rang(s.almanLevel);
            sb.AppendLine(string.IsNullOrEmpty(rang) ? $"Alman-Level: <b>{s.almanLevel}</b>" : $"Alman-Level: <b>{s.almanLevel}</b> ({rang})");
            string stufe = amt != null ? amt.StufeName : "";
            sb.AppendLine(s.flensburgPunkte > 0 && !string.IsNullOrEmpty(stufe)
                ? $"Flensburg-Punkte: <color=#{(s.flensburgPunkte >= 6 ? red : gold)}><b>{s.flensburgPunkte}</b> ({stufe})</color>"
                : $"Flensburg-Punkte: <b>{s.flensburgPunkte}</b>");
            if (amt != null)
            {
                bool ok = !amt.Record.entzogen && !amt.Record.HatFahrverbot && amt.Record.klassen.Count > 0;
                sb.AppendLine(ok ? $"Führerschein: <b>{amt.FuehrerscheinStatus}</b>" : $"Führerschein: <color=#{red}><b>{amt.FuehrerscheinStatus}</b></color>");
            }
            sb.AppendLine(s.bussgelder > 0 ? $"Bußgelder: <color=#{red}><b>{s.bussgelder:N0} €</b></color>" : "Bußgelder: <b>0 €</b>");
            sb.Append($"Ruf: <b>{s.ruf}</b>");
            if (!string.IsNullOrEmpty(s.playerFaction))
                sb.Append($"   Fraktionsruf: <b>{s.GetFactionRep(s.playerFaction)}</b>{(gm.Factions != null ? $" ({gm.Factions.RankTitle(s.playerFaction)})" : "")}");
            _statsText.text = sb.ToString();

            var qb = new StringBuilder();
            qb.AppendLine($"<color=#{gold}><b>QUESTS</b></color>");
            int count = 0;
            foreach (var q in gm.Quests.ActiveQuests)
            {
                count++;
                var obj = gm.Quests.CurrentObjective(q);
                var state = gm.Quests.GetState(q.id);
                qb.AppendLine($"<b>{q.title}</b>");
                if (obj != null)
                {
                    qb.AppendLine(obj.count > 1 ? $"  › {obj.description} ({state.progress}/{obj.count})" : $"  › {obj.description}");
                    // Phase 5: Richtung zum Ziel, die Stadt ist groß.
                    var fokus = World.WorldStreamer.FocusPosition();
                    if (World.QuestLocator.TryFind(obj, fokus, out var target))
                        qb.AppendLine($"    <color=#9AA4AE>{World.QuestLocator.Describe(fokus, target)}</color>");
                }
            }
            if (count == 0) qb.AppendLine("Keine aktive Quest. Sprich mit Leuten.");
            _questText.text = qb.ToString();
        }

        public void SetPrompt(string text)
        {
            bool show = !string.IsNullOrEmpty(text) && !_dialoguePanel.gameObject.activeSelf;
            if (_promptPanel.gameObject.activeSelf != show) _promptPanel.gameObject.SetActive(show);
            if (show) _promptText.text = text;
        }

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
                }, 54f, 26);
                b.navigation = new Navigation { mode = Navigation.Mode.None };
            }
        }

        public void HideDialogue()
        {
            _onDialogueClick = null;
            _dialoguePanel.gameObject.SetActive(false);
        }

        /// <summary>Tacho-Anzeige unten rechts. null blendet sie aus und stellt die Lauf-Steuerung wieder her.</summary>
        public void SetVehicleInfo(string text)
        {
            bool show = !string.IsNullOrEmpty(text);
            if (_vehiclePanel.gameObject.activeSelf != show)
            {
                _vehiclePanel.gameObject.SetActive(show);
                _controlsText.text = show ? DriveControls : WalkControls;
            }
            if (show) _vehicleText.text = text;
        }
    }
}
