using System.Collections.Generic;
using Deutschland.Data;
using Deutschland.Vehicles;
using UnityEngine;
using UnityEngine.Rendering;

namespace Deutschland.World
{
    internal sealed class Landscape
    {
        const int CellsPerTile = 32;
        const float SurfaceOffset = 0.001f;

        internal static readonly Color Meadow = new Color32(112, 132, 72, 255);
        internal static readonly Color Woodland = new Color32(72, 97, 55, 255);
        internal static readonly Color Limestone = new Color32(180, 157, 111, 255);
        internal static readonly Color Water = new Color32(40, 94, 92, 255);
        static readonly Color TownMeadow = new Color32(114, 132, 80, 255);
        static readonly Color Gravel = new Color32(148, 129, 94, 255);

        readonly MapDatabase _map;
        readonly TileGenerator _lots;
        readonly float _step;
        readonly int _cells;
        readonly float[] _heights;
        readonly Color[] _colors;
        readonly Dictionary<Vector2Int, List<TileGenerator.Prop>> _fields = new Dictionary<Vector2Int, List<TileGenerator.Prop>>();
        readonly Dictionary<MapDistrict, Color> _districtColors = new Dictionary<MapDistrict, Color>();
        readonly List<UnityEngine.Object> _assets = new List<UnityEngine.Object>();

        public Landscape(MapDatabase map, TileGenerator lots, System.Func<Vector2Int, TileGenerator.TileContent> generate)
        {
            _map = map;
            _lots = lots;
            _cells = Mathf.Max(1, Mathf.CeilToInt(map.mapSize / (map.tileSize / CellsPerTile)));
            _step = map.mapSize / _cells;
            _heights = new float[(_cells + 1) * (_cells + 1)];
            _colors = new Color[_heights.Length];
            foreach (var district in map.districts)
                _districtColors.Add(district, VehicleFactory.ParseColor(district.ground, Meadow));
            for (int z = 0; z < map.TilesPerSide; z++)
            for (int x = 0; x < map.TilesPerSide; x++)
            {
                var tile = new Vector2Int(x, z);
                var fields = generate(tile).fields;
                if (fields.Count > 0) _fields.Add(tile, fields);
            }

            for (int z = 0; z <= _cells; z++)
            for (int x = 0; x <= _cells; x++)
                _heights[Index(x, z)] = Relief(Point(x, z));

            for (int z = 0; z <= _cells; z++)
            for (int x = 0; x <= _cells; x++)
                _colors[Index(x, z)] = GroundColor(Point(x, z), _heights[Index(x, z)], Normal(x, z).y);
        }

        int Index(int x, int z) => z * (_cells + 1) + x;
        Vector2 Point(int x, int z) => new Vector2(_map.mapOriginX + x * _step, _map.mapOriginZ + z * _step);

        static float Distance(Vector2 p, Rect r)
        {
            float x = Mathf.Max(0f, Mathf.Max(r.xMin - p.x, p.x - r.xMax));
            float z = Mathf.Max(0f, Mathf.Max(r.yMin - p.y, p.y - r.yMax));
            return Mathf.Sqrt(x * x + z * z);
        }

        static float Fade(float distance, float start, float end) =>
            Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(start, end, distance));

        static float Ridge(Vector2 p, float x, float z, float sx, float sz)
        {
            var d = new Vector2((p.x - x) / sx, (p.y - z) / sz);
            float falloff = Mathf.Clamp01(1f - d.sqrMagnitude);
            return falloff * falloff;
        }

        float Relief(Vector2 p)
        {
            float ridge = Mathf.Max(
                Mathf.Max(105f * Ridge(p, -1540f, -1060f, 520f, 900f), 67f * Ridge(p, -1640f, 270f, 410f, 560f)),
                Mathf.Max(83f * Ridge(p, 460f, 1560f, 1120f, 460f), 62f * Ridge(p, 1800f, 840f, 390f, 1080f)));
            ridge = Mathf.Max(ridge, 79f * Ridge(p, 155f, -1610f, 850f, 440f));
            float roll = Mathf.PerlinNoise(p.x * 0.005f + 32f, p.y * 0.006f + 24f);
            float height = ridge * (0.50f + roll * 0.86f) + Mathf.Max(0f, roll - 0.36f) * 9f;
            float edge = Mathf.Min(Mathf.Min(p.x - _map.mapOriginX, p.y - _map.mapOriginZ),
                Mathf.Min(_map.mapOriginX + _map.mapSize - p.x, _map.mapOriginZ + _map.mapSize - p.y));
            height *= Fade(edge, 16f, 115f);
            foreach (var d in _map.districts)
                height *= Fade(Distance(p, Rect.MinMaxRect(d.minX, d.minZ, d.maxX, d.maxZ)), 26f, 110f);
            if (height <= 0f || _map.InHandmade(p.x, p.y, _step * 1.5f)) return 0f;
            if (_map.river != null && _map.river.maxX > _map.river.minX)
                height *= Fade(_map.river.BankDistance(p.x, p.y), 22f, 110f);
            height *= Fade(_lots.RoadClearance(p), 19f, 90f);
            return height * Fade(_lots.ReservedClearance(p), 22f, 79f);
        }

