using System.Collections.Generic;
using Deutschland.Core;
using Deutschland.Data;
using Deutschland.Dialogue;
using Deutschland.Player;
using Deutschland.Vehicles;
using Deutschland.World;
using UnityEngine;

namespace Deutschland.Law
{
    /// <summary>
    /// Fahrschule mit Schalter. Zu Fuß mit E: neue Führerscheinklasse (Theorie + Prüfungsfahrt),
    /// MPU nach Entzug, Neuerteilung, Fahreignungsseminar (Punkteabbau) und Auskunft über die Flensburg-Akte.
    /// </summary>
    public class Fahrschule : Interactable
    {
        FahrschuleData _data;

        public override string Prompt => _data != null ? $"{_data.name} betreten" : "Fahrschule";

        public void Init(FahrschuleData data)
        {
            _data = data;
            Vector3 center = new Vector3(data.x, 0f, data.z);
            transform.SetPositionAndRotation(center, Quaternion.Euler(0f, data.rotY, 0f));

            var haus = VehicleFactory.Prop(transform, "Fahrschule Gebäude", PrimitiveType.Cube, center + Vector3.up * 2f, new Vector3(10f, 4f, 7f), new Color(0.95f, 0.95f, 0.9f), keepCollider: true);
            haus.transform.rotation = transform.rotation;
            var schild = VehicleFactory.Prop(transform, "Fahrschul-Schild", PrimitiveType.Cube, center + Vector3.up * 4.4f - transform.forward * 3.6f, new Vector3(6f, 0.8f, 0.15f), new Color(0.1f, 0.3f, 0.7f));
            schild.transform.rotation = transform.rotation;
            World.StreetDetails.Fahrschule(transform, haus, schild);

            // Schalter vor dem Eingang: dieser Collider macht die Fahrschule mit E benutzbar.
            var schalter = new GameObject("Schalter");
            schalter.transform.SetParent(transform, false);
            schalter.transform.position = center - transform.forward * 4.5f + Vector3.up;
            var col = schalter.AddComponent<BoxCollider>();
            col.isTrigger = true;
            col.size = new Vector3(3f, 2f, 1.5f);
            VehicleFactory.Label(schalter, $"{data.name}\nFührerschein · MPU · Seminar", 4.2f, new Color(0.6f, 0.8f, 1f));
        }

        public override void Interact(PlayerInteractor player)
        {
            var gm = GameManager.Instance;
            var dm = DialogueManager.Instance;
            if (gm == null || dm == null || gm.Ordnung == null) return;
            var amt = gm.Ordnung;
            var o = gm.Database.Ordnung;
            string speaker = _data.name;

            if (Pruefungsfahrt.Instance != null)
            {
                dm.Show(new[] { new DialogueLine(speaker, "Ihre Prüfungsfahrt läuft schon. Der Prüfer wartet im Auto und trommelt mit den Fingern.") });
                return;
            }

            var choices = new List<DialogueChoice>();
            string intro;

            if (amt.Record.entzogen)
            {
                if (amt.SperrfristLaeuft)
                    intro = $"Führerschein entzogen. Die Sperrfrist läuft noch {Bussgeldstelle.Dauer(amt.Record.sperreBis - amt.Jetzt)}. Bis dahin: Bus fahren. Oder laufen.";
                else if (!amt.Record.mpuBestanden)
                {
                    intro = "Sperrfrist vorbei. Jetzt fehlt nur noch die MPU. Manche sagen Idiotentest, wir sagen: medizinisch-psychologische Untersuchung.";
                    choices.Add(new DialogueChoice($"MPU machen ({o.fuehrerschein.mpuKosten:N0} €)", () => Mpu(gm, o)));
                }
                else
                {
                    var b = o.Klasse(FirstStartKlasse(o));
                    intro = "MPU bestanden. Jetzt einmal komplett neu: Theorie und Praxis.";
                    if (b != null) choices.Add(new DialogueChoice($"{b.name} neu machen ({b.kosten:N0} €)", () => Klasse(gm, o, b)));
                }
            }
            else
            {
                intro = "Willkommen! Was darf es sein? Wir haben heute Sonderangebote auf Fahrstunden. Nein, haben wir nicht.";
                foreach (var k in o.fuehrerschein.klassen)
                {
                    if (amt.Record.klassen.Contains(k.id)) continue;
                    var klasse = k;
                    choices.Add(new DialogueChoice($"{k.name} ({k.kosten:N0} €)", () => Klasse(gm, o, klasse)));
                }
            }

            if (amt.SeminarMoeglich)
                choices.Add(new DialogueChoice($"Fahreignungsseminar ({o.punkte.seminar.kosten} €, −{o.punkte.seminar.abzug} Punkt)", () => Seminar(gm, o)));
            choices.Add(new DialogueChoice("Flensburg-Akte ansehen", () => Akte(gm)));
            choices.Add(new DialogueChoice("Tschüss", null));

            dm.Show(new[] { new DialogueLine(speaker, intro) }, choices);
        }

