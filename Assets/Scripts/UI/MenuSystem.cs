using System.Collections.Generic;
using System.IO;
using Deutschland.Core;
using Deutschland.Data;
using Deutschland.Save;
using UnityEngine;
using UnityEngine.UI;

namespace Deutschland.UI
{
    /// <summary>
    /// Hauptmenü, Pausenmenü (Esc), Optionen, Speicherplätze, Tastenbelegung und Credits.
    /// Jeder Bildschirm wird beim Öffnen neu gebaut, damit Speicherplätze und Werte immer stimmen.
    /// Esc / Gamepad-B geht eine Ebene zurück.
    /// </summary>
    public class MenuSystem : MonoBehaviour
    {
        public static MenuSystem Instance { get; private set; }

        enum Screen { None, Main, Pause, Options, Controls, Slots, Credits }

        Canvas _canvas;
        RectTransform _root;
        Screen _screen = Screen.None;
        readonly Stack<Screen> _back = new Stack<Screen>();
        bool _slotsForSave;
        int _openedFrame = -1;
        RectTransform _creditsScroll;
        RectTransform _side;

        /// <summary>True, solange ein Menübildschirm offen ist.</summary>
        public bool IsOpen => _screen != Screen.None;

        void Awake()
        {
            Instance = this;
            MenuKit.EnsureEventSystem();
            _canvas = UIFactory.CreateCanvas("Menü Canvas", 60);
            _canvas.transform.SetParent(transform, false);
            _root = (RectTransform)_canvas.transform;
        }

        void OnDestroy()
        {
            if (Instance == this) Instance = null;
        }

        void Start()
        {
            var gm = GameManager.Instance;
            if (gm != null && gm.InCharacterSelect) ShowMain();
        }

        void Update()
        {
            var gm = GameManager.Instance;
            if (gm == null) return;

            if (_screen == Screen.None)
            {
                // Esc im laufenden Spiel öffnet die Pause. Während der Charakterauswahl kümmert die sich selbst um Esc.
                if (!gm.InCharacterSelect && InputReader.PausePressed) OpenPause();
                return;
            }

            if (_screen == Screen.Credits && _creditsScroll != null)
            {
                _creditsScroll.anchoredPosition += new Vector2(0f, 45f * Time.unscaledDeltaTime);
                // Durchgelaufen: von unten neu beginnen.
                var window = (RectTransform)_creditsScroll.parent;
                if (_creditsScroll.anchoredPosition.y > _creditsScroll.rect.height + window.rect.height)
                    _creditsScroll.anchoredPosition = Vector2.zero;
            }

            if (Time.frameCount == _openedFrame) return;
            if (InputReader.BackPressed) Back();
        }

        // ---------- Navigation ----------

        void Open(Screen screen, bool remember = true)
        {
            if (remember && _screen != Screen.None && _screen != screen) _back.Push(_screen);
            _screen = screen;
            _openedFrame = Time.frameCount;
            Clear();
            _canvas.gameObject.SetActive(true);
            switch (screen)
            {
                case Screen.Main: BuildMain(); break;
                case Screen.Pause: BuildPause(); break;
                case Screen.Options: BuildOptions(); break;
                case Screen.Controls: BuildControls(); break;
                case Screen.Slots: BuildSlots(); break;
                case Screen.Credits: BuildCredits(); break;
            }
        }

        void Back()
        {
            if (_back.Count > 0)
            {
                Open(_back.Pop(), remember: false);
                return;
            }
            // Ganz oben: Pause schließt, das Hauptmenü bleibt.
            if (_screen == Screen.Pause) Resume();
        }

        void CloseAll()
        {
            _back.Clear();
            _screen = Screen.None;
            Clear();
            _canvas.gameObject.SetActive(false);
            MenuKit.ClearSelection();
        }

        void Clear()
        {
            _creditsScroll = null;
            _side = null;
            // Erst abhängen, dann zerstören: Destroy wirkt erst am Ende des Frames.
            for (int i = _root.childCount - 1; i >= 0; i--)
            {
                var child = _root.GetChild(i);
                child.SetParent(null, false);
                Destroy(child.gameObject);
            }
        }