        Vector3 Normal(int x, int z)
        {
            float dx = _heights[Index(Mathf.Min(x + 1, _cells), z)] - _heights[Index(Mathf.Max(x - 1, 0), z)];
            float dz = _heights[Index(x, Mathf.Min(z + 1, _cells))] - _heights[Index(x, Mathf.Max(z - 1, 0))];
            return new Vector3(-dx, 2f * _step, -dz).normalized;
        }

        Color GroundColor(Vector2 p, float height, float up)
        {
            float growth = Mathf.PerlinNoise(p.x * 0.012f + 82f, p.y * 0.011f + 34f);
            var grass = Color.Lerp(Meadow, Woodland, Fade(growth, 0.30f, 0.8f));
            var district = _map.DistrictAt(p.x, p.y);
            if (district != null)
            {
                grass = Color.Lerp(grass, Color.Lerp(_districtColors[district], grass, 0.23f), Fade(DistanceInside(p, district), 0f, 34f));
            }

            float rock = Fade(1f - up, 0.016f, 0.12f) * Fade(height, 3f, 18f);
            rock = Mathf.Max(rock, Fade(height, 43f, 88f) * Fade(1f - growth, 0.27f, 0.7f));
            Color color = Color.Lerp(grass, Color.Lerp(Gravel, Limestone, growth), rock);
            if (OnField(p)) color = Color.Lerp(color, new Color32(139, 128, 77, 255), 0.78f);
            if (_map.river != null && _map.river.maxX > _map.river.minX)
                color = Color.Lerp(Gravel, color, Fade(_map.river.BankDistance(p.x, p.y), 3f, 34f));
            return color;
        }

        bool OnField(Vector2 point)
        {
            var first = _map.TileOf(point.x - 42f, point.y - 42f);
            var last = _map.TileOf(point.x + 42f, point.y + 42f);
            for (int z = first.y; z <= last.y; z++)
            for (int x = first.x; x <= last.x; x++)
                if (_fields.TryGetValue(new Vector2Int(x, z), out var fields))
                    foreach (var field in fields)
                        if (Mathf.Abs(field.position.x - point.x) <= field.size.x * 0.5f &&
                            Mathf.Abs(field.position.z - point.y) <= field.size.z * 0.5f) return true;
            return false;
        }

        static float DistanceInside(Vector2 p, MapDistrict d) =>
            Mathf.Min(Mathf.Min(p.x - d.minX, d.maxX - p.x), Mathf.Min(p.y - d.minZ, d.maxZ - p.y));

        Vector2 Sample(float x, float z, out int index)
        {
            float gx = Mathf.Clamp((x - _map.mapOriginX) / _step, 0f, _cells);
            float gz = Mathf.Clamp((z - _map.mapOriginZ) / _step, 0f, _cells);
            int ix = Mathf.Min(Mathf.FloorToInt(gx), _cells - 1);
            int iz = Mathf.Min(Mathf.FloorToInt(gz), _cells - 1);
            index = Index(ix, iz);
            return new Vector2(gx - ix, gz - iz);
        }

        public float Height(float x, float z)
        {
            var t = Sample(x, z, out int a);
            int row = _cells + 1;
            return t.y >= t.x
                ? (1f - t.y) * _heights[a] + (t.y - t.x) * _heights[a + row] + t.x * _heights[a + row + 1]
                : (1f - t.x) * _heights[a] + (t.x - t.y) * _heights[a + 1] + t.y * _heights[a + row + 1];
        }

        internal bool InTownCenter(Vector2 p) => Mathf.Abs(p.x) < 75f && Mathf.Abs(p.y) < 65f;

        /// <summary>Im ganzen Umkreis weder Straße noch Grundstück: spart die teure Prüfung je Punkt.</summary>
        internal bool OpenLand(Vector2 p, float radius) =>
            _lots.RoadClearance(p) > radius + 5.5f && _lots.ReservedClearance(p) > radius + 4f;

