using System.Collections.Generic;
using Deutschland.Data;
using UnityEngine;

namespace Deutschland.Traffic
{
    /// <summary>
    /// Straßennetz als Graph aus traffic.json. Reines C# ohne MonoBehaviour.
    /// Darauf bauen KI-Verkehr, Navigation, Blitzer und Baustellen auf.
    /// Für Phase 4 (Kachel-Streaming) liefert der Graph schon heute, welche Straßen in welcher Kachel liegen.
    /// </summary>
    public class RoadGraph
    {
        public class Node
        {
            public RoadNodeData data;
            public Vector3 position;
            public readonly List<Edge> outgoing = new List<Edge>();
            public TrafficLight light;
            internal TrafficCar crossing;
            public string Id => data.id;
        }

        /// <summary>
        /// Gerichtete Kante. Eine Straße in beide Richtungen sind zwei Kanten, die sich als Reverse kennen.
        /// </summary>
        public class Edge
        {
            public RoadEdgeData data;
            public Node from;
            public Node to;
            public Edge reverse;
            public float length;
            public Vector3 direction;
            /// <summary>Halteabstand zum Knoten. Bei spitzen Einmündungen größer, sonst stehen sich Wartende im Weg.</summary>
            internal float stopBefore = 7f;

            /// <summary>Gesperrt, z. B. durch Baustelle (dauerhaft) oder Unfall (vorübergehend).</summary>
            public bool closedByConstruction;
            public int blockingAccidents;
            public float constructionLimit;

            /// <summary>Fahrzeuge, die gerade auf dieser Kante fahren (für Staus).</summary>
            public readonly List<Vehicles.Vehicle> occupants = new List<Vehicles.Vehicle>();

            public string Id => data.id;
            public bool Closed => closedByConstruction;
            internal bool IsRing => data.roadType == "kreisverkehr";
            internal bool EntersRing => !IsRing && to.outgoing.Exists(e => e.IsRing);
            internal bool IsDrive => data.roadType == VillageRoads.Drive;
            /// <summary>Private Zufahrt: nur für die Spielfigur, der übrige Verkehr biegt nicht ein.</summary>
            internal bool IsPrivate => data.roadType == "zufahrt";
            internal bool IsVillage => IsDrive || data.roadType == VillageRoads.Lane;
            internal bool AtVillage => IsVillage || (Id == VillageRoads.Main && to.outgoing.Exists(e => e.IsVillage));
            internal int Priority => IsDrive ? 0 : IsVillage ? 1 : 2;
            internal bool Fits(float length) => !IsVillage || (length <= 5.5f &&
                (!IsDrive || this.length >= length + 1.7f));

            /// <summary>Tempolimit in km/h. 0 = unbegrenzt.</summary>
            public float SpeedLimit
            {
                get
                {
                    float limit = data.speedLimit;
                    if (constructionLimit > 0 && (limit <= 0 || constructionLimit < limit)) limit = constructionLimit;
                    // Unfallstelle: alle fahren Schritttempo vorbei und gucken.
                    if (blockingAccidents > 0 && (limit <= 0 || limit > 20)) limit = 20;
                    return limit;
                }
            }

            /// <summary>Punkt auf der rechten Fahrspur, t von 0 (Start) bis 1 (Ende).</summary>
            public Vector3 LanePoint(float t, float laneOffset)
            {
                Vector3 right = Vector3.Cross(Vector3.up, direction);
                float offset = IsDrive ? 0f : IsVillage ? 1.5f : laneOffset;
                return Vector3.LerpUnclamped(from.position, to.position, t) + right * offset;
            }

            /// <summary>Wie weit (0..1) ein Punkt entlang der Kante liegt.</summary>
            public float Project(Vector3 p)
            {
                if (length < 0.01f) return 0f;
                return Mathf.Clamp01(Vector3.Dot(p - from.position, direction) / length);
            }

            public float DistanceTo(Vector3 p)
            {
                Vector3 onLine = Vector3.Lerp(from.position, to.position, Project(p));
                onLine.y = p.y;
                return Vector3.Distance(onLine, p);
            }
        }

        public readonly Dictionary<string, Node> nodes = new Dictionary<string, Node>();
        public readonly List<Edge> edges = new List<Edge>();
        internal readonly List<Edge> Ring = new List<Edge>();
        readonly Dictionary<string, List<Edge>> _edgesById = new Dictionary<string, List<Edge>>();

        public TrafficSettings Settings { get; private set; }

        public static RoadGraph Build(TrafficDatabase db)
        {
            var g = new RoadGraph { Settings = db.settings };
            foreach (var n in db.nodes)
                g.nodes[n.id] = new Node { data = n, position = new Vector3(n.x, 0f, n.z) };

            foreach (var e in db.edges)
            {
                if (!g.nodes.TryGetValue(e.from, out var a) || !g.nodes.TryGetValue(e.to, out var b)) continue;
                var forward = g.AddEdge(e, a, b);
                if (!e.oneWay)
                {
                    var backward = g.AddEdge(e, b, a);
                    forward.reverse = backward;
                    backward.reverse = forward;
                }
            }
            foreach (var e in g.edges)
                foreach (var other in e.to.outgoing)
                    if (other != e.reverse)
                        e.stopBefore = Mathf.Max(e.stopBefore, Mathf.Min(30f,
                            4.5f / Mathf.Tan(Mathf.Max(5f, Vector3.Angle(-e.direction, other.direction)) * .5f * Mathf.Deg2Rad)));
            return g;
        }

