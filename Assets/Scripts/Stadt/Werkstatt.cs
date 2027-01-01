using System.Collections.Generic;
using Deutschland.Core;
using Deutschland.Data;
using Deutschland.Dialogue;
using Deutschland.Vehicles;
using UnityEngine;

namespace Deutschland.Stadt
{
    /// <summary>
    /// Freie Autowerkstatt (stadt.json). Mit dem eigenen Auto auf den Hof fahren, anhalten, [T] drücken.
    /// Anders als der TÖV repariert sie bis 100 % und fragt die deutsche Gretchenfrage: mit oder ohne Rechnung?
    /// </summary>
    public partial class Werkstatt : MonoBehaviour
    {
        public static readonly List<Werkstatt> All = new List<Werkstatt>();

        public WerkstattData Data { get; private set; }
        Bounds _hof;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void ResetStatics() => All.Clear();

        void OnEnable() => All.Add(this);
        void OnDisable() => All.Remove(this);

        public void Init(WerkstattData data)
        {
            Data = data;
            Vector3 center = new Vector3(data.x, 0f, data.z);
            transform.SetPositionAndRotation(center, Quaternion.Euler(0f, data.rotY, 0f));
            _hof = new Bounds(center + Vector3.up, new Vector3(16f, 4f, 16f));

            Vector3 r = transform.right, f = transform.forward;
            Color wand = new Color(0.78f, 0.76f, 0.7f);
            Color tor = new Color(0.25f, 0.42f, 0.7f);

            // Hof mit Ölfleck, dahinter die Halle mit zwei offenen Toren.
            var boden = VehicleFactory.Prop(transform, "Werkstatthof", PrimitiveType.Cube, center + Vector3.up * 0.02f, new Vector3(16f, 0.04f, 14f), new Color(0.42f, 0.42f, 0.44f));
            boden.transform.rotation = transform.rotation;
            var fleck = VehicleFactory.Prop(transform, "Ölfleck", PrimitiveType.Cylinder, center + r * 3f + f * 2f + Vector3.up * 0.05f, new Vector3(2.2f, 0.01f, 1.6f), new Color(0.12f, 0.12f, 0.14f));
            fleck.transform.rotation = transform.rotation;

            Vector3 halle = center + f * 11f;
            var dach = VehicleFactory.Prop(transform, "Hallendach", PrimitiveType.Cube, halle + Vector3.up * 5.2f, new Vector3(12.4f, 0.4f, 10.4f), new Color(0.35f, 0.36f, 0.38f));
            dach.transform.rotation = transform.rotation;
            var rueck = VehicleFactory.Prop(transform, "Rückwand", PrimitiveType.Cube, halle + f * 4.9f + Vector3.up * 2.5f, new Vector3(12f, 5f, 0.4f), wand, keepCollider: true);
            rueck.transform.rotation = transform.rotation;
            foreach (float side in new[] { -5.8f, 5.8f })
            {
                var w = VehicleFactory.Prop(transform, "Seitenwand", PrimitiveType.Cube, halle + r * side + Vector3.up * 2.5f, new Vector3(0.4f, 5f, 10f), wand, keepCollider: true);
                w.transform.rotation = transform.rotation;
            }
            var mitte = VehicleFactory.Prop(transform, "Torpfeiler", PrimitiveType.Cube, halle - f * 4.8f + Vector3.up * 2.5f, new Vector3(0.6f, 5f, 0.6f), wand, keepCollider: true);
            mitte.transform.rotation = transform.rotation;
            foreach (float side in new[] { -3f, 3f })
            {
                var t = VehicleFactory.Prop(transform, "Rolltor", PrimitiveType.Cube, halle - f * 4.8f + r * side + Vector3.up * 4.4f, new Vector3(5.2f, 1.2f, 0.3f), tor);
                t.transform.rotation = transform.rotation;
            }
            var buehne = VehicleFactory.Prop(transform, "Hebebühne", PrimitiveType.Cube, halle + r * 3f + Vector3.up * 0.15f, new Vector3(2.4f, 0.3f, 5f), new Color(0.85f, 0.65f, 0.15f));
            buehne.transform.rotation = transform.rotation;
            var reifen = VehicleFactory.Prop(transform, "Reifenstapel", PrimitiveType.Cylinder, halle - r * 8f - f * 2f + Vector3.up * 0.9f, new Vector3(1.2f, 0.9f, 1.2f), new Color(0.1f, 0.1f, 0.1f), keepCollider: true);
            reifen.transform.rotation = transform.rotation;
            var buero = VehicleFactory.Prop(transform, "Büro", PrimitiveType.Cube, halle - r * 8.2f + f * 2f + Vector3.up * 1.5f, new Vector3(4f, 3f, 4f), new Color(0.9f, 0.88f, 0.8f), keepCollider: true);
            buero.transform.rotation = transform.rotation;

            World.StreetDetails.Werkstatt(transform, data.id, data.name);
            StadtUtil.Schild(transform, "Werkstatt Schild", center - f * 6f - r * 7f, $"{data.name}\nReparatur und Tuning", 3.6f, new Color(1f, 0.8f, 0.35f));
        }

        public bool Contains(Vector3 p) => _hof.Contains(new Vector3(p.x, _hof.center.y, p.z));