        /// <summary>Wie dicht hier Gras steht (0 bis 1). Straßen, Wege, Felder, Ufer und Grundstücke bleiben frei.</summary>
        internal float GrassAmount(Vector2 p, bool open)
        {
            if (!_map.Contains(p.x, p.y) || OnField(p) || _map.InHandmade(p.x, p.y, 0f) && !InTownCenter(p)) return 0f;
            float amount = open ? 1f : Fade(_lots.RoadClearance(p), 3.4f, 5.5f);
            if (!open && amount > 0f) amount *= Fade(_lots.ReservedClearance(p), 1.5f, 4f);
            if (_map.river != null && _map.river.maxX > _map.river.minX) amount *= Fade(_map.river.BankDistance(p.x, p.y), 3f, 9f);
            var color = GrassColor(p);
            return amount * Mathf.InverseLerp(-0.06f, 0.03f, color.g - Mathf.Max(color.r, color.b));
        }

        /// <summary>Bodenfarbe ohne Schattierung. Im Ortskern liegt die eigene Wiese aus der Szene.</summary>
        internal Color GrassColor(Vector2 p)
        {
            if (InTownCenter(p)) return TownMeadow;
            var t = Sample(p.x, p.y, out int a);
            int row = _cells + 1;
            return Color.Lerp(Color.Lerp(_colors[a], _colors[a + 1], t.x), Color.Lerp(_colors[a + row], _colors[a + row + 1], t.x), t.y);
        }

        public Vector3 RecoverSavedPosition(Vector3 position)
        {
            if (!_map.Contains(position.x, position.z)) return position;
            var point = new Vector2(position.x, position.z);
            if (_map.InRiver(position.x, position.z, 1.5f) && _lots.RoadClearance(point) > 2f)
            {
                var banks = _map.river.BoundsAt(position.z);
                position.x = position.x < (banks.x + banks.y) * 0.5f ? banks.x - 3f : banks.y + 3f;
            }

            float ground = Height(position.x, position.z);
            if (ground > 0.02f && position.y < ground + 0.04f) position.y = ground + 0.04f;
            return position;
        }

        public Color MapColor(float x, float z)
        {
            if (_map.InRiver(x, z, 0f))
                return Color.Lerp(Water, new Color32(91, 126, 112, 255), 0.7f * (1f - Fade(-_map.river.BankDistance(x, z), 0f, 20f)));

            var t = Sample(x, z, out int a);
            int row = _cells + 1;
            var color = Color.Lerp(Color.Lerp(_colors[a], _colors[a + 1], t.x),
                Color.Lerp(_colors[a + row], _colors[a + row + 1], t.x), t.y);
            float shade = Mathf.Clamp((Height(x + 9f, z - 11f) - Height(x - 9f, z + 11f)) * 0.035f, -0.32f, 0.22f);
            float elevation = Height(x, z);
            float contour = elevation > 5f && Mathf.Repeat(elevation, 10f) < 0.58f ? 0.11f : 0f;
            return color * (1.03f + shade - contour);
        }

