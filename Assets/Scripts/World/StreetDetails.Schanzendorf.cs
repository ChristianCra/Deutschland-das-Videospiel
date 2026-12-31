using System.Linq;
using Deutschland.Data;
using Deutschland.Vehicles;
using UnityEngine;

namespace Deutschland.World
{
    internal static partial class StreetDetails
    {
        static readonly Color DrivewayStone = new Color32(161, 156, 142, 255);

        internal static GameObject HaggebuddneStrauch(Transform parent, Vector3 ground)
        {
            var shrub = new GameObject("Haggebuddne-Strauch").transform;
            shrub.SetParent(parent, false);
            shrub.position = ground;
            var berries = new GameObject("Rote Haggebuddne");
            berries.transform.SetParent(shrub, false);
            berries.transform.localPosition = Vector3.up * .74f;
            var trigger = berries.AddComponent<BoxCollider>();
            trigger.size = new Vector3(1.7f, .8f, 1.7f);
            trigger.isTrigger = true;

            var bark = new Color32(102, 74, 46, 255);
            var darkGreen = new Color32(52, 94, 40, 255);
            var lightGreen = new Color32(87, 130, 53, 255);
            var scarlet = new Color32(221, 39, 43, 255);
            var crimson = new Color32(174, 27, 35, 255);
            VehicleFactory.Prop(shrub, "Strauchmitte", PrimitiveType.Sphere, ground + Vector3.up * .83f,
                new Vector3(.94f, 1.05f, .90f), darkGreen);

            for (int i = 0; i < 5; i++)
            {
                float angle = (i * 72f + ground.x) * Mathf.Deg2Rad;
                var direction = new Vector3(Mathf.Cos(angle), 0f, Mathf.Sin(angle));
                var tip = ground + direction * .59f + Vector3.up * (.88f + (i % 3) * .10f);
                var branch = VehicleFactory.Prop(shrub, "Zweig", PrimitiveType.Cylinder,
                    (ground + tip) * .5f, new Vector3(.06f, (tip - ground).magnitude * .5f, .06f), bark);
                branch.transform.up = (tip - ground).normalized;
                VehicleFactory.Prop(shrub, "Laub", PrimitiveType.Sphere, tip,
                    new Vector3(.70f, .56f, .66f), i % 2 == 0 ? lightGreen : darkGreen);

                var fruit = tip + direction * .26f + Vector3.down * .36f;
                VehicleFactory.Prop(berries.transform, "Fruchtstiel", PrimitiveType.Cylinder,
                    fruit + Vector3.up * .15f, new Vector3(.035f, .095f, .035f), bark);
                VehicleFactory.Prop(berries.transform, "Haggebuddne", PrimitiveType.Sphere, fruit,
                    new Vector3(.19f, .27f, .19f), i % 2 == 0 ? scarlet : crimson);
                VehicleFactory.Prop(berries.transform, "Kelch", PrimitiveType.Sphere, fruit + Vector3.down * .12f,
                    new Vector3(.072f, .06f, .072f), bark);
            }
            return berries;
        }

