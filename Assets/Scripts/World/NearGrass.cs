using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

namespace Deutschland.World
{
    /// <summary>
    /// Kleine Bodenwellen und dichte Grasbüschel im Umkreis der Kamera. Nur Optik ohne Collider:
    /// Figuren und Autos stehen weiter auf dem flachen Boden darunter.
    /// Der Shader "Boden" lässt das Gras am Rand und an Questobjekten einsinken.
    /// </summary>
    sealed class NearGrass : MonoBehaviour
    {
        const float Size = 8f, Radius = 46f;
        const int Grid = 8, Samples = 4, Spots = 32;
        const float BumpHeight = 0.24f;

        static readonly int SpotsId = Shader.PropertyToID("_GrasFrei");

        readonly Dictionary<Vector2Int, Mesh> _cells = new Dictionary<Vector2Int, Mesh>();
        readonly List<Vector2Int> _remove = new List<Vector2Int>();
        readonly List<Vector2Int> _order = new List<Vector2Int>();
        readonly Vector4[] _spots = new Vector4[Spots];
        readonly List<Vector3> _positions = new List<Vector3>();
        readonly List<Vector3> _normals = new List<Vector3>();
        readonly List<Vector3> _offsets = new List<Vector3>();
        readonly List<Color> _colors = new List<Color>();
        readonly List<int> _ground = new List<int>();
        readonly List<int> _blades = new List<int>();
        readonly float[] _amount = new float[(Samples + 1) * (Samples + 1)];

        /// <summary>Pflaster, Kai und andere flache Beläge aus der Szene. Sie haben keinen Collider.</summary>
        readonly List<Rect> _paved = new List<Rect>();

        /// <summary>Höfe, die erst mit Werkstatt und TÖV entstehen und außerhalb von "Welt" liegen.</summary>
        static readonly HashSet<Rect> Hoefe = new HashSet<Rect>();

        internal static void OhneGras(Renderer hof)
        {
            var b = hof.bounds;
            Hoefe.Add(Rect.MinMaxRect(b.min.x, b.min.z, b.max.x, b.max.z));
        }

        static bool AufHof(Vector2 p)
        {
            foreach (var hof in Hoefe) if (hof.Contains(p)) return true;
            return false;
        }

        Landscape _land;
        System.Func<float, float, bool> _blocked;
        Material _soil, _grass;
        float _nextSpots;

        public void Init(Landscape land, System.Func<float, float, bool> blocked)
        {
            _land = land;
            _blocked = blocked;
            var shader = Resources.Load<Shader>("Grafik/Boden");
            if (shader == null) { enabled = false; return; }
            _soil = new Material(shader) { name = "Bodenwellen" };
            _soil.SetFloat("_Rasen", 1f);
            _grass = new Material(shader) { name = "Grasbüschel nah" };
            _grass.SetFloat("_Rasen", 1f);
            _grass.SetFloat("_Surface", 3f);
            _grass.SetFloat("_Cull", 0f);

            var world = GameObject.Find("Welt");
            if (world != null)
                foreach (var part in world.GetComponentsInChildren<MeshRenderer>())
                {
                    var b = part.bounds;
                    if (!part.enabled || part.sharedMaterial == null || part.sharedMaterial.name == "Wiese im Ortskern" || b.max.y > 0.3f || b.size.x * b.size.z < 4f) continue;
                    _paved.Add(Rect.MinMaxRect(b.min.x - 1f, b.min.z - 1f, b.max.x + 1f, b.max.z + 1f));
                }

            int reach = Mathf.CeilToInt(Radius / Size);
            for (int z = -reach; z <= reach; z++)
            for (int x = -reach; x <= reach; x++)
                if ((x * x + z * z) * Size * Size <= Radius * Radius) _order.Add(new Vector2Int(x, z));
            _order.Sort((a, b) => a.sqrMagnitude.CompareTo(b.sqrMagnitude));
        }

        void OnDestroy()
        {
            foreach (var mesh in _cells.Values) if (mesh != null) Destroy(mesh);
            if (_soil != null) Destroy(_soil);
            if (_grass != null) Destroy(_grass);
        }

