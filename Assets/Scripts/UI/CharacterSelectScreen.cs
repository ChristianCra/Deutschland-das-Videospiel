using System;
using System.Collections.Generic;
using System.Text;
using Deutschland.Characters;
using Deutschland.Core;
using Deutschland.Data;
using Deutschland.Save;
using UnityEngine;
using UnityEngine.UI;

namespace Deutschland.UI
{
    /// <summary>
    /// Charakterauswahl für ein neues Spiel. Jede spielbare Figur aus world.json gehört einer Fraktion an
    /// und startet mit eigenen Boni. Wird aus dem Hauptmenü geöffnet.
    /// Steuerung: Maus, Pfeile/WASD blättern, 1-8 direkt wählen, Enter/Leertaste bestätigen,
    /// Esc zurück ins Hauptmenü, F9 Schnellspeicher laden.
    /// </summary>
    public class CharacterSelectScreen : MonoBehaviour
    {
        static readonly string[] PortraitOrder =
        {
            "kevin_kleinanzeigen", "brigitte_buergeramt", "imbiss_ingo", "logistik_lars",
            "politesse_petra", "schaffnerin_sabine", "kurven_kalle", "jungpolitiker_jonas"
        };

        Canvas _canvas;
        Text _cardText, _footer, _initials, _portraitFaction;
        Image _colorBar, _portrait;
        RawImage _portraitArt;
        readonly List<Button> _entries = new List<Button>();
        readonly List<Text> _entryTexts = new List<Text>();
        int _index;
        int _openedFrame = -1;
        bool _open;
        Action _onBack;
        PlayableCharacterData[] _characters;

        void Start()
        {
            var gm = GameManager.Instance;
            if (gm == null) return;
            _characters = gm.Database.World.playableCharacters;
            if (_characters == null || _characters.Length == 0)
            {
                Debug.LogError("[Charakterauswahl] world.json enthält keine playableCharacters.");
                return;
            }
            Build();
            Render();
            _canvas.gameObject.SetActive(false);
            // Ohne Hauptmenü (alte Szene ohne MenuSystem) direkt öffnen.
            if (MenuSystem.Instance == null && gm.InCharacterSelect) Open(null);
        }

        /// <summary>Auswahl zeigen. onBack wird bei Esc aufgerufen (zurück ins Hauptmenü).</summary>
        public void Open(Action onBack)
        {
            if (_canvas == null) return;
            _onBack = onBack;
            _open = true;
            _openedFrame = Time.frameCount;
            _canvas.gameObject.SetActive(true);
            MenuKit.ClearSelection();
            Render();
        }

        public void Hide()
        {
            _open = false;
            if (_canvas != null) _canvas.gameObject.SetActive(false);
        }

