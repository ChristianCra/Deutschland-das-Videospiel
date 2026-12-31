using System;
using System.Collections.Generic;
using Deutschland.Audio;
using Deutschland.Vehicles;
using UnityEngine;

namespace Deutschland.World
{
    internal sealed class RewoutStudio : MonoBehaviour
    {
        static readonly Color Ink = new Color32(19, 17, 26, 255);
        static readonly Color Metal = new Color32(91, 87, 105, 255);
        static readonly Color Violet = new Color32(198, 104, 255, 255);
        static readonly Color Cyan = new Color32(81, 228, 230, 255);

        readonly List<UnityEngine.Object> _surfaces = new List<UnityEngine.Object>();
        Vector3 _floor;
        Material _steel;
        Material _grille;
        Material _vinyl;

        internal void Build(BoxCollider room)
        {
            _floor = new Vector3(transform.position.x, 0f, transform.position.z);
            var half = room.size * 0.5f;
            var wood = Textured("Studio-Parkett", new Color32(103, 70, 65, 255), 0.24f, 256, (x, y) =>
            {
                int row = y / 12;
                int joint = (x + row * 53) % 128;
                if (y % 12 == 0 || joint == 0) return 0.34f;
                float grain = Mathf.PerlinNoise(x * 0.035f, y * 1.8f);
                return 0.62f + grain * 0.29f + Noise(row, x / 110) * 0.10f;
            });
            var acoustic = Textured("Akustiklamellen", new Color32(93, 73, 113, 255), 0.16f, 256, (x, y) =>
            {
                int slat = x % 8;
                if (slat <= 1) return 0.33f;
                float grain = Mathf.PerlinNoise(x * 1.05f, y * 0.035f);
                return 0.57f + grain * 0.27f + (slat == 2 ? 0.18f : 0f);
            });
            _steel = Textured("Gebürstetes Metall", Metal, 0.47f, 128, (x, y) =>
                0.63f + Noise(0, y) * 0.23f + Mathf.PerlinNoise(x * 0.23f, y) * 0.13f);
            _grille = Textured("Lochgitter", new Color32(98, 91, 112, 255), 0.35f, 256, (x, y) =>
            {
                int dx = (x + y / 8 % 2 * 4) % 8 - 3;
                int dy = y % 8 - 3;
                return dx * dx + dy * dy < 7 ? 0.18f : 0.66f + Noise(x, y) * 0.22f;
            });
            _vinyl = Textured("Vinylrillen", new Color32(55, 52, 67, 255), 0.81f, 256, (x, y) =>
            {
                float radius = new Vector2(x - 127.5f, y - 127.5f).magnitude;
                return 0.45f + 0.25f * Mathf.Cos(radius * 1.28f) + 0.17f * Noise(x, y);
            });

            Box("Studioboden", Vector3.zero, new Vector3(room.size.x, 0.06f, room.size.z), Ink, wood);
            Box("Rückwand", new Vector3(0f, 1.4f, half.z), new Vector3(room.size.x, 2.8f, 0.3f), Ink, acoustic, true);
            foreach (float side in new[] { -1f, 1f })
            {
                Box("Seitenwand", new Vector3(side * half.x, 1.4f, 0f), new Vector3(0.3f, 2.8f, room.size.z), Ink, acoustic, true);
                Box("Eingangswand", new Vector3(side * (half.x + 1.25f) * 0.5f, 1.4f, -half.z),
                    new Vector3(half.x - 1.25f, 2.8f, 0.3f), Ink, acoustic, true);
                Box("Sockelleiste", new Vector3(side * (half.x - 0.16f), 0.19f, 0f),
                    new Vector3(0.07f, 0.28f, room.size.z), Ink, _steel);
                Box("Lichtleiste Rückwand", new Vector3(side * 3.8f, 1.45f, half.z - 0.19f),
                    new Vector3(0.04f, 2.24f, 0.045f), Ink, Glow(side < 0f ? Violet : Cyan));
                AccentLight(new Vector3(side * 2.75f, 2.55f, half.z - 0.73f), side < 0f ? Violet : Cyan);
            }

            Box("Studioeingang", new Vector3(0f, 2.85f, -half.z), new Vector3(room.size.x, 0.25f, 0.65f), Ink, _steel);
            Box("Schild", new Vector3(0f, 1.79f, half.z - 0.20f), new Vector3(3.54f, 0.84f, 0.13f), Ink);
            Box("Schildkante", new Vector3(0f, 1.37f, half.z - 0.28f), new Vector3(3.54f, 0.022f, 0.018f), Ink, Glow(Violet));
            Text("REWOUTS STUDIO", new Vector3(0f, 1.80f, half.z - 0.274f), 0.053f, new Color32(233, 221, 255, 255));
            BuildBooth();
            BuildDiscoBall(half.x);
            Sfx.SetRewoutRoom(room);
        }