        public void ShowMain()
        {
            _back.Clear();
            Open(Screen.Main, remember: false);
        }

        public void OpenPause()
        {
            var gm = GameManager.Instance;
            if (gm == null || gm.InCharacterSelect) return;
            gm.SetPaused(true);
            _back.Clear();
            Open(Screen.Pause, remember: false);
        }

        void Resume()
        {
            CloseAll();
            if (GameManager.Instance != null) GameManager.Instance.SetPaused(false);
        }

        // ---------- Gemeinsame Rahmen ----------

        /// <summary>Linke Spalte über der Welt, mit Schwarz-Rot-Gold-Kante. Für Hauptmenü und Unterseiten davon.</summary>
        RectTransform SideFrame(string title, string subtitle, float width = 700f, float spacing = 12f)
        {
            var shade = UIFactory.Panel(_root, "Abdunkeln", Vector2.zero, Vector2.one, new Vector2(0.5f, 0.5f), Vector2.zero, Vector2.zero, new Color(0f, 0f, 0f, 0.35f));
            var side = UIFactory.Panel(shade, "Spalte", new Vector2(0f, 0f), new Vector2(0f, 1f), new Vector2(0f, 0.5f), Vector2.zero, new Vector2(width, 0f), new Color(0.04f, 0.045f, 0.055f, 0.93f));
            Color[] stripes = { new Color(0.08f, 0.08f, 0.08f), UIFactory.Red, UIFactory.Gold };
            for (int i = 0; i < 3; i++)
                    UIFactory.Panel(side, "Kante" + i, new Vector2(1f, 0f), new Vector2(1f, 1f), new Vector2(0f, 0.5f), new Vector2(i * 8f, 0f), new Vector2(8f, 0f), stripes[i]);
            _side = side;

            var col = MenuKit.Column(side, "Inhalt", spacing);
            bool main = subtitle != null;
            MenuKit.Stretch(col, 70f, main ? 90f : 44f, 70f, 40f);
            var t = MenuKit.Heading(col, title, main ? 72 : 46, Color.white, main ? 90f : 64f);
            t.fontStyle = FontStyle.Bold;
            if (main)
            {
                MenuKit.Heading(col, subtitle, 30, UIFactory.Gold, 50f);
                MenuKit.Heading(col, "", 10, Color.white, 40f);
            }
            return col;
        }

        /// <summary>Kasten in der Mitte über abgedunkelter Welt, für das Pausenmenü und seine Unterseiten.</summary>
        RectTransform CenterFrame(string title, float width, float height, float spacing = 10f)
        {
            var shade = UIFactory.Panel(_root, "Abdunkeln", Vector2.zero, Vector2.one, new Vector2(0.5f, 0.5f), Vector2.zero, Vector2.zero, new Color(0f, 0f, 0f, 0.6f));
            var box = UIFactory.Panel(shade, "Kasten", new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(width, height), new Color(0.05f, 0.055f, 0.065f, 0.97f));
            Color[] stripes = { new Color(0.08f, 0.08f, 0.08f), UIFactory.Red, UIFactory.Gold };
            for (int i = 0; i < 3; i++)
                UIFactory.Panel(box, "Streifen" + i, new Vector2(0f, 1f), new Vector2(1f, 1f), new Vector2(0.5f, 1f), new Vector2(0f, -i * 6f), new Vector2(0f, 6f), stripes[i]);
            var col = MenuKit.Column(box, "Inhalt", spacing);
            MenuKit.Stretch(col, 50f, 36f, 50f, 30f);
            var t = MenuKit.Heading(col, title, 44, Color.white, 64f);
            t.fontStyle = FontStyle.Bold;
            return col;
        }

        /// <summary>Unterseiten sehen im Hauptmenü wie das Hauptmenü aus, in der Pause wie die Pause.</summary>
        bool FromPause => GameManager.Instance != null && !GameManager.Instance.InCharacterSelect;

        RectTransform SubFrame(string title, float width, float height, float spacing = 10f) =>
            FromPause ? CenterFrame(title, width, height, spacing) : SideFrame(title, null, width, spacing);

        // ---------- Hauptmenü ----------

