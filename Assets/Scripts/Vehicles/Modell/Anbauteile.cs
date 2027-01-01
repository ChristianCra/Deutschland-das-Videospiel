using Deutschland.Data;
using Deutschland.World;
using UnityEngine;

namespace Deutschland.Vehicles.Modell
{
    /// <summary>Sichtbare Umbauten aus der Werkstatt: Heckflügel und Unterbodenlicht. Hängen am Modell und verschwinden mit ihm.</summary>
    static class Anbauteile
    {
        static readonly Color Neon = new Color(0.25f, 1f, 0.75f);

        internal static void Montieren(Transform modell, VehicleData d, OwnedVehicle record, AutoModell auto, Color lack)
        {
            if (modell == null) return;
            if (record.Stufe("spoiler") > 0) Heckfluegel(modell, d, auto, lack);
            if (record.Stufe("neon") > 0) Unterbodenlicht(modell, d);
        }

        static void Heckfluegel(Transform modell, VehicleData d, AutoModell auto, Color lack)
        {
            float z = -d.laenge * 0.5f + 0.32f;
            // Höhe des Hecks aus dem Modell messen, damit der Flügel auf Kofferraum, Dach oder Bordwand sitzt.
            float deck = Hoehe(auto.karosserie, d.breite * 0.28f, z);
            float oben = Mathf.Max(deck, Hoehe(auto.karosserie, 0f, z), Hoehe(auto.karosserie, d.breite * 0.45f, z)) + 0.34f;
            var b = new Bausatz();
            var farbe = WorldMaterials.Lack(lack, 0.6f);
            var dunkel = WorldMaterials.Get(new Color(0.12f, 0.12f, 0.13f));
            foreach (float s in new[] { -1f, 1f })
            {
                b.Kasten(new Vector3(s * d.breite * 0.28f, (deck + oben) * 0.5f - 0.02f, z), new Vector3(0.06f, oben - deck + 0.02f, 0.16f), 0.02f, dunkel);
                b.Kasten(new Vector3(s * d.breite * 0.47f, oben, z), new Vector3(0.05f, 0.24f, 0.44f), 0.02f, dunkel);
            }
            b.Kasten(new Vector3(0f, oben, z), new Vector3(d.breite * 0.94f, 0.07f, 0.36f), 0.03f, farbe, default, Quaternion.Euler(-8f, 0f, 0f));
            Form(modell, "Heckflügel", b.Backen(out var mats), mats);
            if (Fahrzeugmodelle.Kontur != null) Form(modell, "Heckflügel Kontur", b.BackenKontur(), new[] { Fahrzeugmodelle.Kontur });
        }

        /// <summary>Höchster Punkt des Netzes senkrecht über (x, z).</summary>
        static float Hoehe(Mesh mesh, float x, float z)
        {
            var v = mesh.vertices;
            var t = mesh.triangles;
            float hoch = 0f;
            for (int i = 0; i < t.Length; i += 3)
            {
                Vector3 a = v[t[i]], b = v[t[i + 1]], c = v[t[i + 2]];
                float det = (b.z - c.z) * (a.x - c.x) + (c.x - b.x) * (a.z - c.z);
                if (Mathf.Abs(det) < 1e-7f) continue;
                float u = ((b.z - c.z) * (x - c.x) + (c.x - b.x) * (z - c.z)) / det;
                float w = ((c.z - a.z) * (x - c.x) + (a.x - c.x) * (z - c.z)) / det;
                if (u >= 0f && w >= 0f && u + w <= 1f) hoch = Mathf.Max(hoch, u * a.y + w * b.y + (1f - u - w) * c.y);
            }
            return hoch;
        }

        static void Unterbodenlicht(Transform modell, VehicleData d)
        {
            var b = new Bausatz();
            var rohr = WorldMaterials.Glow(Neon, Neon * 2.4f, alwaysOn: true);
            foreach (float s in new[] { -1f, 1f })
            {
                b.Kasten(new Vector3(s * d.breite * 0.47f, 0.17f, 0f), new Vector3(0.05f, 0.05f, d.laenge * 0.46f), 0.02f, rohr, kontur: false);
                b.Kasten(new Vector3(0f, 0.17f, s * d.laenge * 0.47f), new Vector3(d.breite * 0.6f, 0.05f, 0.05f), 0.02f, rohr, kontur: false);
            }
            Form(modell, "Unterbodenlicht", b.Backen(out var mats), mats);
            // Zwei Lichter neben dem Auto, darunter würde das Blech alles verdecken.
            foreach (float s in new[] { -1f, 1f })
            {
                var licht = new GameObject("Neonschein").AddComponent<Light>();
                licht.transform.SetParent(modell, false);
                licht.transform.localPosition = new Vector3(s * (d.breite * 0.5f + 0.15f), 0.35f, 0f);
                licht.type = LightType.Point;
                licht.color = Neon;
                licht.range = 3.2f;
                licht.intensity = 2.5f;
            }
        }

        static void Form(Transform modell, string name, Mesh mesh, Material[] mats)
        {
            var go = new GameObject(name);
            go.transform.SetParent(modell, false);
            go.AddComponent<MeshFilter>().sharedMesh = mesh;
            go.AddComponent<MeshRenderer>().sharedMaterials = mats;
        }
    }
}
