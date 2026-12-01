using System.Collections.Generic;
using UnityEngine;

namespace Deutschland.Vehicles.Modell
{
    /// <summary>
    /// Kleine Mesh-Werkstatt für die Fahrzeuge: abgerundete (auch schräge) Kästen und Drehteile.
    /// Alles wird zur Laufzeit erzeugt und zwischengespeichert, es gibt keine Modelldateien.
    /// Runde Kanten und weiche Normalen sind der halbe Comic-Look.
    /// </summary>
    public static class MeshKit
    {
        /// <summary>Verformung eines Kastens nach oben hin: oben schmaler, Front und Heck schräg.</summary>
        public struct Schraege
        {
            /// <summary>Breite oben als Anteil der Breite unten (1 = gerade Seiten).</summary>
            public float obenBreite;
            /// <summary>So viele Meter rückt die Vorderkante oben nach hinten (Windschutzscheibe).</summary>
            public float vorne;
            /// <summary>So viele Meter rückt die Hinterkante oben nach vorne (Heckscheibe).</summary>
            public float hinten;

            public static readonly Schraege Keine = new Schraege { obenBreite = 1f };

            public Schraege(float obenBreite, float vorne = 0f, float hinten = 0f)
            {
                this.obenBreite = obenBreite;
                this.vorne = vorne;
                this.hinten = hinten;
            }

            public bool IstGerade => Mathf.Approximately(obenBreite, 1f) && Mathf.Approximately(vorne, 0f) && Mathf.Approximately(hinten, 0f);
        }

        static readonly Dictionary<string, Mesh> _cache = new Dictionary<string, Mesh>();

        static string Key(string art, params float[] werte)
        {
            var sb = new System.Text.StringBuilder(art);
            foreach (var w in werte) sb.Append('|').Append(Mathf.RoundToInt(w * 1000f));
            return sb.ToString();
        }

        /// <summary>
        /// Kasten mit runden Kanten, Mittelpunkt im Ursprung. radius = halbe kleinste Kante ergibt Kapsel oder Kugel.
        /// </summary>
        public static Mesh RundKasten(Vector3 groesse, float radius, Schraege s = default, int segmente = 3)
        {
            if (s.obenBreite <= 0f) s.obenBreite = 1f;
            groesse = new Vector3(Mathf.Max(0.005f, groesse.x), Mathf.Max(0.005f, groesse.y), Mathf.Max(0.005f, groesse.z));
            var h = groesse * 0.5f;
            float r = Mathf.Clamp(radius, 0.001f, Mathf.Min(h.x, Mathf.Min(h.y, h.z)));
            string key = Key("kasten", groesse.x, groesse.y, groesse.z, r, s.obenBreite, s.vorne, s.hinten, segmente);
            if (_cache.TryGetValue(key, out var m) && m != null) return m;

            var xs = Achse(h.x, r, segmente);
            var ys = Achse(h.y, r, segmente);
            var zs = Achse(h.z, r, segmente);

            var verts = new List<Vector3>();
            var norms = new List<Vector3>();
            var tris = new List<int>();
            var index = new Dictionary<Vector3Int, int>();

            // Sechs Seiten: Achse der Normalen, Vorzeichen, und die zwei Achsen in der Fläche.
            for (int achse = 0; achse < 3; achse++)
            {
                for (int vz = -1; vz <= 1; vz += 2)
                {
                    int ua = (achse + 1) % 3, va = (achse + 2) % 3;
                    var us = ua == 0 ? xs : ua == 1 ? ys : zs;
                    var vs = va == 0 ? xs : va == 1 ? ys : zs;
                    var ids = new int[us.Count, vs.Count];
                    var roh = new Vector3[us.Count, vs.Count];
                    for (int i = 0; i < us.Count; i++)
                    {
                        for (int j = 0; j < vs.Count; j++)
                        {
                            var p = Vector3.zero;
                            p[achse] = vz * h[achse];
                            p[ua] = us[i];
                            p[va] = vs[j];
                            roh[i, j] = p;
                            ids[i, j] = Punkt(p, h, r, s, verts, norms, index);
                        }
                    }
                    var aussen = Vector3.zero;
                    aussen[achse] = vz;
                    for (int i = 0; i < us.Count - 1; i++)
                    {
                        for (int j = 0; j < vs.Count - 1; j++)
                        {
                            Dreieck(tris, ids[i, j], ids[i + 1, j], ids[i + 1, j + 1], roh[i, j], roh[i + 1, j], roh[i + 1, j + 1], aussen);
                            Dreieck(tris, ids[i, j], ids[i + 1, j + 1], ids[i, j + 1], roh[i, j], roh[i + 1, j + 1], roh[i, j + 1], aussen);
                        }
                    }
                }
            }

            m = Fertig("Rundkasten", verts, norms, tris);
            _cache[key] = m;
            return m;
        }

