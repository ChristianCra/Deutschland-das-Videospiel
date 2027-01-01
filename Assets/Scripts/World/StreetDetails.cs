using System;
using System.Collections.Generic;
using Deutschland.Vehicles;
using Deutschland.Vehicles.Modell;
using UnityEngine;

namespace Deutschland.World
{
    internal static partial class StreetDetails
    {
        static readonly Color Ink = new Color32(39, 49, 50, 255);
        static readonly Color Ivory = new Color32(235, 220, 184, 255);
        static readonly Color Glass = new Color32(63, 107, 114, 255);
        static readonly Color Copper = new Color32(172, 82, 61, 255);

        enum Surface { Plaster, Paving, Plastic, Wood, ConcretePanels, Brick, RollerDoor, Roof, WeatheredPlaster }

        static readonly Dictionary<Surface, Texture2D> Textures = new();
        static readonly Dictionary<(Surface, Color, Vector2), Material> Materials = new();

        static void Texture(GameObject obj, Surface surface, Color tint, float u = 1f, float v = 1f) =>
            obj.GetComponent<Renderer>().sharedMaterial = Muster(surface, tint, u, v);

        static Material Muster(Surface surface, Color tint, float u = 1f, float v = 1f)
        {
            var scale = new Vector2(u, v);
            var key = (surface, tint, scale);
            if (!Materials.TryGetValue(key, out var material) || material == null)
            {
                if (!Textures.TryGetValue(surface, out var texture) || texture == null)
                {
                    const int size = 128;
                    var pixels = new Color32[size * size];
                    var rng = new System.Random((int)surface + 37);
                    for (int y = 0; y < size; y++)
                    for (int x = 0; x < size; x++)
                    {
                        int grain = rng.Next(-14, 15);
                        int tone = surface switch
                        {
                            Surface.Paving => (y % 32 < 2 || (x + (y / 32 % 2) * 32) % 64 < 2) ? 135 : 222 + grain,
                            Surface.Plaster => 230 + grain + Mathf.RoundToInt(Mathf.PerlinNoise(x / 12f, y / 12f) * 20f),
                            Surface.Wood => 211 + grain + Mathf.RoundToInt(23f * Mathf.Sin(y * Mathf.PI / 4f + 0.6f * Mathf.Sin(x * Mathf.PI / 32f))),
                            Surface.ConcretePanels => x % 64 < 2 || y % 64 < 2 ? 152 : 234 + grain / 2,
                            Surface.Brick => y % 16 < 2 || (x + (y / 16 % 2) * 16) % 32 < 2 ? 249 :
                                171 + grain / 3 + ((x + (y / 16 % 2) * 16) / 32 * 29 + y / 16 * 13) % 42,
                            Surface.RollerDoor => y % 16 < 2 ? 116 : 217 - (y % 16) * 3 + grain / 4,
                            Surface.Roof => 174 + grain + (x % 5 == y % 5 ? 23 : 0),
                            Surface.WeatheredPlaster => 241 + grain / 2
                                - Mathf.RoundToInt(95f * Mathf.PerlinNoise(x / 19f, y / 22f) * Mathf.PerlinNoise(x / 4f, y / 48f))
                                - Mathf.RoundToInt(52f * Mathf.Pow(Mathf.Abs(2f * y / size - 1f), 5f)),
                            _ => 225 + grain / 2 + (x % 32 < 3 ? 17 : 0)
                        };
                        byte shade = (byte)Mathf.Clamp(tone, 0, 255);
                        pixels[y * size + x] = new Color32(shade, shade, shade, 255);
                    }
                    texture = new Texture2D(size, size, TextureFormat.RGBA32, true) { name = surface.ToString(), anisoLevel = 4 };
                    texture.SetPixels32(pixels);
                    texture.Apply(true, true);
                    Textures[surface] = texture;
                }
                material = new Material(WorldMaterials.Get(tint))
                {
                    name = surface + " " + ColorUtility.ToHtmlStringRGB(tint),
                    mainTexture = texture,
                    mainTextureScale = scale
                };
                Materials[key] = material;
            }
            return material;
        }

        static GameObject Part(Transform root, string name, float x, float y, float z,
            float w, float h, float d, Color tint, PrimitiveType shape = PrimitiveType.Cube, bool solid = false)
        {
            var size = new Vector3(w, shape == PrimitiveType.Cylinder ? h * 0.5f : h, d);
            var obj = VehicleFactory.Prop(root, name, shape, root.TransformPoint(new Vector3(x, y, z)), size, tint, solid);
            obj.transform.localRotation = Quaternion.identity;
            return obj;
        }

