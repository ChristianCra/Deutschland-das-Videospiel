using System.Collections.Generic;
using Deutschland.Core;
using UnityEngine;
using UnityEngine.Rendering;

namespace Deutschland.World
{
    /// <summary>
    /// Der Club im Studio: Dach, Tanzfläche, Laser, Scheinwerfer, Discokugel und Nebel.
    /// Farben und Strahlen bewegen sich nur langsam und nichts blitzt, wegen lichtempfindlicher Spieler.
    /// </summary>
    internal sealed partial class RewoutStudio
    {
        const float WallTop = 2.8f, RoofTop = 3.75f, ShowDistance = 45f;
        const int FloorX = 8, FloorZ = 3, BarsX = 28, BarsY = 8;

        sealed class Laser
        {
            public LineRenderer Line;
            public Vector3 From;
            public float Fan, Side;
        }

        readonly List<Laser> _lasers = new List<Laser>();
        readonly List<Transform> _cones = new List<Transform>();
        readonly List<Renderer> _roofParts = new List<Renderer>();
        readonly List<Renderer>[] _walls = { new List<Renderer>(), new List<Renderer>(), new List<Renderer>(), new List<Renderer>() };
        readonly Color32[] _floorPixels = new Color32[FloorX * FloorZ], _barPixels = new Color32[BarsX * BarsY];
        Texture2D _floorTexture, _barTexture;
        Vector3 _half;
        GameObject _show, _roofCollider;
        Transform _ball, _roof, _roofBall;
        Light _ballLight;
        bool _inside;

        void BuildClub(Transform ball)
        {
            _ball = ball;
            BuildRoof();
            BuildFurniture();
            // Alles bis hier steht fest und wird je Material zu einem Netz.
            var walls = SplitWalls();
            Merge(transform, _ball, _roof, walls[0], walls[1], walls[2], walls[3]);
            Merge(_ball);
            _roofParts.AddRange(Merge(_roof, _roofBall));
            _roofParts.AddRange(Merge(_roofBall));
            foreach (var text in _roof.GetComponentsInChildren<TextMesh>()) _roofParts.Add(text.GetComponent<Renderer>());

            _show = new GameObject("Lichtshow");
            _show.transform.SetParent(transform, false);
            _floorTexture = Panel("Tanzfläche", new Vector3(0f, 0.045f, -2.72f), Quaternion.Euler(90f, 0f, 0f), new Vector2(6.4f, 2.1f), FloorX, FloorZ);
            _barTexture = Panel("Pegelwand", new Vector3(0f, 0.78f, _half.z - 0.20f), Quaternion.identity, new Vector2(6.2f, 0.95f), BarsX, BarsY);
            _walls[3].Add(_show.transform.Find("Pegelwand").GetComponent<Renderer>());
            BuildLasers();
            BuildCones();
            BuildBallLight();
            BuildFog();
            _show.SetActive(false);
        }

        // ---------- Gebäude ----------