        public void Build(Transform world, Transform parent, TrafficDatabase traffic)
        {
            var shader = Resources.Load<Shader>("Grafik/Boden");
            if (world == null || shader == null) return;
            var oldGround = world.Find("Karte");
            if (oldGround == null) return;

            var land = Material(shader, "Wiese und Kalkstein", Color.white, 0f);
            for (int z = 0; z < _cells; z += CellsPerTile)
            for (int x = 0; x < _cells; x += CellsPerTile)
                BuildGroundChunk(parent, land, x, z);
            foreach (var renderer in oldGround.GetComponentsInChildren<Renderer>())
                renderer.enabled = false;

            var pavement = Material(shader, "Gehwegplatten", new Color32(166, 157, 140, 255), 1f);
            var asphalt = Material(shader, "Asphalt mit Splitt", new Color32(58, 60, 59, 255), 2f);
            var verge = Material(shader, "Wiese im Ortskern", TownMeadow, 2f);
            var curbs = new MeshBuilder();
            var walks = new List<Transform>();
            foreach (var renderer in world.GetComponentsInChildren<MeshRenderer>())
            {
                if (renderer.name.StartsWith("Gehweg "))
                {
                    renderer.sharedMaterial = pavement;
                    walks.Add(renderer.transform);
                }
                else if (renderer.sharedMaterial != null && renderer.sharedMaterial.name == "Asphalt")
                    renderer.sharedMaterial = asphalt;
                else if (renderer.name == "Boden Prototyp")
                    renderer.sharedMaterial = verge;
            }

            foreach (var walk in walks) AddCurb(curbs, walk, walks);
            if (curbs.VertexCount > 0)
                AddMesh(parent, curbs.ToMesh("Bordsteine"), WorldMaterials.Get(new Color32(153, 145, 128, 255)), false);
            var footpaths = new MeshBuilder();
            foreach (var path in Haus27.Paths)
                LowPoly.Box(footpaths, new Vector3(path.center.x, -0.02f, path.center.y), new Vector3(path.width, 0.04f, path.height));
            AddMesh(parent, footpaths.ToMesh("Fußwege am Haus 27"), pavement, false);
            var access = new MeshBuilder();
            foreach (var road in Haus27.Roads)
                LowPoly.Box(access, new Vector3(road.center.x, -0.005f, road.center.y), new Vector3(road.width, 0.04f, road.height));
            AddMesh(parent, access.ToMesh("Zufahrt Haus 27"), asphalt, false);
            var bays = new MeshBuilder();
            for (float x = 156f; x <= 196f; x += 3.2f)
                LowPoly.Box(bays, new Vector3(x, 0.02f, -89.4f), new Vector3(0.14f, 0.04f, 4.8f));
            AddMesh(parent, bays.ToMesh("Parkplätze Haus 27"), WorldMaterials.Get(new Color32(228, 226, 216, 255)), false);
            var bridge = System.Array.Find(traffic.edges, edge => edge.id == WorldStreamer.GovernmentBridgeId);
            var bridgeFrom = Vector3.zero;
            var bridgeTo = Vector3.zero;
            if (bridge != null)
            {
                var a = System.Array.Find(traffic.nodes, n => n.id == bridge.from);
                var b = System.Array.Find(traffic.nodes, n => n.id == bridge.to);
                bridgeFrom = new Vector3(a.x, 0f, a.z);
                bridgeTo = new Vector3(b.x, 0f, b.z);
                BuildGovernmentBridge(parent, asphalt, bridgeFrom, bridgeTo, bridge.width);
            }
            BuildRiver(world, bridgeFrom, bridgeTo, bridge?.width ?? 0f);
            // Keep the outside corners of the buildings clear of the pedestrian ring.
            foreach (var name in new[] { "Haus 4", "Haus 9", "Haus 10" })
            {
                var house = world.Find(name);
                if (house == null) continue;
                var point = house.position;
                point.z = name == "Haus 4" ? Mathf.Max(point.z,8.2f) : Mathf.Min(point.z,-31.6f);
                house.position = point;
            }
            RoundaboutWalk.Build(parent, _assets);
            if (world.Find("Industriehafen/Kai") != null)
            {
                new HarborGantry().Build(parent, _assets, 36f, 1, -8f);
                new HarborGantry().Build(parent, _assets, 53f, 2, 6f);
            }
            AlmaniStation.OpenGround(world);
            new AlmaniStation().Build(parent, _assets);
        }

        Material Material(Shader shader, string name, Color color, float surface)
        {
            var material = new Material(shader) { name = name, color = color };
            material.SetFloat("_Surface", surface);
            _assets.Add(material);
            return material;
        }

        void BuildGroundChunk(Transform parent, Material material, int startX, int startZ)
        {
            int nx = Mathf.Min(CellsPerTile, _cells - startX);
            int nz = Mathf.Min(CellsPerTile, _cells - startZ);
            int stride = nx + 1;
            var positions = new Vector3[stride * (nz + 1)];
            var normals = new Vector3[positions.Length];
            var colors = new Color[positions.Length];
            var triangles = new int[nx * nz * 6];
            bool raised = false;
            for (int z = 0; z <= nz; z++)
            for (int x = 0; x <= nx; x++)
            {
                int i = z * stride + x;
                int gx = startX + x, gz = startZ + z;
                int sample = Index(gx, gz);
                Vector2 p = Point(gx, gz);
                float y = _heights[sample];
                raised |= y > 0.02f;
                float riverbed = _map.river != null && _map.river.maxX > _map.river.minX
                    ? 1.7f * Fade(-_map.river.BankDistance(p.x, p.y), 0f, 9f) : 0f;
                positions[i] = new Vector3(p.x, y + SurfaceOffset - riverbed, p.y);
                normals[i] = Normal(gx, gz);
                colors[i] = _colors[sample];
                if (x == nx || z == nz) continue;
                // The prototype slab covers the surrounding cells up to the stairwell.
                if (AlmaniStation.Opening.Overlaps(new Rect(p.x, p.y, _step, _step))) continue;
                int t = (z * nx + x) * 6;
                triangles[t] = i;
                triangles[t + 1] = i + stride;
                triangles[t + 2] = i + stride + 1;
                triangles[t + 3] = i;
                triangles[t + 4] = i + stride + 1;
                triangles[t + 5] = i + 1;
            }
            var mesh = new Mesh { name = $"Gelände {startX}/{startZ}" };
            mesh.vertices = positions;
            mesh.normals = normals;
            mesh.colors = colors;
            mesh.triangles = triangles;
            var ground = AddMesh(parent, mesh, material, false);
            ground.GetComponent<MeshRenderer>().shadowCastingMode = ShadowCastingMode.Off;
            if (!raised) return;

            // Flat ground is carried by the continuous slab at y = 0. Terrain edges must stay
            // below it, otherwise cars get stuck on the 1 mm step between two tiles.
            for (int i = 0; i < positions.Length; i++)
                if (positions[i].y <= SurfaceOffset) positions[i].y = Mathf.Min(positions[i].y, -0.1f);
            var collision = new Mesh { name = mesh.name + " Kollision", vertices = positions, triangles = triangles };
            ground.AddComponent<MeshCollider>().sharedMesh = collision;
            _assets.Add(collision);
        }

