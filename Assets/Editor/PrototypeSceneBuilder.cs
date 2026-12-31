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
    /// Phase 4: Boden, Bezirksflächen und Rhein für die ganze 4 × 4 km Karte aus map.json.
    /// Häuser und Wahrzeichen streamt der WorldStreamer zur Laufzeit pro Kachel.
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
            RenderSettings.sun = sun;
            // Grafik: Der Tag-Nacht-Wechsel setzt Umgebungslicht, Himmel und Nebel zur Laufzeit.
            RenderSettings.ambientMode = AmbientMode.Trilight;
            RenderSettings.ambientSkyColor = new Color(0.69f, 0.78f, 0.9f);
            RenderSettings.ambientEquatorColor = new Color(0.74f, 0.75f, 0.72f);
            RenderSettings.ambientGroundColor = new Color(0.38f, 0.37f, 0.33f);
            BuildResourceMaterials();

            var world = new GameObject("Welt").transform;

            // ---------- Boden & Straßen ----------
            var db = GameDatabase.LoadFromStreamingAssets();
            BuildGround(world, db.Map);
            Flat(world, "Boden Prototyp", new Vector3(0, 0.0015f, 10), new Vector3(150, 0.001f, 140), Mat("Boden", new Color(0.42f, 0.5f, 0.38f)));
            var asphalt = Mat("Asphalt", new Color(0.18f, 0.18f, 0.2f));
            var gehweg = Mat("Gehweg", new Color(0.62f, 0.6f, 0.57f));
            var weiss = Mat("Markierung", new Color(0.92f, 0.92f, 0.9f));
            BuildRoads(world, db.Traffic, asphalt, weiss, gehweg);
            BuildRiver(world, db.Map, db.Traffic);
            // Parkstreifen südlich der Hauptstraße, damit die Falschparker nicht auf der Fahrspur stehen.
            Flat(world, "Parkstreifen", new Vector3(0, 0.012f, -15.25f), new Vector3(150, 0.02f, 2.5f), Mat("Parkstreifen", new Color(0.25f, 0.25f, 0.27f)));
            Flat(world, "Gehweg Nord", new Vector3(0, 0.02f, -4.5f), new Vector3(150, 0.04f, 3), gehweg);
            Flat(world, "Gehweg Süd", new Vector3(0, 0.02f, -18f), new Vector3(150, 0.04f, 3), gehweg);

            // Fußgängerampel ohne Zebrastreifen. Den Überweg am Kreisel erzeugt RoundaboutWalk.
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
                var haus = Box(world, "Haus " + (i + 1), new Vector3(p.x, h / 2, p.z), new Vector3(11, h, 9), putz[i % putz.Length]);
                haus.AddComponent<FassadenHaus>().colorIndex = i;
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
            tower.AddComponent<FassadenHaus>().styleId = "finanz";
            tower.AddComponent<NameTag>().height = 19f;
            tower.GetComponent<NameTag>().text = "EIERKOPF TOWER";
            Npc(world, "herr_von_eierkopf", new Vector3(-48, 1, 23), new Color(0.2f, 0.2f, 0.22f));

            DressRoundabout(world);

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
            cam.farClipPlane = 1500f; // Phase 4: entfernte Kacheln (LOD) sollen beim Rauszoomen sichtbar sein.
            camGo.AddComponent<AudioListener>();
            camGo.AddComponent<PostEffects>();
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
            systems.AddComponent<WorldStreamer>();
            systems.AddComponent<DistrictTracker>();
            systems.AddComponent<MapScreen>();
            systems.AddComponent<ContentSpawner>();
            systems.AddComponent<FactionScreen>();
            systems.AddComponent<Deutschland.Economy.WirtschaftSpawner>();
            systems.AddComponent<BesitzScreen>();
            systems.AddComponent<MenuSystem>();
            systems.AddComponent<DayNightCycle>();

            EditorSceneManager.SaveScene(scene, ScenePath);
            EditorBuildSettings.scenes = new[]
            {
                new EditorBuildSettingsScene(LoadingScreen.ScenePath, true),
                new EditorBuildSettingsScene(ScenePath, true)
            };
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
            for (int i = 0; i < Save.SaveSystem.SlotCount; i++) Save.SaveSystem.Delete(i);
            Debug.Log("[Deutschland] Alle Spielstände gelöscht in " + Application.persistentDataPath);
        }

        // ---------- Straßen aus dem Graph ----------

        /// <summary>
        /// Zeichnet jede Straße aus traffic.json als Asphaltstreifen mit Mittellinie.
        /// Der Boden darunter ist seit Phase 4 eine durchgehende Fläche über die ganze Karte.
        /// </summary>
        static void BuildRoads(Transform world, TrafficDatabase traffic, Material asphalt, Material marking, Material sidewalk)
        {
            var roads = new GameObject("Straßen").transform;
            roads.SetParent(world);
            var nodes = new System.Collections.Generic.Dictionary<string, Vector3>();
            foreach (var n in traffic.nodes) nodes[n.id] = new Vector3(n.x, 0, n.z);

            BuildRoundaboutSurface(roads, traffic, asphalt, marking);
            foreach (var e in traffic.edges)
            {
                if (e.id == WorldStreamer.GovernmentBridgeId) continue;
                if (e.roadType == "kreisverkehr") continue;
                if (!nodes.TryGetValue(e.from, out var a) || !nodes.TryGetValue(e.to, out var b)) continue;
                Vector3 dir = (b - a).normalized;
                float length = Vector3.Distance(a, b);
                Vector3 mid = (a + b) / 2f;
                var rot = Quaternion.LookRotation(dir);

                // Etwas länger als die Kante, damit Kreuzungen geschlossen sind.
                var strip = Flat(roads, e.name, mid + Vector3.up * 0.01f, new Vector3(e.width, 0.02f, length + e.width), asphalt);
                strip.transform.rotation = rot;

                // Grafik: Gehwege links und rechts innerorts. Sie liegen etwas tiefer als der Asphalt,
                // damit querende Straßen an Kreuzungen darüber liegen.
                if (e.roadType == "innerorts")
                {
                    var side = Vector3.Cross(Vector3.up, dir);
                    foreach (float s in new[] { -1f, 1f })
                    {
                        var walk = Flat(roads, "Gehweg " + e.name, mid + side * s * (e.width * 0.5f + 1.25f) + Vector3.up * 0.006f, new Vector3(2.5f, 0.02f, length), sidewalk);
                        walk.transform.rotation = rot;
                    }
                }

                // Gestrichelte Mittellinie, auf der Autobahn durchgezogen.
                if (e.roadType == "autobahn")
                {
                    var line = Flat(roads, "Mittellinie", mid + Vector3.up * 0.025f, new Vector3(0.2f, 0.02f, length), marking);
                    line.transform.rotation = rot;
                }
                else
                {
                    // Lange Landstraßen bekommen weniger Striche, sonst werden es tausende Objekte.
                    float spacing = length > 300f ? 18f : 6f;
                    for (float d = e.width; d < length - e.width; d += spacing)
                    {
                        var dash = Flat(roads, "Mittellinie", a + dir * d + Vector3.up * 0.025f, new Vector3(0.15f, 0.02f, 2.5f), marking);
                        dash.transform.rotation = rot;
                    }
                }
            }
        }

        static void BuildRoundaboutSurface(Transform roads, TrafficDatabase traffic, Material asphalt, Material markings)
        {
            var north = System.Array.Find(traffic.nodes, n => n.id == "n_hafenkreuzung");
            if (north == null || !System.Array.Exists(traffic.edges, e => e.roadType == "kreisverkehr")) return;
            var surface = new MeshBuilder();
            var paint = new MeshBuilder();
            const int segments = 72;
            var center = new Vector3(north.x, 0f, north.z - 11f);
            Vector3 At(int step, float radius, float height)
            {
                float angle = step * Mathf.PI * 2f / segments;
                return center + new Vector3(Mathf.Cos(angle) * radius, height, Mathf.Sin(angle) * radius);
            }

            for (int i = 0; i < segments; i++)
            {
                surface.Quad(At(i, 6.2f, 0.022f), At(i, 14.5f, 0.022f), At(i + 1, 14.5f, 0.022f), At(i + 1, 6.2f, 0.022f));
                if (i < 4 || i >= 68 || Mathf.Abs(i - 18) < 4 || Mathf.Abs(i - 36) < 4) continue;
                paint.Quad(At(i, 14.02f, 0.037f), At(i, 14.18f, 0.037f), At(i + 1, 14.18f, 0.037f), At(i + 1, 14.02f, 0.037f));
            }

            Add("Kreisel Fahrbahn", surface, asphalt);
            Add("Kreisel Randmarkierung", paint, markings);

            void Add(string name, MeshBuilder builder, Material material)
            {
                var mesh = builder.ToMesh(name);
                string path = $"{MaterialFolder}/{name}.asset";
                var stored = AssetDatabase.LoadAssetAtPath<Mesh>(path);
                if (stored == null)
                {
                    AssetDatabase.CreateAsset(mesh, path);
                    stored = mesh;
                }
                else
                {
                    EditorUtility.CopySerialized(mesh, stored);
                    EditorUtility.SetDirty(stored);
                    Object.DestroyImmediate(mesh);
                }

                var go = new GameObject(name, typeof(MeshFilter), typeof(MeshRenderer));
                go.transform.SetParent(roads, false);
                go.GetComponent<MeshFilter>().sharedMesh = stored;
                go.GetComponent<MeshRenderer>().sharedMaterial = material;
            }
        }

        // Aktualisiert die Verkehrsgeometrie in der vorhandenen Szene, ohne Figuren oder Gebäude neu zu bauen.
        [MenuItem("Deutschland/Straßen aktualisieren", priority = 19)]
        public static void UpdateTrafficLayout()
        {
            var scene = EditorSceneManager.GetActiveScene();
            if (scene.path != ScenePath || scene.isDirty || EditorApplication.isPlayingOrWillChangePlaymode)
                throw new System.InvalidOperationException("Prototyp-Szene im Bearbeitungsmodus öffnen und speichern.");
            var world = GameObject.Find("Welt").transform;
            if (world.Find("Straßen") == null)
                throw new System.InvalidOperationException("Straßen-Gruppe fehlt.");
            var db = GameDatabase.LoadFromStreamingAssets();
            var roads = world.Find("Straßen");
            Object.DestroyImmediate(roads.gameObject);
            var asphalt = Mat("Asphalt", new Color(0.18f, 0.18f, 0.2f));
            var marking = Mat("Markierung", new Color(0.92f, 0.92f, 0.9f));
            var sidewalk = Mat("Gehweg", new Color(0.62f, 0.6f, 0.57f));
            BuildRoads(world, db.Traffic, asphalt, marking, sidewalk);
            DressRoundabout(world);
            AssetDatabase.SaveAssets();
            EditorSceneManager.MarkSceneDirty(scene);
            if (!EditorSceneManager.SaveScene(scene))
                throw new System.InvalidOperationException("Prototyp-Szene konnte nicht gespeichert werden.");
        }

        static void DressRoundabout(Transform world)
        {
            var previous = world.Find("Stuttgart 21");
            if (previous != null) Object.DestroyImmediate(previous.gameObject);
            var works = new GameObject("Stuttgart 21").transform;
            works.SetParent(world, false);
            works.position = new Vector3(24f, 0f, -10f);

            foreach (var name in new[] { "Parkstreifen", "Gehweg Nord", "Gehweg Süd" })
            {
                var strip = world.Find(name);
                var part = world.Find(name + " Ost");
                if (part != null) Object.DestroyImmediate(part.gameObject);
                if (strip == null) continue;
                var point = strip.position;
                var scale = strip.localScale;
                var material = strip.GetComponent<Renderer>().sharedMaterial;
                strip.position = new Vector3(-34f, point.y, point.z);
                strip.localScale = new Vector3(82f, scale.y, scale.z);
                Flat(world, name + " Ost", new Vector3(57.5f, point.y, point.z), new Vector3(35f, scale.y, scale.z), material);
            }
            foreach (var name in new[] { "Haus 9", "Haus 10" })
            {
                var house = world.Find(name);
                if (house != null && house.position.z > -29f) house.position += Vector3.back * 4.5f;
            }

            int vehicle = 0;
            var parkedModels = new[] { "limousine", "kleinwagen", "lieferwagen", "limousine", "kleinwagen", "suv", "kleinwagen" };
            foreach (Transform item in world)
            {
                if (item.name != "Falschparker" && item.name != "Auto (korrekt geparkt)") continue;
                var appearance = item.GetComponent<ParkedCarAppearance>();
                if (appearance == null) appearance = item.gameObject.AddComponent<ParkedCarAppearance>();
                appearance.vehicleId = parkedModels[vehicle++ % parkedModels.Length];
                var p = item.position;
                if (Mathf.Abs(p.x - 12f) < 0.5f) item.position = new Vector3(-55f, p.y, p.z);
                if (Mathf.Abs(p.x - 30f) < 0.5f) item.position = new Vector3(56f, p.y, p.z);
            }
            var quay = world.Find("Industriehafen/Kai");
            if (quay != null)
            {
                quay.position = new Vector3(quay.position.x, -0.003f, quay.position.z);
                foreach (Transform child in quay.parent)
                    if (child.name.StartsWith("Container ") && !child.TryGetComponent<HarborContainerAppearance>(out _))
                        child.gameObject.AddComponent<HarborContainerAppearance>();
            }

            var concrete = Mat("S21 Beton", new Color(0.52f, 0.55f, 0.52f));
            var earth = Mat("S21 Erdreich", new Color(0.43f, 0.29f, 0.16f));
            var dark = Mat("S21 Tunneldunkel", new Color(0.032f, 0.035f, 0.041f));
            var red = Mat("S21 Bakenrot", new Color(0.8f, 0.075f, 0.04f));
            var white = Mat("S21 Schilderweiß", new Color(0.97f, 0.96f, 0.87f));
            var steel = Mat("S21 Pfosten", new Color(0.2f, 0.24f, 0.27f));

            var curb = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
            curb.name = "Verkehrsinsel · Bordstein";
            curb.transform.SetParent(works, false);
            curb.transform.localPosition = Vector3.up * 0.11f;
            curb.transform.localScale = new Vector3(12.7f, 0.11f, 12.7f);
            curb.GetComponent<Renderer>().sharedMaterial = concrete;
            var fill = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
            fill.name = "Offenes Erdreich";
            fill.transform.SetParent(works, false);
            fill.transform.localPosition = Vector3.up * 0.24f;
            fill.transform.localScale = new Vector3(12.2f, 0.024f, 12.2f);
            fill.GetComponent<Renderer>().sharedMaterial = earth;
            Object.DestroyImmediate(fill.GetComponent<Collider>());

            void Part(string name, Vector3 position, Vector3 size, Material mat) =>
                Box(works, name, position, size, mat, local: true);

            Part("Tunnelsohle", new Vector3(0, 0.27f, 0), new Vector3(3.2f, 0.14f, 5.4f), dark);
            Part("Tunnelwand West", new Vector3(-1.68f, 0.87f, 0.45f), new Vector3(0.38f, 1.20f, 4.1f), concrete);
            Part("Tunnelwand Ost", new Vector3(1.68f, 0.87f, 0.45f), new Vector3(0.38f, 1.20f, 4.1f), concrete);
            Part("Tunnel im Rohbau", new Vector3(0, 1.45f, 2.25f), new Vector3(3.4f, 2.55f, 0.35f), dark);
            var steelEdge = Mat("S21 Beton hell", new Color(0.65f, 0.66f, 0.60f));
            for (int i = 0; i < 16; i++)
            {
                float angle = Mathf.PI * (i + 0.5f) / 16f;
                float x = Mathf.Cos(angle) * 1.68f, y = 1.4f + Mathf.Sin(angle) * 1.50f;
                var rotation = Quaternion.Euler(0f, 0f, angle * Mathf.Rad2Deg - 90f);
                Box(works, "Gewölbesegment", new Vector3(x,y,0.45f), new Vector3(0.34f,0.37f,4.1f), concrete, local:true).transform.localRotation = rotation;
                Box(works, "Portalring", new Vector3(x,y,-1.62f), new Vector3(0.34f,0.45f,0.16f), steelEdge, local:true).transform.localRotation = rotation;
            }

            var amber = Mat("S21 Warnorange", new Color(0.94f, 0.51f, 0.07f));
            var glass = Mat("S21 Baggerglas", new Color(0.12f, 0.24f, 0.28f));
            foreach (float x in new[] { -4.65f, -3.48f })
            {
                Part("Raupenkette", new Vector3(x,0.43f,0.2f), new Vector3(0.44f,0.40f,2.38f), dark);
                for (int i = -4; i <= 4; i++)
                    Part("Kettenprofil", new Vector3(x,0.65f,0.2f + i*0.24f), new Vector3(0.45f,0.048f,0.10f), steel);
            }
            Part("Bagger Aufbau", new Vector3(-4.06f,0.87f,0.22f), new Vector3(1.58f,0.5f,1.85f), amber);
            Part("Bagger Führerhaus", new Vector3(-4.39f,1.49f,0.12f), new Vector3(0.74f,0.82f,1.05f), glass);
            Part("Bagger Kabinendach", new Vector3(-4.39f,1.94f,0.12f), new Vector3(0.83f,0.14f,1.12f), amber);
            Beam("Bagger Ausleger", new Vector3(-3.59f,1.07f,0.60f), new Vector3(-3.48f,2.73f,1.35f), 0.21f, amber);
            Beam("Bagger Löffelstiel", new Vector3(-3.48f,2.73f,1.35f), new Vector3(-3.12f,1.10f,2.58f), 0.14f, amber);
            Beam("Hydraulik", new Vector3(-3.61f,1.23f,0.80f), new Vector3(-3.51f,2.41f,1.53f), 0.08f, steelEdge);
            Part("Baggerschaufel", new Vector3(-3.10f,0.72f,2.65f), new Vector3(0.66f,0.52f,0.59f), steel);

            void Beam(string name, Vector3 start, Vector3 end, float thickness, Material mat)
            {
                var delta = end - start;
                Box(works, name, (start + end)*0.5f, new Vector3(thickness,thickness,delta.magnitude), mat, local:true)
                    .transform.localRotation = Quaternion.LookRotation(delta);
            }

            foreach (float z in new[] { -3.1f, 3.65f })
            {
                foreach (float x in new[] { -1.65f, 1.65f })
                    Part("Fuß der Absperrung", new Vector3(x, 0.71f, z), new Vector3(0.12f, 0.96f, 0.18f), steel);
                Part("Absperrbake", new Vector3(0, 1.05f, z), new Vector3(3.8f, 0.36f, 0.14f), white);
                for (int i = -3; i <= 3; i++)
                    Part("Roter Bakenstreifen", new Vector3(i * 0.5f, 1.05f, z - 0.078f), new Vector3(0.25f, 0.35f, 0.014f), red);
            }

            Sign("Bauschild", "STUTTGART 21\nTUNNELZUGANG", new Vector3(0, 3.35f, -1.64f), 4.7f, 1.25f, 0.12f);
            Sign("Zutrittsverbot", "BETRETEN VERBOTEN", new Vector3(0, 1.64f, -3.26f), 2.65f, 0.48f, 0.067f);
            Sign("Fertigstellung", "FERTIGSTELLUNG:\nNACH DER UMFAHRUNG", new Vector3(3.85f, 1.7f, -1.6f), 2.65f, 1.0f, 0.065f);

            void Sign(string name, string text, Vector3 position, float width, float height, float textSize)
            {
                Part(name + " Pfosten", new Vector3(position.x, (position.y + 0.24f) / 2f, position.z + 0.08f),
                    new Vector3(0.10f, position.y - 0.24f, 0.10f), steel);
                Part(name, position, new Vector3(width, height, 0.12f), white);
                var label = new GameObject(name + " Text").AddComponent<TextMesh>();
                label.transform.SetParent(works, false);
                label.transform.localPosition = position - Vector3.forward * 0.069f;
                label.font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
                label.GetComponent<MeshRenderer>().sharedMaterial = label.font.material;
                label.text = text;
                label.fontSize = 64;
                label.fontStyle = FontStyle.Bold;
                label.characterSize = textSize;
                label.anchor = TextAnchor.MiddleCenter;
                label.alignment = TextAlignment.Center;
                label.color = dark.color;
                label.gameObject.AddComponent<WorldSign>().boardSize = new Vector2(width, height);
            }
        }

        // ---------- Grafik ----------

        /// <summary>
        /// Vorlagen-Materialien unter Resources, damit der Build die passenden Shader-Varianten enthält
        /// (ohne und mit Leuchten). Die Stadt erzeugt ihre Materialien zur Laufzeit als Kopien davon.
        /// </summary>
        static void BuildResourceMaterials()
        {
            Directory.CreateDirectory("Assets/Resources/Grafik");
            AssetDatabase.Refresh();
            var welt = ResourceMat("Assets/Resources/Grafik/Welt.mat", false);
            var leuchte = ResourceMat("Assets/Resources/Grafik/Leuchte.mat", true);
            EditorUtility.SetDirty(welt);
            EditorUtility.SetDirty(leuchte);
        }

        static Material ResourceMat(string path, bool emission)
        {
            var mat = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (mat == null)
            {
                mat = new Material(LitShader());
                AssetDatabase.CreateAsset(mat, path);
            }
            mat.color = Color.white;
            if (mat.HasProperty("_Glossiness")) mat.SetFloat("_Glossiness", 0.08f);
            if (mat.HasProperty("_Smoothness")) mat.SetFloat("_Smoothness", 0.08f);
            if (emission)
            {
                mat.EnableKeyword("_EMISSION");
                mat.globalIlluminationFlags = MaterialGlobalIlluminationFlags.RealtimeEmissive;
                if (mat.HasProperty("_EmissionColor")) mat.SetColor("_EmissionColor", Color.black);
            }
            else mat.DisableKeyword("_EMISSION");
            return mat;
        }

        [MenuItem("Deutschland/Modelle aus Asset-Paketen prüfen", priority = 22)]
        public static void CheckModels()
        {
            var db = GameDatabase.LoadFromStreamingAssets();
            int ok = 0, missing = 0;
            foreach (var (id, resource, found) in AssetPacks.Report(db.Grafik))
            {
                if (found) { ok++; Debug.Log($"[Grafik] {id}: Assets/Resources/{resource} gefunden."); }
                else { missing++; Debug.LogWarning($"[Grafik] {id}: Assets/Resources/{resource} fehlt."); }
            }
            Debug.Log($"[Grafik] {ok} Modelle gefunden, {missing} fehlen. Einträge stehen in StreamingAssets/Data/grafik.json unter \"modelle\".");
        }

        // ---------- Phase 4: Boden, Bezirke, Rhein ----------

        /// <summary>Ein Boden mit Collider für die ganze Karte, darauf flache Farbflächen je Bezirk.</summary>
        static void BuildGround(Transform world, MapDatabase map)
        {
            var ground = new GameObject("Karte").transform;
            ground.SetParent(world);
            var land = map.Style(map.landStyle);
            var landColor = land != null && land.colors.Length > 0 ? Vehicles.VehicleFactory.ParseColor(land.colors[0], new Color(0.45f, 0.58f, 0.33f)) : new Color(0.45f, 0.58f, 0.33f);
            float size = map.mapSize > 0 ? map.mapSize : 4000f;
            var center = new Vector3(map.mapOriginX + size * 0.5f, -0.5f, map.mapOriginZ + size * 0.5f);
            Box(ground, "Boden Umland", center, new Vector3(size, 1f, size), Mat("Boden Umland", Color.Lerp(landColor, Color.black, 0.15f)));

            // Unsichtbare Wand am Kartenrand: Hinter Bayern ist Österreich, und das ist ein anderes Spiel.
            var rand = Mat("Kartenrand", new Color(0.3f, 0.3f, 0.3f));
            foreach (var (pos, scale) in new[]
            {
                (new Vector3(center.x, 5f, map.mapOriginZ - 1f), new Vector3(size + 4f, 10f, 2f)),
                (new Vector3(center.x, 5f, map.mapOriginZ + size + 1f), new Vector3(size + 4f, 10f, 2f)),
                (new Vector3(map.mapOriginX - 1f, 5f, center.z), new Vector3(2f, 10f, size + 4f)),
                (new Vector3(map.mapOriginX + size + 1f, 5f, center.z), new Vector3(2f, 10f, size + 4f))
            })
            {
                var wall = Box(ground, "Kartenrand", pos, scale, rand);
                Object.DestroyImmediate(wall.GetComponent<Renderer>());
            }

            foreach (var d in map.districts)
            {
                var c = Vehicles.VehicleFactory.ParseColor(d.ground, Color.gray);
                Flat(ground, "Bezirk " + d.name, new Vector3((d.minX + d.maxX) * 0.5f, 0.001f, (d.minZ + d.maxZ) * 0.5f), new Vector3(d.maxX - d.minX, 0.001f, d.maxZ - d.minZ), Mat("Bezirk " + d.id, c));
            }
        }

        /// <summary>
        /// Rhein als Wasserfläche mit Uferkante. Wo eine Straße den Fluss quert, hat die Kante eine Lücke
        /// und die Straße bekommt ein Brückengeländer.
        /// </summary>
        static void BuildRiver(Transform world, MapDatabase map, TrafficDatabase traffic)
        {
            var r = map.river;
            if (r == null || r.maxX <= r.minX) return;
            var root = new GameObject(r.name).transform;
            root.SetParent(world);
            float size = map.mapSize;
            float zMin = map.mapOriginZ, zMax = map.mapOriginZ + size;
            var wasser = Flat(root, "Wasser", new Vector3((r.minX + r.maxX) * 0.5f, 0.003f, zMin + size * 0.5f), new Vector3(r.maxX - r.minX, 0.002f, size), Mat("Wasser", Vehicles.VehicleFactory.ParseColor(r.color, new Color(0.15f, 0.33f, 0.42f))));
            wasser.AddComponent<WaterSurface>();

            var nodes = new System.Collections.Generic.Dictionary<string, Vector3>();
            foreach (var n in traffic.nodes) nodes[n.id] = new Vector3(n.x, 0, n.z);
            var gaps = new System.Collections.Generic.List<(float bank, float z0, float z1)>();
            var stein = Mat("Ufermauer", new Color(0.5f, 0.48f, 0.44f));
            var gelaender = Mat("Brückengeländer", new Color(0.35f, 0.38f, 0.4f));

            foreach (var e in traffic.edges)
            {
                if (e.id == WorldStreamer.GovernmentBridgeId) continue;
                if (!nodes.TryGetValue(e.from, out var a) || !nodes.TryGetValue(e.to, out var b)) continue;
                if (Mathf.Approximately(a.x, b.x)) continue;
                float lo = Mathf.Max(Mathf.Min(a.x, b.x), r.minX - 2f);
                float hi = Mathf.Min(Mathf.Max(a.x, b.x), r.maxX + 2f);
                if (hi <= lo) continue;

                // Teilstück über dem Wasser.
                Vector3 p0 = Vector3.Lerp(a, b, (lo - a.x) / (b.x - a.x));
                Vector3 p1 = Vector3.Lerp(a, b, (hi - a.x) / (b.x - a.x));
                Vector3 dir = (p1 - p0).normalized;
                Vector3 side = Vector3.Cross(Vector3.up, dir);
                float len = Vector3.Distance(p0, p1);
                foreach (float s in new[] { -1f, 1f })
                {
                    var rail = Box(root, "Geländer " + e.name, (p0 + p1) * 0.5f + side * s * (e.width * 0.5f + 0.4f) + Vector3.up * 0.6f, new Vector3(0.3f, 1.2f, len), gelaender);
                    rail.transform.rotation = Quaternion.LookRotation(dir);
                }
                // Lücken in den Ufermauern, schräge Straßen brauchen eine breitere Lücke.
                float half = e.width * 0.5f / Mathf.Max(0.2f, Mathf.Abs(side.x)) + 1f;
                foreach (float bank in new[] { r.minX, r.maxX })
                {
                    if (bank < Mathf.Min(a.x, b.x) || bank > Mathf.Max(a.x, b.x)) continue;
                    float z = Mathf.Lerp(a.z, b.z, (bank - a.x) / (b.x - a.x));
                    gaps.Add((bank, z - half, z + half));
                }
            }

            float h = Mathf.Max(0.5f, r.bankHeight);
            foreach (float bank in new[] { r.minX, r.maxX })
            {
                var mine = gaps.FindAll(g => Mathf.Approximately(g.bank, bank));
                mine.Sort((x, y) => x.z0.CompareTo(y.z0));
                float start = zMin;
                foreach (var g in mine)
                {
                    if (g.z0 > start) Box(root, "Ufermauer", new Vector3(bank, h * 0.5f, (start + g.z0) * 0.5f), new Vector3(1.5f, h, g.z0 - start), stein);
                    start = Mathf.Max(start, g.z1);
                }
                if (zMax > start) Box(root, "Ufermauer", new Vector3(bank, h * 0.5f, (start + zMax) * 0.5f), new Vector3(1.5f, h, zMax - start), stein);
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
