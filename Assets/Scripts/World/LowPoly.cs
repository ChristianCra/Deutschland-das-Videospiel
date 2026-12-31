using System.Collections.Generic;
using UnityEngine;

namespace Deutschland.World
{
    /// <summary>
    /// Sammelt Dreiecke für ein Mesh. Jede Fläche hat eigene Eckpunkte (flache Schattierung),
    /// das gibt den kantigen Low-Poly-Look ohne Texturen für Normalen.
    /// Unity: Vorderseite im Uhrzeigersinn, Normale = Kreuzprodukt der Kanten.
    /// </summary>
    public class MeshBuilder
    {
        public readonly List<Vector3> vertices = new List<Vector3>();
        public readonly List<Vector3> normals = new List<Vector3>();
        public readonly List<Vector2> uvs = new List<Vector2>();
        public readonly List<int> triangles = new List<int>();

        public int VertexCount => vertices.Count;

        /// <summary>Dreieck a, b, c im Uhrzeigersinn von vorne gesehen.</summary>
        public void Triangle(Vector3 a, Vector3 b, Vector3 c, Vector2 ua, Vector2 ub, Vector2 uc)
        {
            var n = Vector3.Cross(b - a, c - a).normalized;
            int i = vertices.Count;
            vertices.Add(a); vertices.Add(b); vertices.Add(c);
            normals.Add(n); normals.Add(n); normals.Add(n);
            uvs.Add(ua); uvs.Add(ub); uvs.Add(uc);
            triangles.Add(i); triangles.Add(i + 1); triangles.Add(i + 2);
        }

        public void Triangle(Vector3 a, Vector3 b, Vector3 c) => Triangle(a, b, c, Vector2.zero, Vector2.zero, Vector2.zero);

        /// <summary>Viereck von vorne gesehen: a unten links, b unten rechts, c oben rechts, d oben links.</summary>
        public void Quad(Vector3 a, Vector3 b, Vector3 c, Vector3 d, Vector2 ua, Vector2 ub, Vector2 uc, Vector2 ud)
        {
            var n = Vector3.Cross(d - a, c - a).normalized;
            int i = vertices.Count;
            vertices.Add(a); vertices.Add(b); vertices.Add(c); vertices.Add(d);
            normals.Add(n); normals.Add(n); normals.Add(n); normals.Add(n);
            uvs.Add(ua); uvs.Add(ub); uvs.Add(uc); uvs.Add(ud);
            triangles.Add(i); triangles.Add(i + 3); triangles.Add(i + 2);
            triangles.Add(i); triangles.Add(i + 2); triangles.Add(i + 1);
        }

        public void Quad(Vector3 a, Vector3 b, Vector3 c, Vector3 d) =>
            Quad(a, b, c, d, Vector2.zero, Vector2.zero, Vector2.zero, Vector2.zero);

        public Mesh ToMesh(string name)
        {
            var mesh = new Mesh { name = name };
            if (vertices.Count > 65000) mesh.indexFormat = UnityEngine.Rendering.IndexFormat.UInt32;
            mesh.SetVertices(vertices);
            mesh.SetNormals(normals);
            mesh.SetUVs(0, uvs);
            mesh.SetTriangles(triangles, 0);
            mesh.RecalculateBounds();
            return mesh;
        }
    }

    /// <summary>Einfache Grundformen für die prozedurale Stadt.</summary>
    public static class LowPoly
    {
        /// <summary>
        /// Quader mit Drehung um die Hochachse. Unterseite wird weggelassen.
        /// uvMeters &gt; 0: Seiten-UVs in Metern / uvMeters (für kachelnde Texturen).
        /// </summary>
        public static void Box(MeshBuilder mb, Vector3 bottomCenter, Vector3 size, float rotY = 0f, float uvMeters = 0f, bool top = true)
        {
            var rot = Quaternion.Euler(0f, rotY, 0f);
            float hx = size.x * 0.5f, hz = size.z * 0.5f, h = size.y;
            Vector3 P(float x, float y, float z) => bottomCenter + rot * new Vector3(x, y, z);
            var c0 = new Vector2(-hx, -hz);
            var c1 = new Vector2(hx, -hz);
            var c2 = new Vector2(hx, hz);
            var c3 = new Vector2(-hx, hz);
            var corners = new[] { c0, c1, c2, c3 };
            for (int i = 0; i < 4; i++)
            {
                var a = corners[i];
                var b = corners[(i + 1) % 4];
                float len = Vector2.Distance(a, b);
                float u = uvMeters > 0f ? len / uvMeters : 1f;
                float v = uvMeters > 0f ? h / uvMeters : 1f;
                mb.Quad(P(a.x, 0f, a.y), P(b.x, 0f, b.y), P(b.x, h, b.y), P(a.x, h, a.y),
                    new Vector2(0f, 0f), new Vector2(u, 0f), new Vector2(u, v), new Vector2(0f, v));
            }
            if (top) mb.Quad(P(c0.x, h, c0.y), P(c1.x, h, c1.y), P(c2.x, h, c2.y), P(c3.x, h, c3.y));
        }