        void BuildBooth()
        {
            // Rewoutside steht bei Z = 0 und blickt über das Pult zum Eingang.
            var booth = Vector3.back * 1.15f;
            Box("DJ-Pult", booth + Vector3.up * 0.52f, new Vector3(2.7f, 1.04f, 0.80f), Ink, collider: true);
            Box("Pultplatte", booth + Vector3.up * 1.04f, new Vector3(2.84f, 0.10f, 0.86f), Ink, _steel);
            Box("Pultblende", booth + new Vector3(0f, 0.54f, -0.41f), new Vector3(2.52f, 0.55f, 0.04f), Ink, _grille);
            Box("Pult-Lichtleiste", booth + new Vector3(0f, 0.87f, -0.44f), new Vector3(2.48f, 0.027f, 0.024f), Ink, Glow(Violet));
            Box("Rack-Schild", booth + new Vector3(0f, 0.52f, -0.44f), new Vector3(0.88f, 0.21f, 0.025f), Ink);
            Text("BASS IM SAUERKRAUT", booth + new Vector3(0f, 0.52f, -0.457f), 0.015f, Cyan);

            var mixer = booth + Vector3.up * 1.13f;
            Box("Mischpult", mixer, new Vector3(0.61f, 0.08f, 0.60f), Ink, _steel);
            foreach (float x in new[] { -0.18f, 0f, 0.18f })
            {
                for (int row = 0; row < 3; row++)
                    Knob(mixer + new Vector3(x, 0.064f, -0.21f + row * 0.079f), 0.043f, row == 0 ? Cyan : Metal);
                Box("Fader-Schiene", mixer + new Vector3(x, 0.043f, 0.12f), new Vector3(0.014f, 0.008f, 0.16f), Ink);
                Box("Fader-Kappe", mixer + new Vector3(x, 0.06f, 0.11f + x * 0.28f), new Vector3(0.065f, 0.022f, 0.034f), Metal);
            }
            for (int led = 0; led < 6; led++)
            {
                var hue = led == 0 ? Violet : Cyan;
                Box("Pegelmeter", mixer + new Vector3(0.259f, 0.044f, 0.18f - led * 0.047f),
                    new Vector3(0.028f, 0.008f, 0.024f), Ink, Glow(hue));
            }

            foreach (float side in new[] { -1f, 1f })
            {
                BuildDeck(booth + new Vector3(side * 0.78f, 1.13f, 0f), side < 0f ? Violet : Cyan);
                var stack = booth + Vector3.right * (side * 2.55f);
                Cabinet("Subwoofer", stack + Vector3.up * 0.5f, new Vector3(1.05f, 1f, 0.80f),
                    new Vector2(0f, 0.72f));
                Cabinet("Lautsprecher", stack + Vector3.up * 1.47f, new Vector3(0.81f, 0.94f, 0.70f),
                    new Vector2(-0.12f, 0.48f), new Vector2(0.21f, 0.19f));
            }
        }

