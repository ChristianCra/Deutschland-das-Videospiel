using System.Collections.Generic;
using Deutschland.Data;
using Deutschland.Vehicles;
using UnityEngine;

namespace Deutschland.World
{
    /// <summary>
    /// Baut aus dem Inhalt einer Kachel (TileGenerator) die sichtbaren Meshes:
    /// Häuser mit Fassaden und Flach- oder Satteldach, Felder, Bäume, Laternen, Bänke, Container.
    /// Alles wird pro Material zu einem Mesh zusammengefasst, damit es wenige Draw Calls bleiben.
    /// Ersatzmodelle aus Asset-Paketen (grafik.json → modelle) werden stattdessen einzeln gesetzt.
    /// </summary>
    public static class CityMesher
    {
        public const string BuildingMeshPrefix = "Häuser";
        public const string DetailMeshPrefix = "Details";

        static readonly Color Trunk = new Color(0.4f, 0.28f, 0.18f);
        static readonly Color[] Leaves = { new Color(0.27f, 0.5f, 0.22f), new Color(0.33f, 0.55f, 0.24f), new Color(0.22f, 0.42f, 0.2f), new Color(0.42f, 0.56f, 0.24f) };
        static readonly Color Needles = new Color(0.16f, 0.33f, 0.2f);
        static readonly Color Pole = new Color(0.22f, 0.24f, 0.26f);
        static readonly Color LampGlass = new Color(0.95f, 0.92f, 0.8f);
        static readonly Color LampLight = new Color(2.4f, 2.0f, 1.3f);
        static readonly Color Wood = new Color(0.45f, 0.3f, 0.18f);
        static readonly Color Bin = new Color(0.25f, 0.4f, 0.3f);
        static readonly Color PostWhite = new Color(0.92f, 0.92f, 0.9f);
        static readonly Color PostBlack = new Color(0.08f, 0.08f, 0.08f);
        static readonly Color Reflector = new Color(1.4f, 0.7f, 0.2f);

        // ---------- Häuser und Felder ----------

        /// <summary>Häuser (mit Kollision, anfangs aus) und Felder einer Kachel. Mesh-Namen beginnen mit <see cref="BuildingMeshPrefix"/>.</summary>
        public static void Buildings(TileGenerator.TileContent content, MapDatabase map, System.Func<string, int, Color> styleColor,
            Transform parent, List<Collider> colliders)
        {
            var groups = new Dictionary<Material, MeshBuilder>();
            MeshBuilder For(Material m)
            {
                if (!groups.TryGetValue(m, out var mb)) groups[m] = mb = new MeshBuilder();
                return mb;
            }

            var colliderRoot = new GameObject("Hauswände").transform;
            colliderRoot.SetParent(parent, false);
            foreach (var b in content.buildings)
            {
                var style = map.Style(b.styleId);
                string fassade = style != null ? style.fassade : "";
                var wallColor = styleColor(b.styleId, b.colorIndex);
                var rng = new System.Random(Seed(b.center));
                var roofColor = style != null && style.dachFarben != null && style.dachFarben.Length > 0
                    ? VehicleFactory.ParseColor(style.dachFarben[rng.Next(style.dachFarben.Length)], Color.gray)
                    : Color.Lerp(wallColor, new Color(0.3f, 0.31f, 0.33f), 0.7f);
                bool gable = style != null && style.dach == "sattel" && b.size.y <= style.dachMaxHoehe;
                Building(For(WorldMaterials.Facade(fassade, wallColor)), For(WorldMaterials.Get(roofColor)), b, FacadeTextures.Get(fassade), gable, rng);

                // Collider gibt es nur in voll geladenen Kacheln.
                var col = colliderRoot.gameObject.AddComponent<BoxCollider>();
                col.center = b.center + Vector3.up * (b.size.y * 0.5f);
                col.size = b.size;
                col.enabled = false;
                colliders.Add(col);
            }
            foreach (var f in content.fields)
            {
                var mb = For(WorldMaterials.Get(styleColor(f.styleId, f.colorIndex)));
                float hx = f.size.x * 0.5f, hz = f.size.z * 0.5f, y = 0.01f;
                var p = f.position;
                mb.Quad(p + new Vector3(-hx, y, -hz), p + new Vector3(hx, y, -hz), p + new Vector3(hx, y, hz), p + new Vector3(-hx, y, hz));
            }
            Emit(groups, parent, BuildingMeshPrefix);
        }