        void AddCurb(MeshBuilder curb, Transform walk, List<Transform> walks)
        {
            var size = walk.lossyScale;
            Vector3 center = walk.position;
            Vector3 side = walk.right;
            float clearance = _lots.RoadClearance(new Vector2(center.x + side.x, center.z + side.z));
            float otherSide = _lots.RoadClearance(new Vector2(center.x - side.x, center.z - side.z));
            if (otherSide > clearance) side = -side;
            center += side * (size.x * 0.5f - 0.06f);
            center.y += size.y * 0.5f - 0.03f;
            float yaw = walk.eulerAngles.y;
            for (float z = -size.z * 0.5f + 1.5f; z < size.z * 0.5f - 1.5f; z += 1.5f)
            {
                Vector3 p = center + walk.forward * z;
                if (RoundaboutWalk.CoversCurb(p)) continue;
                if (_lots.RoadClearance(new Vector2(p.x, p.z)) < 1.05f) continue;
                bool covered = false;
                foreach (var other in walks)
                {
                    if (other == walk) continue;
                    var q = other.InverseTransformPoint(p);
                    if (Mathf.Abs(q.x) < 0.44f && Mathf.Abs(q.z) < 0.495f) { covered = true; break; }
                }
                if (covered) continue;
                LowPoly.Box(curb, p, new Vector3(0.18f, 0.12f, 1.47f), yaw);
            }
        }

        void BuildGovernmentBridge(Transform parent, Material asphalt, Vector3 start, Vector3 end, float width)
        {
            var root = new GameObject("Schanzendorfer Rheinbrücke").transform;
            root.SetParent(parent, false);
            var delta = end - start;
            var direction = delta.normalized;
            var side = Vector3.Cross(Vector3.up, direction);
            var rotation = Quaternion.LookRotation(direction);
            // Ohne Collider: Der Boden trägt auch hier, und an der Kante des Decks blieben Autos hängen.
            var deck = VehicleFactory.Prop(root, "Fahrbahn", PrimitiveType.Cube, (start + end) * .5f - Vector3.up * .19f,
                new Vector3(width, .43f, delta.magnitude + 2f), Color.gray);
            deck.transform.rotation = rotation;
            deck.GetComponent<Renderer>().sharedMaterial = asphalt;

            var markings = new MeshBuilder();
            float yaw = rotation.eulerAngles.y;
            for (float d = 8f; d < delta.magnitude - 8f; d += 16f)
                LowPoly.Box(markings, start + direction * d + Vector3.up * .027f, new Vector3(.13f, .002f, 4f), yaw);
            foreach (float sign in new[] { -1f, 1f })
                LowPoly.Box(markings, (start + end) * .5f + side * (sign * (width * .5f - .24f)) + Vector3.up * .027f,
                    new Vector3(.13f, .002f, delta.magnitude - 8f), yaw);
            AddMesh(root, markings.ToMesh("Brückenmarkierungen"), WorldMaterials.Get(Color.white), false);

            bool OverRiver(float t)
            {
                var p = Vector3.Lerp(start, end, t);
                return _map.river.BankDistance(p.x, p.z) < 9f;
            }

            float first = 1f, last = 0f;
            for (int i = 0; i <= 160; i++)
            {
                float t = i / 160f;
                if (!OverRiver(t)) continue;
                first = Mathf.Min(first, t);
                last = t;
            }
            if (last <= first) return;

            var rails = new MeshBuilder();
            var span = (last - first) * delta.magnitude;
            var mid = Vector3.Lerp(start, end, (first + last) * .5f);
            var steel = new Color32(105, 117, 121, 255);
            foreach (float sign in new[] { -1f, 1f })
            {
                var offset = sign * side * (width * .5f - .25f);
                var barrier = VehicleFactory.Prop(root, "Brückenbrüstung", PrimitiveType.Cube,
                    mid + offset + Vector3.up * .34f, new Vector3(.35f, .64f, span), steel, keepCollider: true);
                barrier.transform.rotation = rotation;
                LowPoly.Box(rails, mid + offset + Vector3.up * .95f, new Vector3(.16f, .16f, span), yaw);
                for (float d = 2f; d < span; d += 4f)
                    LowPoly.Box(rails, Vector3.Lerp(start, end, first) + direction * d + offset + Vector3.up * .66f,
                        new Vector3(.14f, .38f, .14f), yaw);
            }
            AddMesh(root, rails.ToMesh("Brückengeländer"), WorldMaterials.Get(steel), false);
            for (float d = 25f; d < span; d += 42f)
                VehicleFactory.Prop(root, "Brückenpfeiler", PrimitiveType.Cube,
                    Vector3.Lerp(start, end, first) + direction * d - Vector3.up * .92f,
                    new Vector3(3.0f, 1.8f, 3f), steel);
        }