        void LateUpdate()
        {
            var focus = WorldStreamer.FocusPosition();
            if (Time.unscaledTime >= _nextSpots)
            {
                _nextSpots = Time.unscaledTime + 1f;
                FindSpots(focus);
            }

            var center = new Vector2Int(Mathf.FloorToInt(focus.x / Size), Mathf.FloorToInt(focus.z / Size));
            _remove.Clear();
            foreach (var cell in _cells.Keys)
                if ((cell - center).sqrMagnitude * Size * Size > (Radius + 2f * Size) * (Radius + 2f * Size)) _remove.Add(cell);
            foreach (var cell in _remove)
            {
                if (_cells[cell] != null) Destroy(_cells[cell]);
                _cells.Remove(cell);
            }

            int budget = 2;
            foreach (var offset in _order)
            {
                var cell = center + offset;
                if (_cells.ContainsKey(cell)) continue;
                _cells.Add(cell, Build(cell));
                if (--budget == 0) break;
            }

            var soil = new RenderParams(_soil) { receiveShadows = true, shadowCastingMode = ShadowCastingMode.Off };
            var grass = new RenderParams(_grass) { receiveShadows = true, shadowCastingMode = ShadowCastingMode.Off };
            foreach (var mesh in _cells.Values)
            {
                if (mesh == null) continue;
                Graphics.RenderMesh(soil, mesh, 0, Matrix4x4.identity);
                Graphics.RenderMesh(grass, mesh, 1, Matrix4x4.identity);
            }
        }

        /// <summary>Rund um alles Benutzbare bleibt das Gras niedrig, damit nichts darin verschwindet.</summary>
        void FindSpots(Vector3 focus)
        {
            System.Array.Clear(_spots, 0, Spots);
            int count = 0;
            foreach (var item in FindObjectsByType<Interactable>())
            {
                var p = item.transform.position;
                if ((p - focus).sqrMagnitude > Radius * Radius) continue;
                _spots[count] = new Vector4(p.x, p.y, p.z, 1.8f);
                if (++count == Spots) break;
            }
            Shader.SetGlobalVectorArray(SpotsId, _spots);
        }

        Mesh Build(Vector2Int cell)
        {
            var origin = new Vector2(cell.x * Size, cell.y * Size);
            float most = 0f;
            bool open = _land.OpenLand(origin + Vector2.one * (Size * 0.5f), Size * 0.71f);
            for (int z = 0; z <= Samples; z++)
            for (int x = 0; x <= Samples; x++)
            {
                var p = origin + new Vector2(x, z) * (Size / Samples);
                float amount = _land.GrassAmount(p, open);
                if (amount > 0f && (_blocked(p.x, p.y) || AufHof(p) || _land.InTownCenter(p) && Paved(p))) amount = 0f;
                _amount[z * (Samples + 1) + x] = amount;
                most = Mathf.Max(most, amount);
            }
            if (most <= 0f) return null;

            _positions.Clear(); _normals.Clear(); _offsets.Clear(); _colors.Clear(); _ground.Clear(); _blades.Clear();
            for (int z = 0; z <= Grid; z++)
            for (int x = 0; x <= Grid; x++)
            {
                var p = origin + new Vector2(x, z) * (Size / Grid);
                float bump = Bump(p, origin);
                // Etwas unter dem Boden, damit flache Stellen verdeckt bleiben und der Rand nahtlos ausläuft.
                Add(new Vector3(p.x, _land.Height(p.x, p.y) + bump - 0.02f, p.y), Slope(p, origin), new Vector3(0f, bump, 0f),
                    _land.GrassColor(p) * (1f + 0.22f * Amount(p, origin) * Wave(p.x, p.y)));
                if (x == Grid || z == Grid) continue;
                // Ohne Gras auch keine Fläche: Sie läge sonst über Treppenschacht und Ufer.
                if (Amount(p + Vector2.one * (Size / Grid * 0.5f), origin) <= 0f) continue;
                int i = z * (Grid + 1) + x;
                _ground.Add(i); _ground.Add(i + Grid + 1); _ground.Add(i + Grid + 2);
                _ground.Add(i); _ground.Add(i + Grid + 2); _ground.Add(i + 1);
            }

            var rng = new System.Random(unchecked(cell.x * 73856093 ^ cell.y * 19349663));
            const float spacing = 0.47f;
            for (float z = 0f; z < Size; z += spacing)
            for (float x = 0f; x < Size; x += spacing)
            {
                var p = origin + new Vector2(x + (float)rng.NextDouble() * spacing, z + (float)rng.NextDouble() * spacing);
                float growth = Mathf.PerlinNoise(p.x * 0.19f + 71f, p.y * 0.19f + 13f);
                float amount = Amount(p, origin);
                if (rng.NextDouble() > amount * Mathf.Lerp(0.15f, 1.2f, Mathf.InverseLerp(0.25f, 0.7f, growth))) continue;
                var at = new Vector3(p.x, _land.Height(p.x, p.y) + Bump(p, origin) - 0.03f, p.y);
                if (_land.InTownCenter(p) && Physics.CheckSphere(at + Vector3.up * 0.45f, 0.36f, Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore)) continue;
                Clump(at, _land.GrassColor(p), Mathf.Lerp(0.15f, 0.42f, growth * amount), rng);
            }

            var mesh = new Mesh { name = "Gras nah" };
            mesh.SetVertices(_positions);
            mesh.SetNormals(_normals);
            mesh.SetUVs(0, _offsets);
            mesh.SetColors(_colors);
            mesh.subMeshCount = 2;
            mesh.SetTriangles(_ground, 0);
            mesh.SetTriangles(_blades, 1);
            mesh.UploadMeshData(true);
            return mesh;
        }

