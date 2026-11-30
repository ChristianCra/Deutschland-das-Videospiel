using System.Text;
using Deutschland.Core;
using Deutschland.Data;
using Deutschland.Save;
using UnityEngine;
using UnityEngine.UI;

namespace Deutschland.UI
{
    /// <summary>
    /// Charakterauswahl beim Spielstart. Jede spielbare Figur aus world.json gehört einer Fraktion an
    /// und startet mit eigenen Boni. Steuerung: Pfeile/A-D blättern, 1-8 direkt wählen,
    /// Enter/Leertaste bestätigen, F9 Spielstand laden.
    /// </summary>
    public class CharacterSelectScreen : MonoBehaviour
    {
        Canvas _canvas;
        RectTransform _card, _colorBar;
        Text _title, _cardText, _list, _footer;
        Image _colorBarImage;
        int _index;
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
        }

        void Build()
        {
            _canvas = UIFactory.CreateCanvas("Charakterauswahl Canvas", 50);
            _canvas.transform.SetParent(transform, false);
            var root = _canvas.transform;

            var bg = UIFactory.Panel(root, "Hintergrund", Vector2.zero, Vector2.one, new Vector2(0.5f, 0.5f), Vector2.zero, Vector2.zero, new Color(0.05f, 0.05f, 0.06f, 0.96f));

            // Schwarz-Rot-Gold-Streifen oben
            Color[] stripes = { new Color(0.08f, 0.08f, 0.08f), UIFactory.Red, UIFactory.Gold };
            for (int i = 0; i < 3; i++)
                UIFactory.Panel(bg, "Streifen" + i, new Vector2(0, 1), new Vector2(1, 1), new Vector2(0.5f, 1), new Vector2(0, -i * 10), new Vector2(0, 10), stripes[i]);

            var titleBox = new GameObject("Titel", typeof(RectTransform));
            titleBox.transform.SetParent(bg, false);
            var trt = (RectTransform)titleBox.transform;
            trt.anchorMin = new Vector2(0, 1);
            trt.anchorMax = new Vector2(1, 1);
            trt.pivot = new Vector2(0.5f, 1);
            trt.anchoredPosition = new Vector2(0, -50);
            trt.sizeDelta = new Vector2(0, 140);
            _title = UIFactory.Label(titleBox.transform, "TitelText", 64, TextAnchor.MiddleCenter, Color.white, 0);
            _title.fontStyle = FontStyle.Bold;
            _title.text = "DEUTSCHLAND – DAS VIDEOSPIEL\n<size=30><color=#" + UIFactory.Hex(UIFactory.Gold) + ">Wähle deine Figur. Deine Fraktion. Dein Schicksal.</color></size>";

            _card = UIFactory.Panel(bg, "Karte", new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0, 0.5f), new Vector2(-40, -10), new Vector2(760, 520), new Color(0.12f, 0.12f, 0.14f, 1f));
            _colorBar = UIFactory.Panel(_card, "Farbe", new Vector2(0, 0), new Vector2(0, 1), new Vector2(0, 0.5f), Vector2.zero, new Vector2(18, 0), Color.white);
            _colorBarImage = _colorBar.GetComponent<Image>();
            _cardText = UIFactory.Label(_card, "KartenText", 30, TextAnchor.UpperLeft, Color.white, 40);

            var listPanel = UIFactory.Panel(bg, "Liste", new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(1, 0.5f), new Vector2(-80, -10), new Vector2(560, 520), new Color(0.09f, 0.09f, 0.1f, 1f));
            _list = UIFactory.Label(listPanel, "ListText", 28, TextAnchor.UpperLeft, Color.white, 30);

            var footerBox = new GameObject("Fußzeile", typeof(RectTransform));
            footerBox.transform.SetParent(bg, false);
            var frt = (RectTransform)footerBox.transform;
            frt.anchorMin = new Vector2(0, 0);
            frt.anchorMax = new Vector2(1, 0);
            frt.pivot = new Vector2(0.5f, 0);
            frt.anchoredPosition = new Vector2(0, 40);
            frt.sizeDelta = new Vector2(0, 60);
            _footer = UIFactory.Label(footerBox.transform, "FooterText", 26, TextAnchor.MiddleCenter, UIFactory.Gold, 0);
        }

        void Update()
        {
            var gm = GameManager.Instance;
            if (_canvas == null || gm == null || !gm.InCharacterSelect) return;

            int step = InputReader.HorizontalStep;
            if (step != 0)
            {
                _index = (_index + step + _characters.Length) % _characters.Length;
                Render();
            }

            int n = InputReader.NumberPressed;
            if (n >= 1 && n <= _characters.Length)
            {
                _index = n - 1;
                Render();
            }

            if (InputReader.ConfirmPressed)
            {
                gm.StartNewGame(_characters[_index]);
                Close();
            }
            else if (InputReader.LoadPressed && SaveSystem.HasSave)
            {
                if (gm.LoadGame()) Close();
            }
        }

        void Render()
        {
            var gm = GameManager.Instance;
            var c = _characters[_index];
            if (!ColorUtility.TryParseHtmlString(c.color, out Color color)) color = Color.white;
            _colorBarImage.color = color;

            string gold = UIFactory.Hex(UIFactory.Gold);
            var sb = new StringBuilder();
            sb.AppendLine($"<size=48><b>{c.name}</b></size>");
            sb.AppendLine($"<color=#{gold}>{gm.Database.FactionName(c.faction)}</color>  ·  {c.job}");
            sb.AppendLine();
            sb.AppendLine(c.description);
            sb.AppendLine();
            sb.AppendLine($"<b>Perk:</b> {c.perk}");
            sb.AppendLine();
            sb.AppendLine("<b>Startboni</b>");
            sb.AppendLine($"Kontostand {Signed(c.kontostandBonus)} €   Alman-Level {Signed(c.almanLevelBonus)}   Ruf {Signed(c.rufBonus)}");
            sb.Append($"Fraktionsruf {gm.Database.FactionName(c.faction)} +{c.startFactionRep}");
            _cardText.text = sb.ToString();

            var lb = new StringBuilder();
            for (int i = 0; i < _characters.Length; i++)
            {
                var p = _characters[i];
                string line = $"[{i + 1}] {p.name}  <size=22>({gm.Database.FactionName(p.faction)})</size>";
                lb.AppendLine(i == _index ? $"<color=#{gold}><b>› {line}</b></color>" : $"   {line}");
            }
            _list.text = lb.ToString();

            _footer.text = "← → blättern   ·   1–8 wählen   ·   Enter bestätigen" + (SaveSystem.HasSave ? "   ·   F9 Spielstand laden" : "");
        }

        static string Signed(int v) => v >= 0 ? "+" + v : v.ToString();

        void Close()
        {
            if (_canvas != null) Destroy(_canvas.gameObject);
            _canvas = null;
            enabled = false;
        }
    }
}