        void BuildMain()
        {
            var col = SideFrame("DEUTSCHLAND", "Das Videospiel");
            Button first = null;
            int latest = SaveSystem.LatestSlot;
            if (latest >= 0)
            {
                var info = SaveSystem.Info(latest);
                string detail = info.exists ? $"  <size=20><color=#{UIFactory.Hex(MenuKit.Muted)}>{info.figur} · {info.savedAt}</color></size>" : "";
                first = MenuKit.AddButton(col, "Fortsetzen" + detail, () => Load(latest));
            }
            var neu = MenuKit.AddButton(col, "Neues Spiel", NewGame);
            if (first == null) first = neu;
            var laden = MenuKit.AddButton(col, "Spiel laden", () => OpenSlots(false));
            laden.interactable = SaveSystem.HasAnySave;
            MenuKit.AddButton(col, "Optionen", () => Open(Screen.Options));
            MenuKit.AddButton(col, "Credits", () => Open(Screen.Credits));
            MenuKit.ConfirmButton(col, "Beenden", "Wirklich beenden? Nochmal drücken", Quit);

            var footer = UIFactory.Panel(_side, "Fuß", new Vector2(0f, 0f), new Vector2(1f, 0f), new Vector2(0.5f, 0f), new Vector2(0f, 20f), new Vector2(0f, 40f), new Color(0f, 0f, 0f, 0f));
            UIFactory.Label(footer, "Text", 18, TextAnchor.MiddleLeft, MenuKit.Muted, 70f).text =
                "Alpha-Prototyp · Satire, alle Figuren frei erfunden · Esc zurück";
            MenuKit.Select(first);
        }

        void NewGame()
        {
            var select = FindFirstObjectByType<CharacterSelectScreen>();
            if (select == null)
            {
                // Szene ohne Auswahl: mit der ersten Figur loslegen.
                var gm = GameManager.Instance;
                var chars = gm.Database.World.playableCharacters;
                CloseAll();
                gm.StartNewGame(chars.Length > 0 ? chars[0] : null);
                return;
            }
            CloseAll();
            select.Open(ShowMain);
        }

        void Load(int slot)
        {
            var gm = GameManager.Instance;
            if (gm == null) return;
            if (gm.LoadGame(slot))
            {
                CloseAll();
                var select = FindFirstObjectByType<CharacterSelectScreen>();
                if (select != null) select.Hide();
            }
        }

        static void Quit()
        {
#if UNITY_EDITOR
            UnityEditor.EditorApplication.isPlaying = false;
#else
            Application.Quit();
#endif
        }

        // ---------- Pause ----------

        void BuildPause()
        {
            var gm = GameManager.Instance;
            var col = CenterFrame("Pause", 640f, 720f);
            string info = gm.PlayerCharacter != null ? $"{gm.PlayerCharacter.name} · Spielzeit {MenuKit.Duration(gm.PlayTime)}" : "";
            MenuKit.Heading(col, info, 22, MenuKit.Muted, 36f);
            var weiter = MenuKit.AddButton(col, "Weiterspielen", Resume);
            var speichern = MenuKit.AddButton(col, "Speichern", () => OpenSlots(true));
            speichern.interactable = gm.CanSaveNow;
            var laden = MenuKit.AddButton(col, "Laden", () => OpenSlots(false));
            laden.interactable = SaveSystem.HasAnySave;
            MenuKit.AddButton(col, "Optionen", () => Open(Screen.Options));
            MenuKit.ConfirmButton(col, "Hauptmenü", "Ungespeichertes geht verloren. Nochmal drücken", () =>
            {
                CloseAll();
                GameManager.Instance.ReturnToMainMenu();
                ShowMain();
            });
            MenuKit.ConfirmButton(col, "Spiel beenden", "Ungespeichertes geht verloren. Nochmal drücken", Quit);
            MenuKit.Select(weiter);
        }

        // ---------- Speicherplätze ----------

        void OpenSlots(bool save)
        {
            _slotsForSave = save;
            Open(Screen.Slots);
        }

