using Deutschland.Core;
using Deutschland.Data;
using Deutschland.Vehicles;
using Deutschland.World;
using UnityEngine;

namespace Deutschland.Economy
{
    /// <summary>
    /// Baut die kaufbaren Gebäude aus wirtschaft.json mit Makler-Schild davor (Phase 6),
    /// dazu den Gewerbeamt-Schalter. Der Bezirks-Generator lässt dort Platz.
    /// </summary>
    public class WirtschaftSpawner : MonoBehaviour
    {
        void Start()
        {
            var gm = GameManager.Instance;
            if (gm == null || gm.Database == null) return;
            var data = gm.Database.Wirtschaft;
            var root = new GameObject("Wirtschaft (wirtschaft.json)").transform;

            foreach (var i in data.immobilien) Spawn(root, i, false);
            foreach (var u in data.unternehmen) Spawn(root, u, true);

            if (data.gewerbeamt != null && (data.gewerbeamt.x != 0f || data.gewerbeamt.z != 0f))
            {
                var g = data.gewerbeamt;
                var schalter = VehicleFactory.Prop(root, g.name, PrimitiveType.Cube, new Vector3(g.x, 0.6f, g.z), new Vector3(2f, 1.2f, 0.8f), new Color(0.55f, 0.6f, 0.7f), keepCollider: true);
                schalter.AddComponent<GewerbeamtSchalter>();
                var label = new GameObject("Schild " + g.name);
                label.transform.SetParent(root, false);
                label.transform.position = new Vector3(g.x, 0f, g.z);
                VehicleFactory.Label(label, $"{g.name}\nGewerbeschein {g.kosten} €", 2.4f, new Color(0.8f, 0.9f, 1f));
            }
        }

        static void Spawn(Transform root, BesitzData d, bool unternehmen)
        {
            var haus = VehicleFactory.Prop(root, d.name, PrimitiveType.Cube, new Vector3(d.x, d.sy * 0.5f, d.z), new Vector3(d.sx, d.sy, d.sz), Color.white, keepCollider: true);
            haus.transform.rotation = Quaternion.Euler(0f, d.rotY, 0f);
            var tint = VehicleFactory.ParseColor(d.color, new Color(0.75f, 0.72f, 0.66f));
            if (d is UnternehmenData cafe && cafe.typ == "cafe")
                StreetDetails.Cafe(haus, new Vector3(d.sx, d.sy, d.sz), tint, "KAFFEE-KARTELL");
            else if (d.id == "ferienhaus")
                StreetDetails.Cottage(haus, new Vector3(d.sx, d.sy, d.sz), tint);
            else
                StreetDetails.Gebaeude(haus, new Vector3(d.sx, d.sy, d.sz), d.id switch
                {
                    "wohnung_bahnhof" or "altbau_dom" => "altbau",
                    "penthouse" => "buero",
                    "lagerhalle_hafen" => "lager",
                    _ => unternehmen ? "" : "bauernhaus"
                }, tint);

            // Schild vor der Fassade in Richtung schildRichtung.
            var dir = Quaternion.Euler(0f, d.schildRichtung, 0f) * Vector3.forward;
            float abstand = Mathf.Abs(dir.x) * d.sx * 0.5f + Mathf.Abs(dir.z) * d.sz * 0.5f + 2.5f;
            var pos = new Vector3(d.x, 0f, d.z) + dir * abstand;
            var pfosten = VehicleFactory.Prop(root, "Schild " + d.name, PrimitiveType.Cube, pos + Vector3.up * 0.9f, new Vector3(1.4f, 1.8f, 0.15f), unternehmen ? new Color(0.95f, 0.75f, 0.2f) : new Color(0.2f, 0.55f, 0.85f), keepCollider: true);
            pfosten.transform.rotation = Quaternion.LookRotation(dir);

            var labelGo = new GameObject("Text " + d.name);
            labelGo.transform.SetParent(root, false);
            labelGo.transform.position = pos;
            var tag = VehicleFactory.Label(labelGo, $"{d.name}\nZU VERKAUFEN: {d.kaufpreis:N0} €", 2.6f, unternehmen ? new Color(1f, 0.85f, 0.4f) : new Color(0.6f, 0.85f, 1f));

            var schild = pfosten.AddComponent<BesitzSchild>();
            schild.besitzId = d.id;
            schild.istUnternehmen = unternehmen;
            schild.schildText = tag;
        }
    }
}
