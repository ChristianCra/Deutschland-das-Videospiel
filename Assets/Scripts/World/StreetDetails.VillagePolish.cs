using UnityEngine;

namespace Deutschland.World
{
    internal static partial class StreetDetails
    {
        internal static void BusPlatform(Transform root)
        {
            var grey = new Color32(176, 171, 156, 255);
            Texture(Part(root, "Bushaltestelle Gehweg", 1.4f, .045f, .60f, 9.2f, .09f, 5.95f, grey, solid: true),
                Surface.Paving, grey, 7f, 5f);
            Part(root, "Busbordstein", 1.4f, .067f, -2.37f, 9.2f, .134f, .17f, Ivory);
            for (int i = 0; i < 7; i++)
                Part(root, "Taktiler Einstiegsstreifen", .72f + i * .12f, .096f, -1.99f, .055f, .014f, .35f, Ivory);
        }

        internal static void DressTassenbaronCafe(Transform house)
        {
            if (house == null) return;
            foreach (Transform child in house)
                if (child.name is "Säule" or "Dach" or "Theke" or "Riesentasse" or "Boden Kaffeehaus")
                    child.gameObject.SetActive(false);

            var room = new GameObject("Kaffeehaus Innenraum").transform;
            room.SetParent(house);
            room.position = new Vector3(-22f, 0f, 10f);
            var size = new Vector3(12f, 3.5f, 10f);
            var (counter, roof) = BuildCafeInterior(room, size, new Color32(232, 201, 168, 255), "KAFFEEHAUS");
            counter.transform.localPosition += Vector3.right * 2.7f;
            foreach (Transform detail in room)
                if (detail.name is "Thekenplatte" or "Espressomaschine" or "Bedienblende Espressomaschine" or "Espressotasse")
                    detail.localPosition += Vector3.right * 2.7f;

            Part(room, "Streamingtisch", -3.1f, .52f, 3.55f, 2.75f, .95f, .82f, CafeWood, solid: true);
            foreach (float x in new[] { -3.75f, -2.55f })
            {
                Part(room, "Monitor", x, 1.33f, 3.71f, 1.02f, .55f, .095f, Ink);
                Part(room, "Monitorbild", x, 1.33f, 3.65f, .94f, .47f, .018f, Glass);
                Part(room, "Monitorständer", x, 1.07f, 3.73f, .10f, .22f, .13f, Ink);
            }
            Part(room, "Tastatur", -3.10f, 1.01f, 3.28f, .50f, .04f, .17f, Ink);
            Part(room, "Streamingrechner", -4.46f, .31f, 3.60f, .32f, .60f, .55f, Ink);
            var mic = Part(room, "Mikrofonarm", -2f, 1.28f, 3.30f, .065f, .60f, .065f, Ink);
            mic.transform.localRotation = Quaternion.Euler(0f, 0f, -33f);
            Part(room, "Mikrofon", -1.84f, 1.53f, 3.30f, .12f, .21f, .12f, Ink, PrimitiveType.Cylinder);
            Part(room, "Streamingstuhl", -3.1f, .50f, 2.68f, .60f, .12f, .58f, Ink);
            Part(room, "Rückenlehne", -3.1f, .86f, 2.39f, .57f, .82f, .12f, Copper);

            // Die Tasse steht am Eingang, damit sie auch bei ausgeblendetem Dach sichtbar bleibt.
            var cup = new GameObject("Grüne Riesentasse").transform;
            cup.SetParent(room, false);
            cup.localPosition = new Vector3(3.9f, 0f, -6.0f);
            var glaze = new Color32(33, 111, 63, 255);
            var mesh = new MeshBuilder();
            const int segments = 32;
            for (int i = 0; i < segments; i++)
            {
                Vector3 Ring(int index, float radius, float height)
                {
                    float angle = index * Mathf.PI * 2f / segments;
                    return new Vector3(Mathf.Cos(angle) * radius, height, Mathf.Sin(angle) * radius);
                }
                int j = i + 1;
                mesh.Quad(Ring(i, .72f, .10f), Ring(j, .72f, .10f), Ring(j, .90f, 2f), Ring(i, .90f, 2f));
                mesh.Quad(Ring(j, .90f, 2f), Ring(j, .79f, 2f), Ring(i, .79f, 2f), Ring(i, .90f, 2f));
                mesh.Quad(Ring(j, .62f, .28f), Ring(i, .62f, .28f), Ring(i, .79f, 2f), Ring(j, .79f, 2f));
            }
            cup.gameObject.AddComponent<MeshFilter>().sharedMesh = mesh.ToMesh("Keramiktasse");
            cup.gameObject.AddComponent<MeshRenderer>().sharedMaterial = WorldMaterials.Get(glaze);
            var body = cup.gameObject.AddComponent<CapsuleCollider>();
            body.center = Vector3.up;
            body.radius = .86f;
            body.height = 2f;
            Part(cup, "Tassenboden", 0f, .16f, 0f, 1.44f, .22f, 1.44f, glaze, PrimitiveType.Cylinder);
            for (int i = 0; i <= 12; i++)
            {
                float angle = (i / 12f - .5f) * Mathf.PI;
                Part(cup, "Henkel", .83f + Mathf.Cos(angle) * .55f, 1.08f + Mathf.Sin(angle) * .56f,
                    0f, .24f, .24f, .24f, glaze, PrimitiveType.Sphere);
            }
            room.gameObject.AddComponent<CafeInterior>().Configure(roof, size, null);
        }

