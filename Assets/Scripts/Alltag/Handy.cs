using System.Collections.Generic;
using System.Text;
using Deutschland.Core;
using Deutschland.Dialogue;
using Deutschland.Quests;
using Deutschland.UI;
using UnityEngine;
using UnityEngine.UI;

namespace Deutschland.Alltag
{
    /// <summary>
    /// Handy auf Tab: Meme-Feed, Quests, Konto, Wetter und Zettel (später auch Erfolge).
    /// Der Feed füllt sich von selbst und reagiert auf das, was im Spiel passiert
    /// (Quest geschafft, geblitzt, alle Neune, Ärger mit den Nachbarn ...).
    /// </summary>
    public class Handy : MonoBehaviour
    {
        public static Handy Instance { get; private set; }

        AlltagSystem _sys;
        Canvas _canvas;
        Text _kopf, _inhalt;
        readonly List<Button> _tabKnoepfe = new List<Button>();
        readonly List<string> _tabs = new List<string>();
        int _tab;
        float _bisPost = 20f, _nextRefresh;

        HandyData D => _sys.Daten.handy;
        public bool IstOffen => _canvas != null && _canvas.gameObject.activeSelf;

        /// <summary>Weitere Apps (Name, Inhalt). Die Erfolge hängen sich hier ein.</summary>
        public static readonly List<KeyValuePair<string, System.Func<string>>> Apps = new List<KeyValuePair<string, System.Func<string>>>();

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void ResetStatics() => Apps.Clear();

        public void Init(AlltagSystem sys)
        {
            _sys = sys;
            Instance = this;
            GameEvents.QuestFinished += OnQuest;
            GameEvents.TrafficViolation += OnVerstoss;
            AlltagSystem.Gezaehlt += OnGezaehlt;
            Baue();
        }

        void OnDestroy()
        {
            GameEvents.QuestFinished -= OnQuest;
            GameEvents.TrafficViolation -= OnVerstoss;
            AlltagSystem.Gezaehlt -= OnGezaehlt;
            if (Instance == this) Instance = null;
        }

        // ---------- Feed ----------

        public void Poste(string konto, string text)
        {
            var s = _sys.State;
            s.feed.Insert(0, new Post { konto = konto, text = text, likes = Random.Range(3, 4000), zeit = _sys.Stunde });
            if (s.feed.Count > 40) s.feed.RemoveAt(s.feed.Count - 1);
            s.feedUngelesen++;
            _nextRefresh = 0f;
        }

        void PosteEreignis(string ereignis, string platzhalter = "")
        {
            foreach (var e in D.ereignisse)
            {
                if (e.ereignis != ereignis || e.posts.Length == 0) continue;
                var p = e.posts[Random.Range(0, e.posts.Length)];
                Poste(p.konto, p.text.Replace("{x}", platzhalter).Replace("{figur}", FigurName()));
                return;
            }
        }

        static string FigurName()
        {
            var gm = GameManager.Instance;
            return gm != null && gm.PlayerCharacter != null ? gm.PlayerCharacter.name : "jemand";
        }

        void OnQuest(string questId)
        {
            var q = GameManager.Instance != null ? GameManager.Instance.Database.GetQuest(questId) : null;
            PosteEreignis("quest", q != null ? q.title : questId);
        }

        void OnVerstoss(string id, int euro) => PosteEreignis("verstoss", euro + " €");

        void OnGezaehlt(string key, int wert) => PosteEreignis(key, wert.ToString());

        // ---------- Oberfläche ----------