        static string FirstStartKlasse(OrdnungDatabase o) =>
            o.fuehrerschein.startKlassen.Length > 0 ? o.fuehrerschein.startKlassen[0] : "B";

        bool Bezahlen(GameManager gm, int euro)
        {
            if (gm.Stats.kontostand < euro)
            {
                DialogueManager.Instance.Show(new[] { new DialogueLine(_data.name, $"Das kostet {euro:N0} €. Sie haben {gm.Stats.kontostand:N0} €. Kommen Sie wieder, wenn Sie flüssig sind.") });
                return false;
            }
            gm.Stats.AddMoney(-euro);
            return true;
        }

        void Klasse(GameManager gm, OrdnungDatabase o, FuehrerscheinKlasse klasse)
        {
            if (!Bezahlen(gm, klasse.kosten)) return;
            var fs = o.fuehrerschein;
            Quiz.Run(_data.name, "Theorieprüfung", o.theorie, fs.theorieFragen, fs.theorieMaxFehler, (ok, fehler) =>
            {
                if (!ok) return;
                VehicleData auto = null;
                foreach (var v in gm.Database.World.vehicles)
                    if (v.fuehrerscheinklasse == klasse.id && v.kaufpreis > 0) { auto = v; break; }
                if (auto == null)
                    foreach (var v in gm.Database.World.vehicles)
                        if (v.fuehrerscheinklasse == klasse.id) { auto = v; break; }

                if (!Pruefungsfahrt.Starten(klasse, auto))
                {
                    // Ohne Straßennetz keine Prüfungsfahrt: dann reicht die Theorie.
                    gm.Ordnung.KlasseErteilen(klasse.id);
                    GameEvents.RaiseToast($"{klasse.name} erteilt. Die Praxis schenken wir Ihnen, der Prüfer ist krank.");
                }
            });
        }

        void Mpu(GameManager gm, OrdnungDatabase o)
        {
            var fs = o.fuehrerschein;
            if (!Bezahlen(gm, fs.mpuKosten)) return;
            Quiz.Run("MPU-Gutachterin", "MPU", o.mpu, fs.mpuFragen, fs.mpuMaxFehler, (ok, fehler) =>
            {
                if (!ok) return;
                gm.Ordnung.Record.mpuBestanden = true;
                GameEvents.RaiseToast("MPU bestanden. Positives Gutachten. Jetzt noch einmal Fahrschule, dann darfst du wieder.");
            });
        }

        void Seminar(GameManager gm, OrdnungDatabase o)
        {
            var s = o.punkte.seminar;
            if (!Bezahlen(gm, s.kosten)) return;
            gm.Ordnung.SeminarAbschliessen();
            DialogueManager.Instance.Show(new[]
            {
                new DialogueLine(_data.name, "Fahreignungsseminar, Sitzung eins: Warum blinken wir? Sitzung zwei: Warum blinken wir wirklich?"),
                new DialogueLine(_data.name, $"Geschafft. {s.abzug} Punkt weniger in Flensburg. Das nächste Seminar gibt es erst in {Bussgeldstelle.Dauer(s.sperreSekunden)}.")
            });
        }

        void Akte(GameManager gm)
        {
            var amt = gm.Ordnung;
            var lines = new List<DialogueLine>
            {
                new DialogueLine("Kraftfahrt-Bundesamt", $"Punktestand: {amt.Record.PunkteSumme} ({(string.IsNullOrEmpty(amt.StufeName) ? "keine Maßnahme" : amt.StufeName)}). Führerschein: {amt.FuehrerscheinStatus}.")
            };
            lines.Add(new DialogueLine("Kraftfahrt-Bundesamt", string.Join("\n", amt.AkteZeilen())));
            DialogueManager.Instance.Show(lines);
        }
    }
}