        void Build()
        {
            MenuKit.EnsureEventSystem();
            _canvas = UIFactory.CreateCanvas("Charakterauswahl Canvas", 55);
            _canvas.transform.SetParent(transform, false);
            var root = _canvas.transform;

            var bg = UIFactory.Panel(root, "Hintergrund", Vector2.zero, Vector2.one, new Vector2(0.5f, 0.5f), Vector2.zero, Vector2.zero, UiStyle.Backdrop, false);
            UiStyle.Dots(bg, new Color(1f, 1f, 1f, 0.06f));

            // Kleiner Schwarz-Rot-Gold-Akzent über dem Titel.
            UiStyle.FlagAccent(bg, new Vector2(0.5f, 1), new Vector2(0.5f, 1), new Vector2(0, -34));

            var titleBox = UIFactory.Panel(bg, "Titel", new Vector2(0, 1), new Vector2(1, 1), new Vector2(0.5f, 1), new Vector2(0, -50), new Vector2(0, 120), new Color(0, 0, 0, 0));
            var title = UIFactory.Label(titleBox, "TitelText", 72, TextAnchor.MiddleCenter, UiStyle.TextOnDark, 0);
            UiStyle.Title(title, -1f);
            title.text = "WÄHLE DEINE FIGUR\n<size=30><color=#" + UIFactory.Hex(UiStyle.Sun) + ">Deine Fraktion. Dein Schicksal. Dein Bußgeldbescheid.</color></size>";

            // Liste links: anklickbare Einträge.
            var listPanel = UIFactory.Panel(bg, "Liste", new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(1, 0.5f), new Vector2(-380, -20), new Vector2(420, 600), UiStyle.CardStrong);
            var col = MenuKit.Column(listPanel, "Einträge", 6f, 14);
            MenuKit.Stretch(col, 0, 0, 0, 0);
            for (int i = 0; i < _characters.Length; i++)
            {
                int idx = i;
                var b = MenuKit.AddButton(col, _characters[i].name, () => { _index = idx; Render(); }, 64f, 24);
                b.navigation = new Navigation { mode = Navigation.Mode.None };
                _entries.Add(b);
                _entryTexts.Add(MenuKit.LabelOf(b));
            }

            // Die acht Porträts liegen in einem Atlas, in derselben Reihenfolge wie die Figurenliste.
            var portraitBox = UIFactory.Panel(bg, "Porträt", new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(-170, 40), new Vector2(380, 480), UiStyle.CardStrong);
            _portrait = UIFactory.Panel(portraitBox, "Farbe", new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0, -30), new Vector2(320, 320), Color.white).GetComponent<Image>();
            _initials = UIFactory.Label(_portrait.transform, "Initialen", 150, TextAnchor.MiddleCenter, UiStyle.Ink, 0);
            UiStyle.Title(_initials, 0f);
            var art = new GameObject("Figurenbild", typeof(RectTransform), typeof(RawImage));
            art.transform.SetParent(_portrait.transform, false);
            MenuKit.Stretch((RectTransform)art.transform, 0, 0, 0, 0);
            _portraitArt = art.GetComponent<RawImage>();
            _portraitArt.raycastTarget = false;
            _portraitArt.texture = Resources.Load<Texture2D>("Portraets/Auswahl");
            var factionBox = UIFactory.Panel(portraitBox, "Fraktion", new Vector2(0, 0), new Vector2(1, 0), new Vector2(0.5f, 0), new Vector2(0, 20), new Vector2(-40, 100), new Color(0, 0, 0, 0));
            _portraitFaction = UIFactory.Label(factionBox, "Text", 26, TextAnchor.MiddleCenter, UiStyle.Text, 0);

            // Karte rechts: Beschreibung und Boni.
            var card = UIFactory.Panel(bg, "Karte", new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0, 0.5f), new Vector2(40, -20), new Vector2(760, 600), UiStyle.CardStrong);
            _colorBar = UIFactory.Panel(card, "Farbe", new Vector2(0, 0), new Vector2(0, 1), new Vector2(0, 0.5f), Vector2.zero, new Vector2(18, 0), Color.white, false).GetComponent<Image>();
            _cardText = UIFactory.Label(card, "KartenText", 28, TextAnchor.UpperLeft, UiStyle.Text, 40);

            // Knöpfe unten.
            var buttons = UIFactory.Panel(bg, "Knöpfe", new Vector2(0.5f, 0), new Vector2(0.5f, 0), new Vector2(0.5f, 0), new Vector2(0, 110), new Vector2(760, 64), new Color(0, 0, 0, 0));
            var row = new GameObject("Reihe", typeof(RectTransform), typeof(HorizontalLayoutGroup));
            row.transform.SetParent(buttons, false);
            MenuKit.Stretch((RectTransform)row.transform, 0, 0, 0, 0);
            var h = row.GetComponent<HorizontalLayoutGroup>();
            h.spacing = 20f;
            h.childControlWidth = true;
            h.childControlHeight = true;
            h.childForceExpandWidth = true;
            h.childForceExpandHeight = true;
            var back = MenuKit.AddButton(row.transform, "Zurück  <size=20>(Esc)</size>", GoBack, 64f);
            back.navigation = new Navigation { mode = Navigation.Mode.None };
            var go = MenuKit.AddButton(row.transform, "<b>Aussehen wählen</b>  <size=20>(Enter)</size>", Confirm, 64f);
            go.navigation = new Navigation { mode = Navigation.Mode.None };

