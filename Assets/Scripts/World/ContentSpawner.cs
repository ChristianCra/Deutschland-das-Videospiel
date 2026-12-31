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
            Haustier.Spawn(root);
            StreetDetails.DressTassenbaronCafe(GameObject.Find("Welt/Kaffeehaus")?.transform);

            var areaRoot = new GameObject("Zonen").transform;
            areaRoot.SetParent(root, false);
            foreach (var a in content.areas) SpawnArea(areaRoot, a);

            var objRoot = new GameObject("Objekte").transform;
            objRoot.SetParent(root, false);
            foreach (var o in content.objects)
            {
                var positions = o.Positions();
                for (int i = 0; i < positions.Count; i++)
                {
                    var interaction = SpawnObject(objRoot, o, positions[i]);
                    if (interaction != null && interaction.oneShot && !string.IsNullOrEmpty(o.questId))
                        gm.RegisterQuestObject($"{o.id}:{i}", interaction);
                }
            }

            // Werkstätten, Bushaltestellen, Läden und Pfandflaschen aus stadt.json.
            Stadt.StadtSpawner.Build(gm.Database);
        }

        static GameObject SpawnNpc(Transform parent, NpcPlacement n)
        {
            var world = WorldStreamer.Instance;
            bool inGovernment = world?.Map.DistrictAt(n.x, n.z)?.id == "regierungsviertel";
            var home = new Vector3(n.x, 0f, n.z);
            if (inGovernment || n.characterId == "drachenlord" || n.characterId == "koenig_xxl")
                home.y = world?.Landscape?.Height(n.x, n.z) ?? 0f;
            bool onMainStreetSidewalk = n.characterId == "schradinus";
            if (n.characterId == "schradinus")
                SpawnTvVan(parent.parent, home);
            if (onMainStreetSidewalk)
                home.y = .016f;
            bool haus27 = n.house == Haus27.Name;
            if (n.HasHouse && !haus27) BuildQuestHouse(parent.parent, home, n);
            var go = new GameObject("NPC " + n.characterId);
            var collider = go.AddComponent<CapsuleCollider>();
            collider.height = 2f;
            go.transform.SetParent(parent, false);
            go.transform.position = home + Vector3.up * (n.HasHouse ? 1.12f : 1f);
            go.transform.rotation = Quaternion.Euler(0f, n.rotY, 0f);
            var npc = go.AddComponent<NPC>();
            npc.characterId = n.characterId;
            npc.HouseName = n.house;
            npc.WanderNearby = n.wander || inGovernment || n.characterId == "koenig_xxl";
            npc.Stationary = n.stationary || haus27;
            if (haus27) Haus27.MoveIn(npc, parent.parent);
            return go;
        }

        static void SpawnTvVan(Transform parent, Vector3 sidewalk)
        {
            var prefab = Resources.Load<GameObject>("Fahrzeuge/TVWagen");
            if (prefab == null)
            {
                Debug.LogError("[ContentSpawner] Der 9live-Übertragungswagen fehlt.");
                return;
            }
            var parking = sidewalk + Vector3.forward * 4f;
            var landscape = WorldStreamer.Instance?.Landscape;
            if (landscape != null) parking.y = landscape.Height(parking.x, parking.z) + .01f;
            var van = Instantiate(prefab, parking, Quaternion.Euler(0f, 90f, 0f), parent);
            van.name = "9live-Übertragungswagen";
        }

        static void BuildQuestHouse(Transform parent, Vector3 center, NpcPlacement n)
        {
            var house = new GameObject(n.house);
            house.transform.SetParent(parent, false);
            house.transform.position = center;
            var wall = new Color32(194, 179, 156, 255);
            var wood = new Color32(98, 68, 51, 255);
            var accent = VehicleFactory.ParseColor(n.color, Color.gray);

            void Box(string name, Vector3 offset, Vector3 size, Color tint, bool solid = true) =>
                VehicleFactory.Prop(house.transform, name, PrimitiveType.Cube, center + offset, size, tint, solid);

            Box("Dielenboden", new Vector3(0f, 0.06f, 0f), new Vector3(8f, 0.12f, 8f), wood);
            Box("Eingangsstufe", new Vector3(0f, 0.04f, -4.4f), new Vector3(2.4f, 0.08f, 0.8f), wood);
            Box("Rückwand", new Vector3(0f, 1.42f, 3.9f), new Vector3(8f, 2.6f, 0.2f), wall);
            foreach (float side in new[] { -1f, 1f })
            {
                Box("Seitenwand", new Vector3(side * 3.9f, 1.42f, 0f), new Vector3(0.2f, 2.6f, 8f), wall);
                Box("Fassade", new Vector3(side * 2.55f, 1.42f, -3.9f), new Vector3(2.9f, 2.6f, 0.2f), wall);
                Box("Türrahmen", new Vector3(side * 1.13f, 1.4f, -3.97f), new Vector3(0.16f, 2.56f, 0.28f), accent, false);
                Box("Fenster", new Vector3(side * 2.55f, 1.55f, -4.02f), new Vector3(1.3f, 0.95f, 0.05f),
                    new Color32(79, 110, 125, 255), false);
            }
            Box("Türsturz", new Vector3(0f, 2.61f, -3.9f), new Vector3(2.38f, 0.22f, 0.28f), accent);
            Box("Teppich", new Vector3(0f, 0.125f, -0.7f), new Vector3(4.5f, 0.01f, 3f), accent, false);
            Box("Schreibtisch", new Vector3(0f, 0.56f, 2.75f), new Vector3(2.5f, 0.88f, 0.85f), wood);
            Box("Bildschirm", new Vector3(0f, 1.28f, 2.92f), new Vector3(1.1f, 0.56f, 0.12f), new Color32(37, 45, 59, 255));
            var sign = new GameObject("Hausschild");
            sign.transform.SetParent(house.transform, false);
            sign.transform.position = center + Vector3.back * 4f;
            VehicleFactory.Label(sign, n.house, 2.95f, Color.white);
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
            if (a.areaId == "rewout_studio") go.AddComponent<RewoutStudio>().Build(col);
        }

        static WorldInteractable SpawnObject(Transform parent, ObjectPlacement o, Vector2 p)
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
                return null;
            }

            if (o.kind == "festplatte")
            {
                var terrain = WorldStreamer.Instance?.Landscape;
                var basePoint = new Vector3(p.x, (terrain?.Height(p.x, p.y) ?? 0f) + o.heightOffset, p.y);
                var drive = StreetDetails.ExterneFestplatte(parent, o, basePoint);
                return AddWorldInteraction(drive, o, null);
            }

            if (o.id == "schanzendorf_mettigel")
            {
                var terrain = WorldStreamer.Instance?.Landscape;
                var ground = new Vector3(p.x, terrain?.Height(p.x, p.y) ?? 0f, p.y);
                var model = StreetDetails.Mettigel(parent, ground);
                VehicleFactory.Label(model, o.label, .85f, new Color(1f, .9f, .55f));
                return AddWorldInteraction(model, o, null);
            }

            if (o.kind == "haggebuddne_strauch")
            {
                var terrain = WorldStreamer.Instance?.Landscape;
                var ground = new Vector3(p.x, terrain?.Height(p.x, p.y) ?? 0f, p.y);
                var berries = StreetDetails.HaggebuddneStrauch(parent, ground);
                return AddWorldInteraction(berries, o, null);
            }

            if (o.kind == "zimmermannshammer" || o.kind == "dachschindeln" || o.kind == "warnhinweis")
            {
                var terrain = WorldStreamer.Instance?.Landscape;
                var ground = new Vector3(p.x, terrain?.Height(p.x, p.y) ?? 0f, p.y);
                var (target, placed) = StreetDetails.SchanzendorfQuestProp(parent, o, ground);
                var interaction = AddWorldInteraction(target, o, null);
                interaction.ShowAfterUse = placed;
                return interaction;
            }

            if (o.kind == "dach_reparatur")
            {
                var (damaged, repaired) = StreetDetails.DrachenschanzeDach(parent, GameManager.Instance.Database.Map);
                var interaction = AddWorldInteraction(damaged, o, null);
                interaction.ShowAfterUse = repaired;
                return interaction;
            }

            if (o.kind == "zaun_reparatur")
            {
                var db = GameManager.Instance.Database;
                var repair = DrachenschanzeZaun.Build(parent, db.Map, db.Traffic);
                var interaction = AddWorldInteraction(repair.damaged, o, null);
                interaction.ShowAfterUse = repair.fixedPanel;
                return interaction;
            }

            if (o.id == "konkurrenzcafe")
            {
                var cafe = new GameObject(o.id);
                cafe.transform.SetParent(parent, false);
                var terrain = WorldStreamer.Instance?.Landscape;
                cafe.transform.SetPositionAndRotation(new Vector3(p.x, terrain?.Height(p.x, p.y) ?? 0f, p.y),
                    Quaternion.Euler(0f, o.rotY, 0f));
                var size = new Vector3(o.sx, o.sy, o.sz);
                var (counter, roof) = StreetDetails.BuildCafeInterior(cafe.transform, size,
                    VehicleFactory.ParseColor(o.color, Color.gray), o.label);
                var interaction = AddWorldInteraction(counter, o, null);
                cafe.AddComponent<CafeInterior>().Configure(roof, size, interaction);
                return interaction;
            }

            if (o.id is "currywurst" or "doener" or "fischbroetchen" or "kaffee_to_go" or "pc_ersatzteile" or "choreo_material" or "eier_regal")
            {
                var stall = new GameObject(o.id);
                stall.transform.SetParent(parent, false);
                stall.transform.SetPositionAndRotation(new Vector3(p.x, 0f, p.y), Quaternion.Euler(0f, o.rotY, 0f));
                var size = new Vector3(o.sx, o.sy, o.sz);
                var stallTint = VehicleFactory.ParseColor(o.color, Color.gray);
                var body = VehicleFactory.Prop(stall.transform, o.id, PrimitiveType.Cube,
                    stall.transform.position + Vector3.up * (size.y * .5f), size, stallTint, true);
                body.transform.localRotation = Quaternion.identity;
                StreetDetails.WestStreetVenue(stall.transform, body, size, stallTint, table: false, snack: true, title: StallTitle(o.id));
                return AddWorldInteraction(stall, o, null);
            }

            if (o.kind == "chat_terminal")
            {
                var terminal = new GameObject("Stream-Chat");
                terminal.transform.SetParent(parent, false);
                terminal.transform.position = new Vector3(p.x, 0f, p.y);
                var desk = new Color32(51, 46, 45, 255);
                var deskTop = terminal.transform.position + Vector3.up * 0.86f;
                VehicleFactory.Prop(terminal.transform, "Tischplatte", PrimitiveType.Cube, deskTop, new Vector3(1.8f, 0.14f, 0.9f), desk, true);
                foreach (float side in new[] { -1f, 1f })
                    VehicleFactory.Prop(terminal.transform, "Tischbein", PrimitiveType.Cube,
                        deskTop + new Vector3(side * 0.72f, -0.46f, 0f), new Vector3(0.14f, 0.8f, 0.73f), desk, true);
                var screen = VehicleFactory.Prop(terminal.transform, "Chat-Monitor", PrimitiveType.Cube,
                    deskTop + new Vector3(0f, 0.48f, 0.15f), new Vector3(1.25f, 0.68f, 0.14f),
                    new Color32(43, 74, 88, 255), true);
                var chat = AddWorldInteraction(terminal, o, screen.GetComponent<Renderer>());
                chat.useLimit = o.Count;
                VehicleFactory.Label(terminal, o.label, 1.85f, Color.white);
                return chat;
            }

            var type = o.shape == "cylinder" ? PrimitiveType.Cylinder : o.shape == "sphere" ? PrimitiveType.Sphere : o.shape == "capsule" ? PrimitiveType.Capsule : PrimitiveType.Cube;
            var go = GameObject.CreatePrimitive(type);
            go.name = o.id;
            go.transform.SetParent(parent, false);
            bool tall = type == PrimitiveType.Cylinder || type == PrimitiveType.Capsule;
            float groundY = o.alignToTerrain ? WorldStreamer.Instance?.Landscape?.Height(p.x, p.y) ?? 0f : 0f;
            groundY += o.heightOffset;
            go.transform.position = new Vector3(p.x, groundY + o.sy * 0.5f, p.y);
            go.transform.rotation = Quaternion.Euler(0f, o.rotY, 0f);
            go.transform.localScale = new Vector3(o.sx, tall ? o.sy * 0.5f : o.sy, o.sz);
            var renderer = go.GetComponent<Renderer>();
            var tint = VehicleFactory.ParseColor(o.color, new Color(0.8f, 0.7f, 0.45f));
            renderer.material.color = tint;
            if (o.id == "preisschild") StreetDetails.PriceBoard(go);
            else renderer = StreetDetails.Requisite(go, o, tint) ?? renderer;

            WorldInteractable objectInteraction = null;
            if (o.kind == "gluecksrad")
            {
                var wheel = go.AddComponent<CasinoWheel>();
                wheel.wheel = go.transform;
            }
            else
                objectInteraction = AddWorldInteraction(go, o, renderer);
            // Teile unter "Danach" erscheinen erst, wenn das Objekt benutzt wurde.
            var danach = go.transform.Find("Requisite/Danach");
            if (danach != null && objectInteraction != null)
            {
                danach.gameObject.SetActive(false);
                objectInteraction.ShowAfterUse = danach.gameObject;
            }

            // Schild an einem eigenen, unskalierten Objekt, sonst verzerrt die Schrift.
            if (!string.IsNullOrEmpty(o.label))
            {
                var label = new GameObject("Schild " + o.id);
                label.transform.SetParent(parent, false);
                label.transform.position = new Vector3(p.x, groundY, p.y);
                VehicleFactory.Label(label, o.label, o.sy + 0.8f, new Color(1f, 0.9f, 0.55f));
                // Verschwindet das Objekt nach Benutzung, soll das Schild mit.
                if (o.hideAfterUse) label.transform.SetParent(go.transform, true);
            }
            return objectInteraction;
        }

        static string StallTitle(string id) => id switch
        {
            "doener" => "DÖNERBUDE",
            "fischbroetchen" => "FISCHBUDE",
            "kaffee_to_go" => "COFFEE TO GO",
            "pc_ersatzteile" => "KABELSALAT",
            "choreo_material" => "SCHRAUBE & DÜBEL",
            "eier_regal" => "EIER XL",
            _ => "ZUR WURSTBUDE"
        };

        static WorldInteractable AddWorldInteraction(GameObject go, ObjectPlacement o, Renderer renderer)
        {
            var interaction = go.AddComponent<WorldInteractable>();
            interaction.eventId = o.eventId;
            interaction.grantItemId = o.grantItemId;
            interaction.promptText = string.IsNullOrEmpty(o.prompt) ? "Untersuchen" : o.prompt;
            interaction.message = o.message;
            interaction.requiredActiveQuestId = o.questId;
            interaction.requiredParkedVehicleId = o.requiredParkedVehicleId;
            interaction.oneShot = !o.repeat;
            interaction.hideAfterUse = o.hideAfterUse;
            interaction.markRenderer = renderer;
            return interaction;
        }
    }
}