        static void Sign(Transform root, string title, float x, float y, float z, float size)
        {
            var obj = new GameObject(title);
            obj.transform.SetParent(root, false);
            obj.transform.localPosition = new Vector3(x, y, z);
            var text = obj.AddComponent<TextMesh>();
            text.font = Fahrzeugmodelle.StandardFont;
            text.text = title;
            text.color = Ivory;
            text.anchor = TextAnchor.MiddleCenter;
            text.fontStyle = FontStyle.Bold;
            text.fontSize = 64;
            text.characterSize = size;
            obj.GetComponent<MeshRenderer>().sharedMaterial = Fahrzeugmodelle.SchriftMaterial(text.font);
        }

        internal static void Bin(Transform root, GameObject body, Vector3 size, Color tint, string type)
        {
            float w = size.x, h = size.y, d = size.z;
            Texture(body, Surface.Plastic, tint);
            if (type?.StartsWith("altglas", StringComparison.Ordinal) == true)
            {
                Part(root, "Einfassungsring", 0f, h * 0.66f, -d * 0.51f, w * 0.33f, 0.07f, w * 0.33f, Ivory,
                    PrimitiveType.Cylinder).transform.localRotation = Quaternion.Euler(90f, 0f, 0f);
                Part(root, "Einwurföffnung", 0f, h * 0.66f, -d * 0.54f, w * 0.23f, 0.06f, w * 0.23f, Ink,
                    PrimitiveType.Cylinder).transform.localRotation = Quaternion.Euler(90f, 0f, 0f);
                return;
            }
            Part(root, "Deckelfuge", 0f, h * 0.93f, 0f, w * 1.04f, 0.045f, d * 1.04f, Ink);
            Texture(Part(root, "Klappdeckel", 0f, h * 0.98f, 0f, w * 1.09f, 0.08f, d * 1.08f, tint),
                Surface.Plastic, Color.Lerp(tint, Ivory, 0.20f));
            Part(root, "Griff", 0f, h, -d * 0.56f, w * 0.48f, 0.06f, 0.11f, Ink);
            foreach (float side in new[] { -1f, 1f })
                Part(root, "Rad", side * w * 0.52f, 0.13f, d * 0.32f, 0.26f, 0.12f, 0.26f, Ink,
                    PrimitiveType.Cylinder).transform.localRotation = Quaternion.Euler(0f, 0f, 90f);
            Part(root, "Sortierschild", 0f, h * 0.56f, -d * 0.51f, w * 0.65f, 0.24f, 0.04f, Ink);
            Sign(root, (type ?? "MÜLL").ToUpperInvariant(), 0f, h * 0.56f, -d * 0.54f, 0.019f);
        }

        static void Window(Transform root, float x, float y, float z, float w, float h)
        {
            Part(root, "Fensterrahmen", x, y, z, w, h, 0.13f, Ink);
            var pane = Part(root, "Schaufenster", x, y, z - 0.08f, w - 0.14f, h - 0.14f, 0.035f, Glass);
            pane.GetComponent<Renderer>().sharedMaterial = WorldMaterials.Lack(Glass, 0.42f);
            Part(root, "Fenstersprosse", x, y, z - 0.11f, 0.045f, h - 0.10f, 0.035f, Ivory);
            Part(root, "Spiegelung", x + w * 0.24f, y + h * 0.26f, z - 0.103f, w * 0.34f, 0.045f, 0.016f, Ivory);
        }