        /// <summary>Stützstellen einer Achse: nur in den runden Kanten, die flache Mitte braucht keine.</summary>
        static List<float> Achse(float h, float r, int segmente)
        {
            var list = new List<float>();
            for (int k = 0; k <= segmente; k++)
            {
                float t = (float)k / segmente;
                // Gleichmäßige Winkel statt gleichmäßiger Strecke: rundere Kanten bei wenig Punkten.
                float d = r * (1f - Mathf.Tan(Mathf.PI * 0.25f * (1f - t)));
                list.Add(-h + d);
            }
            for (int k = segmente; k >= 0; k--) list.Add(-list[k]);
            list.Sort();
            var sauber = new List<float>();
            foreach (var v in list)
                if (sauber.Count == 0 || v - sauber[sauber.Count - 1] > 0.0005f) sauber.Add(v);
            return sauber;
        }

        static int Punkt(Vector3 p, Vector3 h, float r, Schraege s, List<Vector3> verts, List<Vector3> norms, Dictionary<Vector3Int, int> index)
        {
            var innen = new Vector3(
                Mathf.Clamp(p.x, -(h.x - r), h.x - r),
                Mathf.Clamp(p.y, -(h.y - r), h.y - r),
                Mathf.Clamp(p.z, -(h.z - r), h.z - r));
            var d = p - innen;
            var n = d.sqrMagnitude > 1e-12f ? d.normalized : Vector3.up;
            var pos = innen + n * r;

            if (!s.IstGerade)
            {
                // Schräge als glattes Feld: Breite skaliert mit der Höhe, Front und Heck verschieben sich linear.
                float t = (pos.y + h.y) / (2f * h.y);
                float u = (pos.z + h.z) / (2f * h.z);
                float sx = Mathf.Lerp(1f, s.obenBreite, t);
                float shift = t * Mathf.Lerp(s.hinten, -s.vorne, u);
                float x0 = pos.x;
                pos = new Vector3(x0 * sx, pos.y, pos.z + shift);

                // Normale mit der inversen Transponierten der Jacobi-Matrix mitdrehen.
                var j = Matrix4x4.identity;
                j.m00 = sx;
                j.m01 = x0 * (s.obenBreite - 1f) / (2f * h.y);
                j.m21 = Mathf.Lerp(s.hinten, -s.vorne, u) / (2f * h.y);
                j.m22 = 1f + t * (-s.vorne - s.hinten) / (2f * h.z);
                n = j.inverse.transpose.MultiplyVector(n).normalized;
            }

            var key = new Vector3Int(Mathf.RoundToInt(pos.x * 10000f), Mathf.RoundToInt(pos.y * 10000f), Mathf.RoundToInt(pos.z * 10000f));
            if (index.TryGetValue(key, out int id)) return id;
            id = verts.Count;
            verts.Add(pos);
            norms.Add(n);
            index[key] = id;
            return id;
        }