        public static Werkstatt At(Vector3 p)
        {
            foreach (var w in All)
                if (w != null && w.Contains(p)) return w;
            return null;
        }

        int Kosten(float vonZustand, float bisZustand, float rabatt = 0f) =>
            Mathf.Max(0, Mathf.CeilToInt((bisZustand - vonZustand) * Data.preisProProzent * (1f - Mathf.Clamp01(rabatt))));

        public void Reparieren(Vehicle car)
        {
            var gm = GameManager.Instance;
            var dm = DialogueManager.Instance;
            if (gm == null || dm == null || car == null || car.Record == null) return;
            string meister = Data.meister;
            if (car.IsExamVehicle || car.Mode != VehicleMode.Owned)
            {
                GameEvents.RaiseToast($"{meister}: Das ist nicht Ihr Auto. Da schraub ich nicht dran. Wegen der Versicherung.");
                return;
            }

            float zustand = car.Zustand;
            if (zustand >= 98f)
            {
                dm.Show(new[] { new DialogueLine(meister, StadtUtil.Pick(Data.nichtsKaputt, "Da ist nix kaputt.")) }, new List<DialogueChoice>
                {
                    new DialogueChoice($"Trotzdem Inspektion machen ({Data.inspektionPreis} €)", () =>
                    {
                        if (!StadtUtil.Bezahlen(Data.inspektionPreis))
                        {
                            StadtUtil.Sagen(meister, "Ohne Geld keine Inspektion. Das Scheibenwischwasser fülle ich trotzdem auf. Gratis. Einmalig.");
                            return;
                        }
                        car.Zustand = 100f;
                        gm.Stats.AddAlman(1);
                        Fertig(car, "Inspektion gemacht. Öl gewechselt, Luft geprüft, Stempel ins Scheckheft. Das Scheckheft ist jetzt schöner als das Auto.");
                    }),
                    new DialogueChoice("Tuning und Lack", () => Tunen(car)),
                    new DialogueChoice("Nee, danke", null)
                });
                return;
            }

            int voll = Kosten(zustand, 100f);
            float ohneZiel = Mathf.Max(zustand, Data.ohneRechnungZiel);
            int ohne = Kosten(zustand, ohneZiel, Data.ohneRechnungRabatt);
            var choices = new List<DialogueChoice>
            {
                new DialogueChoice($"Alles machen, mit Rechnung ({voll:N0} €)", () => Auftrag(car, voll, 100f, 1, StadtUtil.Pick(Data.fertig, "Fertig."))),
            };
            if (ohneZiel > zustand + 0.5f)
                choices.Add(new DialogueChoice($"Ohne Rechnung, bar auf die Hand ({ohne:N0} €)", () => Auftrag(car, ohne, ohneZiel, -1, StadtUtil.Pick(Data.ohneRechnung, "Bar. Und ich hab nix gesehen."))));
            if (zustand < Data.notduerftigZiel)
            {
                int noetig = Kosten(zustand, Data.notduerftigZiel);
                choices.Add(new DialogueChoice($"Nur das Nötigste bis {Data.notduerftigZiel:0} % ({noetig:N0} €)", () =>
                    Auftrag(car, noetig, Data.notduerftigZiel, 0, "Nur das Nötigste. Hält bis zur nächsten Kurve. Vielleicht bis zur übernächsten.")));
            }
            choices.Add(new DialogueChoice("Tuning und Lack", () => Tunen(car)));
            choices.Add(new DialogueChoice("Doch nicht, nur gucken", () =>
                StadtUtil.Sagen(meister, "Kostenvoranschlag war gratis. Ausnahmsweise. Das nächste Mal kostet schon das Gucken.")));

            dm.Show(new[]
            {
                new DialogueLine(meister, StadtUtil.Pick(Data.begruessung, "Na, was hat er denn?")),
                new DialogueLine(meister, $"Zustand {zustand:0} %. Was soll ich machen?")
            }, choices);
        }

        void Auftrag(Vehicle car, int kosten, float ziel, int alman, string text)
        {
            var gm = GameManager.Instance;
            if (car == null || gm == null) return;
            if (!StadtUtil.Bezahlen(kosten))
            {
                StadtUtil.Sagen(Data.meister, "Dafür reicht das Geld nicht. Hier wird nicht angeschrieben. Auch nicht bei Stammkunden.");
                return;
            }
            car.Zustand = Mathf.Max(car.Zustand, ziel);
            if (alman != 0) gm.Stats.AddAlman(alman);
            Fertig(car, text);
        }

        void Fertig(Vehicle car, string text)
        {
            StadtUtil.Sagen(Data.meister, text);
            GameEvents.RaiseInteracted(StadtEvents.Werkstatt + Data.id);
            // Quest-Autos (z. B. Mr. Geils Fjord Mastang): wieder fahrtüchtig heißt "repariert".
            var gm = GameManager.Instance;
            float mindest = gm != null && gm.Database != null ? gm.Database.Ordnung.toev.mindestZustand : 50f;
            if (!string.IsNullOrEmpty(car.ParkedId) && car.Zustand >= mindest)
                GameEvents.RaiseInteracted(QuestVehicleEvents.Repariert + car.ParkedId);
        }
    }
}