        Edge AddEdge(RoadEdgeData data, Node a, Node b)
        {
            Vector3 delta = b.position - a.position;
            var edge = new Edge
            {
                data = data,
                from = a,
                to = b,
                length = delta.magnitude,
                direction = delta.sqrMagnitude > 0.0001f ? delta.normalized : Vector3.forward
            };
            a.outgoing.Add(edge);
            edges.Add(edge);
            if (edge.IsRing) Ring.Add(edge);
            if (!_edgesById.TryGetValue(data.id, out var list)) _edgesById[data.id] = list = new List<Edge>();
            list.Add(edge);
            return edge;
        }

        /// <summary>Beide Richtungen einer Straße (eine bei Einbahnstraßen).</summary>
        public List<Edge> EdgesById(string id) => id != null && _edgesById.TryGetValue(id, out var list) ? list : new List<Edge>();

        public Node GetNode(string id) => id != null && nodes.TryGetValue(id, out var n) ? n : null;

        /// <summary>Nächste Kante zu einer Position. Mit direction wird die passende Fahrtrichtung bevorzugt.</summary>
        public Edge NearestEdge(Vector3 position, Vector3? direction = null)
        {
            Edge best = null;
            float bestScore = float.MaxValue;
            foreach (var e in edges)
            {
                float score = e.DistanceTo(position);
                if (direction.HasValue && Vector3.Dot(e.direction, direction.Value) < 0) score += 0.5f;
                if (score < bestScore)
                {
                    bestScore = score;
                    best = e;
                }
            }
            return best;
        }

        /// <summary>Tempolimit an einer Position, 0 = unbegrenzt, -1 = keine Straße in der Nähe.</summary>
        public float SpeedLimitAt(Vector3 position, Vector3 direction)
        {
            var e = NearestEdge(position, direction);
            if (e == null || e.DistanceTo(position) > e.data.width) return -1f;
            return e.SpeedLimit;
        }

        /// <summary>
        /// Nächste Kante für die KI an einem Knoten: zufällig, nicht gesperrt,
        /// nicht direkt zurück. Wenden nur in Sackgassen.
        /// </summary>
        public Edge PickNext(Edge current, float length = 0f)
        {
            var node = current.to;
            Edge fallback = null;
            int count = 0;
            Edge chosen = null;
            foreach (var e in node.outgoing)
            {
                if (e.Closed || e.IsPrivate) continue;
                if (e == current.reverse) { fallback = e; continue; }
                if (!e.Fits(length)) continue;
                // Private Ziele selten anfahren und niemals in eine belegte Einfahrt einbiegen.
                if (e.IsDrive && (e.occupants.Count > 0 || e.reverse.occupants.Count > 0 ||
                    (node.outgoing.Count > 2 && Random.value > .12f))) continue;
                count++;
                // Reservoir-Auswahl: jede offene Kante gleich wahrscheinlich.
                if (Random.Range(0, count) == 0) chosen = e;
            }
            return chosen ?? fallback;
        }

        /// <summary>Kürzester Weg (A*) von einem Knoten zum anderen als Kantenliste. Gesperrte Kanten werden gemieden.</summary>
        public List<Edge> FindPath(Node start, Node goal)
        {
            var result = new List<Edge>();
            if (start == null || goal == null) return result;
            var open = new List<Node> { start };
            var cameFrom = new Dictionary<Node, Edge>();
            var g = new Dictionary<Node, float> { [start] = 0f };
            var closed = new HashSet<Node>();

            while (open.Count > 0)
            {
                Node current = open[0];
                float bestF = float.MaxValue;
                foreach (var n in open)
                {
                    float f = g[n] + Vector3.Distance(n.position, goal.position);
                    if (f < bestF) { bestF = f; current = n; }
                }
                if (current == goal) break;
                open.Remove(current);
                closed.Add(current);

                foreach (var e in current.outgoing)
                {
                    if (e.Closed || closed.Contains(e.to)) continue;
                    float cost = g[current] + e.length;
                    if (!g.TryGetValue(e.to, out float old) || cost < old)
                    {
                        g[e.to] = cost;
                        cameFrom[e.to] = e;
                        if (!open.Contains(e.to)) open.Add(e.to);
                    }
                }
            }

            if (!cameFrom.ContainsKey(goal)) return result;
            for (var n = goal; n != start; n = cameFrom[n].from)
                result.Insert(0, cameFrom[n]);
            return result;
        }

        // ---------- Phase 4: Kacheln ----------

        /// <summary>Kachel (Spalte, Zeile) für eine Weltposition. Die 4 × 4 km Karte hat bei 250 m 16 × 16 Kacheln.</summary>
        public Vector2Int TileOf(Vector3 position)
        {
            float size = Settings != null && Settings.tileSize > 0 ? Settings.tileSize : 250f;
            float ox = Settings != null ? Settings.mapOriginX : 0f;
            float oz = Settings != null ? Settings.mapOriginZ : 0f;
            return new Vector2Int(Mathf.FloorToInt((position.x - ox) / size), Mathf.FloorToInt((position.z - oz) / size));
        }

        /// <summary>Alle Straßen-IDs, deren Knoten in der Kachel liegen oder die sie durchqueren (grob über Stützpunkte).</summary>
        public HashSet<string> EdgeIdsInTile(Vector2Int tile)
        {
            var ids = new HashSet<string>();
            float size = Settings != null && Settings.tileSize > 0 ? Settings.tileSize : 250f;
            foreach (var e in edges)
            {
                int steps = Mathf.Max(1, Mathf.CeilToInt(e.length / (size * 0.5f)));
                for (int i = 0; i <= steps; i++)
                {
                    if (TileOf(Vector3.Lerp(e.from.position, e.to.position, i / (float)steps)) == tile)
                    {
                        ids.Add(e.Id);
                        break;
                    }
                }
            }
            return ids;
        }
    }
}
