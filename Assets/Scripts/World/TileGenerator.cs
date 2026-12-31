using System.Collections.Generic;
using Deutschland.Data;
using UnityEngine;

namespace Deutschland.World
{
    /// <summary>
    /// Erzeugt den Inhalt einer Kachel aus map.json, ohne GameObjects anzulegen.
    /// Gleicher Seed = gleiche Stadt: Jede Parzelle würfelt mit ihrer eigenen Weltkoordinate,
    /// deshalb sieht eine Kachel nach dem Entladen und Neuladen genau gleich aus.
    /// </summary>
    public class TileGenerator
    {
        public struct Building
        {
            public Vector3 center;   // Mitte am Boden
            public Vector3 size;     // Breite, Höhe, Tiefe
            public int colorIndex;
            public string styleId;
        }

        public struct Prop
        {
            /// <summary>"baum", "container", "feld", "laterne", "bank", "muelleimer", "leitpfosten".</summary>
            public string kind;
            public Vector3 position;
            public Vector3 size;
            public float rotY;
            /// <summary>Farbe aus dem Stil, bei Bäumen die Art (0 Laubbaum, 1 Nadelbaum).</summary>
            public int colorIndex;
            public string styleId;
        }

        public class TileContent
        {
            public readonly List<Building> buildings = new List<Building>();
            /// <summary>Felder: flach und billig, stehen auch in entfernten Kacheln.</summary>
            public readonly List<Prop> fields = new List<Prop>();
            /// <summary>Bäume, Container, Laternen, Bänke: nur in voll geladenen Kacheln.</summary>
            public readonly List<Prop> details = new List<Prop>();
            public readonly List<(Vector2 from, Vector2 to)> walks = new List<(Vector2, Vector2)>();
        }

        struct Segment
        {
            public Vector2 a, b;
            public float halfWidth;
            public string roadType;
        }

        readonly MapDatabase _map;
        readonly StrassenDekoData _deko;
        readonly List<Segment> _roads = new List<Segment>();
        readonly List<Rect> _landmarkFootprints = new List<Rect>();

        /// <summary>Abstand zwischen Hauswand und Straßenrand (Gehweg).</summary>
        const float RoadMargin = 5f;
        /// <summary>Abstand zu Wahrzeichen, damit Plätze frei bleiben.</summary>
        const float LandmarkMargin = 15f;

        public TileGenerator(MapDatabase map, TrafficDatabase traffic, ContentDatabase content = null, IEnumerable<Rect> reserved = null, GrafikDatabase grafik = null)
        {
            _map = map;
            _deko = grafik != null ? grafik.strassenDeko : null;
            var nodes = new Dictionary<string, Vector2>();
            if (traffic != null)
            {
                foreach (var n in traffic.nodes) nodes[n.id] = new Vector2(n.x, n.z);
                foreach (var e in traffic.edges)
                    if (nodes.TryGetValue(e.from, out var a) && nodes.TryGetValue(e.to, out var b))
                        _roads.Add(new Segment { a = a, b = b, halfWidth = e.width * 0.5f, roadType = e.roadType });
            }
            foreach (var l in map.landmarks) _landmarkFootprints.Add(l.Footprint());
            // Phase 5: Figuren, Quest-Zonen und Quest-Objekte brauchen Platz (mit demselben Rand wie Wahrzeichen).
            if (content != null)
                foreach (var r in content.Footprints(0f)) _landmarkFootprints.Add(r);
            // Phase 6: kaufbare Gebäude.
            if (reserved != null) _landmarkFootprints.AddRange(reserved);
        }

        public TileContent Generate(Vector2Int tile)
        {
            var content = new TileContent();
            var rect = _map.TileRect(tile);

            // Nur Straßen in der Nähe prüfen, sonst wird die Prüfung pro Parzelle teuer.
            var nearRoads = new List<Segment>();
            var grown = new Rect(rect.xMin - 60f, rect.yMin - 60f, rect.width + 120f, rect.height + 120f);
            foreach (var s in _roads)
            {
                var bounds = Rect.MinMaxRect(Mathf.Min(s.a.x, s.b.x), Mathf.Min(s.a.y, s.b.y), Mathf.Max(s.a.x, s.b.x), Mathf.Max(s.a.y, s.b.y));
                if (bounds.Overlaps(grown)) nearRoads.Add(s);
            }
            var nearLandmarks = new List<Rect>();
            foreach (var f in _landmarkFootprints)
            {
                var g = new Rect(f.xMin - LandmarkMargin, f.yMin - LandmarkMargin, f.width + LandmarkMargin * 2f, f.height + LandmarkMargin * 2f);
                if (g.Overlaps(grown)) nearLandmarks.Add(g);
            }

            // Jeder Bezirk hat sein eigenes Raster. Die Kachel nimmt alle Parzellen, deren Mitte in ihr liegt.
            foreach (var d in _map.districts)
            {
                var style = _map.Style(d.style);
                if (style == null) continue;
                var area = Rect.MinMaxRect(Mathf.Max(rect.xMin, d.minX), Mathf.Max(rect.yMin, d.minZ), Mathf.Min(rect.xMax, d.maxX), Mathf.Min(rect.yMax, d.maxZ));
                if (area.width <= 0f || area.height <= 0f) continue;
                FillArea(content, area, style, nearRoads, nearLandmarks, lot => _map.DistrictAt(lot.x, lot.y) == d);
            }

            // Umland: alles, was in keinem Bezirk liegt.
            var land = _map.Style(_map.landStyle);
            if (land != null)
                FillArea(content, rect, land, nearRoads, nearLandmarks, lot => _map.DistrictAt(lot.x, lot.y) == null);

            // Grafik: Laternen, Bänke und Leitpfosten entlang der Straßen.
            if (_deko != null) AddStreetDeco(content, rect, nearRoads, nearLandmarks);
            AddWalks(content, rect, nearRoads);

            return content;
        }