        /// <summary>Senkrechter Zylinder mit wenigen Seiten, unten offen.</summary>
        public static void Cylinder(MeshBuilder mb, Vector3 bottom, float radius, float height, int sides = 6)
        {
            for (int i = 0; i < sides; i++)
            {
                float a0 = i * Mathf.PI * 2f / sides, a1 = (i + 1) * Mathf.PI * 2f / sides;
                var p0 = bottom + new Vector3(Mathf.Cos(a0), 0f, Mathf.Sin(a0)) * radius;
                var p1 = bottom + new Vector3(Mathf.Cos(a1), 0f, Mathf.Sin(a1)) * radius;
                mb.Quad(p0, p1, p1 + Vector3.up * height, p0 + Vector3.up * height);
                mb.Triangle(bottom + Vector3.up * height, p1 + Vector3.up * height, p0 + Vector3.up * height);
            }
        }

        /// <summary>Kegel (Nadelbaum-Etage), unten mit Boden, damit man von unten nicht hineinsieht.</summary>
        public static void Cone(MeshBuilder mb, Vector3 bottom, float radius, float height, int sides = 7)
        {
            var tip = bottom + Vector3.up * height;
            for (int i = 0; i < sides; i++)
            {
                float a0 = i * Mathf.PI * 2f / sides, a1 = (i + 1) * Mathf.PI * 2f / sides;
                var p0 = bottom + new Vector3(Mathf.Cos(a0), 0f, Mathf.Sin(a0)) * radius;
                var p1 = bottom + new Vector3(Mathf.Cos(a1), 0f, Mathf.Sin(a1)) * radius;
                mb.Triangle(p0, tip, p1);
                mb.Triangle(bottom, p0, p1);
            }
        }

        static Vector3[] _icoVerts;
        static int[] _icoTris;

        /// <summary>Unterteilter Ikosaeder (80 Flächen) als Baumkrone. jitter verbeult die Ecken für einen natürlicheren Look.</summary>
        public static void Blob(MeshBuilder mb, Vector3 center, Vector3 radii, System.Random rng = null, float jitter = 0.15f)
        {
            EnsureIco();
            var pts = new Vector3[_icoVerts.Length];
            for (int i = 0; i < pts.Length; i++)
            {
                float j = rng != null ? 1f + ((float)rng.NextDouble() * 2f - 1f) * jitter : 1f;
                var v = _icoVerts[i] * j;
                pts[i] = center + new Vector3(v.x * radii.x, v.y * radii.y, v.z * radii.z);
            }
            for (int t = 0; t < _icoTris.Length; t += 3)
                mb.Triangle(pts[_icoTris[t]], pts[_icoTris[t + 1]], pts[_icoTris[t + 2]]);
        }

        static void EnsureIco()
        {
            if (_icoVerts != null) return;
            float g = (1f + Mathf.Sqrt(5f)) * 0.5f;
            var v = new[]
            {
                new Vector3(-1, g, 0), new Vector3(1, g, 0), new Vector3(-1, -g, 0), new Vector3(1, -g, 0),
                new Vector3(0, -1, g), new Vector3(0, 1, g), new Vector3(0, -1, -g), new Vector3(0, 1, -g),
                new Vector3(g, 0, -1), new Vector3(g, 0, 1), new Vector3(-g, 0, -1), new Vector3(-g, 0, 1)
            };
            for (int i = 0; i < v.Length; i++) v[i] = v[i].normalized;
            var t = new[]
            {
                0, 11, 5, 0, 5, 1, 0, 1, 7, 0, 7, 10, 0, 10, 11,
                1, 5, 9, 5, 11, 4, 11, 10, 2, 10, 7, 6, 7, 1, 8,
                3, 9, 4, 3, 4, 2, 3, 2, 6, 3, 6, 8, 3, 8, 9,
                4, 9, 5, 2, 4, 11, 6, 2, 10, 8, 6, 7, 9, 8, 1
            };
            // Wicklung prüfen: Die Normale jeder Fläche muss nach außen zeigen.
            for (int i = 0; i < t.Length; i += 3)
            {
                var a = v[t[i]];
                var b = v[t[i + 1]];
                var c = v[t[i + 2]];
                if (Vector3.Dot(Vector3.Cross(b - a, c - a), a + b + c) < 0f)
                {
                    int tmp = t[i + 1];
                    t[i + 1] = t[i + 2];
                    t[i + 2] = tmp;
                }
            }
            var vertices = new List<Vector3>(v);
            var triangles = new List<int>(t.Length * 4);
            var midpoints = new Dictionary<(int, int), int>();
            int Midpoint(int a, int b)
            {
                var key = a < b ? (a, b) : (b, a);
                if (midpoints.TryGetValue(key, out int index)) return index;
                index = vertices.Count;
                vertices.Add((v[a] + v[b]).normalized);
                midpoints.Add(key, index);
                return index;
            }
            for (int i = 0; i < t.Length; i += 3)
            {
                int a = t[i], b = t[i + 1], c = t[i + 2];
                int ab = Midpoint(a, b), bc = Midpoint(b, c), ca = Midpoint(c, a);
                triangles.AddRange(new[] { a, ab, ca, ab, b, bc, ca, bc, c, ab, bc, ca });
            }
            _icoVerts = vertices.ToArray();
            _icoTris = triangles.ToArray();
        }
    }
}