        void BuildRoof()
        {
            _roof = new GameObject("Dach").transform;
            _roof.SetParent(transform, false);
            float w = _half.x * 2f + 0.3f, d = _half.z * 2f + 0.3f, band = RoofTop - WallTop;
            void Top(string name, Vector3 center, Vector3 size, Material material = null) =>
                Box(name, center, size, Ink, material).transform.SetParent(_roof, true);

            Top("Dachplatte", new Vector3(0f, RoofTop - 0.35f, 0f), new Vector3(w - 0.1f, 0.16f, d - 0.1f), _steel);
            foreach (float s in new[] { -1f, 1f })
            {
                Top("Attika", new Vector3(0f, WallTop + band * 0.5f, s * (d * 0.5f - 0.12f)), new Vector3(w, band, 0.24f), _panel);
                Top("Attika", new Vector3(s * (w * 0.5f - 0.12f), WallTop + band * 0.5f, 0f), new Vector3(0.24f, band, d - 0.48f), _panel);
                Top("Dachkante", new Vector3(0f, RoofTop + 0.04f, s * (d * 0.5f - 0.1f)), new Vector3(w + 0.16f, 0.08f, 0.36f), _steel);
                Top("Dachkante", new Vector3(s * (w * 0.5f - 0.1f), RoofTop + 0.04f, 0f), new Vector3(0.36f, 0.08f, d + 0.16f), _steel);
                Top("Neonkante", new Vector3(0f, WallTop + 0.03f, s * (d * 0.5f + 0.02f)), new Vector3(w + 0.08f, 0.05f, 0.05f), Glow(Violet));
                Top("Neonkante", new Vector3(s * (w * 0.5f + 0.02f), WallTop + 0.03f, 0f), new Vector3(0.05f, 0.05f, d + 0.08f), Glow(Violet));
                Top("Vordachstrebe", new Vector3(s * 1.5f, 3.02f, -_half.z - 0.72f), new Vector3(0.05f, 0.05f, 1.15f), _steel);
                // Dachtechnik: Lüfter und Boxen
                Top("Lüftungsgerät", new Vector3(s * 2.9f, RoofTop - 0.02f, 1.9f), new Vector3(1.3f, 0.62f, 1f), _steel);
                Top("Lüftungsgitter", new Vector3(s * 2.9f, RoofTop + 0.02f, 1.38f), new Vector3(1.1f, 0.42f, 0.04f), _grille);
            }
            Top("Vordach", new Vector3(0f, 2.86f, -_half.z - 0.75f), new Vector3(3.3f, 0.12f, 1.2f), _steel);
            Top("Vordachlicht", new Vector3(0f, 2.86f, -_half.z - 1.36f), new Vector3(3.3f, 0.06f, 0.04f), Glow(Cyan));
            Top("Leuchtschild", new Vector3(0f, 3.4f, -_half.z - 0.24f), new Vector3(5.5f, 0.78f, 0.16f));
            foreach (float y in new[] { 3.0f, 3.8f })
                Top("Schildneon", new Vector3(0f, y, -_half.z - 0.30f), new Vector3(5.5f, 0.045f, 0.06f), Glow(y > 3.4f ? Violet : Cyan));
            Text("REWOUTS STUDIO", new Vector3(0f, 3.41f, -_half.z - 0.335f), 0.074f, new Color32(244, 228, 255, 255)).transform.SetParent(_roof, true);

            Top("Kugelsockel", new Vector3(0f, RoofTop + 0.02f, -2.4f), new Vector3(0.7f, 0.62f, 0.7f), _steel);
            _roofBall = Mirrorball(_roof, new Vector3(0f, RoofTop + 1.12f, -2.4f), 1.7f);

            // Hält die Kamera über dem Dach, solange man draußen ist.
            _roofCollider = new GameObject("Dachkollision");
            _roofCollider.transform.SetParent(transform, false);
            _roofCollider.transform.position = _floor + Vector3.up * ((WallTop + RoofTop) * 0.5f + 0.1f);
            _roofCollider.AddComponent<BoxCollider>().size = new Vector3(w, RoofTop - WallTop, d);
        }

        /// <summary>
        /// Trennt die vier Wände samt Schildern und Leisten ab. Die Kamera schaut durch sie hindurch,
        /// und die Wand vor ihr verschwindet, solange der Spieler drinnen ist.
        /// </summary>
        Transform[] SplitWalls()
        {
            var walls = new Transform[4];
            var parts = new List<Transform>();
            foreach (Transform part in transform)
                if (part.GetComponent<Renderer>() != null) parts.Add(part);
            for (int i = 0; i < 4; i++)
            {
                var wall = walls[i] = new GameObject("Wand").transform;
                wall.SetParent(transform, false);
                foreach (var part in parts)
                    if (SideOf(part.position - _floor) == i)
                    {
                        part.SetParent(wall, true);
                        part.gameObject.layer = 2;
                    }
                _walls[i].AddRange(Merge(wall));
                foreach (var text in wall.GetComponentsInChildren<TextMesh>()) _walls[i].Add(text.GetComponent<Renderer>());
            }
            return walls;
        }

        /// <summary>0 links, 1 rechts, 2 Eingang, 3 hinten, sonst -1.</summary>
        int SideOf(Vector3 at)
        {
            if (Mathf.Abs(at.x) > _half.x - 0.25f) return at.x < 0f ? 0 : 1;
            if (Mathf.Abs(at.z + _half.z) < 0.35f) return 2;
            return at.z > _half.z - 0.35f ? 3 : -1;
        }