        internal static GameObject Mettigel(Transform parent, Vector3 ground)
        {
            var root = new GameObject("Mettigel");
            root.transform.SetParent(parent, false);
            root.transform.position = ground;
            var meat = new Color32(174, 76, 67, 255);
            var skin = new Color32(202, 107, 92, 255);
            var onion = new Color32(244, 224, 206, 255);
            var plate = new Color32(231, 234, 224, 255);
            Part(root.transform, "Teller", 0f, .035f, 0f, .81f, .06f, .87f, plate, PrimitiveType.Cylinder);
            Part(root.transform, "Mettrücken", 0f, .21f, .035f, .58f, .34f, .62f, meat, PrimitiveType.Sphere);
            Part(root.transform, "Schnauze", 0f, .155f, -.245f, .25f, .18f, .33f, skin, PrimitiveType.Sphere);
            Part(root.transform, "Olivennase", 0f, .16f, -.413f, .073f, .069f, .063f, Ink, PrimitiveType.Sphere);
            foreach (float side in new[] { -1f, 1f })
                Part(root.transform, "Pfefferkornauge", side * .09f, .22f, -.324f, .048f, .053f, .048f, Ink, PrimitiveType.Sphere);
            for (int row = 0; row < 5; row++)
            for (int column = -2; column <= 2; column++)
            {
                float x = column * .086f + (row % 2 == 0 ? 0f : .03f);
                float z = row * .092f - .13f;
                float y = .2f + .16f * Mathf.Sqrt(Mathf.Max(0f, 1f - x * x / .076f - (z - .035f) * (z - .035f) / .094f));
                var spike = Part(root.transform, "Zwiebelstift", x, y + .045f, z, .023f, .125f, .036f, onion);
                spike.transform.localRotation = Quaternion.Euler((row - 2) * 11f, row * 41f, -column * 13f);
            }
            PlaceTrigger(root, new Vector3(.84f, .63f, .91f), Vector3.up * .30f);
            return root;
        }

        internal static void Castle(Transform root)
        {
            var stone = new Color32(145, 132, 112, 255);
            var cap = new Color32(110, 102, 91, 255);
            const float edge = 27f;

            void Wall(string name, float x, float y, float z, float w, float h, float d) =>
                Texture(Part(root, name, x, y, z, w, h, d, stone, solid: true), Surface.Brick, stone,
                    Mathf.Max(w, d) * .24f, h * .22f);
            foreach (float side in new[] { -1f, 1f })
            {
                Wall("Ringmauer", side * edge, 5f, 0f, 2.6f, 10f, 54f);
                Wall("Torflügel", side * 16f, 5f, -edge, 22f, 10f, 2.6f);
                for (int i = -5; i <= 5; i++)
                {
                    Part(root, "Zinne", side * edge, 10.65f, i * 4.3f, 2.8f, 1.3f, 1.9f, cap);
                    if (Mathf.Abs(i) > 1)
                        Part(root, "Zinne", i * 4.3f, 10.65f, side * edge, 1.9f, 1.3f, 2.8f, cap);
                }
            }
            Wall("Nordmauer", 0f, 5f, edge, 54f, 10f, 2.6f);
            Wall("Torhaus", 0f, 9.5f, -edge, 10f, 5f, 4f);
            Wall("Bergfried", 0f, 10f, 12f, 13f, 20f, 12f);
            foreach (float x in new[] { -edge, edge })
            foreach (float z in new[] { -edge, edge })
            {
                var tower = Part(root, "Rundturm", x, 8.5f, z, 10f, 17f, 10f, stone, PrimitiveType.Cylinder, true);
                Texture(tower, Surface.Brick, stone, 6f, 4f);
                Part(root, "Turmkranz", x, 17.1f, z, 10.6f, .55f, 10.6f, cap, PrimitiveType.Cylinder);
                for (int i = 0; i < 10; i++)
                {
                    float a = i * 36f;
                    var dir = Quaternion.Euler(0f, a, 0f) * Vector3.forward;
                    var top = Part(root, "Turmzinne", x + dir.x * 4.55f, 17.8f, z + dir.z * 4.55f, 1.42f, 1.4f, .9f, cap);
                    top.transform.localRotation = Quaternion.Euler(0f, a, 0f);
                    if (i % 2 == 0)
                    {
                        var slit = Part(root, "Schießscharte", x + dir.x * 4.98f, 12.5f,
                            z + dir.z * 4.98f, .38f, 1.6f, .12f, Ink);
                        slit.transform.localRotation = Quaternion.Euler(0f, a, 0f);
                    }
                }
            }
            for (int i = -2; i <= 2; i++)
                Part(root, "Zinne Bergfried", i * 2.6f, 20.7f, 6f, 1.25f, 1.4f, 1.1f, cap);
            Texture(Part(root, "Burghof", 0f, .023f, 0f, 50f, .025f, 50f, stone), Surface.Paving, stone, 20f, 20f);
        }

