using System.Collections.Generic;
using Deutschland.Core;
using Deutschland.Data;
using Deutschland.Dialogue;
using Deutschland.Player;
using Deutschland.World;
using UnityEngine;

namespace Deutschland.Economy
{
    /// <summary>
    /// Makler-Schild vor einer Immobilie oder einem Unternehmen (Phase 6).
    /// [E] zeigt Preis und Ertrag und bietet Kaufen, Verkaufen oder Ausbauen an.
    /// </summary>
    public partial class BesitzSchild : Interactable
    {
        public string besitzId;
        public bool istUnternehmen;
        public NameTag schildText;

        float _nextLabel;

        BesitzData Daten
        {
            get
            {
                var db = GameManager.Instance != null ? GameManager.Instance.Database : null;
                if (db == null) return null;
                return istUnternehmen ? (BesitzData)db.Wirtschaft.Unternehmen(besitzId) : db.Wirtschaft.Immobilie(besitzId);
            }
        }

        public override string Prompt
        {
            get
            {
                var d = Daten;
                var w = GameManager.Instance != null ? GameManager.Instance.Wirtschaft : null;
                if (d == null || w == null) return "Schild lesen";
                return w.Besitzt(besitzId) ? $"{d.name} verwalten" : $"{d.name} ansehen ({d.kaufpreis:N0} €)";
            }
        }

        void Update()
        {
            // Schild-Text alle zwei Sekunden auffrischen (Besitz kann sich ändern).
            if (schildText == null || Time.time < _nextLabel) return;
            _nextLabel = Time.time + 2f;
            var d = Daten;
            var w = GameManager.Instance != null ? GameManager.Instance.Wirtschaft : null;
            if (d == null) return;
            schildText.SetText(w != null && w.Besitzt(besitzId) ? $"{d.name}\nDEIN EIGENTUM" : $"{d.name}\nZU VERKAUFEN: {d.kaufpreis:N0} €");
        }

        public override void Interact(PlayerInteractor player)
        {
            var gm = GameManager.Instance;
            var dm = DialogueManager.Instance;
            var d = Daten;
            if (gm == null || dm == null || d == null || gm.Wirtschaft == null) return;
            var w = gm.Wirtschaft;
            var data = gm.Database.Wirtschaft;
            string makler = data.texte.makler;
            var lines = new List<DialogueLine>();
            var choices = new List<DialogueChoice>();

            if (!w.Besitzt(besitzId))
            {
                if (data.texte.maklerSprueche.Length > 0)
                    lines.Add(new DialogueLine(makler, data.texte.maklerSprueche[Random.Range(0, data.texte.maklerSprueche.Length)]));
                lines.Add(new DialogueLine(makler, $"{d.name}. {d.beschreibung}"));
                lines.Add(new DialogueLine(makler, Ertrag(d) + $" Kaufpreis: {d.kaufpreis:N0} €."));
                string fehlt = w.FehlendeVoraussetzung(d);
                if (fehlt != null)
                {
                    lines.Add(new DialogueLine(makler, "Aber: " + fehlt));
                    dm.Show(lines);
                    return;
                }
                choices.Add(new DialogueChoice($"{data.texte.kaufen} ({d.kaufpreis:N0} €)", () =>
                {
                    bool ok = istUnternehmen ? w.KaufeUnternehmen(besitzId, out var m) : w.KaufeImmobilie(besitzId, out m);
                    GameEvents.RaiseToast(m);
                }));
                choices.Add(new DialogueChoice("Nur gucken", () => { }));
                dm.Show(lines, choices);
                return;
            }

            // Eigener Besitz: Verwaltung.
            if (istUnternehmen)
            {
                var b = w.Unternehmen(besitzId);
                var next = w.NaechsterAusbau(besitzId);
                lines.Add(new DialogueLine("Buchhaltung", $"{d.name}: letzter Monat {(b.letzterGewinn >= 0 ? "+" : "")}{b.letzterGewinn:N0} €. Ausbauten: {(b.ausbauten.Count == 0 ? "keine" : b.ausbauten.Count.ToString())}."));
                if (next != null)
                    choices.Add(new DialogueChoice($"Ausbauen: {next.name} ({next.kosten:N0} €, +{Mathf.RoundToInt(next.umsatzBonus * 100f)} % Umsatz)", () =>
                    {
                        w.Ausbauen(besitzId, out var m);
                        GameEvents.RaiseToast(m);
                    }));
                choices.Add(new DialogueChoice($"Personal ({b.personal.Count}/{data.maxPersonal})", () => Personal()));
                choices.Add(new DialogueChoice($"Preise ({w.Preis(b).name})", Preise));
                int preis = w.Rueckkaufpreis(b);
                choices.Add(new DialogueChoice($"{data.texte.verkaufen} ({preis:N0} €)", () =>
                {
                    w.Verkaufe(besitzId, out var m);
                    GameEvents.RaiseToast(m);
                }));
            }
            else
            {
                var b = w.Immobilie(besitzId);
                int preis = w.Verkaufspreis(b);
                int diff = Mathf.RoundToInt(b.wert) - b.gekauftFuer;
                lines.Add(new DialogueLine(makler, $"{d.name}: Marktwert {b.wert:N0} € ({(diff >= 0 ? "+" : "")}{diff:N0} € seit dem Kauf)."));
                choices.Add(new DialogueChoice($"{data.texte.verkaufen} ({preis:N0} € nach Provision)", () =>
                {
                    w.Verkaufe(besitzId, out var m);
                    GameEvents.RaiseToast(m);
                }));
            }
            choices.Add(new DialogueChoice("Behalten", () => { }));
            dm.Show(lines, choices);
        }

        string Ertrag(BesitzData d)
        {
            if (d is ImmobilieData i)
                return $"Miete {i.miete:N0} € im Monat, Nebenkosten {i.nebenkosten:N0} €. Wertentwicklung etwa {i.wertsteigerung * 100f:+0.0;-0.0} % im Monat.";
            if (d is UnternehmenData u)
                return $"Umsatz {u.umsatzMin:N0} bis {u.umsatzMax:N0} € im Monat, feste Kosten {u.kosten:N0} €.";
            return "";
        }
    }
}