        /// <summary>
        /// Ein Haus. Das Dach läuft entlang der längeren Seite, deshalb wird im lokalen Rahmen gebaut
        /// (x = lange Seite) und bei Bedarf um 90° gedreht.
        /// </summary>
        static void Building(MeshBuilder walls, MeshBuilder roof, TileGenerator.Building b, FacadeTextures.Facade f, bool gable, System.Random rng)
        {
            float w = b.size.x, d = b.size.z, h = b.size.y;
            bool alongX = w >= d;
            float hx = (alongX ? w : d) * 0.5f, hz = (alongX ? d : w) * 0.5f;
            var rot = Quaternion.Euler(0f, alongX ? 0f : 90f, 0f);
            var c = b.center;
            Vector3 P(float x, float y, float z) => c + rot * new Vector3(x, y, z);

            float tw = Mathf.Max(1f, f.tileWidth), th = Mathf.Max(1f, f.tileHeight);
            // Versatz, damit nicht alle Häuser dasselbe Fenstermuster zeigen.
            float u = (float)rng.NextDouble();
            float vTop = h / th;
            var corners = new[] { new Vector2(-hx, -hz), new Vector2(hx, -hz), new Vector2(hx, hz), new Vector2(-hx, hz) };
            for (int i = 0; i < 4; i++)
            {
                var a = corners[i];
                var e = corners[(i + 1) % 4];
                float len = Vector2.Distance(a, e) / tw;
                walls.Quad(P(a.x, 0f, a.y), P(e.x, 0f, e.y), P(e.x, h, e.y), P(a.x, h, a.y),
                    new Vector2(u, 0f), new Vector2(u + len, 0f), new Vector2(u + len, vTop), new Vector2(u, vTop));
                u += len;
            }

            if (!gable)
            {
                roof.Quad(P(-hx, h, -hz), P(hx, h, -hz), P(hx, h, hz), P(-hx, h, hz));
                // Brüstung rundherum und bei höheren Häusern ein Aufbau (Treppenhaus, Technik).
                const float rim = 0.5f, t = 0.3f;
                LowPoly.Box(roof, P(0f, h, -hz + t * 0.5f), new Vector3(hx * 2f, rim, t), alongX ? 0f : 90f);
                LowPoly.Box(roof, P(0f, h, hz - t * 0.5f), new Vector3(hx * 2f, rim, t), alongX ? 0f : 90f);
                LowPoly.Box(roof, P(-hx + t * 0.5f, h, 0f), new Vector3(t, rim, hz * 2f), alongX ? 0f : 90f);
                LowPoly.Box(roof, P(hx - t * 0.5f, h, 0f), new Vector3(t, rim, hz * 2f), alongX ? 0f : 90f);
                if (h > 12f && rng.NextDouble() < 0.75)
                {
                    float s = Mathf.Min(hx, hz);
                    var pos = P((float)(rng.NextDouble() - 0.5) * hx, h, (float)(rng.NextDouble() - 0.5) * hz);
                    LowPoly.Box(roof, pos, new Vector3(s * 0.5f, 2.4f, s * 0.4f), alongX ? 0f : 90f);
                }
                return;
            }

            // Satteldach mit Überstand, Giebel in Wandfarbe.
            float rh = Mathf.Min(hz * 0.9f, 7f);
            const float o = 0.5f;
            roof.Quad(P(-hx - o, h, -hz - o), P(hx + o, h, -hz - o), P(hx + o, h + rh, 0f), P(-hx - o, h + rh, 0f));
            roof.Quad(P(hx + o, h, hz + o), P(-hx - o, h, hz + o), P(-hx - o, h + rh, 0f), P(hx + o, h + rh, 0f));
            // Unterseite des Überstands, sonst sieht man von unten durch.
            roof.Quad(P(hx + o, h, -hz - o), P(-hx - o, h, -hz - o), P(-hx - o, h, hz + o), P(hx + o, h, hz + o));
            var g0 = new Vector2(0f, vTop);
            var g1 = new Vector2(hz * 2f / tw, vTop);
            var gt = new Vector2(hz / tw, (h + rh) / th);
            walls.Triangle(P(hx, h, -hz), P(hx, h + rh, 0f), P(hx, h, hz), g0, gt, g1);
            walls.Triangle(P(-hx, h, hz), P(-hx, h + rh, 0f), P(-hx, h, -hz), g0, gt, g1);
            // Schornstein.
            if (rng.NextDouble() < 0.6)
                LowPoly.Box(roof, P(hx * 0.4f, h + rh * 0.35f, -hz * 0.3f), new Vector3(0.7f, rh * 0.7f + 0.8f, 0.7f), alongX ? 0f : 90f);
        }

