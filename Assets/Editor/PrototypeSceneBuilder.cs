using System.IO;
using Deutschland.Core;
using Deutschland.Data;
using Deutschland.Dialogue;
using Deutschland.Npcs;
using Deutschland.Player;
using Deutschland.Traffic;
using Deutschland.UI;
using Deutschland.World;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.SceneManagement;

namespace Deutschland.EditorTools
{
    /// <summary>
    /// Baut die Graybox-Szene für Phase 1 per Menü "Deutschland → Prototyp-Szene bauen".
    /// Enthält: Innenstadt mit Straße, Kaffeehaus mit Tassenbaron, Oberwachtmeister Zollstock,
    /// 5 Falschparker, Fußgängerampel, Industriehafen mit Container 17, Eierkopf Tower.
    /// Phase 2: Straßen kommen aus dem Straßengraph in traffic.json. Ampeln, Blitzer, Baustellen,
    /// Tankstellen und Autos baut der TrafficManager beim Start aus denselben Daten.
    /// </summary>
    public static class PrototypeSceneBuilder
    {
        const string ScenePath = "Assets/Scenes/Prototyp.unity";
        const string MaterialFolder = "Assets/Generated/Materials";

        [MenuItem("Deutschland/Prototyp-Szene bauen", priority = 0)]
        public static void Build()
        {
            if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;

            Directory.CreateDirectory("Assets/Scenes");
            Directory.CreateDirectory(MaterialFolder);
            AssetDatabase.Refresh();

            var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);

            // ---------- Licht & Umgebung ----------
            var sun = new GameObject("Sonne").AddComponent<Light>();
            sun.type = LightType.Directional;
            sun.intensity = 1.2f;
            sun.shadows = LightShadows.Soft;
            sun.transform.rotation = Quaternion.Euler(50f, -30f, 0f);
            RenderSettings.ambientMode = AmbientMode.Flat;
            RenderSettings.ambientLight = new Color(0.55f, 0.57f, 0.62f);

            var world = new GameObject("Welt").transform;

            // ---------- Boden & Straßen ----------
            Box(world, "Boden", new Vector3(0, -0.5f, 10), new Vector3(150, 1, 140), Mat("Boden", new Color(0.42f, 0.5f, 0.38f)));
            var asphalt = Mat("Asphalt", new Color(0.18f, 0.18f, 0.2f));
            var gehweg = Mat("Gehweg", new Color(0.62f, 0.6f, 0.57f));
            var weiss = Mat("Markierung", new Color(0.92f, 0.92f, 0.9f));
            var db = GameDatabase.LoadFromStreamingAssets();
            BuildRoads(world, db.Traffic, asphalt, weiss);
            // Parkstreifen südlich der Hauptstraße, damit die Falschparker nicht auf der Fahrspur stehen.
            Flat(world, "Parkstreifen", new Vector3(0, 0.012f, -15.25f), new Vector3(150, 0.02f, 2.5f), Mat("Parkstreifen", new Color(0.25f, 0.25f, 0.27f)));
            Flat(world, "Gehweg Nord", new Vector3(0, 0.02f, -4.5f), new Vector3(150, 0.04f, 3), gehweg);
            Flat(world, "Gehweg Süd", new Vector3(0, 0.02f, -18f), new Vector3(150, 0.04f, 3), gehweg);

            // Zebrastreifen + Fußgängerampel (Rote-Ampel-Gesetz)
            for (int i = 0; i < 7; i++)
                Flat(world, "Zebrastreifen", new Vector3(0, 0.03f, -13.2f + i * 1.07f), new Vector3(3, 0.02f, 0.5f), weiss);
            var ampelZone = new GameObject("Fußgängerampel Zone");
            ampelZone.transform.SetParent(world);
            ampelZone.transform.position = new Vector3(0, 1, -10);
            var ampelCol = ampelZone.AddComponent<BoxCollider>();
            ampelCol.isTrigger = true;
            ampelCol.size = new Vector3(3, 2, 6);
            var ampel = ampelZone.AddComponent<RedLightZone>();
            Box(world, "Ampelmast", new Vector3(2.2f, 1.5f, -5.6f), new Vector3(0.2f, 3, 0.2f), Mat("Metall", new Color(0.3f, 0.32f, 0.35f)));
            var ampelLicht = Box(world, "Ampelmännchen", new Vector3(2.2f, 3.2f, -5.6f), new Vector3(0.5f, 0.8f, 0.5f), Mat("Ampel", Color.red));
            ampel.lightRenderer = ampelLicht.GetComponent<Renderer>();