        void BuildSlots()
        {
            bool save = _slotsForSave;
            var col = SubFrame(save ? "Speichern" : "Laden", 900f, 700f);
            MenuKit.Heading(col, save ? "Wähle einen Platz. Belegte Plätze werden nach Rückfrage überschrieben." : "Welcher Spielstand?", 22, MenuKit.Muted, 40f);
            Button first = null;
            for (int slot = 0; slot < SaveSystem.SlotCount; slot++)
            {
                if (save && slot == SaveSystem.AutoSlot) continue;
                var info = SaveSystem.Info(slot);
                string name = SaveSystem.SlotName(slot) + (slot == SaveSystem.QuickSlot ? "  <size=18>(F5/F9)</size>" : "");
                string detail = info.exists
                    ? $"<size=20><color=#{UIFactory.Hex(MenuKit.Muted)}>{info.figur} · {info.kontostand:N0} € · {MenuKit.Duration(info.spielzeit)} · {info.savedAt}</color></size>"
                    : $"<size=20><color=#{UIFactory.Hex(MenuKit.Muted)}>– leer –</color></size>";
                string label = name + "\n" + detail;
                int s = slot;
                Button b;
                if (save && info.exists)
                    b = MenuKit.ConfirmButton(col, label, $"{SaveSystem.SlotName(slot)} überschreiben? Nochmal drücken", () => SaveTo(s), 78f);
                else if (save)
                    b = MenuKit.AddButton(col, label, () => SaveTo(s), 78f);
                else
                {
                    b = MenuKit.AddButton(col, label, () => Load(s), 78f);
                    b.interactable = info.exists;
                }
                if (first == null && b.interactable) first = b;
            }
            var zurueck = MenuKit.AddButton(col, "Zurück", Back);
            MenuKit.Select(first != null ? first : zurueck);
        }

        void SaveTo(int slot)
        {
            var gm = GameManager.Instance;
            if (gm == null || !gm.CanSaveNow) return;
            gm.SaveGame(slot);
            Open(Screen.Slots, remember: false);
        }

        // ---------- Optionen ----------

        void BuildOptions()
        {
            var col = SubFrame("Optionen", 900f, 1040f, 5f);
            var gold = UIFactory.Hex(UIFactory.Gold);

            MenuKit.Heading(col, "Audio", 24, UIFactory.Gold, 30f);
            var first = MenuKit.Option(col, "Gesamtlautstärke", () => GameSettings.MasterVolume + " %", d => GameSettings.MasterVolume += d * 10);
            MenuKit.Option(col, "Musik", () => GameSettings.MusicVolume + " %", d => GameSettings.MusicVolume += d * 10);
            MenuKit.Option(col, "Effekte", () => GameSettings.EffectsVolume + " %", d => GameSettings.EffectsVolume += d * 10);
            MenuKit.Option(col, "Stimmen", () => GameSettings.VoiceVolume + " %", d => GameSettings.VoiceVolume += d * 10);

            MenuKit.Heading(col, "Grafik", 24, UIFactory.Gold, 30f);
            MenuKit.Option(col, "Qualität", () => QualitySettings.names.Length > 0 ? QualitySettings.names[QualitySettings.GetQualityLevel()] : "–", d =>
            {
                int n = QualitySettings.names.Length;
                if (n > 0) GameSettings.QualityLevel = (QualitySettings.GetQualityLevel() + d + n) % n;
            });
            MenuKit.Option(col, "Vollbild", () => MenuKit.OnOff(GameSettings.Fullscreen), d => GameSettings.Fullscreen = !GameSettings.Fullscreen);
            MenuKit.Option(col, "Auflösung", ResolutionLabel, d =>
            {
                int n = GameSettings.Resolutions.Length;
                if (n == 0) return;
                int i = GameSettings.ResolutionIndex < 0 ? CurrentResolutionIndex() : GameSettings.ResolutionIndex;
                GameSettings.ResolutionIndex = (i + d + n) % n;
            });
            MenuKit.Option(col, "VSync", () => MenuKit.OnOff(GameSettings.VSync), d => GameSettings.VSync = !GameSettings.VSync);
            MenuKit.Option(col, "Bildrate begrenzen", () => GameSettings.FpsLimit == 0 ? "Aus" : GameSettings.FpsLimit + " FPS",
                d => GameSettings.FpsLimit = GameSettings.Step(GameSettings.FpsSteps, GameSettings.FpsLimit, d));
            MenuKit.Option(col, "Sichtweite", () => GameSettings.ViewDistance + " m",
                d => GameSettings.ViewDistance = GameSettings.Step(GameSettings.ViewSteps, GameSettings.ViewDistance, d));
            MenuKit.Option(col, "Schatten", () => MenuKit.OnOff(GameSettings.Shadows), d => GameSettings.Shadows = !GameSettings.Shadows);
            MenuKit.Option(col, "Nachbearbeitung", () => MenuKit.OnOff(GameSettings.PostProcessing), d => GameSettings.PostProcessing = !GameSettings.PostProcessing);

            MenuKit.Heading(col, "Steuerung", 24, UIFactory.Gold, 30f);
            MenuKit.Option(col, "Kameraabstand", () => GameSettings.CameraDistance <= 80 ? "Nah" : GameSettings.CameraDistance >= 130 ? "Weit" : "Normal",
                d => GameSettings.CameraDistance = GameSettings.Step(GameSettings.CameraSteps, GameSettings.CameraDistance, d));
            MenuKit.Option(col, "Tastenhinweise im HUD", () => MenuKit.OnOff(GameSettings.ShowControlHints), d => GameSettings.ShowControlHints = !GameSettings.ShowControlHints);
            MenuKit.AddButton(col, "Tastenbelegung ansehen", () => Open(Screen.Controls), 40f, 24);

            MenuKit.Heading(col, "", 10, Color.white, 8f);
            MenuKit.ConfirmButton(col, "Standard wiederherstellen", "Alles zurücksetzen? Nochmal drücken", () =>
            {
                GameSettings.ResetAll();
                Open(Screen.Options, remember: false);
            }, 40f);
            MenuKit.AddButton(col, $"<color=#{gold}>Zurück</color>", Back, 40f, 24);
            MenuKit.Select(first.GetComponent<Selectable>());
        }