        void AddWalks(TileContent content, Rect rect, List<Segment> roads)
        {
            foreach (var road in roads)
            {
                if (road.roadType != "innerorts") continue;
                Vector2 line = road.b - road.a;
                float length = line.magnitude;
                float margin = road.halfWidth + 9f;
                if (length < 2f * margin) continue;
                Vector2 direction = line / length;
                Vector2 side = new Vector2(direction.y, -direction.x) * (road.halfWidth + 1.65f);
                int index = 0;
                for (float distance = margin; distance <= length - margin; distance += 36f)
                {
                    Vector2 center = road.a + direction * distance + (index++ % 2 == 0 ? side : -side);
                    if (!rect.Contains(center) || _map.DistrictAt(center.x, center.y) == null) continue;

                    Vector2 step = direction * 2f;
                    Vector2 from = center - 3f * step;
                    Vector2 to = center + 3f * step;
                    bool clear = true;
                    for (int i = 0; i <= 6; i++)
                    {
                        Vector2 point = from + step * i;
                        if (!_map.Contains(point.x, point.y) || _map.InRiver(point.x, point.y, 1f) ||
                            RoadClearance(point) < 0.8f || ReservedClearance(point) < 0.6f)
                        {
                            clear = false;
                            break;
                        }
                    }
                    if (clear) content.walks.Add((from, to));
                }
            }
        }

        /// <summary>
        /// Punkte in festem Abstand entlang jeder Straße, ab dem Anfangsknoten gezählt.
        /// Jede Kachel nimmt nur die Punkte, die in ihr liegen, so gibt es keine Doppelten.
        /// </summary>
        void AddStreetDeco(TileContent content, Rect rect, List<Segment> roads, List<Rect> landmarks)
        {
            foreach (var s in roads)
            {
                Vector2 ab = s.b - s.a;
                float len = ab.magnitude;
                if (len < 1f) continue;
                Vector2 dir = ab / len;
                Vector2 right = new Vector2(dir.y, -dir.x);
                bool lit = _deko.laternenAbstand > 1f && System.Array.IndexOf(_deko.laternenAn, s.roadType) >= 0;
                bool posts = s.roadType == "landstrasse" || s.roadType == "autobahn";
                float spacing = lit ? _deko.laternenAbstand : posts ? 50f : 0f;
                if (spacing <= 0f) continue;
                // Abstand zu den Knoten, damit nichts mitten auf einer Kreuzung steht.
                float margin = s.halfWidth + 4f;

                for (int k = Mathf.CeilToInt(margin / spacing); k * spacing <= len - margin; k++)
                {
                    float sideSign = lit ? (k % 2 == 0 ? 1f : -1f) : 1f;
                    Vector2 along = s.a + dir * (k * spacing);
                    for (int pass = 0; pass < (posts ? 2 : 1); pass++)
                    {
                        if (pass == 1) sideSign = -1f;
                        Vector2 p = along + right * sideSign * (s.halfWidth + (lit ? 1.2f : 0.8f));
                        if (p.x < rect.xMin || p.x >= rect.xMax || p.y < rect.yMin || p.y >= rect.yMax) continue;
                        if (_map.InRiver(p.x, p.y, 2f) || _map.InHandmade(p.x, p.y, 1f)) continue;
                        if (!_map.Contains(p.x, p.y)) continue;
                        if (HitsLandmark(p, 0.5f, landmarks)) continue;

                        Vector2 toRoad = -right * sideSign;
                        float rotY = Mathf.Atan2(toRoad.x, toRoad.y) * Mathf.Rad2Deg;
                        if (!lit)
                        {
                            if (RoadClearance(p) < 0.3f) continue;
                            content.details.Add(new Prop { kind = "leitpfosten", position = new Vector3(p.x, 0f, p.y), size = new Vector3(0.12f, 1f, 0.12f), rotY = rotY });
                            continue;
                        }
                        content.details.Add(new Prop { kind = "laterne", position = new Vector3(p.x, 0f, p.y), size = new Vector3(0.3f, 5.4f, 0.3f), rotY = rotY });

                        var rng = new System.Random(Hash(_map.seed, "deko", Mathf.RoundToInt(p.x), Mathf.RoundToInt(p.y)));
                        if (rng.NextDouble() < _deko.moebelChance)
                        {
                            bool bank = rng.NextDouble() < 0.5;
                            Vector2 q = p + dir * 2.5f + right * sideSign * 0.4f;
                            content.details.Add(new Prop
                            {
                                kind = bank ? "bank" : "muelleimer",
                                position = new Vector3(q.x, 0f, q.y),
                                size = bank ? new Vector3(1.6f, 0.9f, 0.5f) : new Vector3(0.55f, 0.9f, 0.55f),
                                rotY = rotY
                            });
                        }
                    }
                }
            }
        }