        static void Dreieck(List<int> tris, int a, int b, int c, Vector3 pa, Vector3 pb, Vector3 pc, Vector3 aussen)
        {
            if (a == b || b == c || a == c) return;
            var n = Vector3.Cross(pb - pa, pc - pa);
            if (n.sqrMagnitude < 1e-14f) return;
            if (Vector3.Dot(n, aussen) >= 0f) { tris.Add(a); tris.Add(b); tris.Add(c); }
            else { tris.Add(a); tris.Add(c); tris.Add(b); }
        }

        /// <summary>
        /// Drehteil um die Y-Achse aus einem Profil (x = Radius, y = Höhe), von unten nach oben.
        /// Ein doppelter Punkt im Profil ergibt eine scharfe Kante. bogen = 360 für ganz, 180 für einen Halbkreis (oben).
        /// </summary>
        public static Mesh Drehteil(Vector2[] profil, int segmente = 16, float bogen = 360f)
        {
            var sb = new System.Text.StringBuilder("dreh");
            foreach (var p in profil) sb.Append('|').Append(Mathf.RoundToInt(p.x * 1000f)).Append(',').Append(Mathf.RoundToInt(p.y * 1000f));
            sb.Append('|').Append(segmente).Append('|').Append(Mathf.RoundToInt(bogen));
            string key = sb.ToString();
            if (_cache.TryGetValue(key, out var m) && m != null) return m;

            int n = profil.Length;
            var normal2 = new Vector2[n];
            for (int i = 0; i < n; i++)
            {
                Vector2 t;
                bool gleichVor = i > 0 && (profil[i] - profil[i - 1]).sqrMagnitude < 1e-10f;
                bool gleichNach = i < n - 1 && (profil[i] - profil[i + 1]).sqrMagnitude < 1e-10f;
                if (i == 0 || gleichVor) t = profil[Mathf.Min(n - 1, i + 1)] - profil[i];
                else if (i == n - 1 || gleichNach) t = profil[i] - profil[i - 1];
                else t = (profil[i] - profil[i - 1]).normalized + (profil[i + 1] - profil[i]).normalized;
                if (gleichVor && i + 1 < n) t = profil[i + 1] - profil[i];
                if (gleichNach && i > 0) t = profil[i] - profil[i - 1];
                if (t.sqrMagnitude < 1e-12f) t = Vector2.up;
                t.Normalize();
                normal2[i] = new Vector2(t.y, -t.x);
            }

            bool ganz = bogen >= 359.9f;
            int ringe = ganz ? segmente : segmente + 1;
            var verts = new List<Vector3>();
            var norms = new List<Vector3>();
            for (int k = 0; k < ringe; k++)
            {
                // Halbkreis von +X über +Z... gedreht, damit der Bogen oben (+Z im Profilraum = +Y nach dem Kippen) liegt.
                float phi = Mathf.Deg2Rad * (ganz ? 360f * k / segmente : bogen * k / segmente);
                float c = Mathf.Cos(phi), s = Mathf.Sin(phi);
                for (int i = 0; i < n; i++)
                {
                    verts.Add(new Vector3(profil[i].x * c, profil[i].y, profil[i].x * s));
                    norms.Add(new Vector3(normal2[i].x * c, normal2[i].y, normal2[i].x * s).normalized);
                }
            }

            var tris = new List<int>();
            int schritte = segmente;
            for (int k = 0; k < schritte; k++)
            {
                int k2 = ganz ? (k + 1) % segmente : k + 1;
                for (int i = 0; i < n - 1; i++)
                {
                    if ((profil[i] - profil[i + 1]).sqrMagnitude < 1e-10f) continue;
                    int a = k * n + i, b = k * n + i + 1, c = k2 * n + i + 1, d = k2 * n + i;
                    var aussen = (norms[a] + norms[b] + norms[c] + norms[d]);
                    Dreieck(tris, a, b, c, verts[a], verts[b], verts[c], aussen);
                    Dreieck(tris, a, c, d, verts[a], verts[c], verts[d], aussen);
                }
            }

            if (!ganz)
            {
                // Schnittflächen des Halbkreises schließen (flache Unterseite).
                foreach (int k in new[] { 0, segmente })
                {
                    float phi = Mathf.Deg2Rad * bogen * k / segmente;
                    // Normale der Schnittfläche: senkrecht zur Schnittebene, vom Körper weg.
                    var tangente = new Vector3(Mathf.Cos(phi), 0f, Mathf.Sin(phi));
                    var nrm = Vector3.Cross(Vector3.up, tangente).normalized * (k == 0 ? 1f : -1f);
                    int start = verts.Count;
                    for (int i = 0; i < n; i++)
                    {
                        verts.Add(new Vector3(profil[i].x * tangente.x, profil[i].y, profil[i].x * tangente.z));
                        norms.Add(nrm);
                    }
                    // Fächer zwischen Profil und Achse.
                    int achseStart = verts.Count;
                    for (int i = 0; i < n; i++)
                    {
                        verts.Add(new Vector3(0f, profil[i].y, 0f));
                        norms.Add(nrm);
                    }
                    for (int i = 0; i < n - 1; i++)
                    {
                        int a = start + i, b = start + i + 1, c = achseStart + i + 1, d = achseStart + i;
                        Dreieck(tris, a, b, c, verts[a], verts[b], verts[c], nrm);
                        Dreieck(tris, a, c, d, verts[a], verts[c], verts[d], nrm);
                    }
                }
            }

            m = Fertig("Drehteil", verts, norms, tris);
            _cache[key] = m;
            return m;
        }

