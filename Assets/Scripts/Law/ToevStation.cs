using System.Collections.Generic;
using Deutschland.Core;
using Deutschland.Data;
using Deutschland.Dialogue;
using Deutschland.Vehicles;
using UnityEngine;

namespace Deutschland.Law
{
    /// <summary>
    /// TÖV-Prüfstelle (Hauptuntersuchung). Mit dem eigenen Auto auf den Hof fahren, anhalten, [T] drücken.
    /// Zustand unter dem Mindestwert: Mängel, Plakette verweigert, Reparatur vor Ort möglich.
    /// Bestanden: neue Plakette für intervallMonate. Überzogene Plaketten kosten bei der Polizeikontrolle.
    /// </summary>
    public class ToevStation : MonoBehaviour
    {
        public static readonly List<ToevStation> All = new List<ToevStation>();

        ToevRegeln _data;
        Bounds _area;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void ResetStatics() => All.Clear();

        void OnEnable() => All.Add(this);
        void OnDisable() => All.Remove(this);

        public void Init(ToevRegeln data)
        {
            _data = data;
            Vector3 center = new Vector3(data.x, 0f, data.z);
            transform.SetPositionAndRotation(center, Quaternion.Euler(0f, data.rotY, 0f));
            _area = new Bounds(center + Vector3.up, new Vector3(12f, 4f, 12f));

            VehicleFactory.Prop(transform, "TÖV Hof", PrimitiveType.Cube, center + Vector3.up * 0.02f, new Vector3(12f, 0.04f, 12f), new Color(0.55f, 0.58f, 0.6f));
            var halle = VehicleFactory.Prop(transform, "Prüfhalle", PrimitiveType.Cube, center + transform.forward * 3f + Vector3.up * 5.2f, new Vector3(9f, 0.4f, 6f), new Color(0.1f, 0.35f, 0.7f));
            halle.transform.rotation = transform.rotation;
            foreach (float side in new[] { -4.2f, 4.2f })
            {
                var wand = VehicleFactory.Prop(transform, "Hallenwand", PrimitiveType.Cube, center + transform.forward * 3f + transform.right * side + Vector3.up * 2.5f, new Vector3(0.4f, 5f, 6f), new Color(0.85f, 0.85f, 0.85f), keepCollider: true);
                wand.transform.rotation = transform.rotation;
            }
            World.StreetDetails.Toev(transform);
            var schild = new GameObject("TÖV Schild");
            schild.transform.SetParent(transform, false);
            schild.transform.position = center - transform.forward * 5f;
            VehicleFactory.Label(schild, $"{data.name}\nHauptuntersuchung {data.kosten} €\nHinweis im Auto", 3.5f, new Color(0.5f, 0.75f, 1f));
        }

        public bool Contains(Vector3 p) => _area.Contains(new Vector3(p.x, _area.center.y, p.z));

        public static ToevStation At(Vector3 p)
        {
            foreach (var s in All)
                if (s != null && s.Contains(p)) return s;
            return null;
        }

        public void Pruefen(Vehicle car)
        {
            var gm = GameManager.Instance;
            var dm = DialogueManager.Instance;
            if (gm == null || dm == null || car == null || car.Record == null || gm.Ordnung == null) return;
            if (car.IsExamVehicle || car.Mode != VehicleMode.Owned)
            {
                GameEvents.RaiseToast($"{_data.pruefer}: Das ist nicht Ihr Auto. Hier wird nur geprüft, was Ihnen gehört.");
                return;
            }
            // Phase 5: Stempel-Connection bei der Bürokratie.
            int kosten = Mathf.RoundToInt(_data.kosten * (1f - Mathf.Clamp01(Factions.FactionSystem.Perk("toev_rabatt"))));
            if (gm.Stats.kontostand < kosten)
            {
                dm.Show(new[] { new DialogueLine(_data.pruefer, $"Die Hauptuntersuchung kostet {kosten} €. Vorkasse. Wir sind hier nicht beim Bäcker.") });
                return;
            }
            gm.Stats.AddMoney(-kosten);
            if (kosten < _data.kosten) GameEvents.RaiseToast($"Bürokratie-Rabatt: {_data.kosten - kosten} € gespart. Man kennt sich.");

            var amt = gm.Ordnung;
            bool warUeberzogen = car.Record.toevBis < amt.Jetzt;
            var lines = new List<DialogueLine>
            {
                new DialogueLine(_data.pruefer, "Dann wollen wir mal. Bitte einmal bremsen. Und hupen. Und das Licht. Ja, das Fernlicht auch.")
            };

            if (car.Zustand >= _data.mindestZustand)
            {
                Erteilen(car, amt, warUeberzogen, lines);
                dm.Show(lines);
                return;
            }

            lines.Add(new DialogueLine(_data.pruefer, $"Erhebliche Mängel. {Pick(_data.maengel, "Da ist einiges kaputt.")} Keine Plakette."));
            int reparatur = Mathf.CeilToInt((_data.reparaturZiel - car.Zustand) * _data.reparaturProProzent);
            var choices = new List<DialogueChoice>
            {
                new DialogueChoice($"Gleich reparieren lassen ({reparatur:N0} €)", () =>
                {
                    if (gm.Stats.kontostand < reparatur)
                    {
                        dm.Show(new[] { new DialogueLine(_data.pruefer, "Dafür reicht das Geld nicht. Dann eben ohne Plakette. Viel Glück bei der nächsten Kontrolle.") });
                        return;
                    }
                    gm.Stats.AddMoney(-reparatur);
                    car.Zustand = _data.reparaturZiel;
                    var after = new List<DialogueLine> { new DialogueLine(_data.pruefer, "Repariert. Gerade so. Dann bekommen Sie die Plakette.") };
                    Erteilen(car, amt, warUeberzogen, after);
                    dm.Show(after);
                }),
                new DialogueChoice("Ohne Plakette weiterfahren", null)
            };
            dm.Show(lines, choices);
        }

        void Erteilen(Vehicle car, Bussgeldstelle amt, bool warUeberzogen, List<DialogueLine> lines)
        {
            Audio.Sfx.Play("reparatur", 0.9f, 1f);
            car.Record.toevBis = amt.Jetzt + _data.intervallMonate * amt.Monat;
            lines.Add(new DialogueLine(_data.pruefer, $"{Pick(_data.bestanden, "Bestanden.")} Neue Plakette, nächste Hauptuntersuchung in {_data.intervallMonate} Monaten."));
            if (!warUeberzogen) GameManager.Instance.Stats.AddAlman(1);
            // Quest-Autos (z. B. Mr. Geils Fjord Mastang): Plakette heißt "repariert".
            if (!string.IsNullOrEmpty(car.ParkedId)) GameEvents.RaiseInteracted(QuestVehicleEvents.Repariert + car.ParkedId);
        }

        static string Pick(string[] pool, string fallback) =>
            pool == null || pool.Length == 0 ? fallback : pool[Random.Range(0, pool.Length)];

        /// <summary>Monate, die die Plakette abgelaufen ist (0 = gültig).</summary>
        public static float MonateUeberzogen(OwnedVehicle record, Bussgeldstelle amt) =>
            record == null || amt == null ? 0f : Mathf.Max(0f, (amt.Jetzt - record.toevBis) / amt.Monat);
    }
}