        internal static void SkiJump(Transform root)
        {
            var timber = new Color32(90, 58, 45, 255);
            var metal = new Color32(86, 107, 105, 255);
            var ice = new Color32(213, 227, 232, 255);
            void Beam(string name, float x, float y1, float z1, float y2, float z2, float width, float height, Color tint, bool solid = false)
            {
                var direction = new Vector3(0f, y2 - y1, z2 - z1);
                var beam = Part(root, name, x, (y1 + y2) * .5f, (z1 + z2) * .5f, width, height, direction.magnitude, tint, solid: solid);
                beam.transform.localRotation = Quaternion.LookRotation(direction);
            }
            float Rise(float z) => Mathf.Lerp(1.3f, 31f, Mathf.Pow(Mathf.InverseLerp(-49f, 52f, z), 1.4f));
            foreach (float side in new[] { -1f, 1f })
            {
                for (int z = -42; z <= 50; z += 8)
                {
                    float h = Rise(z);
                    float x = side * 3.9f;
                    Part(root, "Stütze", x, h * .5f, z, .46f, h, .46f, timber, solid: true);
                    if (z + 8 <= 50)
                        Beam("Fachwerkstrebe", x, Mathf.Max(.4f, h - 4f), z, Rise(z + 8), z + 8, .26f, .32f, timber);
                }
            }
            for (int z = -49; z < 52; z += 8)
            {
                int next = Mathf.Min(z + 8, 52);
                Beam("Anlaufspur", 0f, Rise(z), z, Rise(next), next, 7.6f, .36f, ice, solid: true);
                foreach (float side in new[] { -1f, 1f })
                    Beam("Seitenschutz", side * 3.8f, Rise(z) + .55f, z, Rise(next) + .55f, next, .13f, .65f, metal);
            }
            Part(root, "Startplattform", 0f, 31f, 54.8f, 8.5f, .55f, 5.7f, timber, solid: true);
            Part(root, "Startüberdachung", 0f, 34f, 54.8f, 9.3f, .25f, 6.4f, metal);
        }

        internal static void Cottage(GameObject shell, Vector3 size, Color tint)
        {
            var root = new GameObject("Ferienhaus Details").transform;
            root.SetParent(shell.transform.parent, false);
            root.SetPositionAndRotation(shell.transform.position - Vector3.up * size.y * .5f, shell.transform.rotation);
            Texture(shell, Surface.Plaster, tint, 3f, 2f);
            var red = new Color32(117, 62, 49, 255);
            var dark = new Color32(85, 63, 49, 255);
            float slope = size.z * .57f;
            float depth = slope / Mathf.Cos(27f * Mathf.Deg2Rad);
            foreach (float side in new[] { -1f, 1f })
            {
                var roof = Part(root, "Ziegeldach", 0f, size.y + slope * .255f, side * slope * .5f,
                    size.x + .7f, .24f, depth, red);
                roof.transform.localRotation = Quaternion.Euler(side * 27f, 0f, 0f);
                Texture(roof, Surface.Roof, red, 4f, 3f);
                var gable = new MeshBuilder();
                float xEnd = side * size.x * .5f;
                Vector3 a = new Vector3(xEnd, size.y, -slope);
                Vector3 b = new Vector3(xEnd, size.y, slope);
                Vector3 c = new Vector3(xEnd, size.y + slope * .51f, 0f);
                if (side > 0) gable.Triangle(b, a, c);
                else gable.Triangle(a, b, c);
                var panel = new GameObject("Holzgiebel");
                panel.transform.SetParent(root, false);
                panel.AddComponent<MeshFilter>().sharedMesh = gable.ToMesh("Holzgiebel");
                panel.AddComponent<MeshRenderer>().sharedMaterial = WorldMaterials.Get(dark);
            }
            float front = -size.z * .5f;
            foreach (float x in new[] { -3.1f, 3.1f })
            {
                if (x > 0f) Window(root, x, 1.65f, front, 1.6f, 1.8f);
                Window(root, x, 4.9f, front, 1.45f, 1.52f);
            }
            Part(root, "Türvordach", -3f, 2.52f, front - .52f, 2.35f, .15f, 1.10f, dark);
            Part(root, "Eingangsstufe", -3f, .065f, front - .52f, 2.4f, .13f, 1.05f, dark, solid: true);
            Part(root, "Kamin", 2.6f, size.y + 2.42f, .8f, .76f, 2.15f, .64f, red, solid: true);
        }
    }
}