            // ---------- Häuserblöcke ----------
            var putz = new[]
            {
                Mat("Putz Beige", new Color(0.86f, 0.8f, 0.68f)),
                Mat("Putz Grau", new Color(0.66f, 0.66f, 0.68f)),
                Mat("Backstein", new Color(0.6f, 0.32f, 0.24f)),
                Mat("Plattenbau", new Color(0.75f, 0.76f, 0.7f))
            };
            Vector3[] haeuser =
            {
                new Vector3(-55, 0, 6), new Vector3(-40, 0, 6), new Vector3(-6, 0, 6), new Vector3(8, 0, 6),
                new Vector3(-55, 0, -26), new Vector3(-38, 0, -26), new Vector3(-20, 0, -26), new Vector3(-2, 0, -26),
                new Vector3(16, 0, -26), new Vector3(34, 0, -26), new Vector3(52, 0, -26), new Vector3(-6, 0, 24), new Vector3(8, 0, 24)
            };
            for (int i = 0; i < haeuser.Length; i++)
            {
                float h = 6 + (i * 37 % 5) * 2.5f;
                var p = haeuser[i];
                Box(world, "Haus " + (i + 1), new Vector3(p.x, h / 2, p.z), new Vector3(11, h, 9), putz[i % putz.Length]);
            }

            // ---------- Kaffeehaus (Quest: Die goldene Bohne) ----------
            var kaffee = new GameObject("Kaffeehaus").transform;
            kaffee.SetParent(world);
            var holz = Mat("Holz", new Color(0.42f, 0.27f, 0.16f));
            Flat(kaffee, "Boden Kaffeehaus", new Vector3(-22, 0.03f, 10), new Vector3(12, 0.05f, 10), Mat("Fliesen", new Color(0.82f, 0.74f, 0.6f)));
            foreach (var x in new[] { -27.5f, -16.5f })
                foreach (var z in new[] { 5.5f, 14.5f })
                    Box(kaffee, "Säule", new Vector3(x, 2, z), new Vector3(0.6f, 4, 0.6f), holz);
            Box(kaffee, "Dach", new Vector3(-22, 4.2f, 10), new Vector3(12.5f, 0.4f, 10.5f), Mat("Markise", new Color(0.55f, 0.12f, 0.1f)));
            Box(kaffee, "Theke", new Vector3(-22, 0.55f, 13), new Vector3(6, 1.1f, 1.2f), holz);
            var schild = Box(kaffee, "Riesentasse", new Vector3(-22, 5.4f, 10), new Vector3(1.6f, 1.6f, 1.6f), Mat("Tasse", Color.white));
            schild.AddComponent<NameTag>().text = "KAFFEEHAUS";
            Area(kaffee, "Areal Kaffeehaus", "kaffeehaus", "Kaffeehaus", new Vector3(-22, 2, 10), new Vector3(12, 4, 10));
            Npc(kaffee, "tassenbaron", new Vector3(-22, 1, 11.6f), new Color(0.35f, 0.2f, 0.1f));

            // ---------- Oberwachtmeister Zollstock (Quest: Falschparker) ----------
            Npc(world, "oberwachtmeister_zollstock", new Vector3(6, 1, -4.5f), new Color(0.1f, 0.45f, 0.25f));
            Box(world, "Damenfahrrad", new Vector3(7.6f, 0.5f, -4.2f), new Vector3(1.6f, 1, 0.3f), Mat("Fahrrad", new Color(0.7f, 0.85f, 0.95f)));