        internal static (GameObject damaged, GameObject repaired) DrachenschanzeDach(Transform parent, MapDatabase map)
        {
            var house = System.Array.Find(map.landmarks, l => l.id == "drachenschanze");
            var terrain = WorldStreamer.Instance?.Landscape;
            var ground = terrain?.Height(house.x, house.z) ?? 0f;
            var roof = new GameObject("Dachreparatur Drachenschanze").transform;
            roof.SetParent(parent, false);
            roof.SetPositionAndRotation(new Vector3(house.x, ground, house.z), Quaternion.Euler(0f, house.rotY, 0f));

            var basePoint = roof.TransformPoint(new Vector3(5.55f, 0f, .20f));
            basePoint.y = terrain?.Height(basePoint.x, basePoint.z) ?? ground;
            var stepOff = roof.TransformPoint(new Vector3(4.52f, 6.32f, .20f));
            var platform = roof.TransformPoint(new Vector3(3.84f, 6.32f, .20f));
            var facing = -roof.right;
            Dachleiter.Spawn(roof, "Leiter hochsteigen", basePoint, stepOff, platform, facing);
            Dachleiter.Spawn(roof, "Leiter hinabsteigen", platform, stepOff, basePoint, facing);

            var metal = new Color32(165, 165, 159, 255);
            var foot = roof.InverseTransformPoint(basePoint);
            var exit = roof.InverseTransformPoint(stepOff);
            var top = exit + (exit - foot).normalized * .90f;
            var rails = Quaternion.FromToRotation(Vector3.up, top - foot);
            foreach (float side in new[] { -.35f, .35f })
                Part(roof, "Leiterholm", (foot + top) * .5f + Vector3.forward * side,
                    new Vector3(.085f, Vector3.Distance(foot, top), .085f), metal, rails);
            int steps = Mathf.RoundToInt(Vector3.Distance(foot, exit) / .32f);
            for (int rung = 1; rung <= steps; rung++)
                Part(roof, "Sprosse", Vector3.Lerp(foot, exit, (float)rung / steps),
                    new Vector3(.072f, .064f, .70f), metal, rails);
            Part(roof, "Arbeitsplattform am Dach", new Vector3(3.53f, 6.23f, .20f),
                new Vector3(2.42f, .18f, 1.65f), new Color32(136, 106, 73, 255), Quaternion.identity, true);
            foreach (float edge in new[] { -.61f, 1.01f })
            {
                Part(roof, "Plattformgeländer", new Vector3(3.53f, 7.14f, edge),
                    new Vector3(2.40f, .065f, .065f), metal, Quaternion.identity);
                foreach (float x in new[] { 2.45f, 4.65f })
                    Part(roof, "Geländerpfosten", new Vector3(x, 6.72f, edge),
                        new Vector3(.07f, .88f, .07f), metal, Quaternion.identity);
            }

            // Ebene der zur Leiter geneigten Dachfläche im Gebäudekern-Prefab.
            var patch = new Vector3(1.50f, 6.56f, .20f);
            var slope = Quaternion.Euler(0f, 0f, -50.35f);
            var damaged = new GameObject("Beschädigte Dachstelle");
            damaged.transform.SetParent(roof, false);
            damaged.transform.localPosition = patch;
            PlaceTrigger(damaged, new Vector3(1.10f, 1.50f, 1.50f), Vector3.up * .32f);
            Part(damaged.transform, "Blaue Schutzplane", patch, new Vector3(1.70f, .055f, 1.80f),
                new Color32(46, 96, 153, 255), slope);

            var repaired = new GameObject("Neue Dachschindeln");
            repaired.transform.SetParent(roof, false);
            var slate = new Color32(57, 55, 59, 255);
            for (int row = -1; row <= 1; row++)
                for (int column = -2; column <= 2; column++)
                    Part(repaired.transform, "Dachschindel", patch + slope * new Vector3(row * .48f, -.012f, column * .32f),
                        new Vector3(.50f, .045f, .309f), slate, slope);
            repaired.SetActive(false);
            return (damaged, repaired);

            void Part(Transform holder, string name, Vector3 at, Vector3 size, Color color, Quaternion rotation, bool solid = false)
            {
                var piece = VehicleFactory.Prop(holder, name, PrimitiveType.Cube, roof.TransformPoint(at), size, color, solid);
                piece.transform.localRotation = rotation;
            }
        }

        internal static (GameObject target, GameObject placed) SchanzendorfQuestProp(Transform parent, ObjectPlacement data, Vector3 ground)
        {
            var target = new GameObject(data.id);
            target.transform.SetParent(parent, false);
            target.transform.SetPositionAndRotation(ground, Quaternion.Euler(0f, data.rotY, 0f));
            if (data.kind == "warnhinweis")
            {
                PlaceTrigger(target, new Vector3(.62f, 1.05f, .30f), Vector3.up * .77f);
                var page = VehicleFactory.Prop(parent, "Aushang an der Schanze", PrimitiveType.Cube,
                    ground + Vector3.up * .94f, new Vector3(.30f, .41f, .013f), new Color32(232, 224, 193, 255));
                page.transform.rotation = target.transform.rotation;
                for (int line = 0; line < 4; line++)
                    VehicleFactory.Prop(page.transform, "Druckzeile", PrimitiveType.Cube,
                        page.transform.TransformPoint(new Vector3(0f, .28f - line * .16f, .55f)),
                        new Vector3(.70f, .045f, .15f), new Color32(85, 66, 56, 255));
                page.SetActive(false);
                return (target, page);
            }

            PlaceTrigger(target, new Vector3(.74f, .62f, .65f), Vector3.up * .25f);
            if (data.kind == "zimmermannshammer") Zimmermannshammer(target.transform);
            else Schindelstapel(target.transform);
            return (target, null);
        }

