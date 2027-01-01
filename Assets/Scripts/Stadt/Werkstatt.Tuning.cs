using System.Collections.Generic;
using Deutschland.Alltag;
using Deutschland.Core;
using Deutschland.Dialogue;
using Deutschland.Vehicles;

namespace Deutschland.Stadt
{
    /// <summary>Lackieren und Umbauen (stadt.json → tuning). Alles steht im Datensatz des Autos und damit im Spielstand.</summary>
    public partial class Werkstatt
    {
        void Tunen(Vehicle car, string text = "Was darf's sein? Eintragung in die Papiere ist im Preis drin. Sagen wir mal.")
        {
            if (car == null || car.Record == null) return;
            if (car.Record.leihgabe)
            {
                StadtUtil.Sagen(Data.meister, "Der ist nur geliehen. Da kommt mir kein Flügel dran.");
                return;
            }
            var tuning = GameManager.Instance.Database.Stadt.tuning;
            var antworten = new List<DialogueChoice> { new DialogueChoice($"Neuer Lack ({tuning.lackPreis:N0} €)", () => Lackieren(car)) };
            foreach (var t in tuning.teile)
            {
                var teil = t;
                int stufe = car.Record.Stufe(teil.id);
                if (stufe >= teil.preise.Length) continue;
                string bis = teil.preise.Length > 1 ? $" Stufe {stufe + 1}" : "";
                antworten.Add(new DialogueChoice($"{teil.name}{bis}, {teil.wirkung} ({teil.preise[stufe]:N0} €)", () =>
                {
                    if (!Kassieren(teil.preise[stufe])) return;
                    car.Record.tuning.Add(teil.id);
                    var alltag = AlltagSystem.Instance;
                    alltag?.Zaehle("tuning_teile");
                    if (System.Array.TrueForAll(tuning.teile, x => car.Record.Stufe(x.id) >= x.preise.Length)) alltag?.Zaehle("tuning_voll");
                    Umgebaut(car, teil.sprueche.Length > stufe ? teil.sprueche[stufe] : "Eingebaut.");
                }));
            }
            StadtUtil.Auswahl(Data.meister, text, antworten, new DialogueChoice("Reicht, danke", null));
        }

        void Lackieren(Vehicle car)
        {
            var tuning = GameManager.Instance.Database.Stadt.tuning;
            var antworten = new List<DialogueChoice>();
            foreach (var f in tuning.farben)
            {
                var farbe = f;
                if (car.Record.lack == farbe.hex) continue;
                antworten.Add(new DialogueChoice(farbe.name, () =>
                {
                    if (!Kassieren(tuning.lackPreis)) return;
                    car.Record.lack = farbe.hex;
                    AlltagSystem.Instance?.Zaehle("lackiert");
                    Umgebaut(car, $"{farbe.name}. Trocknet seit eben. Nicht anlehnen.");
                }));
            }
            StadtUtil.Auswahl(Data.meister, "Welche Farbe? Wir haben alles außer Geschmack.", antworten, new DialogueChoice("Zurück", () => Tunen(car)));
        }

        bool Kassieren(int preis)
        {
            if (StadtUtil.Bezahlen(preis)) return true;
            StadtUtil.Sagen(Data.meister, "Dafür reicht das Geld nicht. Ich kann dir einen Aufkleber schenken.");
            return false;
        }

        void Umgebaut(Vehicle car, string text)
        {
            VehicleFactory.NeuesAussehen(car);
            Audio.Sfx.Play("reparatur", 1f, 0f);
            Tunen(car, text + " Noch was?");
        }
    }
}