        void BuildRiver(Transform world, Vector3 bridgeFrom, Vector3 bridgeTo, float bridgeWidth)
        {
            var river = _map.river;
            if (river == null || river.maxX <= river.minX) return;
            var root = world.Find(river.name);
            var oldWater = root == null ? null : root.Find("Wasser");
            if (oldWater == null) return;

            var ribbon = new MeshBuilder();
            float zMin = _map.mapOriginZ;
            float zMax = zMin + _map.mapSize;
            for (float z = zMin; z < zMax; z += 10f)
            {
                float end = Mathf.Min(z + 10f, zMax);
                var a = RiverPoint(river, z, -1f);
                var b = RiverPoint(river, z, 1f);
                var c = RiverPoint(river, end, 1f);
                var d = RiverPoint(river, end, -1f);
                Vector2 UV(Vector3 p) => new Vector2(p.x, p.z) / 14f;
                ribbon.Quad(a, b, c, d, UV(a), UV(b), UV(c), UV(d));
            }

            var water = AddMesh(root, ribbon.ToMesh("Rhein mit Flussschleifen"), WorldMaterials.Get(Water), false);
            water.GetComponent<MeshRenderer>().shadowCastingMode = ShadowCastingMode.Off;
            water.AddComponent<WaterSurface>().worldUvs = true;
            oldWater.gameObject.SetActive(false);

            var banks = new List<Transform>();
            foreach (Transform child in root)
                if (child.name == "Ufermauer") banks.Add(child);
            foreach (var bank in banks)
            {
                var oldSize = bank.lossyScale;
                float side = bank.position.x < (river.minX + river.maxX) * 0.5f ? -1f : 1f;
                float start = bank.position.z - oldSize.z * 0.5f;
                float finish = bank.position.z + oldSize.z * 0.5f;
                var stone = bank.GetComponent<Renderer>().sharedMaterial;
                var mesh = new MeshBuilder();
                const float bankStep = 6f;
                var bridgeDirection = (bridgeTo - bridgeFrom).normalized;
                var bridgeNormal = Vector3.Cross(Vector3.up, bridgeDirection);
                for (float z = start; z < finish; z += bankStep)
                {
                    var a = RiverPoint(river, z, side);
                    var b = RiverPoint(river, Mathf.Min(z + bankStep, finish), side);
                    if (bridgeWidth > 0f)
                    {
                        var center = (a + b) * .5f - bridgeFrom;
                        float along = Vector3.Dot(center, bridgeDirection);
                        float across = Mathf.Abs(Vector3.Dot(center, bridgeNormal));
                        if (along > 0f && along < Vector3.Distance(bridgeFrom, bridgeTo) &&
                            across < bridgeWidth * .5f + bankStep * .55f) continue;
                    }
                    Vector3 delta = b - a;
                    float yaw = Mathf.Atan2(delta.x, delta.z) * Mathf.Rad2Deg;
                    LowPoly.Box(mesh, (a + b) * 0.5f, new Vector3(oldSize.x, oldSize.y, delta.magnitude + oldSize.x * 0.3f), yaw);
                }
                if (mesh.VertexCount > 0) AddMesh(root, mesh.ToMesh("Rhein-Uferkante"), stone, true);
                bank.gameObject.SetActive(false);
            }
        }

        static Vector3 RiverPoint(MapRiver river, float z, float side)
        {
            Vector2 bounds = river.BoundsAt(z);
            return new Vector3(side < 0f ? bounds.x : bounds.y, 0.007f, z);
        }