        void BuildFurniture()
        {
            // Fassade: Sockel, Lisenen und Neon neben dem Eingang.
            foreach (float s in new[] { -1f, 1f })
            {
                Box("Türrahmen", new Vector3(s * 1.31f, 1.4f, -_half.z - 0.02f), new Vector3(0.16f, 2.8f, 0.42f), Ink, _steel);
                Box("Türneon", new Vector3(s * 1.31f, 1.4f, -_half.z - 0.25f), new Vector3(0.05f, 2.6f, 0.04f), Ink, Glow(s < 0f ? Violet : Cyan));
                Box("Fassadensockel", new Vector3(s * 2.98f, 0.2f, -_half.z - 0.19f), new Vector3(3.2f, 0.4f, 0.1f), Ink, _steel);
                Box("Seitensockel", new Vector3(s * (_half.x + 0.18f), 0.2f, 0f), new Vector3(0.08f, 0.4f, _half.z * 2f + 0.3f), Ink, _steel);
                for (int i = 0; i < 4; i++)
                    Box("Lisene", new Vector3(s * (_half.x + 0.19f), 1.55f, -_half.z + 0.25f + i * 2.5f), new Vector3(0.1f, 2.5f, 0.22f), Ink, _steel);
                // Plakatkästen
                Box("Plakatrahmen", new Vector3(s * 3f, 1.55f, -_half.z - 0.18f), new Vector3(1.3f, 1.75f, 0.08f), Ink, _steel);
                Box("Plakat", new Vector3(s * 3f, 1.55f, -_half.z - 0.225f), new Vector3(1.14f, 1.59f, 0.02f), s < 0f ? new Color32(88, 40, 122, 255) : new Color32(24, 92, 108, 255));
                Text(s < 0f ? "HEUTE\nBASS IM\nSAUERKRAUT" : "EINLASS\nAB 18\nDEZIBEL", new Vector3(s * 3f, 1.55f, -_half.z - 0.24f), 0.024f, new Color32(244, 228, 255, 255));
                // Absperrung neben dem Weg
                for (int i = 0; i < 2; i++)
                {
                    var post = new Vector3(s * 1.62f, 0.45f, -_half.z - 0.75f - i * 1.25f);
                    Cylinder("Absperrpfosten", post, 0.07f, 0.9f, Metal, _steel);
                    Cylinder("Pfostenfuß", post + Vector3.down * 0.42f, 0.32f, 0.05f, Metal, _steel);
                    Knob(post + Vector3.up * 0.47f, 0.11f, Metal);
                }
                Box("Absperrkordel", new Vector3(s * 1.62f, 0.74f, -_half.z - 1.375f), new Vector3(0.05f, 0.06f, 1.2f), new Color32(134, 28, 52, 255));

                // Lichttraverse mit Laserköpfen
                Box("Laserkopf", new Vector3(s * 2.6f, 2.62f, _half.z - 0.33f), new Vector3(0.42f, 0.24f, 0.36f), Ink, _steel);
                Box("Laseröffnung", new Vector3(s * 2.6f, 2.62f, _half.z - 0.52f), new Vector3(0.28f, 0.07f, 0.03f), Ink, Glow(s < 0f ? Violet : Cyan));
                Box("Nebelmaschine", new Vector3(s * 3.95f, 0.19f, -0.2f), new Vector3(0.42f, 0.32f, 0.62f), Ink, _grille);
            }

            // Sofaecke hinten links
            var leather = WorldMaterials.Lack(new Color32(110, 42, 88, 255), 0.45f);
            Box("Sofa", new Vector3(-3.55f, 0.27f, 2.35f), new Vector3(0.95f, 0.38f, 2.3f), Ink, leather, true);
            Box("Sofalehne", new Vector3(-3.95f, 0.68f, 2.35f), new Vector3(0.24f, 0.62f, 2.3f), Ink, leather);
            foreach (float z in new[] { 1.2f, 3.5f }) Box("Armlehne", new Vector3(-3.55f, 0.52f, z), new Vector3(0.95f, 0.28f, 0.2f), Ink, leather);
            foreach (float z in new[] { 1.83f, 2.87f }) Box("Sitzkissen", new Vector3(-3.45f, 0.5f, z), new Vector3(0.75f, 0.12f, 0.96f), Ink, leather);
            Cylinder("Tischplatte", new Vector3(-2.45f, 0.48f, 2.35f), 0.75f, 0.05f, Ink, _steel);
            Cylinder("Tischfuß", new Vector3(-2.45f, 0.25f, 2.35f), 0.1f, 0.44f, Metal, _steel);
            foreach (var spot in new[] { new Vector3(-2.6f, 0.62f, 2.25f), new Vector3(-2.35f, 0.62f, 2.5f) })
                Cylinder("Limo", spot, 0.07f, 0.22f, new Color32(214, 122, 38, 255));

            // Plattenregal hinten rechts
            Box("Plattenregal", new Vector3(3.95f, 0.75f, 2.35f), new Vector3(0.5f, 1.5f, 2.3f), new Color32(58, 44, 52, 255), collider: true);
            var sleeves = new[] { new Color32(198, 104, 255, 255), new Color32(222, 180, 84, 255), new Color32(196, 70, 76, 255),
                new Color32(72, 142, 170, 255), new Color32(226, 220, 206, 255), new Color32(92, 150, 96, 255) };
            for (int row = 0; row < 3; row++)
                for (int i = 0; i < 34; i++)
                    Box("Schallplattenhülle", new Vector3(3.68f, 0.30f + row * 0.47f, 1.30f + i * 0.064f),
                        new Vector3(0.05f, 0.33f + Noise(i, row) * 0.03f, 0.04f), sleeves[(int)(Noise(i * 7, row + 3) * 5.99f)]);

            // Schneideplatz: hier entstehen die Clips.
            Box("Schneidetisch", new Vector3(2.35f, 0.72f, _half.z - 0.62f), new Vector3(1.7f, 0.07f, 0.62f), Ink, _steel, true);
            foreach (float x in new[] { 1.58f, 3.12f }) Box("Tischbein", new Vector3(x, 0.36f, _half.z - 0.62f), new Vector3(0.06f, 0.7f, 0.5f), Ink, _steel);
            foreach (float x in new[] { 1.95f, 2.75f })
            {
                Box("Monitor", new Vector3(x, 1.10f, _half.z - 0.5f), new Vector3(0.74f, 0.44f, 0.04f), Ink);
                Box("Monitorbild", new Vector3(x, 1.10f, _half.z - 0.525f), new Vector3(0.68f, 0.38f, 0.01f), Ink, Glow(Cyan));
                Box("Monitorfuß", new Vector3(x, 0.82f, _half.z - 0.48f), new Vector3(0.08f, 0.16f, 0.08f), Ink, _steel);
            }
        }