            var footerBox = UIFactory.Panel(bg, "Fußzeile", new Vector2(0, 0), new Vector2(1, 0), new Vector2(0.5f, 0), new Vector2(0, 36), new Vector2(0, 50), new Color(0, 0, 0, 0));
            _footer = UIFactory.Label(footerBox, "FooterText", 22, TextAnchor.MiddleCenter, UiStyle.TextOnDark, 0);
        }

        void Update()
        {
            var gm = GameManager.Instance;
            if (!_open || _canvas == null || gm == null) return;
            if (!gm.InCharacterSelect)
            {
                Hide();
                return;
            }
            // Derselbe Tastendruck, der die Auswahl geöffnet hat, soll nicht gleich eine Figur wählen.
            if (Time.frameCount == _openedFrame) return;

            int step = InputReader.HorizontalStep + InputReader.VerticalStep;
            if (step != 0)
            {
                _index = (_index + Math.Sign(step) + _characters.Length) % _characters.Length;
                Render();
            }

            int n = InputReader.NumberPressed;
            if (n >= 1 && n <= _characters.Length)
            {
                _index = n - 1;
                Render();
            }

            if (InputReader.ConfirmPressed) Confirm();
            else if (InputReader.BackPressed && _onBack != null) GoBack();
            else if (InputReader.LoadPressed && SaveSystem.HasSave)
            {
                if (gm.LoadGame()) Hide();
            }
        }

        void Confirm()
        {
            var gm = GameManager.Instance;
            if (!_open || gm == null) return;
            var character = _characters[_index];
            bool weiblich = character.id == "brigitte_buergeramt" || character.id == "politesse_petra" ||
                            character.id == "schaffnerin_sabine";
            Hide();
            WardrobeScreen.Open(transform, character.id, new PlayerLook { body = weiblich ? 2 : 1 },
                look => gm.StartNewGame(character, look), () => Open(_onBack));
        }

        void GoBack()
        {
            if (_onBack == null) return;
            Hide();
            _onBack();
        }

        void Render()
        {
            var gm = GameManager.Instance;
            if (gm == null || _cardText == null) return;
            var c = _characters[_index];
            if (!ColorUtility.TryParseHtmlString(c.color, out Color color)) color = Color.white;
            _colorBar.color = color;
            _portrait.color = color;
            _initials.text = Initials(c.name);
            int cell = Array.IndexOf(PortraitOrder, c.id);
            bool portraitExists = _portraitArt.texture != null && cell >= 0;
            _portraitArt.gameObject.SetActive(portraitExists);
            _initials.gameObject.SetActive(!portraitExists);
            if (portraitExists)
                _portraitArt.uvRect = new Rect((cell % 4) * .25f + .002f, (1 - cell / 4) * .5f + .004f, .246f, .492f);
            string gold = UIFactory.Hex(UIFactory.Gold);
            _portraitFaction.text = $"<b>{gm.Database.FactionName(c.faction)}</b>\n<size=22><color=#{UIFactory.Hex(MenuKit.Muted)}>{c.job}</color></size>";

            var sb = new StringBuilder();
            sb.AppendLine($"<size=46><b>{c.name}</b></size>");
            sb.AppendLine($"<color=#{gold}>{gm.Database.FactionName(c.faction)}</color>  ·  {c.job}");
            sb.AppendLine();
            sb.AppendLine(c.description);
            sb.AppendLine();
            sb.AppendLine($"<b>Perk:</b> {c.perk}");
            sb.AppendLine();
            sb.AppendLine("<b>Startboni</b>");
            sb.AppendLine($"Kontostand {Signed(c.kontostandBonus)} €   Alman level {Signed(c.almanLevelBonus)}   Ruf {Signed(c.rufBonus)}");
            sb.Append($"Fraktionsruf {gm.Database.FactionName(c.faction)} +{c.startFactionRep}");
            _cardText.text = sb.ToString();

            for (int i = 0; i < _entryTexts.Count; i++)
            {
                var p = _characters[i];
                string line = $"{i + 1}  {p.name}";
                _entryTexts[i].text = i == _index ? $"<color=#{gold}><b>{line}</b></color>" : line;
                var colors = _entries[i].colors;
                colors.normalColor = i == _index ? MenuKit.ButtonHover : MenuKit.ButtonNormal;
                _entries[i].colors = colors;
            }

            _footer.text = "Maus oder ← → ↑ ↓ blättern   ·   1–8 wählen   ·   Enter bestätigen   ·   Esc zurück" + (SaveSystem.HasSave ? $"   ·   {KeyBindings.Label(GameKey.Load)} Schnellspeicher laden" : "");
        }

        static string Initials(string name)
        {
            if (string.IsNullOrEmpty(name)) return "?";
            var sb = new StringBuilder();
            foreach (var part in name.Split(' '))
                if (part.Length > 0 && char.IsUpper(part[0]) && sb.Length < 2) sb.Append(part[0]);
            return sb.Length > 0 ? sb.ToString() : name.Substring(0, 1).ToUpperInvariant();
        }

        static string Signed(int v) => v >= 0 ? "+" + v : v.ToString();
    }
}
