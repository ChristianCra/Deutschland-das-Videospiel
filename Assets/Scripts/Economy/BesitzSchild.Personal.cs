using System.Collections.Generic;
using Deutschland.Alltag;
using Deutschland.Core;
using Deutschland.Dialogue;
using Deutschland.Stadt;
using UnityEngine;

namespace Deutschland.Economy
{
    /// <summary>Chefsache am Schild des eigenen Unternehmens: Leute einstellen, kündigen und Preise festlegen.</summary>
    public partial class BesitzSchild
    {
        const string Buero = "Buchhaltung";

        void Personal(string text = null)
        {
            var w = GameManager.Instance.Wirtschaft;
            var data = GameManager.Instance.Database.Wirtschaft;
            var d = data.Unternehmen(besitzId);
            var b = w.Unternehmen(besitzId);
            if (d == null || b == null) return;

            var antworten = new List<DialogueChoice>();
            foreach (var id in b.personal)
            {
                var p = data.Person(id);
                if (p == null) continue;
                antworten.Add(new DialogueChoice($"{p.name} kündigen (spart {w.Lohn(d, p):N0} €/Monat)", () =>
                {
                    w.Kuendigen(besitzId, p.id);
                    Personal($"{p.name} ist raus. Der Locher fehlt auch.");
                }));
            }
            if (b.personal.Count < data.maxPersonal)
                foreach (var bewerber in w.Bewerber())
                {
                    var p = bewerber;
                    antworten.Add(new DialogueChoice($"{p.name} einstellen ({w.Lohn(d, p):N0} €/Monat)", () => Bewerbung(p)));
                }
            text = text ?? (b.personal.Count == 0 ? "Hier arbeitet niemand außer der Kaffeemaschine." : $"{b.personal.Count} von {data.maxPersonal} Stellen sind besetzt.");
            StadtUtil.Auswahl(Buero, $"{text} Geschätzter Gewinn: {Geld(w.Schaetzung(d, b, w.Preis(b)))} im Monat.", antworten, new DialogueChoice("Fertig", null));
        }

        void Bewerbung(Data.PersonalData p)
        {
            var w = GameManager.Instance.Wirtschaft;
            var d = GameManager.Instance.Database.Wirtschaft.Unternehmen(besitzId);
            string krank = p.krank >= 0.3f ? "ständig krank" : p.krank >= 0.1f ? "öfter krank" : "selten krank";
            string service = p.service >= 0.4f ? "sehr gut" : p.service >= 0.25f ? "gut" : p.service > 0f ? "geht so" : "keiner";
            StadtUtil.Auswahl(Buero, $"{p.name}: {p.text} Kundschaft +{p.umsatz * 100f:0} %, Service: {service}, {krank}. Lohn {w.Lohn(d, p):N0} € im Monat.", new List<DialogueChoice>
            {
                new DialogueChoice("Einstellen", () =>
                {
                    if (!w.Einstellen(besitzId, p.id)) return;
                    AlltagSystem.Instance?.Zaehle("personal_eingestellt");
                    if (w.Unternehmen(besitzId).personal.Count == GameManager.Instance.Database.Wirtschaft.maxPersonal) AlltagSystem.Instance?.Zaehle("firma_voll");
                    Personal($"{p.name} fängt morgen an. Oder übermorgen.");
                })
            }, new DialogueChoice("Wir melden uns", () => Personal()));
        }

        void Preise()
        {
            var w = GameManager.Instance.Wirtschaft;
            var data = GameManager.Instance.Database.Wirtschaft;
            var d = data.Unternehmen(besitzId);
            var b = w.Unternehmen(besitzId);
            if (d == null || b == null) return;
            var antworten = new List<DialogueChoice>();
            foreach (var stufe in data.preise)
            {
                var s = stufe;
                int prozent = Mathf.RoundToInt((s.faktor - 1f) * 100f);
                antworten.Add(new DialogueChoice($"{(s == w.Preis(b) ? "✓ " : "")}{s.name} ({(prozent == 0 ? "±0" : prozent.ToString("+0;-0"))} %): etwa {Geld(w.Schaetzung(d, b, s))} im Monat", () =>
                {
                    w.SetzePreis(besitzId, s.id);
                    GameEvents.RaiseToast($"{d.name}: Preise jetzt {s.name}. Die Tafel wird neu beschriftet, mit Kreide und Tippfehler.");
                }));
            }
            StadtUtil.Auswahl(Buero, "Billig lockt Kundschaft, aber jemand muss sie bedienen. Teuer geht nur, wenn der Service stimmt.", antworten, new DialogueChoice("So lassen", null));
        }

        static string Geld(float euro) => $"{(euro >= 0f ? "+" : "")}{Mathf.RoundToInt(euro):N0} €";
    }
}
