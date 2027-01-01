using Deutschland.Core;
using Deutschland.Data;
using Deutschland.World;
using UnityEngine;

namespace Deutschland.Stadt
{
    /// <summary>
    /// Baut beim Start alles aus stadt.json: Werkstätten, Bushaltestellen, Ladentheken, Pfandflaschen, Gartenzwerge und Rennstarts.
    /// Wie content.json sind das nur ein paar Dutzend Objekte, sie stehen dauerhaft und werden nicht gestreamt.
    /// Die Gebäude dazu (Bäckerei, Autohaus, Krankenhaus ...) sind Wahrzeichen in map.json.
    /// </summary>
    public static class StadtSpawner
    {
        public static void Build(GameDatabase db)
        {
            if (db == null || db.Stadt == null) return;
            var s = db.Stadt;
            var root = new GameObject("Stadt (stadt.json)").transform;

            var werkstaetten = new GameObject("Werkstätten").transform;
            werkstaetten.SetParent(root, false);
            foreach (var w in s.werkstaetten)
                new GameObject("Werkstatt " + w.name).AddComponent<Werkstatt>().Attach(werkstaetten).Init(w);

            var halte = new GameObject("Bushaltestellen").transform;
            halte.SetParent(root, false);
            foreach (var h in s.haltestellen)
                new GameObject("Haltestelle " + h.name).AddComponent<Bushaltestelle>().Attach(halte).Init(h, s);

            var laeden = new GameObject("Läden").transform;
            laeden.SetParent(root, false);
            foreach (var l in s.laeden) Laden.Spawn(laeden, l);

            if (s.pfand != null && !string.IsNullOrEmpty(s.pfand.itemId))
            {
                var pfand = new GameObject("Pfandflaschen").transform;
                pfand.SetParent(root, false);
                foreach (var p in s.pfand.positionen)
                {
                    var go = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
                    go.name = "Pfandflasche";
                    go.transform.SetParent(pfand, false);
                    go.transform.position = new Vector3(p.x, 0.15f, p.z);
                    go.transform.rotation = Quaternion.Euler(90f, Random.Range(0f, 360f), 0f);
                    go.transform.localScale = new Vector3(0.12f, 0.15f, 0.12f);
                    go.GetComponent<Renderer>().sharedMaterial = WorldMaterials.Get(new Color(0.35f, 0.6f, 0.35f));
                    // Trigger: man stolpert nicht drüber, findet sie aber mit [E].
                    go.GetComponent<Collider>().isTrigger = true;
                    go.AddComponent<Pfandflasche>().Init(s.pfand.itemId, s.pfand.respawnSekunden);
                }
            }

            var zwerge = new GameObject("Gartenzwerge").transform;
            zwerge.SetParent(root, false);
            for (int i = 0; i < s.zwerge.orte.Length; i++)
                new GameObject("Zwerg " + s.zwerge.orte[i].id).AddComponent<Gartenzwerg>().Attach(zwerge).Init(s.zwerge, s.zwerge.orte[i], i);

            var rennen = new GameObject("Rennstarts").transform;
            rennen.SetParent(root, false);
            foreach (var r in s.rennen)
                new GameObject("Rennstart " + r.name).AddComponent<Rennstart>().Attach(rennen).Init(r);
        }

        static T Attach<T>(this T component, Transform parent) where T : Component
        {
            component.transform.SetParent(parent, false);
            return component;
        }
    }
}
