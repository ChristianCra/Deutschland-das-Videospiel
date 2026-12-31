using System.Collections.Generic;
using Deutschland.Data;
using UnityEngine;
using UnityEngine.UI;

namespace Deutschland.UI
{
    [RequireComponent(typeof(CanvasRenderer))]
    public sealed class MinimapRoads : MaskableGraphic
    {
        sealed class Stroke
        {
            public readonly List<Vector2> points = new List<Vector2>();
            public float radius;
            public Color fill;
        }

        readonly List<Stroke> strokes = new List<Stroke>();
        float feather;

        internal void Build(RoadEdgeData[] edges, Dictionary<string, Vector2> nodes,
            float scale, float displayScale, Color street, Color highway)
        {
            strokes.Clear();
            raycastTarget = false;
            feather = 1f / displayScale;
            var incident = new Dictionary<string, List<RoadEdgeData>>();
            foreach (var id in nodes.Keys) incident[id] = new List<RoadEdgeData>();
            foreach (var edge in edges)
            {
                if (!nodes.TryGetValue(edge.from, out var a) || !nodes.TryGetValue(edge.to, out var b)
                    || (b - a).sqrMagnitude < 0.0001f) continue;
                incident[edge.from].Add(edge);
                incident[edge.to].Add(edge);
            }

            // An Kreuzungen nur eine eindeutige Fortsetzung gleichen Namens glätten.
            Vector2 Tangent(string id, RoadEdgeData edge, Vector2 outward)
            {
                RoadEdgeData next = null;
                foreach (var other in incident[id])
                {
                    if (other == edge) continue;
                    if (incident[id].Count > 2 && (string.IsNullOrEmpty(edge.name) || other.name != edge.name)) continue;
                    if (next != null) return outward;
                    next = other;
                }
                if (next == null) return outward;
                var incoming = (nodes[id] - nodes[next.from == id ? next.to : next.from]).normalized;
                return Vector2.Dot(incoming, outward) < -0.8f ? outward : (incoming + outward).normalized;
            }

            foreach (var edge in edges)
            {
                if (!nodes.TryGetValue(edge.from, out var a) || !nodes.TryGetValue(edge.to, out var b)) continue;
                float length = Vector2.Distance(a, b);
                if (length < 0.01f) continue;
                var dir = (b - a) / length;
                float radius = Mathf.Max(0.9f, edge.width * scale) * 0.5f;
                float reach = Mathf.Min(length * 0.45f, radius * 5f);
                var stroke = new Stroke { radius = radius, fill = edge.roadType == "autobahn" ? highway : street };
                stroke.points.Add(a);
                AddBend(stroke.points, a, a + Tangent(edge.from, edge, dir) * (reach * 0.45f),
                    a + dir * (reach * 0.55f), a + dir * reach);
                stroke.points.Add(b - dir * reach);
                AddBend(stroke.points, b - dir * reach, b - dir * (reach * 0.55f),
                    b + Tangent(edge.to, edge, -dir) * (reach * 0.45f), b);
                strokes.Add(stroke);
            }
            SetVerticesDirty();
        }

        static void AddBend(List<Vector2> points, Vector2 a, Vector2 b, Vector2 c, Vector2 d)
        {
            const int steps = 6;
            for (int i = 1; i <= steps; i++)
            {
                float t = i / (float)steps, s = 1f - t;
                points.Add(s*s*s*a + 3f*s*s*t*b + 3f*s*t*t*c + t*t*t*d);
            }
        }

        protected override void OnPopulateMesh(VertexHelper mesh)
        {
            mesh.Clear();
            // Der gemeinsame Konturpass verhindert dunkle Quernähte an Abzweigen.
            foreach (var stroke in strokes) Draw(mesh, stroke, stroke.radius + 0.24f, new Color32(69, 62, 49, 255));
            foreach (var stroke in strokes) Draw(mesh, stroke, stroke.radius, stroke.fill);
        }

        void Draw(VertexHelper mesh, Stroke stroke, float radius, Color ink)
        {
            var points = stroke.points;
            var clear = new Color(ink.r, ink.g, ink.b, 0f);
            float inner = Mathf.Max(0f, radius - feather * 0.5f), outer = radius + feather * 0.5f;
            for (int i = 0; i < points.Count; i++)
            {
                var p = points[i];
                var before = i == 0 ? Vector2.zero : (p - points[i - 1]).normalized;
                var after = i + 1 == points.Count ? Vector2.zero : (points[i + 1] - p).normalized;
                var tangent = (before + after).normalized;
                var normal = new Vector2(-tangent.y, tangent.x);
                int start = mesh.currentVertCount;
                mesh.AddVert(p - normal * outer, clear, Vector2.zero);
                mesh.AddVert(p - normal * inner, ink, Vector2.zero);
                mesh.AddVert(p + normal * inner, ink, Vector2.zero);
                mesh.AddVert(p + normal * outer, clear, Vector2.zero);
                if (i > 0)
                    for (int j = start; j < start + 3; j++)
                    {
                        mesh.AddTriangle(j - 4, j - 3, j);
                        mesh.AddTriangle(j - 3, j + 1, j);
                    }
            }
            Cap(mesh, points[0], (points[0] - points[1]).normalized, inner, outer, ink, clear);
            int last = points.Count - 1;
            Cap(mesh, points[last], (points[last] - points[last - 1]).normalized, inner, outer, ink, clear);
        }

        static void Cap(VertexHelper mesh, Vector2 p, Vector2 forward, float inner, float outer, Color ink, Color clear)
        {
            const int steps = 10;
            var side = new Vector2(-forward.y, forward.x);
            int center = mesh.currentVertCount;
            mesh.AddVert(p, ink, Vector2.zero);
            for (int i = 0; i <= steps; i++)
            {
                float angle = Mathf.PI * i / steps;
                var normal = side * Mathf.Cos(angle) + forward * Mathf.Sin(angle);
                int index = mesh.currentVertCount;
                mesh.AddVert(p + normal * inner, ink, Vector2.zero);
                mesh.AddVert(p + normal * outer, clear, Vector2.zero);
                if (i == 0) continue;
                mesh.AddTriangle(center, index - 2, index);
                mesh.AddTriangle(index - 2, index - 1, index);
                mesh.AddTriangle(index - 1, index + 1, index);
            }
        }
    }
}