        static string ResolutionLabel()
        {
            var res = GameSettings.Resolutions;
            int i = GameSettings.ResolutionIndex;
            if (Application.isEditor) return "im Editor fest";
            if (i < 0 || i >= res.Length) return $"{UnityEngine.Screen.width} × {UnityEngine.Screen.height}";
            return $"{res[i].width} × {res[i].height}";
        }

        static int CurrentResolutionIndex()
        {
            var res = GameSettings.Resolutions;
            for (int i = 0; i < res.Length; i++)
                if (res[i].width == UnityEngine.Screen.width && res[i].height == UnityEngine.Screen.height) return i;
            return Mathf.Max(0, res.Length - 1);
        }

        // ---------- Tastenbelegung ----------

        static readonly string[,] Keys =
        {
            { "WASD / Pfeile", "Laufen, im Auto Gas, Bremse, Lenken" },
            { "Shift", "Rennen" },
            { "E", "Sprechen, untersuchen, einsteigen, aussteigen" },
            { "1 – 9", "Antwort im Dialog wählen" },
            { "Leertaste", "Dialog weiter, im Auto Handbremse" },
            { "T", "Tanken, beim TÖV Hauptuntersuchung" },
            { "R", "Pannenhilfe bei leerem Tank" },
            { "V", "Zug von der Vape: kurz schneller laufen" },
            { "P", "Offene Bußgelder bezahlen" },
            { "M", "Stadtkarte" },
            { "F", "Fraktionen" },
            { "B", "Besitz: Immobilien und Unternehmen" },
            { "F5 / F9", "Schnellspeichern / Schnellladen" },
            { "Esc", "Pause, im Menü zurück" },
            { "Gamepad", "Linker Stick laufen, A interagieren, B Handbremse/zurück, Start Pause" },
        };

        void BuildControls()
        {
            var col = SubFrame("Tastenbelegung", 900f, 900f);
            var sb = new System.Text.StringBuilder();
            string gold = UIFactory.Hex(UIFactory.Gold);
            for (int i = 0; i < Keys.GetLength(0); i++)
                sb.Append($"<color=#{gold}><b>{Keys[i, 0]}</b></color>\n      {Keys[i, 1]}\n");
            var holder = new GameObject("Liste", typeof(RectTransform), typeof(LayoutElement));
            holder.transform.SetParent(col, false);
            holder.GetComponent<LayoutElement>().preferredHeight = 640f;
            UIFactory.Label(holder.transform, "Text", 21, TextAnchor.UpperLeft, Color.white, 4f).text = sb.ToString();
            MenuKit.Heading(col, "Eigene Belegung kommt mit der Steam-Version.", 20, MenuKit.Muted, 30f);
            MenuKit.Select(MenuKit.AddButton(col, "Zurück", Back));
        }

