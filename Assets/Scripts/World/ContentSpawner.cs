using Deutschland.Core;
using Deutschland.Data;
using Deutschland.Npcs;
using Deutschland.Vehicles;
using UnityEngine;

namespace Deutschland.World
{
    /// <summary>
    /// Baut beim Start alle Figuren, Quest-Zonen und Quest-Objekte aus content.json (Phase 5).
    /// Das sind ein paar Dutzend Objekte, deshalb stehen sie dauerhaft und werden nicht gestreamt.
    /// </summary>
    public class ContentSpawner : MonoBehaviour
    {
        void Start()
        {
            var gm = GameManager.Instance;
            if (gm == null || gm.Database == null) return;
            var content = gm.Database.Content;
            var root = new GameObject("Inhalte (content.json)").transform;

            var npcRoot = new GameObject("Figuren").transform;
            npcRoot.SetParent(root, false);
            foreach (var n in content.npcs)
            {
                var npc = SpawnNpc(npcRoot, n);
                // Zurufe als Sprechblase (ambientLines), z. B. Monti ruft nach Agatha.
                var data = gm.Database.GetCharacter(n.characterId);
                if (data != null && data.ambientLines != null && data.ambientLines.Length > 0 && npc.GetComponent<Zurufe>() == null)
                {
                    var z = npc.AddComponent<Zurufe>();
                    z.characterId = n.characterId;
                    z.zeilen = data.ambientLines;
                }
                // Immer eine Vape in der Hand (Monti).
                if (data != null && data.dauerVape && npc.GetComponent<Characters.DauerVape>() == null)
                {
                    var vape = npc.AddComponent<Characters.DauerVape>();
                    vape.farbe = VehicleFactory.ParseColor(data.vapeFarbe, vape.farbe);
                }
                // E-Rollator mit Livestream (Schradinus).
                foreach (var r in content.rollatorFahrten)
                {
                    if (r.characterId != n.characterId || npc.GetComponent<ERollator>() != null) continue;
                    npc.AddComponent<ERollator>().daten = r;
                    var zr = npc.GetComponent<Zurufe>();
                    // Beim Streamen redet er mehr und man hört ihn weiter.
                    if (zr != null)
                    {
                        zr.reichweite = 30f;
                        zr.pauseMin = 9f;
                        zr.pauseMax = 18f;
                    }
                }
            }

            var areaRoot = new GameObject("Zonen").transform;
            areaRoot.SetParent(root, false);
            foreach (var a in content.areas) SpawnArea(areaRoot, a);

            var objRoot = new GameObject("Objekte").transform;
            objRoot.SetParent(root, false);
            foreach (var o in content.objects)
                foreach (var p in o.Positions()) SpawnObject(objRoot, o, p);

            // Werkstätten, Bushaltestellen, Läden und Pfandflaschen aus stadt.json.
            Stadt.StadtSpawner.Build(gm.Database);
        }

        static GameObject SpawnNpc(Transform parent, NpcPlacement n)
        {
            var go = GameObject.CreatePrimitive(PrimitiveType.Capsule);
            go.name = "NPC " + n.characterId;
            go.transform.SetParent(parent, false);
            go.transform.position = new Vector3(n.x, 1f, n.z);
            go.transform.rotation = Quaternion.Euler(0f, n.rotY, 0f);
            go.GetComponent<Renderer>().sharedMaterial = WorldMaterials.Get(VehicleFactory.ParseColor(n.color, new Color(0.7f, 0.55f, 0.4f)));
            // Nase, damit man sieht, wohin die Figur schaut.
            var nose = VehicleFactory.Prop(go.transform, "Blickrichtung", PrimitiveType.Cube, Vector3.zero, new Vector3(0.3f, 0.2f, 0.4f), Color.black);
            nose.transform.localPosition = new Vector3(0f, 0.5f, 0.45f);
            nose.transform.localRotation = Quaternion.identity;
            go.AddComponent<NPC>().characterId = n.characterId;
            // Eigenes Modell aus Resources/Figuren, sonst wackelnde Kapsel.
            Characters.FigurRig.Attach(go, n.characterId, false);
            return go;
        }

        static void SpawnArea(Transform parent, AreaPlacement a)
        {
            var go = new GameObject("Zone " + a.areaId);
            go.transform.SetParent(parent, false);
            go.transform.position = new Vector3(a.x, 2f, a.z);
            var col = go.AddComponent<BoxCollider>();
            col.isTrigger = true;
            col.size = new Vector3(a.sx, 6f, a.sz);
            var area = go.AddComponent<AreaTrigger>();
            area.areaId = a.areaId;
            area.displayName = a.name;
        }

        static void SpawnObject(Transform parent, ObjectPlacement o, Vector2 p)
        {
            // Agathas Schreibtisch: eigenes Modell, kein Questobjekt.
            if (o.kind == "leerer_platz")
            {
                LeererPlatz.Baue(parent, o, p);
                if (!string.IsNullOrEmpty(o.label))
                {
                    var schild = new GameObject("Schild " + o.id);
                    schild.transform.SetParent(parent, false);
                    schild.transform.position = new Vector3(p.x, 0f, p.y);
                    VehicleFactory.Label(schild, o.label, 1.9f, new Color(1f, 0.9f, 0.55f));
                }
                return;
            }
            var type = o.shape == "cylinder" ? PrimitiveType.Cylinder : o.shape == "sphere" ? PrimitiveType.Sphere : o.shape == "capsule" ? PrimitiveType.Capsule : PrimitiveType.Cube;
            var go = GameObject.CreatePrimitive(type);
            go.name = o.id;
            go.transform.SetParent(parent, false);
            bool tall = type == PrimitiveType.Cylinder || type == PrimitiveType.Capsule;
            go.transform.position = new Vector3(p.x, o.sy * 0.5f, p.y);
            go.transform.rotation = Quaternion.Euler(0f, o.rotY, 0f);
            go.transform.localScale = new Vector3(o.sx, tall ? o.sy * 0.5f : o.sy, o.sz);
            var renderer = go.GetComponent<Renderer>();
            renderer.material.color = VehicleFactory.ParseColor(o.color, new Color(0.8f, 0.7f, 0.45f));

            if (o.kind == "gluecksrad")
            {
                var wheel = go.AddComponent<CasinoWheel>();
                wheel.wheel = go.transform;
            }
            else
            {
                var wi = go.AddComponent<WorldInteractable>();
                wi.eventId = o.eventId;
                wi.grantItemId = o.grantItemId;
                wi.promptText = string.IsNullOrEmpty(o.prompt) ? "Untersuchen" : o.prompt;
                wi.message = o.message;
                wi.requiredActiveQuestId = o.questId;
                wi.oneShot = !o.repeat;
                wi.hideAfterUse = o.hideAfterUse;
                wi.markRenderer = renderer;
            }

            // Schild an einem eigenen, unskalierten Objekt, sonst verzerrt die Schrift.
            if (!string.IsNullOrEmpty(o.label))
            {
                var label = new GameObject("Schild " + o.id);
                label.transform.SetParent(parent, false);
                label.transform.position = new Vector3(p.x, 0f, p.y);
                VehicleFactory.Label(label, o.label, o.sy + 0.8f, new Color(1f, 0.9f, 0.55f));
                // Verschwindet das Objekt nach Benutzung, soll das Schild mit.
                if (o.hideAfterUse) label.transform.SetParent(go.transform, true);
            }
        }
    }
}