        void BuildDeck(Vector3 deck, Color accent)
        {
            Box("Plattenspieler", deck, new Vector3(0.77f, 0.08f, 0.65f), Ink, _steel);
            var record = deck + new Vector3(-0.061f, 0.067f, 0.01f);
            Cylinder("Plattenteller", record - Vector3.up * 0.01f, 0.56f, 0.017f, Metal, _steel);
            Cylinder("Schallplatte", record, 0.52f, 0.009f, Ink, _vinyl);
            Cylinder("Plattenlabel", record + Vector3.up * 0.011f, 0.16f, 0.003f, accent);
            Cylinder("Spindel", record + Vector3.up * 0.015f, 0.018f, 0.006f, Metal);
            var pivot = deck + new Vector3(0.30f, 0.09f, -0.20f);
            var needle = deck + new Vector3(0.075f, 0.083f, 0.10f);
            Knob(pivot - Vector3.up * 0.02f, 0.075f, Metal);
            var arm = Box("Tonarm", (pivot + needle) * 0.5f, new Vector3(0.022f, 0.023f, Vector3.Distance(pivot, needle)), Metal, _steel);
            arm.transform.rotation = Quaternion.LookRotation(needle - pivot);
            Box("Tonabnehmer", needle, new Vector3(0.043f, 0.026f, 0.052f), Ink);
            Box("Start/Stopp", deck + new Vector3(0.30f, 0.045f, 0.235f), new Vector3(0.07f, 0.01f, 0.059f), Ink, Glow(accent));
        }

        void Cabinet(string name, Vector3 center, Vector3 size, params Vector2[] drivers)
        {
            Box(name, center, size, Ink, collider: true);
            var face = center + Vector3.back * (size.z * 0.5f);
            Box("Lochgitter", face, new Vector3(size.x - 0.11f, size.y - 0.11f, 0.022f), Ink, _grille);
            foreach (var driver in drivers)
            {
                var position = face + new Vector3(0f, driver.x, -0.022f);
                Cylinder("Lautsprecherring", position, driver.y, 0.025f, Metal, _steel).transform.localRotation = Quaternion.Euler(90f, 0f, 0f);
                Cylinder("Membran", position + Vector3.back * 0.025f, driver.y * 0.82f, 0.017f, Ink, _grille)
                    .transform.localRotation = Quaternion.Euler(90f, 0f, 0f);
                Cylinder("Staubschutzkalotte", position + Vector3.back * 0.042f, driver.y * 0.33f, 0.014f, Ink)
                    .transform.localRotation = Quaternion.Euler(90f, 0f, 0f);
            }
            foreach (float x in new[] { -1f, 1f })
                foreach (float y in new[] { -1f, 1f })
                {
                    var screw = face + new Vector3(x * (size.x * 0.5f - 0.045f), y * (size.y * 0.5f - 0.045f), -0.018f);
                    Cylinder("Gehäuseschraube", screw, 0.028f, 0.006f, Metal)
                        .transform.localRotation = Quaternion.Euler(90f, 0f, 0f);
                }
        }

        void BuildDiscoBall(float halfWidth)
        {
            foreach (float side in new[] { -1f, 1f })
                Box("Traversenstütze", new Vector3(side * (halfWidth - 0.07f), 2.93f, 1.1f), new Vector3(0.14f, 0.42f, 0.23f), Ink, _steel);
            Box("Discokugel-Traverse", new Vector3(0f, 3.08f, 1.1f), new Vector3(halfWidth * 2f - 0.10f, 0.17f, 0.20f), Ink, _steel);

            var center = new Vector3(1.55f, 2.49f, 1.1f);
            Cylinder("Discokugel-Aufhängung", center + Vector3.up * 0.5f, 0.045f, 0.20f, Metal, _steel);
            var ball = VehicleFactory.Prop(transform, "Discokugel", PrimitiveType.Sphere, _floor + center, Vector3.one * 0.79f, Metal);
            var mirrorColors = new[] { new Color32(218, 228, 250, 255), new Color32(150, 164, 192, 255),
                new Color32(205, 178, 240, 255), new Color32(164, 220, 229, 255) };
            for (int row = -3; row <= 3; row++)
            {
                float latitude = row * 22f * Mathf.Deg2Rad;
                float width = Mathf.Cos(latitude);
                for (int tile = 0; tile < 16; tile++)
                {
                    float longitude = tile * 22.5f * Mathf.Deg2Rad;
                    var normal = new Vector3(Mathf.Sin(longitude) * width, Mathf.Sin(latitude), Mathf.Cos(longitude) * width);
                    var color = mirrorColors[(tile + row * row + row + 4) % mirrorColors.Length];
                    var mirror = Box("Spiegelfliese", center + normal * 0.397f, new Vector3(0.15f * width, 0.146f, 0.011f),
                        color, WorldMaterials.Lack(color, 0.94f));
                    mirror.transform.rotation = Quaternion.LookRotation(normal);
                    mirror.transform.SetParent(ball.transform, true);
                }
            }
        }