        // ---------- Credits ----------

        void BuildCredits()
        {
            var shade = UIFactory.Panel(_root, "Hintergrund", Vector2.zero, Vector2.one, new Vector2(0.5f, 0.5f), Vector2.zero, Vector2.zero, new Color(0.03f, 0.03f, 0.04f, 0.97f));
            var mask = UIFactory.Panel(shade, "Fenster", new Vector2(0.5f, 0f), new Vector2(0.5f, 1f), new Vector2(0.5f, 0.5f), new Vector2(0f, 20f), new Vector2(1100f, -180f), new Color(0f, 0f, 0f, 0f));
            mask.gameObject.AddComponent<RectMask2D>();

            var scroll = new GameObject("Laufband", typeof(RectTransform), typeof(ContentSizeFitter));
            scroll.transform.SetParent(mask, false);
            _creditsScroll = (RectTransform)scroll.transform;
            _creditsScroll.anchorMin = new Vector2(0f, 0f);
            _creditsScroll.anchorMax = new Vector2(1f, 0f);
            _creditsScroll.pivot = new Vector2(0.5f, 1f);
            _creditsScroll.anchoredPosition = Vector2.zero;
            scroll.GetComponent<ContentSizeFitter>().verticalFit = ContentSizeFitter.FitMode.PreferredSize;
            var text = scroll.AddComponent<Text>();
            text.font = UIFactory.DefaultFont;
            text.fontSize = 28;
            text.alignment = TextAnchor.UpperCenter;
            text.color = Color.white;
            text.supportRichText = true;
            text.horizontalOverflow = HorizontalWrapMode.Wrap;
            text.verticalOverflow = VerticalWrapMode.Overflow;
            text.text = CreditsText();

            var bottom = UIFactory.Panel(shade, "Unten", new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), new Vector2(0f, 30f), new Vector2(360f, 70f), new Color(0f, 0f, 0f, 0f));
            var col = MenuKit.Column(bottom, "Knopf");
            MenuKit.Stretch(col, 0f, 0f, 0f, 0f);
            MenuKit.Select(MenuKit.AddButton(col, "Zurück", Back));
        }

        /// <summary>
        /// Credits aus StreamingAssets/Data/credits.txt (frei editierbar, z. B. für Asset-Pakete).
        /// Zeilen mit # am Anfang werden als Überschrift gezeigt.
        /// </summary>
        static string CreditsText()
        {
            string path = Path.Combine(GameDatabase.DataFolder, "credits.txt");
            string raw = File.Exists(path) ? File.ReadAllText(path) : "# Deutschland – Das Videospiel\nIdee und Spieldesign: Christian";
            // Aktive Asset-Pakete aus grafik.json automatisch dazu.
            var gm = GameManager.Instance;
            if (gm != null && gm.Database != null && gm.Database.Grafik.pakete != null)
            {
                var pakete = new System.Text.StringBuilder();
                foreach (var p in gm.Database.Grafik.pakete)
                    if (p != null && p.aktiv) pakete.Append($"{p.name}\n<size=22>{p.autor} · {p.lizenz}</size>\n");
                if (pakete.Length > 0) raw += "\n## Asset-Pakete\n" + pakete;
            }
            var sb = new System.Text.StringBuilder();
            string gold = UIFactory.Hex(UIFactory.Gold);
            foreach (var line in raw.Replace("\r", "").Split('\n'))
            {
                if (line.StartsWith("# ")) sb.Append($"\n<size=44><b>{line.Substring(2)}</b></size>\n");
                else if (line.StartsWith("## ")) sb.Append($"\n<color=#{gold}><size=32>{line.Substring(3)}</size></color>\n");
                else sb.Append(line).Append('\n');
            }
            return sb.ToString();
        }
    }
}
