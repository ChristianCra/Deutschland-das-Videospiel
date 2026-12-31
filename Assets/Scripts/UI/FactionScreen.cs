using System.Text;
using Deutschland.Core;
using Deutschland.Dialogue;
using UnityEngine;
using UnityEngine.UI;

namespace Deutschland.UI
{
    /// <summary>Scrollbare Fraktionsübersicht mit Ruf, Rang, Vorteilen und Rivalen.</summary>
    public class FactionScreen : MonoBehaviour
    {
        public static FactionScreen Instance { get; private set; }
        public bool IsOpen => _canvas != null && _canvas.gameObject.activeInHierarchy;

        Canvas _canvas;
        RectTransform _content;
        ScrollRect _scroll;
        Text _subtitle;
        Text _hint;
        float _nextRefresh;
        string _lastState;

        public void Close() => _canvas?.gameObject.SetActive(false);

        void Awake() => Instance = this;

        void OnDestroy()
        {
            if (Instance == this) Instance = null;
        }

        void Start()
        {
            MenuKit.EnsureEventSystem();
            _canvas = UIFactory.CreateCanvas("Fraktionen", 49);
            _canvas.transform.SetParent(transform, false);
            _canvas.GetComponent<CanvasScaler>().matchWidthOrHeight = 1f;
            var panel = UIFactory.Panel(_canvas.transform, "Fenster", new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(1200f, 920f), UiStyle.CardStrong);
            var title = UIFactory.Label(panel, "Titel", 42, TextAnchor.UpperLeft, UiStyle.Text, 0);
            SetTop(title.rectTransform, 32, -22, 1136, 54);
            title.text = "FRAKTIONEN";
            UiStyle.Title(title, 0);
            _subtitle = UIFactory.Label(panel, "Untertitel", 21, TextAnchor.UpperLeft, UiStyle.TextMuted, 0);
            SetTop(_subtitle.rectTransform, 34, -80, 1132, 60);
            _hint = UIFactory.Label(panel, "Hinweis", 19, TextAnchor.MiddleRight, UiStyle.TextMuted, 0);
            SetTop(_hint.rectTransform, 700, -25, 460, 40);


            var view = UIFactory.Panel(panel, "Scrollbereich", new Vector2(0, 0), new Vector2(1, 1), new Vector2(0.5f, 0.5f), new Vector2(0, -68), new Vector2(-60, -160), new Color(0, 0, 0, 0), false);
            view.gameObject.AddComponent<RectMask2D>();
            _scroll = view.gameObject.AddComponent<ScrollRect>();
            _scroll.horizontal = false;
            _scroll.scrollSensitivity = 55f;
            _scroll.movementType = ScrollRect.MovementType.Clamped;
            _scroll.viewport = view;
            var contentObject = new GameObject("Fraktionskarten", typeof(RectTransform));
            contentObject.transform.SetParent(view, false);
            _content = (RectTransform)contentObject.transform;
            _content.anchorMin = new Vector2(0, 1);
            _content.anchorMax = new Vector2(1, 1);
            _content.pivot = new Vector2(0.5f, 1);
            _content.anchoredPosition = Vector2.zero;
            _content.sizeDelta = Vector2.zero;
            _scroll.content = _content;
            _canvas.gameObject.SetActive(false);
        }

        void Update()
        {
            var gm = GameManager.Instance;
            if (gm == null || gm.InCharacterSelect || gm.Factions == null)
            {
                if (_canvas != null && _canvas.gameObject.activeSelf) _canvas.gameObject.SetActive(false);
                return;
            }
            bool dialog = gm.Paused || (DialogueManager.Instance != null && DialogueManager.Instance.BlocksInput);
            if (InputReader.FactionsPressed && !dialog)
            {
                _canvas.gameObject.SetActive(!_canvas.gameObject.activeSelf);
                _hint.text = $"Mausrad: blättern   ·   {KeyBindings.Label(GameKey.Factions)}: schließen";
                _nextRefresh = 0f;
            }
            if (!_canvas.gameObject.activeSelf || Time.unscaledTime < _nextRefresh) return;
            _nextRefresh = Time.unscaledTime + 0.5f;
            var state = new StringBuilder(gm.Stats.playerFaction);
            foreach (var faction in gm.Database.World.factions)
                state.Append('|').Append(gm.Stats.GetFactionRep(faction.id));
            string current = state.ToString();
            if (current == _lastState) return;
            Refresh(gm);
            _lastState = current;
        }