        internal static GameObject ExterneFestplatte(Transform parent, ObjectPlacement data, Vector3 basePoint)
        {
            var root = new GameObject(data.id).transform;
            root.SetParent(parent, false);
            root.SetPositionAndRotation(basePoint, Quaternion.Euler(0f, data.rotY, 0f));
            var caseColor = VehicleFactory.ParseColor(data.color, new Color32(65, 69, 73, 255));
            var outline = new[] {
                new Vector2(-.46f, -.50f), new Vector2(.46f, -.50f), new Vector2(.50f, -.43f),
                new Vector2(.50f, .43f), new Vector2(.46f, .50f), new Vector2(-.46f, .50f),
                new Vector2(-.50f, .43f), new Vector2(-.50f, -.43f)
            };
            for (int i = 0; i < outline.Length; i++)
                outline[i] = Vector2.Scale(outline[i], new Vector2(data.sx, data.sz));
            FlatProp(root, "Festplattengehäuse", outline, 0f, data.sy, caseColor);
            Part("USB-Buchse", new Vector3(0f, data.sy * .42f, -data.sz * .50f), new Vector3(.055f, .025f, .008f),
                new Color32(23, 24, 27, 255));
            Part("Beschriftungsstreifen", new Vector3(-.045f, data.sy, 0f), new Vector3(.095f, .004f, .115f),
                new Color32(205, 198, 180, 255));
            Part("Status-LED", new Vector3(.08f, data.sy * .64f, -data.sz * .50f), new Vector3(.017f, .012f, .008f),
                new Color32(102, 213, 227, 255));
            PlaceTrigger(root.gameObject, new Vector3(data.sx + .16f, .45f, data.sz + .16f), Vector3.up * .13f);
            return root.gameObject;

            void Part(string name, Vector3 at, Vector3 size, Color tint)
            {
                var part = VehicleFactory.Prop(root, name, PrimitiveType.Cube, root.TransformPoint(at), size, tint);
                part.transform.localRotation = Quaternion.identity;
            }
        }

        static BoxCollider PlaceTrigger(GameObject go, Vector3 size, Vector3 center)
        {
            var trigger = go.AddComponent<BoxCollider>();
            trigger.size = size;
            trigger.center = center;
            trigger.isTrigger = true;
            return trigger;
        }

        static void Zimmermannshammer(Transform root)
        {
            var wood = new Color32(173, 102, 47, 255);
            var grip = new Color32(74, 52, 33, 255);
            var steel = new Color32(107, 120, 134, 255);
            var strikingFace = new Color32(184, 197, 200, 255);
            // Stiel, Schlagkopf und gespaltene Klaue sind getrennte Meshes.
            FlatProp(root, "Holzstiel", new[] {
                new Vector2(-.34f, -.047f), new Vector2(.16f, -.028f), new Vector2(.24f, -.022f),
                new Vector2(.24f, .026f), new Vector2(-.34f, .051f)
            }, .035f, .092f, wood);
            FlatProp(root, "Griffschale", new[] {
                new Vector2(-.34f, -.050f), new Vector2(-.13f, -.043f), new Vector2(-.13f, .044f), new Vector2(-.34f, .053f)
            }, .070f, .018f, grip);
            FlatProp(root, "Stahlkopf", new[] {
                new Vector2(.138f, -.071f), new Vector2(.19f, -.105f), new Vector2(.272f, -.105f),
                new Vector2(.295f, -.06f), new Vector2(.286f, .055f), new Vector2(.157f, .066f)
            }, .036f, .112f, steel);
            var face = VehicleFactory.Prop(root, "Runde Schlagfläche", PrimitiveType.Cylinder,
                root.TransformPoint(new Vector3(.232f, .092f, -.122f)), new Vector3(.126f, .032f, .126f), strikingFace);
            face.transform.localRotation = Quaternion.Euler(90f, 0f, 0f);
            for (int tine = 0; tine < 2; tine++)
            {
                float x = .16f + .074f * tine;
                FlatProp(root, "Klauenzinke", new[] {
                    new Vector2(x, .041f), new Vector2(x + .051f, .044f), new Vector2(x + .047f, .146f),
                    new Vector2(x + .014f, .195f), new Vector2(x - .018f, .123f)
                }, .043f, .052f, steel);
            }
        }

        static void Schindelstapel(Transform root)
        {
            var colors = new[] { new Color32(71, 74, 81, 255), new Color32(91, 94, 103, 255), new Color32(57, 59, 66, 255) };
            for (int i = 0; i < 7; i++)
            {
                var tile = new GameObject($"Schindel {i + 1}").transform;
                tile.SetParent(root, false);
                tile.localPosition = new Vector3((i - 3) * .012f, i * .032f, .022f * (i % 3));
                tile.localRotation = Quaternion.Euler(0f, (i - 3) * 2.9f, 0f);
                FlatProp(tile, "Abgekantete Schieferplatte", new[] {
                    new Vector2(-.27f, -.21f), new Vector2(.17f, -.22f), new Vector2(.255f, -.155f),
                    new Vector2(.265f, .17f), new Vector2(.17f, .23f), new Vector2(-.26f, .19f)
                }, .02f, .027f, colors[i % colors.Length]);
            }
        }