        void Baue()
        {
            _canvas = UIFactory.CreateCanvas("Handy", 55);
            _canvas.transform.SetParent(transform, false);
            var rahmen = UIFactory.Panel(_canvas.transform, "Handy", new Vector2(1, 0.5f), new Vector2(1, 0.5f), new Vector2(1, 0.5f), new Vector2(-60, 0), new Vector2(500, 900), UiStyle.Ink);
            var screen = UIFactory.Panel(rahmen, "Bildschirm", Vector2.zero, Vector2.one, new Vector2(0.5f, 0.5f), Vector2.zero, Vector2.zero, UiStyle.Paper);
            MenuKit.Stretch(screen, 16, 40, 16, 40);

            var kopf = new GameObject("Kopf", typeof(RectTransform)).GetComponent<RectTransform>();
            kopf.SetParent(screen, false);
            MenuKit.Stretch(kopf, 10, 6, 10, 820 - 50);
            _kopf = UIFactory.Label(kopf, "Text", 20, TextAnchor.MiddleLeft, UiStyle.TextMuted, 4f);

            var tabs = new GameObject("Apps", typeof(RectTransform), typeof(GridLayoutGroup)).GetComponent<RectTransform>();
            tabs.SetParent(screen, false);
            MenuKit.Stretch(tabs, 8, 52, 8, 820 - 160);
            var grid = tabs.GetComponent<GridLayoutGroup>();
            grid.cellSize = new Vector2(107, 48);
            grid.spacing = new Vector2(6, 6);
            grid.childAlignment = TextAnchor.UpperCenter;

            _tabs.Clear();
            _tabs.AddRange(new[] { "Feed", "Quests", "Konto", "Wetter", "Zettel", "Zwerge", "Rennen" });
            foreach (var app in Apps) _tabs.Add(app.Key);
            for (int i = 0; i < _tabs.Count; i++)
            {
                int idx = i;
                var b = MenuKit.AddButton(tabs, _tabs[i], () => { _tab = idx; _nextRefresh = 0f; }, 48f, 18);
                var t = MenuKit.LabelOf(b);
                if (t != null) t.alignment = TextAnchor.MiddleCenter;
                _tabKnoepfe.Add(b);
            }

            var inhalt = new GameObject("Inhalt", typeof(RectTransform)).GetComponent<RectTransform>();
            inhalt.SetParent(screen, false);
            MenuKit.Stretch(inhalt, 12, 170, 12, 12);
            _inhalt = UIFactory.Label(inhalt, "Text", 20, TextAnchor.UpperLeft, UiStyle.Text, 4f);
            _inhalt.verticalOverflow = VerticalWrapMode.Truncate;
            _canvas.gameObject.SetActive(false);
        }

        void Update()
        {
            var gm = GameManager.Instance;
            if (gm == null || gm.InCharacterSelect || gm.Stats == null)
            {
                if (IstOffen) Zeige(false);
                return;
            }
            if (!gm.Paused)
            {
                _bisPost -= Time.deltaTime;
                if (_bisPost <= 0f && D.posts.Length > 0)
                {
                    _bisPost = D.postsAlle * Random.Range(0.6f, 1.4f);
                    var p = D.posts[Random.Range(0, D.posts.Length)];
                    Poste(p.konto, p.text);
                }
            }
            bool blockiert = gm.Paused || MinispielFenster.Offen != null || (DialogueManager.Instance != null && DialogueManager.Instance.BlocksInput);
            if (!blockiert && AlltagInput.Down(string.IsNullOrEmpty(D.taste) ? "Tab" : D.taste)) Zeige(!IstOffen);
            else if (IstOffen && (AlltagInput.Down("Backspace") || blockiert)) Zeige(false);
            if (!IstOffen || Time.unscaledTime < _nextRefresh) return;
            _nextRefresh = Time.unscaledTime + 0.5f;
            Fuelle(gm);
        }

        void Zeige(bool an)
        {
            _canvas.gameObject.SetActive(an);
            var gm = GameManager.Instance;
            if (gm != null && gm.player != null && !gm.InCharacterSelect) gm.player.InputLocked = an;
            _nextRefresh = 0f;
            if (an) _sys.Zaehle("handy_geoeffnet");
        }

        void Fuelle(GameManager gm)
        {
            _kopf.text = $"{_sys.Wochentag.Substring(0, 2)} {_sys.Datum}   {(DayNightCycle() ?? "")}   ·   Akku 3 %   ·   1 Balken (Funkloch)";
            for (int i = 0; i < _tabKnoepfe.Count; i++)
            {
                var t = MenuKit.LabelOf(_tabKnoepfe[i]);
                string name = _tabs[i];
                if (name == "Feed" && _sys.State.feedUngelesen > 0) name += $" ({_sys.State.feedUngelesen})";
                if (name == "Zettel" && _sys.Nachbarn.UngeleseneZettel > 0) name += $" ({_sys.Nachbarn.UngeleseneZettel})";
                if (t != null) t.text = i == _tab ? $"<b>{name}</b>" : name;
            }
            string tab = _tab < _tabs.Count ? _tabs[_tab] : "Feed";
            switch (tab)
            {
                case "Feed": _inhalt.text = Feed(); break;
                case "Quests": _inhalt.text = Quests(gm); break;
                case "Konto": _inhalt.text = Konto(gm); break;
                case "Wetter": _inhalt.text = WetterApp(); break;
                case "Zwerge": _inhalt.text = Stadt.Gartenzwerg.HandyText(gm); break;
                case "Rennen": _inhalt.text = Stadt.Rennen.HandyText(gm); break;
                case "Zettel": _inhalt.text = ZettelApp(); break;
                default:
                    foreach (var app in Apps)
                        if (app.Key == tab) _inhalt.text = app.Value();
                    break;
            }
        }