        void Refresh(GameManager gm)
        {
            float scrollPosition = _lastState == null ? 1f : _scroll.verticalNormalizedPosition;
            for (int i = _content.childCount - 1; i >= 0; i--)
            {
                var child = _content.GetChild(i).gameObject;
                child.SetActive(false);
                Destroy(child);
            }
            _subtitle.text = $"Deine Fraktion: <b><color=#{UIFactory.Hex(UiStyle.Accent)}>{gm.Database.FactionName(gm.Stats.playerFaction)}</color></b>   ·   Questgeld: +10 % pro Rang";
            float y = 6f;
            foreach (var faction in gm.Database.World.factions)
            {
                bool mine = faction.id == gm.Stats.playerFaction;
                int rep = gm.Stats.GetFactionRep(faction.id);
                int next = gm.Factions.RepToNextRank(faction.id);
                var details = new StringBuilder();
                details.Append($"<b>Ruf:</b> {rep}     <b>Rang:</b> {gm.Factions.RankTitle(faction.id)}     ");
                details.Append(next > 0 ? $"<color=#{UIFactory.Hex(UiStyle.TextMuted)}>Noch {next} Ruf bis zum nächsten Rang</color>" : $"<color=#{UIFactory.Hex(UiStyle.TextMuted)}>Höchster Rang erreicht</color>");
                var active = gm.Factions.ActivePerks(faction.id, out var locked);
                details.Append("\n<b>Vorteile</b>");
                if (active.Count == 0 && locked.Count == 0) details.Append(": Keine");
                foreach (var perk in active) details.Append($"\n<color=#31752C>Freigeschaltet: {perk}</color>");
                foreach (var perk in locked) details.Append($"\n<color=#{UIFactory.Hex(UiStyle.TextMuted)}>Gesperrt: {perk}</color>");
                details.Append("\n<b>Rivalen:</b> ");
                if (faction.rivalen.Length == 0) details.Append("Keine");
                for (int i = 0; i < faction.rivalen.Length; i++)
                    details.Append(i == 0 ? "" : ", ").Append(gm.Database.FactionName(faction.rivalen[i]));

                var card = UIFactory.Panel(_content, faction.name, new Vector2(0, 1), new Vector2(1, 1), new Vector2(0.5f, 1), new Vector2(0, -y), new Vector2(-16, 200), mine ? new Color(1f, 0.90f, 0.62f) : new Color(1f, 0.985f, 0.95f));
                var icon = UIFactory.Icon(card, FactionIcon(faction.id), mine ? UiStyle.Accent : UiStyle.Blue, 36);
                SetTop(icon.rectTransform, 194, -18, 36, 36);
                var texture = Resources.Load<Texture2D>("Fraktionen/" + faction.id);
                if (texture != null)
                {
                    var frame = UIFactory.Panel(card, "Bildrahmen", Vector2.up, Vector2.up, Vector2.up,
                        new Vector2(18, -16), new Vector2(160, 160), UiStyle.Ink, false);
                    frame.GetComponent<UnityEngine.UI.Image>().raycastTarget = false;
                    var art = new GameObject("Fraktionsbild", typeof(RectTransform), typeof(RawImage));
                    art.transform.SetParent(frame, false);
                    var image = art.GetComponent<RawImage>();
                    image.texture = texture;
                    image.raycastTarget = false;
                    SetTop(image.rectTransform, 3, -3, 154, 154);
                }
                var heading = UIFactory.Label(card, "Name", 27, TextAnchor.MiddleLeft, UiStyle.Text, 0);
                SetTop(heading.rectTransform, 242, -15, 850, 42);
                heading.text = faction.name + (mine ? "   ·   DEINE FRAKTION" : "");
                var body = UIFactory.Label(card, "Eigenschaften", 21, TextAnchor.UpperLeft, UiStyle.Text, 0);
                SetTop(body.rectTransform, 244, -62, 840, 1000);
                body.text = details.ToString();
                float height = Mathf.Max(texture != null ? 192f : 135f, body.preferredHeight + 82f);
                body.rectTransform.SetSizeWithCurrentAnchors(RectTransform.Axis.Vertical, height - 76f);
                card.SetSizeWithCurrentAnchors(RectTransform.Axis.Vertical, height);
                y += height + 16f;
            }
            _content.sizeDelta = new Vector2(0, y + 6f);
            Canvas.ForceUpdateCanvases();
            _scroll.verticalNormalizedPosition = scrollPosition;
        }

        static string FactionIcon(string id)
        {
            switch (id)
            {
                case "industrie": return "auto";
                case "gastronomie":
                case "kaffee": return "krug";
                case "buerokratie": return "ticket";
                case "polizei": return "schild";
                case "bahn": return "uhr";
                case "fussball":
                case "politik": return "flagge";
                case "tech": return "blitz";
                case "casino": return "muenze";
                case "klimakleber": return "tropfen";
                default: return "stern";
            }
        }

        static void SetTop(RectTransform rect, float x, float y, float width, float height)
        {
            rect.anchorMin = rect.anchorMax = new Vector2(0, 1);
            rect.pivot = new Vector2(0, 1);
            rect.anchoredPosition = new Vector2(x, y);
            rect.sizeDelta = new Vector2(width, height);
        }
    }
}
