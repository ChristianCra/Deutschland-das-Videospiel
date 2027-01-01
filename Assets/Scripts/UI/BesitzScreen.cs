using System.Text;
using Deutschland.Core;
using Deutschland.Dialogue;
using UnityEngine;
using UnityEngine.UI;

namespace Deutschland.UI
{
    /// <summary>Besitzübersicht auf B: Immobilien, Unternehmen, letzte Monatsabrechnung (Phase 6).</summary>
    public class BesitzScreen : MonoBehaviour
    {
        Canvas _canvas;
        Text _text;
        float _nextRefresh;

        void Start()
        {
            _canvas = UIFactory.CreateCanvas("Besitz", 48);
            _canvas.transform.SetParent(transform, false);
            var panel = UIFactory.Panel(_canvas.transform, "Fenster", new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(1000f, 820f), UiStyle.CardStrong);
            _text = UIFactory.Label(panel, "Text", 20, TextAnchor.UpperLeft, UiStyle.Text, 28f);
            _canvas.gameObject.SetActive(false);
        }

        void Update()
        {
            var gm = GameManager.Instance;
            if (gm == null || gm.InCharacterSelect || gm.Wirtschaft == null)
            {
                if (_canvas != null && _canvas.gameObject.activeSelf) _canvas.gameObject.SetActive(false);
                return;
            }
            bool dialog = gm.Paused || (DialogueManager.Instance != null && DialogueManager.Instance.BlocksInput);
            if (InputReader.BesitzPressed && !dialog)
            {
                _canvas.gameObject.SetActive(!_canvas.gameObject.activeSelf);
                _nextRefresh = 0f;
            }
            if (!_canvas.gameObject.activeSelf || Time.unscaledTime < _nextRefresh) return;
            _nextRefresh = Time.unscaledTime + 1f;
            _text.text = Build(gm);
        }

        static string Build(GameManager gm)
        {
            var w = gm.Wirtschaft;
            var data = gm.Database.Wirtschaft;
            var sb = new StringBuilder();
            sb.Append("<size=28><b>Besitz</b></size>   <size=16>(B schließt)</size>\n");
            sb.Append($"Kontostand: <b>{gm.Stats.kontostand:N0} €</b>\n");
            sb.Append(w.Uebersicht()).Append('\n');

            sb.Append("<b>Immobilien</b>\n");
            if (w.State.immobilien.Count == 0) sb.Append("   keine. Makler-Schilder stehen überall in der Stadt (blau).\n");
            foreach (var b in w.State.immobilien)
            {
                var d = data.Immobilie(b.id);
                if (d == null) continue;
                sb.Append($"   {d.name}: Wert {b.wert:N0} €, Miete {d.miete:N0} €, Nebenkosten {d.nebenkosten:N0} €\n");
            }
            sb.Append("\n<b>Unternehmen</b>\n");
            if (w.State.unternehmen.Count == 0) sb.Append("   keine. Unternehmen haben gelbe Schilder und brauchen einen Gewerbeschein.\n");
            foreach (var b in w.State.unternehmen)
            {
                var d = data.Unternehmen(b.id);
                if (d == null) continue;
                sb.Append($"   {d.name}: letzter Monat {(b.letzterGewinn >= 0 ? "+" : "")}{b.letzterGewinn:N0} €, Ausbauten {b.ausbauten.Count}/{d.ausbauten.Length}, Personal {b.personal.Count}/{data.maxPersonal}, {w.Preis(b).name}\n");
            }
            if (w.State.letzteAbrechnung.Count > 0)
            {
                sb.Append($"\n<b>{data.texte.abrechnungTitel} (Monat {w.State.monat})</b>\n");
                foreach (var z in w.State.letzteAbrechnung) sb.Append("   ").Append(z).Append('\n');
            }
            return sb.ToString();
        }
    }
}