        public System.Collections.IEnumerator BuildVegetation(Vector2Int tile, System.Func<float, float, bool> isBuilding, Transform parent, List<Mesh> owned)
        {
            var rect = _map.TileRect(tile);
            var rng = new System.Random(unchecked(_map.seed * 397 ^ tile.x * 9209 ^ tile.y * 3779));
            var grass = new MeshBuilder();
            var reed = new MeshBuilder();
            var rocks = new MeshBuilder();
            var shrubs = new MeshBuilder();
            var dryGrass = new MeshBuilder();
            var scree = new MeshBuilder();
            var screeRandom = new System.Random(unchecked(tile.x * 6737 + tile.y * 3571));
            var crowns = new MeshBuilder();
            var trunks = new MeshBuilder();
            var tallGrass = new MeshBuilder();
            var blossomYellow = new MeshBuilder();
            var blossomWhite = new MeshBuilder();
            var shrubTips = new MeshBuilder();
            var detailRandom = new System.Random(unchecked(_map.seed ^ tile.x * 7411 ^ tile.y * 5843));
            bool placeHare = (tile.x + 2 * tile.y) % 4 == 0;
            int rows = 0;
            for (float z = rect.yMin + 1f; z < rect.yMax - 2f; z += 3.8f, rows++)
            {
                if (rows > 0 && rows % 8 == 0) yield return null;
                for (float x = rect.xMin + 1f; x < rect.xMax - 2f; x += 3.8f)
                {
                    var p = new Vector2(x + (float)rng.NextDouble() * 2.8f, z + (float)rng.NextDouble() * 2.8f);
                    if (!_map.Contains(p.x, p.y)) continue;
                    float shore = _map.river != null && _map.river.maxX > _map.river.minX
                        ? _map.river.BankDistance(p.x, p.y) : 100f;
                    if (shore < 1.8f) continue;

                    float growth = Mathf.PerlinNoise(p.x * 0.071f + 32f, p.y * 0.068f + 16f);
                    var district = _map.DistrictAt(p.x, p.y);
                    bool center = Mathf.Abs(p.x) < 75f && Mathf.Abs(p.y) < 65f;
                    float threshold = shore < 18f ? 0.40f : center ? 0.42f : district == null ? 0.48f : 0.57f;
                    if (growth < threshold || _lots.RoadClearance(p) < 3.8f ||
                        _lots.ReservedClearance(p) < 2.5f || isBuilding(p.x, p.y) || OnField(p)) continue;

                    var at = new Vector3(p.x, Height(p.x, p.y) - 0.03f, p.y);
                    if (_map.InHandmade(p.x, p.y, 0f) &&
                        (!center || Physics.CheckSphere(at + Vector3.up * 0.55f, 0.48f, Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore)))
                        continue;
                    if (shore < 10f)
                        Tuft(reed, at, rng, 0.92f, 0.085f);
                    else if (at.y > 19f && rng.NextDouble() < 0.065)
                    {
                        LowPoly.Blob(rocks, at + Vector3.up * 0.22f, new Vector3(0.9f, 0.62f, 0.68f), rng);
                        for (int stone = 0; stone < 3; stone++)
                        {
                            float sx = p.x + (float)screeRandom.NextDouble() * 1.4f - 0.7f;
                            float sz = p.y + (float)screeRandom.NextDouble() * 1.4f - 0.7f;
                            var basePoint = new Vector3(sx, Height(sx, sz) + 0.04f, sz);
                            LowPoly.Blob(scree, basePoint, new Vector3(0.28f, 0.13f, 0.20f), screeRandom, 0.23f);
                        }
                    }
                    else
                    {
                        bool dry = at.y > 9f && growth < 0.61f;
                        Tuft(dry ? dryGrass : grass, at, rng, dry ? 0.55f : 0.42f, 0.17f);
                        if (growth > 0.68f && rng.NextDouble() < 0.09)
                            LowPoly.Blob(shrubs, at + Vector3.up * 0.34f, new Vector3(0.68f, 0.51f, 0.56f), rng);
                        if (!dry && detailRandom.NextDouble() < 0.16)
                        {
                            Tuft(tallGrass, at, detailRandom, 0.64f, 0.12f);
                            var flowers = detailRandom.NextDouble() < 0.56 ? blossomWhite : blossomYellow;
                            for (int flower = 0; flower < 3; flower++)
                            {
                                float offset = (flower - 1) * 0.17f;
                                float height = 0.28f + (float)detailRandom.NextDouble() * 0.22f;
                                var stem = at + new Vector3(offset, 0f, offset * offset * 4f);
                                LowPoly.Cylinder(tallGrass, stem, 0.016f, height, 3);
                                LowPoly.Blob(flowers, stem + Vector3.up * height, new Vector3(0.081f, 0.05f, 0.081f), detailRandom);
                            }
                        }
                        if (growth > 0.64f && detailRandom.NextDouble() < 0.05)
                        {
                            LowPoly.Blob(shrubs, at + Vector3.up * 0.30f, new Vector3(0.79f, 0.46f, 0.68f), detailRandom);
                            LowPoly.Blob(shrubTips, at + new Vector3(-0.25f, 0.66f, 0.12f), new Vector3(0.41f, 0.38f, 0.45f), detailRandom);
                            LowPoly.Blob(shrubTips, at + new Vector3(0.32f, 0.54f, -0.12f), new Vector3(0.50f, 0.32f, 0.43f), detailRandom);
                        }
                        if (placeHare && district == null && shore > 14f && at.y > 1f && at.y < 38f &&
                            p.x > rect.xMin + 30f && p.x < rect.xMax - 30f && p.y > rect.yMin + 30f &&
                            _lots.RoadClearance(p) > 10f && _lots.ReservedClearance(p) > 10f &&
                            !isBuilding(p.x + 1.8f, p.y) && !isBuilding(p.x + 3.6f, p.y))
                        {
                            var start = new Vector3(p.x, 0.01f, p.y);
                            WorldLife.AddAnimal(parent, start, start + Vector3.right * 3.6f, true, p.x + p.y, this);
                            placeHare = false;
                        }
                        if (at.y > 10f && growth > 0.59f && rng.NextDouble() < 0.032)
                        {
                            float h = 2.5f + (float)rng.NextDouble() * 2.3f;
                            LowPoly.Cylinder(trunks, at, 0.10f, h * 0.53f, 7);
                            LowPoly.Cone(crowns, at + Vector3.up * (h * 0.25f), h * 0.22f, h * 0.56f, 7);
                            LowPoly.Cone(crowns, at + Vector3.up * (h * 0.53f), h * 0.15f, h * 0.47f, 7);
                        }
                    }
                }
            }

            void Emit(MeshBuilder builder, string name, Color color)
            {
                if (builder.VertexCount == 0) return;
                var mesh = builder.ToMesh(name);
                var obj = new GameObject(name, typeof(MeshFilter), typeof(MeshRenderer));
                obj.transform.SetParent(parent, false);
                obj.GetComponent<MeshFilter>().sharedMesh = mesh;
                var renderer = obj.GetComponent<MeshRenderer>();
                renderer.sharedMaterial = WorldMaterials.Get(color);
                renderer.shadowCastingMode = ShadowCastingMode.Off;
                owned.Add(mesh);
            }
            yield return null;
            Emit(grass, "Grasbüschel", new Color32(103, 128, 62, 255));
            Emit(reed, "Schilf", new Color32(128, 137, 79, 255));
            Emit(rocks, "Kalksteinbrocken", Limestone);
            Emit(shrubs, "Bodendecker", Woodland);
            Emit(dryGrass, "Trockenes Hanggras", new Color32(153, 135, 80, 255));
            Emit(scree, "Hangschotter", new Color32(130, 123, 108, 255));
            yield return null;
            Emit(crowns, "Junge Kiefern", new Color32(55, 85, 49, 255));
            Emit(trunks, "Kiefernstämme", new Color32(102, 78, 57, 255));
            Emit(tallGrass, "Rispen und Blütenstiele", new Color32(97, 122, 59, 255));
            Emit(blossomYellow, "Gelbe Wildblumen", new Color32(238, 186, 63, 255));
            Emit(blossomWhite, "Weiße Wildblumen", new Color32(244, 229, 207, 255));
            Emit(shrubTips, "Junges Strauchlaub", new Color32(106, 135, 68, 255));
        }