        /// <summary>Discokugel aus einzelnen Spiegelfliesen, Mitte relativ zum Studioboden.</summary>
        Transform Mirrorball(Transform parent, Vector3 center, float diameter)
        {
            var ball = Deutschland.Vehicles.VehicleFactory.Prop(parent, "Discokugel", PrimitiveType.Sphere, _floor + center, Vector3.one * diameter, Metal).transform;
            var tints = new[] { new Color32(218, 228, 250, 255), new Color32(150, 164, 192, 255),
                new Color32(205, 178, 240, 255), new Color32(164, 220, 229, 255) };
            const int Rows = 13;
            for (int row = 0; row < Rows; row++)
            {
                float latitude = ((row + 0.5f) / Rows - 0.5f) * Mathf.PI, ring = Mathf.Cos(latitude);
                int count = Mathf.Max(5, Mathf.RoundToInt(ring * 26f));
                for (int i = 0; i < count; i++)
                {
                    float longitude = i * 2f * Mathf.PI / count;
                    var normal = new Vector3(Mathf.Sin(longitude) * ring, Mathf.Sin(latitude), Mathf.Cos(longitude) * ring);
                    var tint = tints[(int)(Noise(i * 3 + 1, row * 5) * 3.99f)];
                    var tile = Box("Spiegelfliese", center + normal * (diameter * 0.5f), new Vector3(
                        diameter * Mathf.PI * ring / count * 0.9f, diameter * Mathf.PI / Rows * 0.45f, 0.012f), tint, WorldMaterials.Lack(tint, 0.94f)).transform;
                    tile.rotation = Quaternion.LookRotation(normal);
                    tile.SetParent(ball, true);
                }
            }
            return ball;
        }

