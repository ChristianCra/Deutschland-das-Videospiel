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
            /// <summary>Erzeugter Inhalt, damit Details beim Hochstufen nicht neu gewürfelt werden müssen.</summary>
            public TileGenerator.TileContent content;
            /// <summary>Zusammengefasste Detail-Meshes, werden beim Herabstufen zerstört.</summary>
            public readonly List<Mesh> detailMeshes = new List<Mesh>();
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
            var reserviert = BesitzFlaechen(gm.Database.Wirtschaft);
            // Werkstätten, Haltestellen, Läden, Pfandflaschen (stadt.json) und Tankstellen brauchen auch Platz.
            if (gm.Database.Stadt != null) reserviert.AddRange(gm.Database.Stadt.Footprints());
            foreach (var g in gm.Database.Traffic.gasStations) reserviert.Add(new Rect(g.x - 13f, g.z - 13f, 26f, 26f));
            foreach (var p in gm.Database.Traffic.parkedVehicles) reserviert.Add(new Rect(p.x - 4f, p.z - 4f, 8f, 8f));
            _generator = new TileGenerator(_map, gm.Database.Traffic, gm.Database.Content, reserviert, gm.Database.Grafik);
            AssetPacks.Init(gm.Database.Grafik);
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

            // Häuser mit Fassaden und Dächern, pro Material zu einem Mesh zusammengefasst: wenige Draw Calls, auch bei hunderten Häusern.
            CityMesher.Buildings(content, _map, StyleColor, tile.root.transform, tile.colliders);

            // Wahrzeichen dieser Kachel. Ihre Collider sind ebenfalls nur voll geladen aktiv.
            if (_landmarksByTile.TryGetValue(coord, out var landmarks))
                foreach (var l in landmarks) BuildLandmark(l, tile.root.transform, tile);

            // Details (Bäume, Container) werden beim Hochstufen erzeugt und hier zwischengespeichert.
            tile.content = content;
            return tile;
        }

        void Upgrade(Tile tile)
        {
            foreach (var c in tile.colliders) if (c != null) c.enabled = true;
            foreach (var a in tile.root.GetComponentsInChildren<AreaTrigger>(true)) a.gameObject.SetActive(true);

            tile.details = CityMesher.Details(tile.content.details, StyleColor, tile.root.transform, tile.detailMeshes);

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
            DestroyDetails(tile);
            UnloadScene(tile);
            tile.state = TileState.Lod;
        }

        static void DestroyDetails(Tile tile)
        {
            if (tile.details != null) Destroy(tile.details);
            tile.details = null;
            foreach (var m in tile.detailMeshes) if (m != null) Destroy(m);
            tile.detailMeshes.Clear();
        }

        void Unload(Tile tile)
        {
            UnloadScene(tile);
            DestroyDetails(tile);
            foreach (var mf in tile.root.GetComponentsInChildren<MeshFilter>(true))
                if (mf.sharedMesh != null && mf.sharedMesh.name.StartsWith(CityMesher.BuildingMeshPrefix)) Destroy(mf.sharedMesh);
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
}