        void Knob(Vector3 center, float diameter, Color marker)
        {
            Cylinder("Drehregler", center, diameter, 0.044f, Ink);
            Box("Reglermarkierung", center + new Vector3(0f, 0.023f, diameter * 0.19f), new Vector3(0.010f, 0.004f, diameter * 0.39f), marker);
        }

        GameObject Box(string name, Vector3 center, Vector3 size, Color color, Material material = null, bool collider = false)
        {
            var part = VehicleFactory.Prop(transform, name, PrimitiveType.Cube, _floor + center, size, color, collider);
            if (material != null) part.GetComponent<Renderer>().sharedMaterial = material;
            return part;
        }

        GameObject Cylinder(string name, Vector3 center, float diameter, float height, Color color, Material material = null)
        {
            var part = VehicleFactory.Prop(transform, name, PrimitiveType.Cylinder, _floor + center,
                new Vector3(diameter, height * 0.5f, diameter), color);
            if (material != null) part.GetComponent<Renderer>().sharedMaterial = material;
            return part;
        }

        void AccentLight(Vector3 center, Color color)
        {
            var lamp = new GameObject("Studio-Akzentlicht");
            lamp.transform.SetParent(transform, false);
            lamp.transform.position = _floor + center;
            var light = lamp.AddComponent<Light>();
            light.type = LightType.Point;
            light.color = color;
            light.intensity = 0.9f;
            light.range = 4.5f;
        }

        void Text(string caption, Vector3 center, float size, Color color)
        {
            var label = new GameObject(caption);
            label.transform.SetParent(transform, false);
            label.transform.position = _floor + center;
            var text = label.AddComponent<TextMesh>();
            text.font = Resources.Load<Font>("Grafik/Titel") ?? Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            label.GetComponent<MeshRenderer>().sharedMaterial = Vehicles.Modell.Fahrzeugmodelle.SchriftMaterial(text.font);
            text.text = caption;
            text.anchor = TextAnchor.MiddleCenter;
            text.characterSize = size;
            text.fontSize = 96;
            text.color = color;
        }

        static Material Glow(Color color) => WorldMaterials.Glow(color, color, alwaysOn: true);

        Material Textured(string name, Color tint, float gloss, int size, Func<int, int, float> value)
        {
            var texture = new Texture2D(size, size, TextureFormat.RGB24, true)
            {
                name = name,
                filterMode = FilterMode.Trilinear,
                anisoLevel = 4
            };
            var pixels = new Color32[size * size];
            for (int y = 0; y < size; y++)
                for (int x = 0; x < size; x++)
                {
                    float shade = value(x, y);
                    pixels[y * size + x] = new Color(tint.r * shade, tint.g * shade, tint.b * shade);
                }
            texture.SetPixels32(pixels);
            texture.Apply(true, true);
            var material = new Material(WorldMaterials.Lack(Color.white, gloss)) { name = name, mainTexture = texture };
            _surfaces.Add(material);
            _surfaces.Add(texture);
            return material;
        }

        static float Noise(int x, int y)
        {
            uint bits = (uint)x * 374761393u + (uint)y * 668265263u;
            bits = (bits ^ (bits >> 13)) * 1274126177u;
            return (bits & 255u) / 255f;
        }

        void OnDestroy()
        {
            foreach (var surface in _surfaces) Destroy(surface);
        }
    }
}
