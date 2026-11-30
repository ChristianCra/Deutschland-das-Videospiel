using System.Text;
using Deutschland.Core;
using Deutschland.Dialogue;
using UnityEngine;
using UnityEngine.UI;

namespace Deutschland.UI
{
    /// <summary>Fraktionsübersicht auf F: Ruf, Rang, nächster Rang, Vorteile und Rivalen (Phase 5).</summary>
    public class FactionScreen : MonoBehaviour
    {
        Canvas _canvas;
        Text _text;
        float _nextRefresh;

        void Start()
        {
            _canvas = UIFactory.CreateCanvas("Fraktionen", 49);
            _canvas.transform.SetParent(transform, false);
            var panel = UIFactory.Panel(_canvas.transform, "Fenster", new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(1000f, 860f), UIFactory.PanelColor);
            _text = UIFactory.Label(panel, "Text", 19, TextAnchor.UpperLeft, Color.white, 28f);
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
                _nextRefresh = 0f;
            }
            if (!_canvas.gameObject.activeSelf || Time.unscaledTime < _nextRefresh) return;
            _nextRefresh = Time.unscaledTime + 0.5f;
            _text.text = Build(gm);
        }

        static string Build(GameManager gm)
        {
            var db = gm.Database;
            var f = gm.Factions;
            var sb = new StringBuilder();
            sb.Append("<size=28><b>Fraktionen</b></size>   <size=16>(F schließt)</size>\n");
            sb.Append($"Deine Fraktion: <color=#FFD24D>{db.FactionName(gm.Stats.playerFaction)}</color>. Höherer Rang = mehr Geld für Quests dieser Fraktion (+10 % pro Rang).\n\n");
            foreach (var faction in db.World.factions)
            {
                int rep = gm.Stats.GetFactionRep(faction.id);
                bool mine = faction.id == gm.Stats.playerFaction;
                int next = f.RepToNextRank(faction.id);
                sb.Append(mine ? "<color=#FFD24D>" : "").Append($"<b>{faction.name}</b>").Append(mine ? "</color>" : "");
                sb.Append($"  Ruf {rep}  ·  {f.RankTitle(faction.id)}");
                if (next > 0) sb.Append($"  <color=#9AA4AE>(noch {next} bis zum nächsten Rang)</color>");
                sb.Append('\n');
                var active = f.ActivePerks(faction.id, out var locked);
                foreach (var p in active) sb.Append("   <color=#7CD67C>✓ ").Append(p).Append("</color>\n");
                foreach (var p in locked) sb.Append("   <color=#8A8F96>○ ").Append(p).Append("</color>\n");
                if (faction.rivalen.Length > 0)
                {
                    sb.Append("   <color=#D98080>Rivalen: ");
                    for (int i = 0; i < faction.rivalen.Length; i++)
                        sb.Append(i > 0 ? ", " : "").Append(db.FactionName(faction.rivalen[i]));
                    sb.Append("</color>\n");
                }
            }
            return sb.ToString();
        }
    }
}
