using System.Collections.Generic;
using System.Linq;
using Deutschland.Data;
using UnityEngine;

namespace Deutschland.World
{
    internal static partial class StreetDetails
    {
        internal static void PaveAccess(GameObject obj) => Texture(obj, Surface.Paving, DrivewayStone);
    }

    // Private Wege auf dem ebenen Dorfboden. Sie verändern weder Verkehrsgraph noch Parzellen.
    internal sealed class SchanzendorfAccess
    {
        internal readonly List<Rect> lanes = new();
        internal readonly List<Rect> drives = new();

        public SchanzendorfAccess(MapDatabase map, TrafficDatabase traffic, WirtschaftDatabase economy,
            System.Func<Vector2Int, TileGenerator.TileContent> generate)
        {
            var village = map.districts.FirstOrDefault(d => d.id == "schanzendorf");
            var road = traffic?.edges?.FirstOrDefault(e => e.id == "e_l_schanze");
            if (village == null || road == null) return;
            var from = traffic.nodes.First(n => n.id == road.from);
            var to = traffic.nodes.First(n => n.id == road.to);

            // Je zwei 40-m-Parzellenreihen teilen sich einen Weg an der gemeinsamen Grenze.
            // Stichwege enden am letzten Haus. Getrennte Abschnitte umgehen die Wahrzeichen.
            var rows = new Dictionary<(float z, float anchor), List<float>>();
            void Join(float z, float anchor, float x)
            {
                if (!rows.TryGetValue((z, anchor), out var ends))
                    rows[(z, anchor)] = ends = new List<float> { anchor };
                ends.Add(x);
            }

            const float spine = -1520f;
            void House(float x, float z, float depth)
            {
                float row = Mathf.Min(1920f, 1240f + 80f * Mathf.Floor((z - 1200f) / 80f));
                float wall = z + Mathf.Sign(row - z) * depth * .5f;
                drives.Add(Rect.MinMaxRect(x - 2f, Mathf.Min(row, wall), x + 2f, Mathf.Max(row, wall)));

                float anchor = spine;
                if ((row == 1400 || row == 1480) && x < -1760) anchor = -1800; // Sprungschanze
                if (row == 1480 && x > -1450) anchor = -1400; // Bahnhof
                if (row == 1720 && x < -1600) anchor = -1680; // Burg
                Join(row, anchor, x);
            }

            var first = map.TileOf(village.minX, village.minZ);
            var last = map.TileOf(village.maxX, village.maxZ);
            var tiles = new List<TileGenerator.TileContent>();
            for (int i = first.x; i <= last.x; i++)
            for (int j = first.y; j <= last.y; j++)
            {
                var tile = generate(new Vector2Int(i, j));
                tiles.Add(tile);
                foreach (var b in tile.buildings)
                    if (b.styleId == village.style && map.DistrictAt(b.center.x, b.center.z) == village)
                        House(b.center.x, b.center.z, b.size.z);
            }
            var cottage = economy?.immobilien?.FirstOrDefault(h => h.id == "ferienhaus");
            if (cottage != null) House(cottage.x, cottage.z, cottage.sz);
            if (drives.Count == 0) return;

            // Die ersten drei Querwege münden direkt auf e_l_schanze (Ende bei -1550/1400).
            for (float z = 1240; z <= 1400; z += 80)
                Join(z, spine, Mathf.Lerp(from.x, to.x, Mathf.InverseLerp(from.z, to.z, z)));
            void Link(float x, float start, float end)
            {
                Join(start, spine, x);
                lanes.Add(Rect.MinMaxRect(x - 3, Mathf.Min(start, end) - 3, x + 3, Mathf.Max(start, end) + 3));
            }
            Link(spine, 1400, rows.Keys.Max(k => k.z));
            if (rows.ContainsKey((1480, -1800))) Link(-1800, 1320, 1480);
            else if (rows.ContainsKey((1400, -1800))) Link(-1800, 1320, 1400);
            if (rows.ContainsKey((1480, -1400))) Link(-1400, 1560, 1480);
            if (rows.ContainsKey((1720, -1680))) Link(-1680, 1640, 1720);
            foreach (var pair in rows)
            {
                float z = pair.Key.z;
                lanes.Add(Rect.MinMaxRect(pair.Value.Min() - 3, z - 3, pair.Value.Max() + 3, z + 3));
            }
            foreach (var tile in tiles)
                tile.details.RemoveAll(p => Contains(p.position.x, p.position.z, p.kind == "leitpfosten" ? 4f : 1.5f));
        }

        public bool Contains(float x, float z, float clearance = 1.5f)
        {
            if (x < -1960 || x > -1240 || z < 1190 || z > 1960) return false;
            var margin = new Rect(x - clearance, z - clearance, clearance * 2f, clearance * 2f);
            foreach (var r in lanes) if (r.Overlaps(margin)) return true;
            foreach (var r in drives) if (r.Overlaps(margin)) return true;
            return false;
        }

        public Mesh Build(Transform parent)
        {
            BuildVillageEntrance(parent);
            return BuildPaving(parent);
        }

        void BuildVillageEntrance(Transform parent)
        {
            if (lanes.Count == 0) return;
            // Die Zubringerfahrbahn läuft über die Einmündung in die Dorfhauptstraße weiter.
            var eastWest = new Rect(-1553f, 1396f, 37f, 8f);
            var north = new Rect(-1524f, 1396f, 8f, 84f);
            foreach (var segment in new[] { eastWest, north })
                Vehicles.VehicleFactory.Prop(parent, "Fahrbahn Schanzendorf", PrimitiveType.Cube,
                    new Vector3(segment.center.x, .020f, segment.center.y),
                    new Vector3(segment.width, .018f, segment.height), new Color32(66, 66, 64, 255));
        }

        Mesh BuildPaving(Transform parent)
        {
            if (drives.Count == 0) return null;
            var mesh = new MeshBuilder();
            // Der Geländecollider trägt die Fahrzeuge. Asphalt liegt bei 2 cm, Pflaster darunter.
            foreach (var r in lanes.Concat(drives))
            {
                var a = new Vector3(r.xMin, .014f, r.yMin);
                var b = new Vector3(r.xMax, .014f, r.yMax);
                mesh.Quad(a, new Vector3(b.x, a.y, a.z), b, new Vector3(a.x, a.y, b.z),
                    r.min, new Vector2(r.xMax, r.yMin), r.max, new Vector2(r.xMin, r.yMax));
            }
            var go = new GameObject("Hauszufahrten Schanzendorf");
            go.transform.SetParent(parent, false);
            var surface = mesh.ToMesh(go.name);
            go.AddComponent<MeshFilter>().sharedMesh = surface;
            go.AddComponent<MeshRenderer>().shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            StreetDetails.PaveAccess(go);
            return surface;
        }
    }
}