        void Clump(Vector3 at, Color ground, float height, System.Random rng)
        {
            var root = ground * 0.62f;
            var tip = Color.Lerp(ground, new Color(0.72f, 0.80f, 0.34f), 0.22f + (float)rng.NextDouble() * 0.2f) * 1.12f;
            float phase = (float)rng.NextDouble() * Mathf.PI * 2f;
            const int count = 6;
            for (int i = 0; i < count; i++)
            {
                float angle = phase + i * Mathf.PI * 2f / count;
                var dir = new Vector3(Mathf.Cos(angle), 0f, Mathf.Sin(angle));
                float h = height * (0.65f + (float)rng.NextDouble() * 0.6f);
                float width = h * 0.13f + 0.012f;
                var side = new Vector3(dir.z, 0f, -dir.x) * width;
                var foot = dir * 0.05f;
                var middle = foot + dir * (h * 0.16f) + Vector3.up * (h * 0.55f);
                var end = foot + dir * (h * 0.52f) + Vector3.up * h;
                var normal = (Vector3.up * 2f + dir).normalized;
                int v = _positions.Count;
                Add(at + foot - side, normal, foot - side, root);
                Add(at + foot + side, normal, foot + side, root);
                Add(at + middle - side * 0.8f, normal, middle - side * 0.8f, Color.Lerp(root, tip, 0.6f));
                Add(at + middle + side * 0.8f, normal, middle + side * 0.8f, Color.Lerp(root, tip, 0.6f));
                Add(at + end, normal, end, tip);
                _blades.Add(v); _blades.Add(v + 2); _blades.Add(v + 1);
                _blades.Add(v + 1); _blades.Add(v + 2); _blades.Add(v + 3);
                _blades.Add(v + 2); _blades.Add(v + 4); _blades.Add(v + 3);
            }
        }

        void Add(Vector3 position, Vector3 normal, Vector3 offset, Color color)
        {
            _positions.Add(position); _normals.Add(normal); _offsets.Add(offset); _colors.Add(color);
        }

        float Amount(Vector2 p, Vector2 origin)
        {
            var g = (p - origin) * (Samples / Size);
            int x = Mathf.Clamp((int)g.x, 0, Samples - 1), z = Mathf.Clamp((int)g.y, 0, Samples - 1);
            int i = z * (Samples + 1) + x;
            return Mathf.Lerp(Mathf.Lerp(_amount[i], _amount[i + 1], g.x - x),
                Mathf.Lerp(_amount[i + Samples + 1], _amount[i + Samples + 2], g.x - x), g.y - z);
        }

        bool Paved(Vector2 p)
        {
            foreach (var rect in _paved) if (rect.Contains(p)) return true;
            return false;
        }

        static float Wave(float x, float z) =>
            Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(0.36f, 0.78f, Mathf.PerlinNoise(x * 0.31f + 211f, z * 0.31f + 97f)));

        float Bump(Vector2 p, Vector2 origin) => BumpHeight * Amount(p, origin) * Wave(p.x, p.y);

        Vector3 Slope(Vector2 p, Vector2 origin)
        {
            // Der Hang wird breiter abgetastet als die Wölbung: Das große Gelände ist weich schattiert.
            const float d = 0.4f, far = 5f;
            // Doppelt gerechnet: Sonst ist die flache Wölbung im Comic-Licht kaum zu sehen.
            float scale = BumpHeight * Amount(p, origin) / (2f * d);
            float dx = (Wave(p.x + d, p.y) - Wave(p.x - d, p.y)) * scale * 2f;
            float dz = (Wave(p.x, p.y + d) - Wave(p.x, p.y - d)) * scale * 2f;
            dx += (_land.Height(p.x + far, p.y) - _land.Height(p.x - far, p.y)) / (2f * far);
            dz += (_land.Height(p.x, p.y + far) - _land.Height(p.x, p.y - far)) / (2f * far);
            return new Vector3(-dx, 1f, -dz).normalized;
        }
    }
}