        static void Tuft(MeshBuilder mesh, Vector3 at, System.Random rng, float height, float width)
        {
            float phase = (float)rng.NextDouble() * Mathf.PI * 2f;
            for (int i = 0; i < 4; i++)
            {
                float angle = phase + i * Mathf.PI * 0.5f;
                var dir = new Vector3(Mathf.Cos(angle), 0f, Mathf.Sin(angle));
                var basePoint = at + dir * (0.03f + i * 0.021f);
                var side = new Vector3(dir.z, 0f, -dir.x) * (width * 0.5f);
                var tip = basePoint + dir * (height * 0.28f) + Vector3.up * (height * (0.65f + (float)rng.NextDouble() * 0.65f));
                mesh.Triangle(basePoint - side, basePoint + side, tip);
                mesh.Triangle(basePoint + side, basePoint - side, tip);
            }
        }

        GameObject AddMesh(Transform parent, Mesh mesh, Material material, bool collision)
        {
            var obj = new GameObject(mesh.name, typeof(MeshFilter), typeof(MeshRenderer));
            obj.transform.SetParent(parent, false);
            obj.GetComponent<MeshFilter>().sharedMesh = mesh;
            obj.GetComponent<MeshRenderer>().sharedMaterial = material;
            if (collision) obj.AddComponent<MeshCollider>().sharedMesh = mesh;
            _assets.Add(mesh);
            return obj;
        }

        public void Dispose()
        {
            foreach (var asset in _assets) UnityEngine.Object.Destroy(asset);
            _assets.Clear();
        }
    }
}