        /// <summary>Fasst alle Würfel und Zylinder unter root je Material zu einem Netz zusammen. Kollision bleibt.</summary>
        List<Renderer> Merge(Transform root, params Transform[] skip)
        {
            var groups = new Dictionary<Material, List<CombineInstance>>();
            foreach (var filter in root.GetComponentsInChildren<MeshFilter>())
            {
                if (System.Array.Exists(skip, filter.transform.IsChildOf)) continue;
                var renderer = filter.GetComponent<MeshRenderer>();
                if (!groups.TryGetValue(renderer.sharedMaterial, out var group)) groups[renderer.sharedMaterial] = group = new List<CombineInstance>();
                group.Add(new CombineInstance { mesh = filter.sharedMesh, transform = root.worldToLocalMatrix * filter.transform.localToWorldMatrix });
                DestroyImmediate(renderer);
                DestroyImmediate(filter);
            }
            var merged = new List<Renderer>();
            foreach (var pair in groups)
            {
                var mesh = new Mesh { name = root.name, indexFormat = IndexFormat.UInt32 };
                mesh.CombineMeshes(pair.Value.ToArray());
                _surfaces.Add(mesh);
                var part = new GameObject(root.name);
                part.transform.SetParent(root, false);
                part.AddComponent<MeshFilter>().sharedMesh = mesh;
                var renderer = part.AddComponent<MeshRenderer>();
                renderer.sharedMaterial = pair.Key;
                merged.Add(renderer);
            }
            return merged;
        }

        // ---------- Lichtshow ----------

        Material Shine(Texture texture, bool add)
        {
            var material = new Material(Resources.Load<Shader>("Grafik/Lichtschein")) { mainTexture = texture };
            material.SetFloat("_Dst", (float)(add ? BlendMode.One : BlendMode.OneMinusSrcAlpha));
            _surfaces.Add(material);
            return material;
        }

        Texture2D Soft(string name, int width, int height, System.Func<float, float, float> alpha)
        {
            var texture = new Texture2D(width, height, TextureFormat.RGBA32, false) { name = name, wrapMode = TextureWrapMode.Clamp };
            for (int y = 0; y < height; y++)
                for (int x = 0; x < width; x++)
                    texture.SetPixel(x, y, new Color(1f, 1f, 1f, alpha((x + 0.5f) / width * 2f - 1f, (y + 0.5f) / height * 2f - 1f)));
            texture.Apply(false, true);
            _surfaces.Add(texture);
            return texture;
        }

        /// <summary>Leuchtende Rasterfläche, deren Felder sich über eine winzige Textur färben.</summary>
        Texture2D Panel(string name, Vector3 center, Quaternion rotation, Vector2 size, int columns, int rows)
        {
            var texture = new Texture2D(columns, rows, TextureFormat.RGBA32, false) { name = name, filterMode = FilterMode.Point, wrapMode = TextureWrapMode.Clamp };
            _surfaces.Add(texture);
            // Ein Quad je Feld, damit dunkle Fugen bleiben.
            var vertices = new List<Vector3>(); var uvs = new List<Vector2>(); var colors = new List<Color>(); var triangles = new List<int>();
            for (int y = 0; y < rows; y++)
                for (int x = 0; x < columns; x++)
                {
                    int first = vertices.Count;
                    foreach (var corner in new[] { new Vector2(.04f, .04f), new Vector2(.04f, .96f), new Vector2(.96f, .96f), new Vector2(.96f, .04f) })
                    {
                        vertices.Add(new Vector3(((x + corner.x) / columns - 0.5f) * size.x, ((y + corner.y) / rows - 0.5f) * size.y, 0f));
                        uvs.Add(new Vector2((x + 0.5f) / columns, (y + 0.5f) / rows));
                        colors.Add(Color.white);
                    }
                    triangles.AddRange(new[] { first, first + 1, first + 2, first, first + 2, first + 3 });
                }
            var mesh = new Mesh { name = name };
            mesh.SetVertices(vertices); mesh.SetUVs(0, uvs); mesh.SetColors(colors); mesh.SetTriangles(triangles, 0);
            _surfaces.Add(mesh);
            var panel = new GameObject(name);
            panel.transform.SetParent(_show.transform, false);
            panel.transform.SetPositionAndRotation(_floor + center, rotation);
            panel.AddComponent<MeshFilter>().sharedMesh = mesh;
            panel.AddComponent<MeshRenderer>().sharedMaterial = Shine(texture, false);
            return texture;
        }

