using System.Collections.Generic;
using Deutschland.Data;
using Deutschland.Traffic;
using Deutschland.World;
using UnityEngine;

namespace Deutschland.UI
{
    internal static class QuestRoute
    {
        sealed class Access
        {
            public RoadGraph.Edge edge;
            public float t;
            public List<Vector3> connector;
            public float length;
        }

        public static List<Vector3> Find(RoadGraph graph, MapDatabase map, WorldStreamer world, Vector3 start, Vector3 goal, out float distance, bool driving = false)
        {
            distance = float.PositiveInfinity;
            if (graph == null) return null;
            start.y = goal.y = 0f;
            float nearby = Vector3.Distance(start, goal);
            if (!driving && nearby < 18f)
            {
                var local = Connect(map, world, start, goal);
                if (local != null && local.Count == 2)
                {
                    distance = nearby;
                    return local;
                }
            }
            var starts = AccessPoints(graph, map, world, start, driving, isGoal: false);
            var goals = AccessPoints(graph, map, world, goal, driving, isGoal: true);
            List<Vector3> route = null;
            foreach (var a in starts)
            foreach (var b in goals)
            {
                bool direct = a.edge == b.edge && a.t <= b.t;
                var path = direct ? null : graph.FindPath(a.edge.to, b.edge.from);
                if (!direct && path.Count == 0 && a.edge.to != b.edge.from) continue;
                float length = a.length + b.length;
                if (direct) length += (b.t - a.t) * a.edge.length;
                else
                {
                    length += (1f - a.t) * a.edge.length + b.t * b.edge.length;
                    foreach (var edge in path) length += edge.length;
                }
                if (length >= distance) continue;

                distance = length;
                route = new List<Vector3>(a.connector);
                if (!direct)
                {
                    route.Add(a.edge.to.position);
                    foreach (var edge in path) route.Add(edge.to.position);
                }
                for (int i = b.connector.Count - 1; i >= 0; i--) route.Add(b.connector[i]);
            }
            return route;
        }

        static List<Access> AccessPoints(RoadGraph graph, MapDatabase map, WorldStreamer world, Vector3 point, bool driving, bool isGoal)
        {
            var candidates = new List<RoadGraph.Edge>();
            var seen = new HashSet<(string from, string to)>();
            foreach (var edge in graph.edges)
            {
                if (edge.Closed || edge.length < 0.1f || !seen.Add((edge.from.Id, edge.to.Id))) continue;
                if (edge.reverse != null) seen.Add((edge.to.Id, edge.from.Id));
                candidates.Add(edge);
            }
            candidates.Sort((a, b) => a.DistanceTo(point).CompareTo(b.DistanceTo(point)));
            var access = new List<Access>();
            float nearest = candidates.Count > 0 ? candidates[0].DistanceTo(point) : 0f;
            int attempts = 0;
            foreach (var edge in candidates)
            {
                if (edge.DistanceTo(point) > nearest + 45f || attempts++ == 5) break;
                float t = edge.Project(point);
                Vector3 onRoad = Vector3.Lerp(edge.from.position, edge.to.position, t);
                var connector = driving
                    ? isGoal ? new List<Vector3> { onRoad } : new List<Vector3> { point, onRoad }
                    : Connect(map, world, point, onRoad);
                if (connector == null) continue;
                float length = 0f;
                for (int i = 1; i < connector.Count; i++) length += Vector3.Distance(connector[i - 1], connector[i]);
                access.Add(new Access { edge = edge, connector = connector, length = length, t = t });
                if (edge.reverse != null && !edge.reverse.Closed)
                    access.Add(new Access { edge = edge.reverse, connector = connector, length = length, t = 1f - t });
                if (driving || (length <= nearest + 2f && access.Count >= 2 && nearest < 8f)) break;
            }
            return access;
        }

        /// <summary>Fußweg um Häuser und Hindernisse herum, null wenn es keinen kurzen gibt.</summary>
        internal static List<Vector3> Connect(MapDatabase map, WorldStreamer world, Vector3 start, Vector3 goal)
        {
            bool Free(Vector3 point)
            {
                if (!map.Contains(point.x, point.z) || map.InRiver(point.x, point.z, 1.4f)) return false;
                if (world == null) return true;
                var elevation = world.Landscape.Height(point.x, point.z);
                return !world.HasBuildingAt(point.x, point.z) &&
                    !Physics.CheckSphere(new Vector3(point.x, elevation + 0.95f, point.z), 0.43f,
                        Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore);
            }

            bool Clear(Vector3 a, Vector3 b)
            {
                int samples = Mathf.CeilToInt(Vector3.Distance(a, b) / 1.25f);
                for (int i = 1; i < samples; i++)
                    if (!Free(Vector3.Lerp(a, b, (float)i / samples))) return false;
                return true;
            }

            if (Clear(start, goal)) return new List<Vector3> { start, goal };

            const float step = 5f;
            Vector3 At(Vector2Int p) => start + new Vector3(p.x * step, 0f, p.y * step);
            var goalCell = new Vector2Int(Mathf.RoundToInt((goal.x - start.x) / step), Mathf.RoundToInt((goal.z - start.z) / step));
            var origin = Vector2Int.zero;
            var queue = new List<Vector2Int> { origin };
            var distance = new Dictionary<Vector2Int, float> { [origin] = 0f };
            var cameFrom = new Dictionary<Vector2Int, Vector2Int>();
            var closed = new HashSet<Vector2Int>();
            int searched = 0;
            while (queue.Count > 0 && searched++ < 520)
            {
                int best = 0;
                float score = float.PositiveInfinity;
                for (int i = 0; i < queue.Count; i++)
                {
                    float cost = distance[queue[i]] + Vector3.Distance(At(queue[i]), goal);
                    if (cost < score) { score = cost; best = i; }
                }

                var cell = queue[best];
                queue.RemoveAt(best);
                closed.Add(cell);
                var point = At(cell);
                if (Vector3.Distance(point, goal) < 11f && Clear(point, goal))
                {
                    var path = new List<Vector3> { goal, point };
                    while (cameFrom.TryGetValue(cell, out var previous))
                    {
                        cell = previous;
                        path.Add(At(cell));
                    }
                    path.Reverse();
                    return path;
                }

                for (int dz = -1; dz <= 1; dz++)
                for (int dx = -1; dx <= 1; dx++)
                {
                    var next = cell + new Vector2Int(dx, dz);
                    if (closed.Contains(next) ||
                        next.x < Mathf.Min(0, goalCell.x) - 7 || next.x > Mathf.Max(0, goalCell.x) + 7 ||
                        next.y < Mathf.Min(0, goalCell.y) - 7 || next.y > Mathf.Max(0, goalCell.y) + 7) continue;
                    float cost = distance[cell] + step * (dx != 0 && dz != 0 ? 1.414214f : 1f);
                    if (distance.TryGetValue(next, out float old) && old <= cost) continue;
                    var destination = At(next);
                    if (!Free(destination) || !Clear(point, destination)) continue;
                    distance[next] = cost;
                    cameFrom[next] = cell;
                    if (!queue.Contains(next)) queue.Add(next);
                }
            }
            return null;
        }
    }
}
