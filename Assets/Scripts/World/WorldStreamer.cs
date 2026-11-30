using System.Collections.Generic;
using Deutschland.Core;
using Deutschland.Data;
using Deutschland.Player;
using Deutschland.Vehicles;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace Deutschland.World
{
    /// <summary>
    /// Kachel-Streaming für die 4 × 4 km Karte (Phase 4).
    /// Um den Spieler herum sind Kacheln voll geladen (Collider, Bäume, Container, Zonen),
    /// weiter weg stehen nur die Häuser als ein zusammengefasstes Modell pro Farbe (LOD),
    /// noch weiter weg wird entladen. Der Boden, die Straßen und der Rhein liegen fest in der Szene.
    ///
    /// Handgebaute Inhalte: Gibt es in den Build Settings eine Szene "Kachel_{x}_{z}",
    /// wird sie beim vollen Laden der Kachel additiv dazugeladen.
    /// </summary>
    public class WorldStreamer : MonoBehaviour
    {
        public static WorldStreamer Instance { get; private set; }

        enum TileState { None, Lod, Full }

        class Tile
        {
            public Vector2Int coord;
            public TileState state;
            public GameObject root;
            public GameObject details;
            public readonly List<Collider> colliders = new List<Collider>();
            public bool sceneLoaded;
        }

        MapDatabase _map;
        TileGenerator _generator;
        readonly Dictionary<Vector2Int, Tile> _tiles = new Dictionary<Vector2Int, Tile>();
        readonly Dictionary<Vector2Int, List<LandmarkData>> _landmarksByTile = new Dictionary<Vector2Int, List<LandmarkData>>();
        Transform _root;
        Vector2Int _center = new Vector2Int(int.MinValue, int.MinValue);
        float _nextCheck;
        readonly List<(Vector2Int coord, TileState want)> _queue = new List<(Vector2Int, TileState)>();

        /// <summary>Anzahl Kacheln je Zustand, für Debug-Anzeigen.</summary>
        public int LoadedTiles => _tiles.Count;
        public MapDatabase Map => _map;

        void Awake()
        {
            if (Instance != null && Instance != this) { Destroy(this); return; }
            Instance = this;
        }

        void OnDestroy()
        {
            if (Instance == this) Instance = null;
        }

        void Start()
        {
            var gm = GameManager.Instance;
            if (gm == null || gm.Database == null)
            {
                Debug.LogError("[WorldStreamer] Kein GameManager gefunden. Die Karte bleibt leer.");
                enabled = false;
                return;
            }
            _map = gm.Database.Map;
            if (_map.tileSize <= 0f || _map.TilesPerSide == 0)
            {
                Debug.LogError("[WorldStreamer] map.json fehlt oder ist leer.");
                enabled = false;
                return;
            }
            _generator = new TileGenerator(_map, gm.Database.Traffic, gm.Database.Content, BesitzFlaechen(gm.Database.Wirtschaft));
            _root = new GameObject("Stadt (gestreamt)").transform;

            // Sehr große Wahrzeichen (Gleise, Rheinpromenade, Hafenbecken) stehen immer,
            // kleine gehören zu der Kachel, in der ihre Mitte liegt.
            var global = new GameObject("Wahrzeichen (immer geladen)").transform;
            global.SetParent(_root, false);
            foreach (var l in _map.landmarks)
            {
                var f = l.Footprint();
                if (f.width > _map.tileSize * 2f || f.height > _map.tileSize * 2f)
                {
                    BuildLandmark(l, global, null);
                    continue;
                }
                var t = _map.TileOf(l.x, l.z);
                if (!_landmarksByTile.TryGetValue(t, out var list)) _landmarksByTile[t] = list = new List<LandmarkData>();
                list.Add(l);
            }
        }

        /// <summary>Grundflächen der kaufbaren Gebäude samt Schild (Phase 6), damit dort keine generierten Häuser stehen.</summary>
        static List<Rect> BesitzFlaechen(WirtschaftDatabase w)
        {
            var list = new List<Rect>();
            if (w == null) return list;
            void Add(BesitzData d)
            {
                float r = Mathf.Max(d.sx, d.sz) * 0.75f + 4f;
                list.Add(new Rect(d.x - r, d.z - r, r * 2f, r * 2f));
            }
            foreach (var i in w.immobilien) Add(i);
            foreach (var u in w.unternehmen) Add(u);
            if (w.gewerbeamt != null) list.Add(new Rect(w.gewerbeamt.x - 2f, w.gewerbeamt.z - 2f, 4f, 4f));
            return list;
        }

        /// <summary>Position, um die gestreamt wird: das Auto, wenn der Spieler fährt.</summary>
        public static Vector3 FocusPosition()
        {
            var driver = PlayerDriver.Instance;
            if (driver != null && driver.Current != null) return driver.Current.transform.position;
            var gm = GameManager.Instance;
            if (gm != null && gm.player != null) return gm.player.transform.position;
            return Camera.main != null ? Camera.main.transform.position : Vector3.zero;
        }

        void Update()
        {
            if (Time.time >= _nextCheck)
            {
                _nextCheck = Time.time + 0.25f;
                var pos = FocusPosition();
                var center = _map.TileOf(pos.x, pos.z);
                if (center != _center)
                {
                    _center = center;
                    Plan();
                }
            }

            int budget = Mathf.Max(1, _map.streaming.tilesPerFrame);
            while (budget > 0 && _queue.Count > 0)
            {
                var job = _queue[0];
                _queue.RemoveAt(0);
                if (Apply(job.coord, job.want)) budget--;
            }
        }

        /// <summary>Wunschzustand aller Kacheln neu berechnen, nach Abstand sortiert (nah zuerst).</summary>
        void Plan()
        {
            var s = _map.streaming;
            _queue.Clear();
            var wanted = new List<(Vector2Int, TileState, int)>();
            for (int dx = -s.lodRadius; dx <= s.lodRadius; dx++)
            for (int dz = -s.lodRadius; dz <= s.lodRadius; dz++)
            {
                var c = new Vector2Int(_center.x + dx, _center.y + dz);
                if (!_map.TileExists(c)) continue;
                int ring = Mathf.Max(Mathf.Abs(dx), Mathf.Abs(dz));
                var want = ring <= s.loadRadius ? TileState.Full : TileState.Lod;
                // Puffer: Eine voll geladene Kachel knapp außerhalb bleibt voll, sonst flackert es an der Grenze.
                if (want == TileState.Lod && ring <= s.loadRadius + Mathf.Max(0, s.unloadExtra)
                    && _tiles.TryGetValue(c, out var existing) && existing.state == TileState.Full)
                    want = TileState.Full;
                wanted.Add((c, want, ring));
            }
            wanted.Sort((a, b) => a.Item3.CompareTo(b.Item3));
            foreach (var w in wanted) _queue.Add((w.Item1, w.Item2));

            // Entladen erst mit Puffer, sonst flackert es an der Kachelgrenze.
            int keep = s.lodRadius + Mathf.Max(0, s.unloadExtra);
            foreach (var kv in _tiles)
            {
                int ring = Mathf.Max(Mathf.Abs(kv.Key.x - _center.x), Mathf.Abs(kv.Key.y - _center.y));
                if (ring > keep) _queue.Add((kv.Key, TileState.None));
                else if (ring > s.lodRadius && kv.Value.state == TileState.Full) _queue.Add((kv.Key, TileState.Lod));
            }
        }

        /// <summary>Gibt true zurück, wenn wirklich etwas gebaut oder abgebaut wurde.</summary>
        bool Apply(Vector2Int coord, TileState want)
        {
            _tiles.TryGetValue(coord, out var tile);
            var have = tile?.state ?? TileState.None;

            if (want == TileState.None)
            {
                if (tile == null) return false;
                Unload(tile);
                return true;
            }
            if (have == want) return false;

            if (tile == null)
            {
                tile = BuildLod(coord);
                _tiles[coord] = tile;
            }
            if (want == TileState.Full && tile.state != TileState.Full) Upgrade(tile);
            else if (want == TileState.Lod && tile.state == TileState.Full) Downgrade(tile);
            return true;
        }

        Tile BuildLod(Vector2Int coord)
        {
            var tile = new Tile { coord = coord, state = TileState.Lod };
            tile.root = new GameObject($"Kachel {coord.x}/{coord.y}");
            tile.root.transform.SetParent(_root, false);
            var content = _generator.Generate(coord);

            // Häuser pro Farbe zu einem Mesh zusammenfassen: wenige Draw Calls, auch bei hunderten Häusern.
            var groups = new Dictionary<Color, List<CombineInstance>>();
            var cube = WorldMaterials.CubeMesh;
            var colliderRoot = new GameObject("Hauswände").transform;
            colliderRoot.SetParent(tile.root.transform, false);
            foreach (var b in content.buildings)
            {
                var color = StyleColor(b.styleId, b.colorIndex);
                if (!groups.TryGetValue(color, out var list)) groups[color] = list = new List<CombineInstance>();
                var c = b.center + Vector3.up * (b.size.y * 0.5f);
                list.Add(new CombineInstance { mesh = cube, transform = Matrix4x4.TRS(c, Quaternion.identity, b.size) });

                // Collider gibt es nur in voll geladenen Kacheln.
                var col = colliderRoot.gameObject.AddComponent<BoxCollider>();
                col.center = c;
                col.size = b.size;
                col.enabled = false;
                tile.colliders.Add(col);
            }
            foreach (var f in content.fields)
            {
                var color = StyleColor(f.styleId, f.colorIndex);
                if (!groups.TryGetValue(color, out var list)) groups[color] = list = new List<CombineInstance>();
                list.Add(new CombineInstance { mesh = cube, transform = Matrix4x4.TRS(f.position + Vector3.up * 0.005f, Quaternion.identity, new Vector3(f.size.x, 0.004f, f.size.z)) });
            }
            foreach (var kv in groups)
            {
                var go = new GameObject("Häuser " + ColorUtility.ToHtmlStringRGB(kv.Key));
                go.transform.SetParent(tile.root.transform, false);
                var mesh = new Mesh { name = go.name };
                if (kv.Value.Count * 24 > 65000) mesh.indexFormat = UnityEngine.Rendering.IndexFormat.UInt32;
                mesh.CombineMeshes(kv.Value.ToArray(), true, true);
                go.AddComponent<MeshFilter>().sharedMesh = mesh;
                go.AddComponent<MeshRenderer>().sharedMaterial = WorldMaterials.Get(kv.Key);
            }

            // Wahrzeichen dieser Kachel. Ihre Collider sind ebenfalls nur voll geladen aktiv.
            if (_landmarksByTile.TryGetValue(coord, out var landmarks))
                foreach (var l in landmarks) BuildLandmark(l, tile.root.transform, tile);

            // Details (Bäume, Container) werden beim Hochstufen erzeugt und hier zwischengespeichert.
            tile.root.AddComponent<TileContentHolder>().content = content;
            return tile;
        }

        void Upgrade(Tile tile)
        {
            foreach (var c in tile.colliders) if (c != null) c.enabled = true;
            foreach (var a in tile.root.GetComponentsInChildren<AreaTrigger>(true)) a.gameObject.SetActive(true);

            var content = tile.root.GetComponent<TileContentHolder>().content;
            tile.details = new GameObject("Details");
            tile.details.transform.SetParent(tile.root.transform, false);
            foreach (var p in content.details)
            {
                if (p.kind == "baum")
                {
                    var stamm = VehicleFactory.Prop(tile.details.transform, "Baumstamm", PrimitiveType.Cylinder, p.position + Vector3.up * (p.size.y * 0.25f), new Vector3(0.4f, p.size.y * 0.25f, 0.4f), Color.white, keepCollider: true);
                    stamm.GetComponent<Renderer>().sharedMaterial = WorldMaterials.Get(new Color(0.36f, 0.25f, 0.16f));
                    var krone = VehicleFactory.Prop(tile.details.transform, "Baumkrone", PrimitiveType.Sphere, p.position + Vector3.up * (p.size.y * 0.7f), new Vector3(p.size.x, p.size.y * 0.6f, p.size.z), Color.white);
                    krone.GetComponent<Renderer>().sharedMaterial = WorldMaterials.Get(new Color(0.24f, 0.45f, 0.2f));
                }
                else if (p.kind == "container")
                {
                    var box = VehicleFactory.Prop(tile.details.transform, "Container", PrimitiveType.Cube, p.position + Vector3.up * (p.size.y * 0.5f), p.size, Color.white, keepCollider: true);
                    box.transform.rotation = Quaternion.Euler(0f, p.rotY, 0f);
                    box.GetComponent<Renderer>().sharedMaterial = WorldMaterials.Get(StyleColor(p.styleId, p.colorIndex));
                }
            }

            string sceneName = $"Kachel_{tile.coord.x}_{tile.coord.y}";
            if (!tile.sceneLoaded && Application.CanStreamedLevelBeLoaded(sceneName))
            {
                SceneManager.LoadSceneAsync(sceneName, LoadSceneMode.Additive);
                tile.sceneLoaded = true;
            }
            tile.state = TileState.Full;
        }

        void Downgrade(Tile tile)
        {
            foreach (var c in tile.colliders) if (c != null) c.enabled = false;
            foreach (var a in tile.root.GetComponentsInChildren<AreaTrigger>(true)) a.gameObject.SetActive(false);
            if (tile.details != null) Destroy(tile.details);
            tile.details = null;
            UnloadScene(tile);
            tile.state = TileState.Lod;
        }

        void Unload(Tile tile)
        {
            UnloadScene(tile);
            foreach (var mf in tile.root.GetComponentsInChildren<MeshFilter>(true))
                if (mf.sharedMesh != null && mf.sharedMesh.name.StartsWith("Häuser")) Destroy(mf.sharedMesh);
            Destroy(tile.root);
            _tiles.Remove(tile.coord);
        }

        void UnloadScene(Tile tile)
        {
            if (!tile.sceneLoaded) return;
            var scene = SceneManager.GetSceneByName($"Kachel_{tile.coord.x}_{tile.coord.y}");
            if (scene.isLoaded) SceneManager.UnloadSceneAsync(scene);
            tile.sceneLoaded = false;
        }

        // ---------- Wahrzeichen ----------

        /// <summary>
        /// Baut ein Wahrzeichen aus seinen Grundformen. Gehört es zu einer Kachel (tile != null),
        /// sind Collider und Zone erst aktiv, wenn die Kachel voll geladen ist.
        /// </summary>
        void BuildLandmark(LandmarkData l, Transform parent, Tile tile)
        {
            var root = new GameObject("Wahrzeichen " + l.name);
            root.transform.SetParent(parent, false);
            root.transform.position = new Vector3(l.x, 0f, l.z);
            root.transform.rotation = Quaternion.Euler(0f, l.rotY, 0f);

            foreach (var p in l.parts)
            {
                var go = GameObject.CreatePrimitive(Shape(p.shape));
                go.name = l.name + " " + p.shape;
                go.transform.SetParent(root.transform, false);
                go.transform.localPosition = new Vector3(p.x, p.y, p.z);
                go.transform.localRotation = Quaternion.Euler(0f, p.rotY, 0f);
                // Unity-Zylinder sind 2 m hoch: Höhe halbieren, damit sy wirklich die Höhe in Metern ist.
                go.transform.localScale = p.shape == "cylinder" || p.shape == "capsule" ? new Vector3(p.sx, p.sy * 0.5f, p.sz) : new Vector3(p.sx, p.sy, p.sz);
                go.GetComponent<Renderer>().sharedMaterial = WorldMaterials.Get(VehicleFactory.ParseColor(p.color, Color.gray));
                var col = go.GetComponent<Collider>();
                if (!p.collider) Destroy(col);
                else if (tile != null)
                {
                    col.enabled = false;
                    tile.colliders.Add(col);
                }
            }

            // Text an einem eigenen, unskalierten Objekt, sonst verzerrt die Skalierung die Schrift.
            if (!string.IsNullOrEmpty(l.label))
            {
                var label = new GameObject("Schild " + l.name);
                label.transform.SetParent(root.transform, false);
                VehicleFactory.Label(label, l.label, l.labelHeight, new Color(1f, 0.95f, 0.8f));
            }

            if (!string.IsNullOrEmpty(l.areaId) && l.areaSx > 0f && l.areaSz > 0f)
            {
                var zone = new GameObject("Zone " + l.areaId);
                zone.transform.SetParent(root.transform, false);
                zone.transform.localPosition = Vector3.up * 2f;
                var box = zone.AddComponent<BoxCollider>();
                box.isTrigger = true;
                box.size = new Vector3(l.areaSx, 6f, l.areaSz);
                var area = zone.AddComponent<AreaTrigger>();
                area.areaId = l.areaId;
                area.displayName = l.name;
                if (tile != null && tile.state != TileState.Full) zone.SetActive(false);
            }
        }

        static PrimitiveType Shape(string shape)
        {
            switch (shape)
            {
                case "cylinder": return PrimitiveType.Cylinder;
                case "sphere": return PrimitiveType.Sphere;
                case "capsule": return PrimitiveType.Capsule;
                default: return PrimitiveType.Cube;
            }
        }

        Color StyleColor(string styleId, int index)
        {
            var style = _map.Style(styleId);
            if (style == null || style.colors.Length == 0) return Color.gray;
            return VehicleFactory.ParseColor(style.colors[Mathf.Abs(index) % style.colors.Length], Color.gray);
        }
    }

    /// <summary>Hält den erzeugten Inhalt einer Kachel, damit Details beim Hochstufen nicht neu gewürfelt werden müssen.</summary>
    public class TileContentHolder : MonoBehaviour
    {
        public TileGenerator.TileContent content;
    }

    /// <summary>Gemeinsame Materialien pro Farbe, damit nicht jedes Haus ein eigenes Material bekommt.</summary>
    public static class WorldMaterials
    {
        static readonly Dictionary<Color, Material> _cache = new Dictionary<Color, Material>();
        static Material _template;
        static Mesh _cube;

        public static Mesh CubeMesh
        {
            get
            {
                if (_cube == null)
                {
                    var go = GameObject.CreatePrimitive(PrimitiveType.Cube);
                    _cube = go.GetComponent<MeshFilter>().sharedMesh;
                    Object.Destroy(go);
                }
                return _cube;
            }
        }

        public static Material Get(Color color)
        {
            if (_cache.TryGetValue(color, out var m) && m != null) return m;
            if (_template == null)
            {
                // Das Standardmaterial der Grundformen nutzt den Shader der aktiven Render-Pipeline.
                var go = GameObject.CreatePrimitive(PrimitiveType.Cube);
                _template = go.GetComponent<Renderer>().sharedMaterial;
                Object.Destroy(go);
            }
            m = new Material(_template) { color = color, name = "Welt " + ColorUtility.ToHtmlStringRGB(color) };
            _cache[color] = m;
            return m;
        }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void ResetStatics()
        {
            _cache.Clear();
            _template = null;
            _cube = null;
        }
    }
}