        void BuildLasers()
        {
            var beam = Shine(Soft("Laserstrahl", 4, 32, (x, y) => Mathf.Pow(1f - Mathf.Abs(y), 1.6f)), true);
            foreach (float side in new[] { -1f, 1f })
                for (int i = 0; i < 6; i++)
                {
                    var go = new GameObject("Laser");
                    go.transform.SetParent(_show.transform, false);
                    var line = go.AddComponent<LineRenderer>();
                    line.sharedMaterial = beam;
                    line.positionCount = 2;
                    line.widthMultiplier = 0.06f;
                    line.shadowCastingMode = ShadowCastingMode.Off;
                    line.receiveShadows = false;
                    _lasers.Add(new Laser { Line = line, From = new Vector3(side * 2.6f, 2.62f, _half.z - 0.54f), Fan = i - 2.5f, Side = side });
                }
        }

        void BuildCones()
        {
            const int Segments = 28;
            var vertices = new List<Vector3>(); var colors = new List<Color>(); var triangles = new List<int>();
            for (int i = 0; i <= Segments; i++)
            {
                float angle = i * 2f * Mathf.PI / Segments;
                var ring = new Vector3(Mathf.Cos(angle), Mathf.Sin(angle), 0f);
                vertices.Add(ring * 0.07f); colors.Add(new Color(1f, 1f, 1f, 0.20f));
                vertices.Add(ring * 0.62f + Vector3.forward * 2.7f); colors.Add(new Color(1f, 1f, 1f, 0f));
                if (i == Segments) break;
                int v = i * 2;
                triangles.AddRange(new[] { v, v + 1, v + 2, v + 2, v + 1, v + 3 });
            }
            foreach (var place in new[] { new Vector3(-3.3f, 2.72f, -3.4f), new Vector3(3.3f, 2.72f, -3.4f), new Vector3(-1.5f, 2.95f, 1f), new Vector3(0.4f, 2.95f, 1f) })
            {
                var tint = _cones.Count % 2 == 0 ? Violet : Cyan;
                var mesh = new Mesh { name = "Scheinwerferkegel" };
                mesh.SetVertices(vertices); mesh.SetColors(colors.ConvertAll(c => new Color(tint.r, tint.g, tint.b, c.a))); mesh.SetTriangles(triangles, 0);
                _surfaces.Add(mesh);
                var cone = new GameObject("Scheinwerfer");
                cone.transform.SetParent(_show.transform, false);
                cone.transform.position = _floor + place;
                cone.AddComponent<MeshFilter>().sharedMesh = mesh;
                cone.AddComponent<MeshRenderer>().sharedMaterial = Shine(Texture2D.whiteTexture, true);
                _cones.Add(cone.transform);
            }
        }

        /// <summary>Lichtpunkte der Discokugel: ein Punktlicht mit gelochter Würfelmaske, das sich mit der Kugel dreht.</summary>
        void BuildBallLight()
        {
            const int Size = 128, Cells = 9;
            var mask = new Cubemap(Size, TextureFormat.RGBA32, false) { name = "Spiegelpunkte" };
            var pixels = new Color[Size * Size];
            for (int face = 0; face < 6; face++)
            {
                for (int y = 0; y < Size; y++)
                    for (int x = 0; x < Size; x++)
                    {
                        int cx = x * Cells / Size, cy = y * Cells / Size;
                        float dx = (x + 0.5f) * Cells / Size - cx - 0.5f, dy = (y + 0.5f) * Cells / Size - cy - 0.5f;
                        float lit = Noise(cx + face * 17, cy + 5) > 0.42f ? Mathf.Clamp01((0.30f - Mathf.Sqrt(dx * dx + dy * dy)) * 9f) : 0f;
                        pixels[y * Size + x] = new Color(lit, lit, lit, lit);
                    }
                mask.SetPixels(pixels, (CubemapFace)face);
            }
            mask.Apply(false, true);
            _surfaces.Add(mask);
            var lamp = new GameObject("Kugellicht");
            lamp.transform.SetParent(_show.transform, false);
            lamp.transform.position = _ball.position;
            _ballLight = lamp.AddComponent<Light>();
            _ballLight.type = LightType.Point;
            _ballLight.range = 7.5f;
            _ballLight.intensity = 2.6f;
            _ballLight.color = new Color(1f, 0.93f, 1f);
            _ballLight.cookie = mask;
            _ballLight.renderMode = LightRenderMode.ForcePixel;
        }