        static string DayNightCycle() => World.DayNightCycle.Instance != null ? World.DayNightCycle.Instance.ClockText : null;

        string Feed()
        {
            var s = _sys.State;
            s.feedUngelesen = 0;
            if (s.feed.Count == 0) return "<b>Memegram</b>\n\nNoch nichts los. Scroll später nochmal.";
            var sb = new StringBuilder("<b>Memegram</b>\n\n");
            int n = 0;
            foreach (var p in s.feed)
            {
                if (n++ >= 6) break;
                int h = Mathf.FloorToInt(p.zeit), m = Mathf.FloorToInt(p.zeit % 1f * 60f);
                sb.Append($"<b>{p.konto}</b>  <color=#7A7480>{h:00}:{m:00}</color>\n{p.text}\n<color=#C0504D>♥</color> {p.likes}\n\n");
            }
            return sb.ToString();
        }

        static string Quests(GameManager gm)
        {
            var sb = new StringBuilder("<b>Aufgaben</b>\n\n");
            int n = 0;
            if (gm.Quests != null)
                foreach (var q in gm.Quests.ActiveQuests)
                {
                    var obj = gm.Quests.CurrentObjective(q);
                    sb.Append($"<b>{q.title}</b>\n{(obj != null ? obj.description : q.summary)}\n<color=#7A7480>von {gm.Database.CharacterName(q.giverId)}</color>\n\n");
                    n++;
                }
            if (n == 0) sb.Append("Keine offenen Aufgaben. Genieß es, das hält nicht lange.");
            return sb.ToString();
        }

        string Konto(GameManager gm)
        {
            var st = gm.Stats;
            var sb = new StringBuilder("<b>Sparkasse Musterstadt Mobil</b>\n\n");
            sb.Append($"Kontostand: <b>{st.kontostand:N0} €</b>\n");
            if (st.bussgelder > 0) sb.Append($"Offene Bußgelder: <color=#C0504D>{st.bussgelder} €</color> (P zahlt)\n");
            sb.Append($"Flensburg: {st.flensburgPunkte} Punkte\nAlman level: {st.almanLevel}\nRuf: {st.ruf}\n");
            if (gm.Wirtschaft != null)
                sb.Append($"\nGeschätzter Monatsgewinn (Besitz): {gm.Wirtschaft.GeschaetzterMonatsgewinn():N0} €\n");
            if (st.titles.Count > 0) sb.Append($"\nTitel: {string.Join(", ", st.titles)}\n");
            sb.Append($"\n<color=#7A7480>Kontoführungsgebühr: 4,95 € im Monat. Für die App: 0,50 € pro Öffnen. Scherz. Noch.</color>");
            return sb.ToString();
        }

        string WetterApp()
        {
            var w = _sys.Wetter;
            var j = _sys.Jahreszeit;
            var sb = new StringBuilder("<b>Wetter</b>\n\n");
            sb.Append($"Jetzt: <b>{w.Kurzbericht}</b>\n");
            if (j != null) sb.Append($"Jahreszeit: {j.name} ({j.tempMin:0} bis {j.tempMax:0} °C)\n");
            sb.Append($"\nAussichten: {AlltagSystem.Zufall(D.wetterSprueche, "Wechselhaft.")}\n");
            var ruhe = _sys.Nachbarn.AktuelleRuhezeit;
            sb.Append(ruhe != null ? $"\n<color=#C0504D>Gerade {ruhe.name}.</color> Leise sein!" : "\nKeine Ruhezeit. Rasenmäher frei.");
            foreach (var f in _sys.Daten.feste.feste)
                sb.Append($"\n{f.name}: {(_sys.Feste.IstOffen(f) ? "<color=#2E7D32>geöffnet</color>" : "zu")}");
            return sb.ToString();
        }

        string ZettelApp()
        {
            var s = _sys.State;
            var sb = new StringBuilder("<b>Hausgemeinschaft Südallee 7</b> (WhatsApp-Gruppe, 48 Mitglieder)\n\n");
            if (s.zettel.Count == 0) return sb.Append("Nur ein Foto von einem Fahrrad im Hausflur. Mit drei Ausrufezeichen.").ToString();
            sb.Append($"Beschwerden über dich: {s.beschwerden}\n\n");
            int n = 0;
            foreach (var z in s.zettel)
            {
                if (n++ >= 4) break;
                sb.Append($"<b>{z.von}</b> <color=#7A7480>{z.datum}</color>\n{z.text}\n\n");
                z.gelesen = true;
            }
            return sb.ToString();
        }
    }
}