        // ---------- Details ----------

        /// <summary>Bäume, Laternen, Bänke, Mülleimer, Leitpfosten und Container einer voll geladenen Kachel.</summary>
        public static GameObject Details(List<TileGenerator.Prop> props, System.Func<string, int, Color> styleColor, Transform parent, List<Mesh> meshes)
        {
            var root = new GameObject("Details");
            root.transform.SetParent(parent, false);
            var groups = new Dictionary<Material, MeshBuilder>();
            MeshBuilder For(Material m)
            {
                if (!groups.TryGetValue(m, out var mb)) groups[m] = mb = new MeshBuilder();
                return mb;
            }
            void Collide(Vector3 bottom, Vector3 size, float rotY)
            {
                bool swap = Mathf.Abs(Mathf.DeltaAngle(rotY, 90f)) < 45f || Mathf.Abs(Mathf.DeltaAngle(rotY, 270f)) < 45f;
                var col = root.AddComponent<BoxCollider>();
                col.center = bottom + Vector3.up * (size.y * 0.5f);
                col.size = swap ? new Vector3(size.z, size.y, size.x) : size;
            }

            foreach (var p in props)
            {
                var rot = Quaternion.Euler(0f, p.rotY, 0f);
                Vector3 L(float x, float y, float z) => p.position + rot * new Vector3(x, y, z);
                var rng = new System.Random(Seed(p.position));
                switch (p.kind)
                {
                    case "baum":
                    {
                        bool nadel = p.colorIndex == 1;
                        float h = p.size.y;
                        Collide(p.position, new Vector3(0.5f, h * 0.5f, 0.5f), 0f);
                        if (AssetPacks.TrySpawn(nadel ? "baum_nadel" : "baum_laub", root.transform, p.position, p.rotY, p.size)) break;
                        if (nadel)
                        {
                            float r = p.size.x * 0.5f;
                            LowPoly.Cylinder(For(WorldMaterials.Get(Trunk)), p.position, 0.18f, h * 0.25f, 5);
                            var needles = For(WorldMaterials.Get(Needles));
                            LowPoly.Cone(needles, p.position + Vector3.up * (h * 0.15f), r, h * 0.45f);
                            LowPoly.Cone(needles, p.position + Vector3.up * (h * 0.4f), r * 0.75f, h * 0.38f);
                            LowPoly.Cone(needles, p.position + Vector3.up * (h * 0.62f), r * 0.5f, h * 0.38f);
                        }
                        else
                        {
                            LowPoly.Cylinder(For(WorldMaterials.Get(Trunk)), p.position, 0.22f, h * 0.5f, 5);
                            var leaves = For(WorldMaterials.Get(Leaves[rng.Next(Leaves.Length)]));
                            LowPoly.Blob(leaves, p.position + Vector3.up * (h * 0.64f), new Vector3(p.size.x * 0.55f, h * 0.36f, p.size.z * 0.55f), rng);
                            // Zweiter, kleinerer Ballen versetzt: wirkt weniger wie ein Lutscher.
                            if (rng.NextDouble() < 0.6)
                                LowPoly.Blob(leaves, L(p.size.x * 0.3f, h * 0.5f, 0f), new Vector3(p.size.x * 0.35f, h * 0.24f, p.size.z * 0.35f), rng);
                        }
                        break;
                    }
                    case "laterne":
                    {
                        Collide(p.position, new Vector3(0.25f, 3f, 0.25f), 0f);
                        if (AssetPacks.TrySpawn("laterne", root.transform, p.position, p.rotY, p.size)) break;
                        float h = p.size.y;
                        var pole = For(WorldMaterials.Get(Pole));
                        LowPoly.Cylinder(pole, p.position, 0.09f, h, 6);
                        LowPoly.Box(pole, L(0f, h - 0.15f, 0.55f), new Vector3(0.08f, 0.08f, 1.1f), p.rotY);
                        LowPoly.Box(For(WorldMaterials.Glow(LampGlass, LampLight)), L(0f, h - 0.32f, 1.05f), new Vector3(0.32f, 0.16f, 0.5f), p.rotY);
                        break;
                    }
                    case "bank":
                    {
                        Collide(p.position, p.size, p.rotY);
                        if (AssetPacks.TrySpawn("bank", root.transform, p.position, p.rotY, p.size)) break;
                        var wood = For(WorldMaterials.Get(Wood));
                        var metal = For(WorldMaterials.Get(Pole));
                        LowPoly.Box(wood, L(0f, 0.42f, 0f), new Vector3(1.6f, 0.07f, 0.45f), p.rotY);
                        LowPoly.Box(wood, L(0f, 0.55f, -0.22f), new Vector3(1.6f, 0.4f, 0.06f), p.rotY);
                        LowPoly.Box(metal, L(-0.7f, 0f, 0f), new Vector3(0.06f, 0.42f, 0.4f), p.rotY);
                        LowPoly.Box(metal, L(0.7f, 0f, 0f), new Vector3(0.06f, 0.42f, 0.4f), p.rotY);
                        break;
                    }
                    case "muelleimer":
                        Collide(p.position, p.size, 0f);
                        if (AssetPacks.TrySpawn("muelleimer", root.transform, p.position, p.rotY, p.size)) break;
                        LowPoly.Cylinder(For(WorldMaterials.Get(Bin)), p.position, 0.27f, 0.9f, 7);
                        break;
                    case "leitpfosten":
                    {
                        // Weißer Pfosten, schwarzes Band, oranger Rückstrahler. Steht an jeder deutschen Landstraße.
                        if (AssetPacks.TrySpawn("leitpfosten", root.transform, p.position, p.rotY, p.size)) break;
                        LowPoly.Box(For(WorldMaterials.Get(PostWhite)), p.position, new Vector3(0.12f, 1f, 0.1f), p.rotY);
                        LowPoly.Box(For(WorldMaterials.Get(PostBlack)), L(0f, 0.78f, 0f), new Vector3(0.13f, 0.15f, 0.11f), p.rotY);
                        LowPoly.Box(For(WorldMaterials.Glow(Reflector, Reflector, alwaysOn: true)), L(0f, 0.8f, 0.055f), new Vector3(0.06f, 0.1f, 0.01f), p.rotY);
                        break;
                    }
                    case "container":
                        Collide(p.position, p.size, p.rotY);
                        if (AssetPacks.TrySpawn("container", root.transform, p.position, p.rotY, p.size)) break;
                        LowPoly.Box(For(WorldMaterials.Get(styleColor(p.styleId, p.colorIndex))), p.position, p.size, p.rotY);
                        break;
                }
            }
            meshes.AddRange(Emit(groups, root.transform, DetailMeshPrefix));
            return root;
        }

        // ---------- Hilfen ----------

        static List<Mesh> Emit(Dictionary<Material, MeshBuilder> groups, Transform parent, string prefix)
        {
            var list = new List<Mesh>();
            foreach (var kv in groups)
            {
                if (kv.Value.VertexCount == 0) continue;
                var go = new GameObject(prefix + " " + kv.Key.name);
                go.transform.SetParent(parent, false);
                var mesh = kv.Value.ToMesh(go.name);
                go.AddComponent<MeshFilter>().sharedMesh = mesh;
                go.AddComponent<MeshRenderer>().sharedMaterial = kv.Key;
                list.Add(mesh);
            }
            return list;
        }

        /// <summary>Stabiler Zufall pro Position, damit ein Haus nach dem Neuladen gleich aussieht.</summary>
        static int Seed(Vector3 p)
        {
            unchecked
            {
                int x = Mathf.RoundToInt(p.x * 10f), z = Mathf.RoundToInt(p.z * 10f);
                return (x * 73856093) ^ (z * 19349663);
            }
        }
    }
}