            // ---------- Parkende Autos: 5 Falschparker, 2 korrekt ----------
            var lack = new[]
            {
                Mat("Lack Silber", new Color(0.75f, 0.76f, 0.78f)), Mat("Lack Schwarz", new Color(0.1f, 0.1f, 0.12f)),
                Mat("Lack Rot", new Color(0.65f, 0.1f, 0.1f)), Mat("Lack Blau", new Color(0.15f, 0.25f, 0.55f)),
                Mat("Lack Weiß", new Color(0.9f, 0.9f, 0.9f))
            };
            var glas = Mat("Glas", new Color(0.2f, 0.25f, 0.3f));
            float[] autoX = { -44, -32, -20, -8, 12, 30, 46 };
            bool[] falsch = { true, false, true, true, false, true, true };
            string[] befunde =
            {
                "Falschparker erfasst. Abstand zum Bordstein: 34 cm. Skandal.",
                "Falschparker erfasst. Parkscheibe auf 'ungefähr Mittag' gestellt.",
                "Falschparker erfasst. Steht mit einem Reifen auf dem Gehweg. Mit einem!",
                "Falschparker erfasst. Seit 1997 nicht mehr bewegt. Moos auf dem Dach.",
                "Falschparker erfasst. Vier Zentimeter im Halteverbot. Zollstock wäre stolz."
            };
            int befund = 0;
            for (int i = 0; i < autoX.Length; i++)
            {
                var car = new GameObject(falsch[i] ? "Falschparker" : "Auto (korrekt geparkt)");
                car.transform.SetParent(world);
                // Falschparker stehen schief und weiter vom Bordstein weg.
                car.transform.position = new Vector3(autoX[i], 0, falsch[i] ? -15.0f : -15.6f);
                car.transform.rotation = Quaternion.Euler(0, falsch[i] ? 8 + i * 3 : 0, 0);
                var body = Box(car.transform, "Karosserie", Vector3.zero, new Vector3(4.2f, 1.1f, 1.9f), lack[i % lack.Length], local: true);
                body.transform.localPosition = new Vector3(0, 0.65f, 0);
                var cabin = Box(car.transform, "Kabine", Vector3.zero, new Vector3(2.2f, 0.8f, 1.7f), glas, local: true);
                cabin.transform.localPosition = new Vector3(-0.2f, 1.6f, 0);
                if (falsch[i])
                {
                    var wi = car.AddComponent<WorldInteractable>();
                    wi.eventId = "falschparker";
                    wi.promptText = "Falschparker erfassen";
                    wi.requiredActiveQuestId = "falschparker";
                    wi.message = befunde[befund++ % befunde.Length];
                    wi.markRenderer = body.GetComponent<Renderer>();
                }
            }

            // ---------- Industriehafen (Quest: Die goldene Bohne) ----------
            var hafen = new GameObject("Industriehafen").transform;
            hafen.SetParent(world);
            Flat(hafen, "Kai", new Vector3(42, 0.02f, 42), new Vector3(46, 0.04f, 34), Mat("Beton", new Color(0.55f, 0.55f, 0.53f)));
            Flat(hafen, "Hafenbecken", new Vector3(42, -0.2f, 66), new Vector3(70, 0.1f, 14), Mat("Wasser", new Color(0.12f, 0.28f, 0.38f)));
            Box(hafen, "Kaimauer", new Vector3(42, 0.5f, 59.2f), new Vector3(70, 1, 0.6f), Mat("Beton dunkel", new Color(0.35f, 0.35f, 0.34f)));
            Area(hafen, "Areal Industriehafen", "industriehafen", "Bezirk: Industriehafen", new Vector3(42, 2, 42), new Vector3(46, 4, 34));
            var containerFarben = new[]
            {
                Mat("Container Blau", new Color(0.1f, 0.3f, 0.6f)), Mat("Container Grün", new Color(0.15f, 0.45f, 0.25f)),
                Mat("Container Rot", new Color(0.6f, 0.15f, 0.12f)), Mat("Container Grau", new Color(0.45f, 0.47f, 0.5f))
            };
            int nr = 1;
            for (int row = 0; row < 3; row++)
            {
                for (int col = 0; col < 6; col++)
                {
                    var pos = new Vector3(26 + col * 6.5f, 1.3f, 32 + row * 7f);
                    bool gesucht = nr == 17;
                    var c = Box(hafen, "Container " + nr, pos, new Vector3(6, 2.6f, 2.5f),
                        gesucht ? Mat("Container Orange", new Color(0.95f, 0.5f, 0.1f)) : containerFarben[(nr * 7) % containerFarben.Length]);
                    if (gesucht)
                    {
                        c.AddComponent<NameTag>().text = "17";
                        var wi = c.AddComponent<WorldInteractable>();
                        wi.eventId = "container_17";
                        wi.grantItemId = "goldene_bohne";
                        wi.promptText = "Container 17 öffnen";
                        wi.requiredActiveQuestId = "die_goldene_bohne";
                        wi.message = "Container 17: 400 Kartons Kaffeefilter. Und ganz hinten glänzt etwas.";
                    }
                    nr++;
                }
            }
            Npc(hafen, "kaeptn_sangria", new Vector3(30, 1, 54), new Color(0.15f, 0.2f, 0.45f));

