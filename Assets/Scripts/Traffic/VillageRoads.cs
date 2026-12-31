using System.Collections.Generic;
using System.Linq;
using Deutschland.Data;
using Deutschland.World;
using UnityEngine;

namespace Deutschland.Traffic
{
    internal static class VillageRoads
    {
        internal const string Main = "e_l_schanze";
        internal const string Lane = "dorfweg";
        internal const string Drive = "hauszufahrt";

        // Nur den Laufzeitgraphen ergänzen. Karte, Parzellen und die gebaute Landstraße bleiben unverändert.
        internal static TrafficDatabase Network(TrafficDatabase source, SchanzendorfAccess access)
        {
            if (access == null || access.lanes.Count == 0) return source;
            var main = source.edges.First(e => e.id == Main);
            var nodes = source.nodes.ToList();
            var edges = source.edges.Where(e => e != main).ToList();
            var start = nodes.First(n => n.id == main.from);
            var end = nodes.First(n => n.id == main.to);
            var points = new Dictionary<Vector2, RoadNodeData> { [new Vector2(end.x, end.z)] = end };
            RoadNodeData At(float x, float z)
            {
                var point = new Vector2(x, z);
                if (points.TryGetValue(point, out var existing)) return existing;
                var node = new RoadNodeData { id = "n_dorf_" + points.Count, name = "Schanzendorf", x = x, z = z };
                points.Add(point, node);
                nodes.Add(node);
                return node;
            }

            void Connect(RoadNodeData a, RoadNodeData b, string type)
            {
                if (a == b) return;
                bool trunk = type == Main, drive = type == Drive;
                edges.Add(new RoadEdgeData
                {
                    id = trunk ? main.id : "e_dorf_" + edges.Count,
                    name = trunk ? main.name : drive ? "Hauszufahrt" : "Dorfweg",
                    roadType = trunk ? main.roadType : type, district = trunk ? main.district : "schanzendorf",
                    from = a.id, to = b.id, oneWay = trunk && main.oneWay,
                    width = trunk ? main.width : drive ? 4f : 6f,
                    speedLimit = trunk ? main.speedLimit : drive ? 7f : 20f
                });
            }

            // Jeder Schnittpunkt wird genau ein Knoten, auch bei T-Mündungen.
            var trunkPoints = new List<RoadNodeData> { start, end };
            var columns = access.lanes.Where(r => r.width == 6f).ToList();
            var cuts = columns.ToDictionary(r => r, r => new List<RoadNodeData>());
            foreach (var row in access.lanes.Where(r => r.height == 6f && r.width > 6f))
            {
                float z = row.center.y;
                var line = new List<RoadNodeData>();
                if (z >= start.z && z <= end.z)
                {
                    float x = Mathf.Lerp(start.x, end.x, Mathf.InverseLerp(start.z, end.z, z));
                    if (x >= row.xMin && x <= row.xMax)
                    {
                        var crossing = At(x, z);
                        line.Add(crossing);
                        if (crossing != end) trunkPoints.Add(crossing);
                    }
                }
                foreach (var column in columns)
                {
                    if (!row.Overlaps(column)) continue;
                    var crossing = At(column.center.x, z);
                    line.Add(crossing);
                    cuts[column].Add(crossing);
                }
                foreach (var drive in access.drives)
                {
                    if (!drive.Overlaps(row)) continue;
                    float x = drive.center.x;
                    var entry = At(x, z);
                    line.Add(entry);
                    Connect(entry, At(x, drive.center.y > z ? drive.yMax : drive.yMin), Drive);
                }
                Chain(line.OrderBy(n => n.x), Lane);
            }
            foreach (var line in cuts.Values) Chain(line.OrderBy(n => n.z), Lane);
            Chain(trunkPoints.OrderBy(n => n.z), Main);
            return new TrafficDatabase { settings = source.settings, nodes = nodes.ToArray(), edges = edges.ToArray() };

            void Chain(IEnumerable<RoadNodeData> line, string type)
            {
                RoadNodeData previous = null;
                foreach (var node in line)
                {
                    if (previous != null) Connect(previous, node, type);
                    previous = node;
                }
            }
        }
    }
}