        /// <summary>Einfacher Zylinder um Y: Durchmesser 1, Höhe 1, Mitte im Ursprung. Mit kleiner Fase.</summary>
        public static Mesh Zylinder(int segmente = 14, float fase = 0.08f)
        {
            float f = Mathf.Clamp(fase, 0f, 0.24f);
            return Drehteil(new[]
            {
                new Vector2(0f, -0.5f), new Vector2(0.5f - f, -0.5f), new Vector2(0.5f, -0.5f + f),
                new Vector2(0.5f, 0.5f - f), new Vector2(0.5f - f, 0.5f), new Vector2(0f, 0.5f)
            }, segmente);
        }

        static Mesh Fertig(string name, List<Vector3> verts, List<Vector3> norms, List<int> tris)
        {
            var m = new Mesh { name = name };
            if (verts.Count > 65000) m.indexFormat = UnityEngine.Rendering.IndexFormat.UInt32;
            m.SetVertices(verts);
            m.SetNormals(norms);
            m.SetTriangles(tris, 0);
            m.RecalculateBounds();
            return m;
        }

        /// <summary>
        /// Kopie eines Meshes mit gemittelten Normalen an gleichen Positionen. Für die Konturlinie:
        /// sonst reißt der aufgeblähte Rand an harten Kanten auf.
        /// </summary>
        public static Mesh KonturVersion(Mesh quelle)
        {
            var verts = quelle.vertices;
            var norms = quelle.normals;
            var summe = new Dictionary<Vector3Int, Vector3>();
            var keys = new Vector3Int[verts.Length];
            for (int i = 0; i < verts.Length; i++)
            {
                var k = new Vector3Int(Mathf.RoundToInt(verts[i].x * 2000f), Mathf.RoundToInt(verts[i].y * 2000f), Mathf.RoundToInt(verts[i].z * 2000f));
                keys[i] = k;
                summe.TryGetValue(k, out var s);
                summe[k] = s + norms[i];
            }
            var neu = new Vector3[verts.Length];
            for (int i = 0; i < verts.Length; i++)
            {
                var n = summe[keys[i]];
                neu[i] = n.sqrMagnitude > 1e-10f ? n.normalized : norms[i];
            }
            var m = new Mesh { name = quelle.name + " Kontur", indexFormat = quelle.indexFormat };
            m.vertices = verts;
            m.normals = neu;
            m.triangles = quelle.triangles;
            m.RecalculateBounds();
            return m;
        }
    }
}