            // ---------- Finanzviertel: Eierkopf Tower ----------
            var tower = Box(world, "Eierkopf Tower", new Vector3(-48, 18, 32), new Vector3(14, 36, 14), Mat("Glasfassade", new Color(0.35f, 0.5f, 0.6f)));
            tower.AddComponent<NameTag>().height = 19f;
            tower.GetComponent<NameTag>().text = "EIERKOPF TOWER";
            Npc(world, "herr_von_eierkopf", new Vector3(-48, 1, 23), new Color(0.2f, 0.2f, 0.22f));

            // ---------- Spieler & Kamera ----------
            var player = GameObject.CreatePrimitive(PrimitiveType.Capsule);
            player.name = "Spieler";
            player.tag = "Player";
            player.transform.position = new Vector3(0, 1.05f, -2);
            Object.DestroyImmediate(player.GetComponent<CapsuleCollider>());
            player.GetComponent<Renderer>().sharedMaterial = Mat("Spieler", Color.white);
            var cc = player.AddComponent<CharacterController>();
            cc.height = 2f;
            cc.radius = 0.45f;
            cc.center = Vector3.zero;
            var nose = Box(player.transform, "Blickrichtung", Vector3.zero, new Vector3(0.3f, 0.2f, 0.4f), Mat("Nase", Color.black), local: true);
            nose.transform.localPosition = new Vector3(0, 0.5f, 0.45f);
            Object.DestroyImmediate(nose.GetComponent<Collider>());
            var controller = player.AddComponent<PlayerController>();
            controller.bodyRenderer = player.GetComponent<Renderer>();
            player.AddComponent<PlayerInteractor>();
            player.AddComponent<PlayerDriver>();

            var camGo = new GameObject("Main Camera");
            camGo.tag = "MainCamera";
            var cam = camGo.AddComponent<Camera>();
            cam.clearFlags = CameraClearFlags.SolidColor;
            cam.backgroundColor = new Color(0.62f, 0.75f, 0.85f);
            cam.fieldOfView = 50;
            camGo.AddComponent<AudioListener>();
            var follow = camGo.AddComponent<TopDownCamera>();
            follow.target = player.transform;
            camGo.transform.position = player.transform.position + follow.offset;
            camGo.transform.LookAt(player.transform);

            // ---------- Systeme ----------
            var systems = new GameObject("Spiel");
            var gm = systems.AddComponent<GameManager>();
            gm.player = controller;
            systems.AddComponent<DialogueManager>();
            systems.AddComponent<HUD>();
            systems.AddComponent<CharacterSelectScreen>();
            systems.AddComponent<TrafficManager>();

            EditorSceneManager.SaveScene(scene, ScenePath);
            EditorBuildSettings.scenes = new[] { new EditorBuildSettingsScene(ScenePath, true) };
            AssetDatabase.SaveAssets();
            Debug.Log($"[Deutschland] Prototyp-Szene gebaut: {ScenePath}. Drück Play.");
        }

        [MenuItem("Deutschland/Daten prüfen", priority = 20)]
        public static void ValidateData()
        {
            var db = GameDatabase.LoadFromStreamingAssets();
            var errors = db.Validate();
            foreach (var e in errors) Debug.LogError("[Daten] " + e);
            Debug.Log($"[Daten] {db.Characters.characters.Count} Figuren, {db.Quests.quests.Count} Quests, " +
                      $"{db.World.playableCharacters.Length} spielbare Figuren, {db.World.vehicles.Length} Fahrzeugklassen, " +
                      $"{db.Traffic.nodes.Length} Knoten und {db.Traffic.edges.Length} Straßen geprüft. Fehler: {errors.Count}");
        }

        [MenuItem("Deutschland/Spielstand löschen", priority = 21)]
        public static void DeleteSave()
        {
            Save.SaveSystem.Delete();
            Debug.Log("[Deutschland] Spielstand gelöscht: " + Save.SaveSystem.SavePath);
        }

        // ---------- Straßen aus dem Graph ----------