        void FillArea(TileContent content, Rect area, BuildingStyle style, List<Segment> roads, List<Rect> landmarks, System.Func<Vector2, bool> belongs)
        {
            float step = Mathf.Max(4f, style.step);
            // Weltweit ausgerichtetes Raster: Parzelle i liegt bei origin + (i + 0,5) · step.
            int ix0 = Mathf.CeilToInt((area.xMin - _map.mapOriginX) / step - 0.5f);
            int ix1 = Mathf.FloorToInt((area.xMax - _map.mapOriginX) / step - 0.5f);
            int iz0 = Mathf.CeilToInt((area.yMin - _map.mapOriginZ) / step - 0.5f);
            int iz1 = Mathf.FloorToInt((area.yMax - _map.mapOriginZ) / step - 0.5f);

            for (int ix = ix0; ix <= ix1; ix++)
            for (int iz = iz0; iz <= iz1; iz++)
            {
                var lot = new Vector2(_map.mapOriginX + (ix + 0.5f) * step, _map.mapOriginZ + (iz + 0.5f) * step);
                // Rand der Kachel: Mitte muss wirklich drin liegen (halboffen), sonst gäbe es Doppelte.
                if (lot.x < area.xMin || lot.x >= area.xMax || lot.y < area.yMin || lot.y >= area.yMax) continue;
                if (!belongs(lot)) continue;

                float half = step * 0.5f;
                if (_map.InHandmade(lot.x, lot.y, half)) continue;
                // Bestehende städtische Parzellen bleiben dieselben, auch wenn der Fluss zurückweicht.
                if (style.HasBuildings && _map.river != null && _map.river.maxX > _map.river.minX &&
                    lot.x >= _map.river.minX - half - 10f && lot.x <= _map.river.maxX + half + 10f) continue;
                if (_map.InRiver(lot.x, lot.y, half + 10f)) continue;
                if (!_map.Contains(lot.x - half, lot.y - half) || !_map.Contains(lot.x + half, lot.y + half)) continue;
                if (HitsLandmark(lot, half, landmarks)) continue;
                if (NearRoad(lot, half, roads)) continue;

                var rng = new System.Random(Hash(_map.seed, style.id, ix, iz));
                bool used = rng.NextDouble() < style.fill;

                if (used && style.HasBuildings)
                {
                    float w = Range(rng, style.minSize, style.maxSize);
                    float dpt = Range(rng, style.minSize, style.maxSize);
                    float h = Range(rng, style.minHeight, style.maxHeight);
                    // Hochhäuser im Finanzviertel und Lagerhallen am Hafen bekommen etwas Streuung nach oben.
                    if (rng.NextDouble() < 0.08) h *= 1.4f;
                    float jx = Range(rng, -(step - w) * 0.5f, (step - w) * 0.5f) * 0.6f;
                    float jz = Range(rng, -(step - dpt) * 0.5f, (step - dpt) * 0.5f) * 0.6f;
                    content.buildings.Add(new Building
                    {
                        center = new Vector3(lot.x + jx, 0f, lot.y + jz),
                        size = new Vector3(w, h, dpt),
                        colorIndex = rng.Next(Mathf.Max(1, style.colors.Length)),
                        styleId = style.id
                    });
                    continue;
                }

                switch (style.props)
                {
                    case "feld":
                        if (used)
                            content.fields.Add(new Prop
                            {
                                kind = "feld",
                                position = new Vector3(lot.x, 0f, lot.y),
                                size = new Vector3(step * 0.85f, 0.04f, step * 0.85f),
                                colorIndex = rng.Next(Mathf.Max(1, style.colors.Length)),
                                styleId = style.id
                            });
                        else if (rng.NextDouble() < 0.5)
                            AddTrees(content, rng, lot, half, 1 + rng.Next(3), style);
                        break;
                    case "baum":
                        AddTrees(content, rng, lot, half, 1 + rng.Next(3), style);
                        break;
                    case "container":
                        int stacks = 1 + rng.Next(3);
                        for (int i = 0; i < stacks; i++)
                        {
                            bool lang = rng.NextDouble() < 0.5;
                            int hoehe = 1 + rng.Next(3);
                            var pos = new Vector3(lot.x + Range(rng, -half * 0.5f, half * 0.5f), 0f, lot.y + Range(rng, -half * 0.5f, half * 0.5f));
                            content.details.Add(new Prop
                            {
                                kind = "container",
                                position = pos,
                                size = new Vector3(2.5f, 2.6f * hoehe, lang ? 12f : 6f),
                                rotY = rng.NextDouble() < 0.5 ? 0f : 90f,
                                colorIndex = rng.Next(Mathf.Max(1, style.colors.Length)),
                                styleId = style.id
                            });
                        }
                        break;
                }
            }
        }