        static void FlatProp(Transform root, string name, Vector2[] outline, float bottom, float thickness, Color tint)
        {
            // Extrudierter Umriss in der XZ-Ebene. Getrennte Flächen erhalten harte Kanten.
            var corners = new Vector3[outline.Length * 2];
            for (int i = 0; i < outline.Length; i++)
            {
                corners[i] = new Vector3(outline[i].x, bottom, outline[i].y);
                corners[i + outline.Length] = corners[i] + Vector3.up * thickness;
            }
            var vertices = new System.Collections.Generic.List<Vector3>();
            void Face(int a, int b, int c)
            {
                vertices.Add(corners[a]);
                vertices.Add(corners[b]);
                vertices.Add(corners[c]);
            }
            int n = outline.Length;
            for (int i = 1; i < n - 1; i++)
            {
                Face(0, i, i + 1);
                Face(n, n + i + 1, n + i);
            }
            for (int i = 0; i < n; i++)
            {
                int next = (i + 1) % n;
                Face(i, i + n, next + n);
                Face(i, next + n, next);
            }
            var mesh = new Mesh { name = name };
            mesh.SetVertices(vertices);
            mesh.triangles = Enumerable.Range(0, vertices.Count).ToArray();
            mesh.RecalculateNormals();
            mesh.RecalculateBounds();
            var part = new GameObject(name);
            part.transform.SetParent(root, false);
            part.AddComponent<MeshFilter>().sharedMesh = mesh;
            part.AddComponent<MeshRenderer>().sharedMaterial = WorldMaterials.Get(tint);
        }

        internal static void DrachenschanzeHof(Transform lot, TrafficDatabase traffic)
        {
            SchanzendorfZufahrt(lot, traffic, -4.78f, 2.56f);
            SchanzendorfPflaster(lot, "Parkbucht am Zaun", -4.30f, -10.73f, 6.04f, 4.87f);
            SchanzendorfPflaster(lot, "Pflaster am Hauseingang", 2.26f, -4.46f, 2f, 2f);
        }

        internal static void DrachenschanzeGarage(Transform root, GameObject shell, TrafficDatabase traffic)
        {
            var plaster = new Color32(178, 157, 111, 255);
            var tar = new Color32(76, 69, 64, 255);
            var doors = new Color32(96, 80, 68, 255);
            Texture(shell, Surface.WeatheredPlaster, plaster);
            Texture(Part(root, "Teerpappdach", 0f, 3.16f, 0f, 8.15f, .22f, 6.80f, tar),
                Surface.Roof, tar, 4f, 3f);
            Part(root, "Dachrinne", 0f, 3.04f, -3.43f, 8.18f, .11f, .12f, tar);
            Part(root, "Fallrohr", 3.75f, 1.56f, -3.29f, .11f, 2.95f, .10f, tar, PrimitiveType.Cylinder);
            Part(root, "Verwitterter Sockel", 0f, .15f, 0f, 7.83f, .30f, 6.43f,
                new Color32(113, 101, 82, 255));
            foreach (float x in new[] { -1.94f, 1.94f })
            {
                Part(root, "Torrahmen", x, 1.28f, -3.229f, 3.45f, 2.57f, .08f, tar);
                Texture(Part(root, "Garagentor", x, 1.24f, -3.278f, 3.29f, 2.39f, .05f, doors),
                    Surface.RollerDoor, doors, 1f, 2f);
                Part(root, "Torgriff", x, .94f, -3.32f, .22f, .055f, .07f, tar);
            }
            SchanzendorfZufahrt(root, traffic, -3.20f, 7.65f);
        }

        static void SchanzendorfZufahrt(Transform root, TrafficDatabase traffic, float innerEdge, float width)
        {
            var road = traffic.edges.First(e => e.id == "e_l_schanze");
            var from = traffic.nodes.First(n => n.id == road.from);
            var to = traffic.nodes.First(n => n.id == road.to);
            var a = new Vector3(from.x, root.position.y, from.z);
            var b = new Vector3(to.x, root.position.y, to.z);
            var segment = b - a;
            var center = a + segment * Mathf.Clamp01(Vector3.Dot(root.position - a, segment) / segment.sqrMagnitude);
            var verge = center + (root.position - center).normalized * (road.width * .5f - .11f);
            float outerEdge = root.InverseTransformPoint(verge).z;
            SchanzendorfPflaster(root, "Gepflasterte Zufahrt", 0f, (innerEdge + outerEdge) * .5f,
                width, innerEdge - outerEdge);
        }

        static void SchanzendorfPflaster(Transform root, string name, float x, float z, float width, float length)
        {
            var paving = Part(root, name, x, .018f, z, width, .018f, length, DrivewayStone);
            Texture(paving, Surface.Paving, DrivewayStone, width * 1.2f, length * 1.2f);
        }
    }
}