        internal static void Cafe(GameObject body, Vector3 size, Color tint, string title)
        {
            Texture(body, Surface.Plaster, tint, 3f, 2f);
            var root = new GameObject("Café-Fassade").transform;
            root.SetParent(body.transform, false);
            root.localPosition = Vector3.down * 0.5f;
            root.localScale = new Vector3(1f / size.x, 1f / size.y, 1f / size.z);
            float front = -size.z * 0.5f;
            float width = size.x;
            Part(root, "Dachgesims", 0f, size.y - 0.07f, 0f, width + 0.20f, 0.22f, size.z + 0.20f, Ink);
            Window(root, 0f, 1.08f, front, 0.94f, 2.08f);
            foreach (float side in new[] { -1f, 1f })
            {
                float x = side * width * 0.28f;
                Window(root, x, 1.25f, front, width * 0.31f, 1.35f);
                Texture(Part(root, "Holzfensterbank", x, 0.54f, front - 0.13f, width * 0.33f, 0.12f, 0.28f, Copper),
                    Surface.Wood, Copper);
            }
            for (int i = 0; i < 10; i++)
            {
                var awning = Part(root, "Markisenstreifen", (i - 4.5f) * width * 0.083f, 2.25f, front - 0.46f,
                    width * 0.083f, 0.08f, 0.94f, i % 2 == 0 ? Copper : Ivory);
                awning.transform.localRotation = Quaternion.Euler(-14f, 0f, 0f);
            }
            float signHeight = size.y - 0.42f;
            Part(root, "Ladenschild", 0f, signHeight, front - 0.05f, width * 0.58f, 0.37f, 0.12f, Ink);
            Sign(root, title, 0f, signHeight, front - 0.12f, 0.029f);
        }

        internal static void Station(Transform root, GameObject ground, Color red)
        {
            Texture(ground, Surface.Paving, new Color32(128, 132, 130, 255), 8f, 6f);
            var shop = new GameObject("Tankshop").transform;
            shop.SetParent(root, false);
            shop.localPosition = Vector3.forward * 8.5f;
            var size = new Vector3(10f, 3.2f, 4f);
            var (_, shopRoof) = BuildCafeInterior(shop, size, Ivory, "TANKSHOP");
            foreach (Transform child in shop)
                if (child.name.StartsWith("Cafétisch") || child.name is "Caféstuhl" or "Kaffeekarte" or "KAFFEE & KUCHEN")
                    child.gameObject.SetActive(false);

            foreach (float side in new[] { -1f, 1f })
            {
                Part(root, "Dachblende", 0f, 4.59f, 4.02f * side, 14.06f, .13f, .04f, Ivory);
                Part(root, "Vorfeldmarkierung", 3.7f * side, .044f, 0f, .10f, .008f, 6.4f, Ivory);
                Part(root, "Dachleuchte", 4f * side, 4.37f, 0f, 1.7f, .07f, .30f, Ivory)
                    .GetComponent<Renderer>().sharedMaterial = WorldMaterials.Glow(Ivory, Ivory);
                Part(root, "Rammschutz", side * 1.35f, .38f, 5.85f, .15f, .77f, .15f, red, PrimitiveType.Cylinder, true);
                Part(shop, "Warenregal", side * 3.55f, .68f, .48f, 1.22f, 1.36f, .46f, Ink, solid: true);
                for (int shelf = 0; shelf < 3; shelf++)
                for (int item = 0; item < 5; item++)
                    Part(shop, "Shopware", side * 3.55f + (item - 2) * .19f, .36f + shelf * .38f, .20f,
                        .12f, .25f, .15f, item % 2 == 0 ? red : Ivory);
            }
            Texture(Part(root, "Gehweg Tankshop", 0f, .024f, 6.17f, 10.1f, .05f, 1.2f, Ivory),
                Surface.Paving, new Color32(179, 171, 153, 255), 7f, 1f);
            Part(root, "Luft und Wasser", -6.25f, .61f, 6.0f, .75f, 1.18f, .53f, red, solid: true);
            Sign(root, "LUFT", -6.25f, .91f, 5.72f, .027f);
            Part(root, "Abfall und Papier", 5.9f, .47f, 6.02f, .65f, .94f, .54f, Ink, solid: true);
            shop.gameObject.AddComponent<CafeInterior>().Configure(shopRoof, size, null);
        }

        internal static void Pump(Transform root, float x, Color red, string number)
        {
            Part(root, "Zapfinsel", x, 0.09f, 0f, 1.04f, 0.17f, 1.54f, Ivory);
            Part(root, "Pumpenkopf", x, 1.44f, 0f, 0.64f, 0.29f, 1.06f, red);
            Part(root, "Display", x, 1.16f, -0.51f, 0.42f, 0.20f, 0.045f, Ink);
            Sign(root, number, x, 1.45f, -0.54f, 0.026f);
            Part(root, "Schlauch", x + 0.29f, 0.72f, -0.36f, 0.045f, 0.85f, 0.045f, Ink);
            Part(root, "Zapfpistole", x + 0.28f, 0.94f, -0.46f, 0.10f, 0.20f, 0.09f, red);
        }
    }
}