        static void AddTrees(TileContent content, System.Random rng, Vector2 lot, float half, int count, BuildingStyle style)
        {
            for (int i = 0; i < count; i++)
            {
                float h = Range(rng, 5f, 9f);
                var pos = new Vector3(lot.x + Range(rng, -half * 0.6f, half * 0.6f), 0f, lot.y + Range(rng, -half * 0.6f, half * 0.6f));
                bool nadel = rng.NextDouble() < style.nadelbaeume;
                if (nadel) h *= 1.3f;
                content.details.Add(new Prop
                {
                    kind = "baum",
                    position = pos,
                    size = nadel ? new Vector3(h * 0.38f, h, h * 0.38f) : new Vector3(h * 0.55f, h, h * 0.55f),
                    rotY = Range(rng, 0f, 360f),
                    colorIndex = nadel ? 1 : 0,
                    styleId = style.id
                });
            }
        }

        internal float RoadClearance(Vector2 p)
        {
            float clearance = 120f;
            foreach (var road in _roads)
            {
                float range = clearance + road.halfWidth;
                if (p.x < Mathf.Min(road.a.x, road.b.x) - range || p.x > Mathf.Max(road.a.x, road.b.x) + range ||
                    p.y < Mathf.Min(road.a.y, road.b.y) - range || p.y > Mathf.Max(road.a.y, road.b.y) + range) continue;
                clearance = Mathf.Min(clearance, DistanceToSegment(p, road.a, road.b) - road.halfWidth);
                if (clearance <= 0f) return 0f;
            }
            return clearance;
        }

        internal float ReservedClearance(Vector2 p)
        {
            float sq = 100f * 100f;
            foreach (var r in _landmarkFootprints)
            {
                float x = Mathf.Max(0f, Mathf.Max(r.xMin - p.x, p.x - r.xMax));
                float z = Mathf.Max(0f, Mathf.Max(r.yMin - p.y, p.y - r.yMax));
                sq = Mathf.Min(sq, x * x + z * z);
                if (sq == 0f) break;
            }
            return Mathf.Sqrt(sq);
        }

        static bool HitsLandmark(Vector2 lot, float half, List<Rect> landmarks)
        {
            var r = new Rect(lot.x - half, lot.y - half, half * 2f, half * 2f);
            foreach (var l in landmarks)
                if (l.Overlaps(r)) return true;
            return false;
        }

        static bool NearRoad(Vector2 lot, float half, List<Segment> roads)
        {
            // Halbe Diagonale der Parzelle: so bleibt auch die Ecke eines Hauses von der Straße weg.
            float radius = half * 1.414f;
            foreach (var s in roads)
                if (DistanceToSegment(lot, s.a, s.b) < s.halfWidth + RoadMargin + radius) return true;
            return false;
        }

        static float DistanceToSegment(Vector2 p, Vector2 a, Vector2 b)
        {
            Vector2 ab = b - a;
            float len2 = ab.sqrMagnitude;
            float t = len2 > 0f ? Mathf.Clamp01(Vector2.Dot(p - a, ab) / len2) : 0f;
            return Vector2.Distance(p, a + ab * t);
        }

        static float Range(System.Random rng, float min, float max) => min + (float)rng.NextDouble() * (max - min);

        /// <summary>Stabiler Hash (string.GetHashCode ist nicht über Plattformen gleich).</summary>
        static int Hash(int seed, string styleId, int ix, int iz)
        {
            unchecked
            {
                int h = (int)2166136261;
                h = (h ^ seed) * 16777619;
                if (styleId != null)
                    foreach (char c in styleId) h = (h ^ c) * 16777619;
                h = (h ^ ix) * 16777619;
                h = (h ^ iz) * 16777619;
                return h;
            }
        }
    }
}