        /// <summary>
        /// Zeichnet jede Straße aus traffic.json als Asphaltstreifen mit Mittellinie.
        /// Liegt eine Straße außerhalb des Prototyp-Bodens (z. B. die A 0815), bekommt sie einen eigenen Boden mit Collider.
        /// </summary>
        static void BuildRoads(Transform world, TrafficDatabase traffic, Material asphalt, Material marking)
        {
            var roads = new GameObject("Straßen").transform;
            roads.SetParent(world);
            var groundBounds = new Bounds(new Vector3(0, 0, 10), new Vector3(150, 10, 140));
            var gras = Mat("Boden", new Color(0.42f, 0.5f, 0.38f));
            var nodes = new System.Collections.Generic.Dictionary<string, Vector3>();
            foreach (var n in traffic.nodes) nodes[n.id] = new Vector3(n.x, 0, n.z);

            foreach (var e in traffic.edges)
            {
                if (!nodes.TryGetValue(e.from, out var a) || !nodes.TryGetValue(e.to, out var b)) continue;
                Vector3 dir = (b - a).normalized;
                float length = Vector3.Distance(a, b);
                Vector3 mid = (a + b) / 2f;
                var rot = Quaternion.LookRotation(dir);

                if (!groundBounds.Contains(a) || !groundBounds.Contains(b))
                {
                    var ground = Box(roads, "Boden " + e.name, mid + Vector3.down * 0.5f, new Vector3(e.width + 40f, 1f, length + 40f), gras);
                    ground.transform.rotation = rot;
                }

                // Etwas länger als die Kante, damit Kreuzungen geschlossen sind.
                var strip = Flat(roads, e.name, mid + Vector3.up * 0.01f, new Vector3(e.width, 0.02f, length + e.width), asphalt);
                strip.transform.rotation = rot;

                // Gestrichelte Mittellinie, auf der Autobahn durchgezogen.
                if (e.roadType == "autobahn")
                {
                    var line = Flat(roads, "Mittellinie", mid + Vector3.up * 0.025f, new Vector3(0.2f, 0.02f, length), marking);
                    line.transform.rotation = rot;
                }
                else
                {
                    for (float d = e.width; d < length - e.width; d += 6f)
                    {
                        var dash = Flat(roads, "Mittellinie", a + dir * d + Vector3.up * 0.025f, new Vector3(0.15f, 0.02f, 2.5f), marking);
                        dash.transform.rotation = rot;
                    }
                }
            }
        }

        // ---------- Hilfsfunktionen ----------

        static GameObject Box(Transform parent, string name, Vector3 position, Vector3 scale, Material mat, bool local = false)
        {
            var go = GameObject.CreatePrimitive(PrimitiveType.Cube);
            go.name = name;
            go.transform.SetParent(parent, false);
            if (local) go.transform.localPosition = position;
            else go.transform.position = position;
            go.transform.localScale = scale;
            go.GetComponent<Renderer>().sharedMaterial = mat;
            return go;
        }

        /// <summary>Flache Bodenfläche ohne Collider (Straßen, Markierungen).</summary>
        static GameObject Flat(Transform parent, string name, Vector3 position, Vector3 scale, Material mat)
        {
            var go = Box(parent, name, position, scale, mat);
            Object.DestroyImmediate(go.GetComponent<Collider>());
            return go;
        }

        static void Area(Transform parent, string name, string areaId, string displayName, Vector3 center, Vector3 size)
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            go.transform.position = center;
            var col = go.AddComponent<BoxCollider>();
            col.isTrigger = true;
            col.size = size;
            var area = go.AddComponent<AreaTrigger>();
            area.areaId = areaId;
            area.displayName = displayName;
        }

        static GameObject Npc(Transform parent, string characterId, Vector3 position, Color color)
        {
            var go = GameObject.CreatePrimitive(PrimitiveType.Capsule);
            go.name = "NPC " + characterId;
            go.transform.SetParent(parent, false);
            go.transform.position = position;
            go.GetComponent<Renderer>().sharedMaterial = Mat("NPC " + characterId, color);
            go.AddComponent<NPC>().characterId = characterId;
            return go;
        }

        static Material Mat(string name, Color color)
        {
            string path = $"{MaterialFolder}/{name}.mat";
            var mat = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (mat == null)
            {
                mat = new Material(LitShader());
                AssetDatabase.CreateAsset(mat, path);
            }
            mat.color = color;
            EditorUtility.SetDirty(mat);
            return mat;
        }

        static Shader LitShader()
        {
            Shader shader = null;
            if (GraphicsSettings.currentRenderPipeline != null)
                shader = Shader.Find("Universal Render Pipeline/Lit");
            if (shader == null) shader = Shader.Find("Standard");
            if (shader == null) shader = Shader.Find("Universal Render Pipeline/Lit");
            return shader;
        }
    }
}