        void BuildFog()
        {
            var go = new GameObject("Nebel");
            go.transform.SetParent(_show.transform, false);
            go.transform.position = _floor + Vector3.up * 0.38f;
            var fog = go.AddComponent<ParticleSystem>();
            fog.Stop();
            var main = fog.main;
            main.duration = 12f;
            main.prewarm = true;
            main.startLifetime = new ParticleSystem.MinMaxCurve(9f, 13f);
            main.startSpeed = 0f;
            main.startSize = new ParticleSystem.MinMaxCurve(1.4f, 2.4f);
            main.startRotation = new ParticleSystem.MinMaxCurve(0f, Mathf.PI * 2f);
            main.startColor = new ParticleSystem.MinMaxGradient(new Color(0.72f, 0.58f, 0.95f, 0.5f), new Color(0.55f, 0.80f, 0.92f, 0.42f));
            main.maxParticles = 70;
            var emission = fog.emission;
            emission.rateOverTime = 6f;
            var shape = fog.shape;
            shape.shapeType = ParticleSystemShapeType.Box;
            shape.scale = new Vector3(_half.x * 2f - 2.2f, 0.3f, _half.z * 2f - 2.2f);
            var drift = fog.velocityOverLifetime;
            drift.enabled = true;
            drift.x = new ParticleSystem.MinMaxCurve(-0.07f, 0.07f);
            drift.y = new ParticleSystem.MinMaxCurve(0f, 0.03f);
            drift.z = new ParticleSystem.MinMaxCurve(-0.07f, 0.07f);
            var spin = fog.rotationOverLifetime;
            spin.enabled = true;
            spin.z = new ParticleSystem.MinMaxCurve(-0.08f, 0.08f);
            var fade = fog.colorOverLifetime;
            fade.enabled = true;
            var gradient = new Gradient();
            gradient.SetKeys(new[] { new GradientColorKey(Color.white, 0f), new GradientColorKey(Color.white, 1f) },
                new[] { new GradientAlphaKey(0f, 0f), new GradientAlphaKey(1f, 0.3f), new GradientAlphaKey(1f, 0.7f), new GradientAlphaKey(0f, 1f) });
            fade.color = gradient;
            var renderer = go.GetComponent<ParticleSystemRenderer>();
            renderer.shadowCastingMode = ShadowCastingMode.Off;
            renderer.sharedMaterial = Shine(Soft("Nebelschwade", 64, 64, (x, y) =>
            {
                float edge = Mathf.Clamp01(1f - Mathf.Sqrt(x * x + y * y));
                return edge * edge * (0.45f + 0.75f * Mathf.PerlinNoise(x * 2.4f + 7f, y * 2.4f + 3f));
            }), false);
            fog.Play();
        }

        // ---------- Ablauf ----------

        void LateUpdate()
        {
            var player = GameManager.Instance != null ? GameManager.Instance.player : null;
            if (player == null) return;
            var at = player.transform.position - _floor;
            bool near = at.sqrMagnitude < ShowDistance * ShowDistance;
            if (_show.activeSelf != near) _show.SetActive(near);

            bool inside = Mathf.Abs(at.x) < _half.x && Mathf.Abs(at.z) < _half.z && at.y < WallTop;
            if (inside != _inside)
            {
                _inside = inside;
                _roofCollider.SetActive(!inside);
                // Drinnen wirft das Dach nur noch Schatten: Man schaut hinein, und es bleibt dunkel.
                foreach (var part in _roofParts)
                    part.shadowCastingMode = inside ? ShadowCastingMode.ShadowsOnly : ShadowCastingMode.On;
            }
            if (!near) return;

            var eye = Camera.main != null ? Camera.main.transform.position - _floor : Vector3.zero;
            for (int i = 0; i < 4; i++)
            {
                float outside = i == 0 ? -eye.x - _half.x : i == 1 ? eye.x - _half.x : i == 2 ? -eye.z - _half.z : eye.z - _half.z;
                var mode = _inside && outside > -0.2f ? ShadowCastingMode.ShadowsOnly : ShadowCastingMode.On;
                foreach (var part in _walls[i]) part.shadowCastingMode = mode;
            }

            float time = Time.time;
            _ball.localRotation = _ballLight.transform.localRotation = Quaternion.Euler(0f, time * 9f, 0f);
            _roofBall.localRotation = Quaternion.Euler(0f, time * -14f, 0f);
            foreach (var laser in _lasers) Aim(laser, time);
            for (int i = 0; i < _cones.Count; i++)
                _cones[i].localRotation = Quaternion.Euler(68f + 14f * Mathf.Sin(time * 0.31f + i * 1.7f), 38f * Mathf.Sin(time * 0.23f + i * 2.1f) + (i < 2 ? 0f : 180f), 0f);

            // Farbwellen brauchen rund zehn Sekunden für einen Durchlauf.
            for (int z = 0; z < FloorZ; z++)
                for (int x = 0; x < FloorX; x++)
                {
                    float wave = 0.5f + 0.5f * Mathf.Sin(time * 0.6f + x * 0.8f + z * 1.1f);
                    var tint = Color.Lerp(Violet, Cyan, wave) * (0.45f + 0.35f * Mathf.PerlinNoise(x * 0.7f + time * 0.12f, z * 0.9f));
                    tint.a = 0.85f;
                    _floorPixels[z * FloorX + x] = tint;
                }
            _floorTexture.SetPixels32(_floorPixels);
            _floorTexture.Apply(false);
            for (int x = 0; x < BarsX; x++)
            {
                float level = (0.15f + 0.85f * Mathf.PerlinNoise(x * 0.33f, time * 0.55f)) * BarsY;
                for (int y = 0; y < BarsY; y++)
                {
                    var tint = Color.Lerp(Cyan, Violet, y / (BarsY - 1f)) * Mathf.Lerp(0.12f, 0.95f, Mathf.Clamp01(level - y));
                    tint.a = 1f;
                    _barPixels[y * BarsX + x] = tint;
                }
            }
            _barTexture.SetPixels32(_barPixels);
            _barTexture.Apply(false);
        }

        void Aim(Laser laser, float time)
        {
            float yaw = 180f - laser.Side * 14f + laser.Fan * (9f + 3f * Mathf.Sin(time * 0.27f)) + 16f * Mathf.Sin(time * 0.21f + laser.Side);
            float pitch = 17f + 9f * Mathf.Sin(time * 0.33f + laser.Side * 1.3f + laser.Fan * 0.35f);
            var direction = Quaternion.Euler(pitch, yaw, 0f) * Vector3.forward;
            // Bis zur Wand oder zum Boden. Durch den offenen Eingang geht der Strahl nicht hinaus.
            float reach = 20f;
            if (direction.y < -0.001f) reach = Mathf.Min(reach, (laser.From.y - 0.05f) / -direction.y);
            if (Mathf.Abs(direction.x) > 0.001f) reach = Mathf.Min(reach, (Mathf.Sign(direction.x) * (_half.x - 0.16f) - laser.From.x) / direction.x);
            if (Mathf.Abs(direction.z) > 0.001f) reach = Mathf.Min(reach, (Mathf.Sign(direction.z) * (_half.z - 0.16f) - laser.From.z) / direction.z);
            var tint = Color.Lerp(Violet, Cyan, 0.5f + 0.5f * Mathf.Sin(time * 0.35f + laser.Side * 1.6f));
            laser.Line.SetPosition(0, _floor + laser.From);
            laser.Line.SetPosition(1, _floor + laser.From + direction * reach);
            tint.a = 0.9f;
            laser.Line.startColor = tint;
            tint.a = 0.45f;
            laser.Line.endColor = tint;
        }
    }
}
