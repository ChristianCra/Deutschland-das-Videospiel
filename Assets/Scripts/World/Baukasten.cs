using System.Collections.Generic;
using Deutschland.Vehicles;
using UnityEngine;

namespace Deutschland.World
{
    internal static partial class StreetDetails
    {
        /// <summary>
        /// Sammelt Anbauteile eines Gebäudes und fasst sie pro Material zu einem Mesh zusammen: viele Details, wenige Draw Calls.
        /// Alle Maße in Metern, Vorderseite ist -Z. <see cref="An"/> dreht das Koordinatensystem, z. B. für Seitenwände.
        /// </summary>
        sealed class Baukasten
        {
            static readonly (Vector3 normale, Vector3 oben)[] Seiten =
            {
                (Vector3.back, Vector3.up), (Vector3.forward, Vector3.up), (Vector3.left, Vector3.up),
                (Vector3.right, Vector3.up), (Vector3.up, Vector3.forward), (Vector3.down, Vector3.forward)
            };

            internal readonly Transform wurzel;
            readonly Dictionary<Material, MeshBuilder> _netze = new();
            Vector3 _ort;
            Quaternion _drehung = Quaternion.identity;

            internal Baukasten(Transform eltern, string name)
            {
                wurzel = new GameObject(name).transform;
                wurzel.SetParent(eltern, false);
            }

            internal Baukasten An(float x, float z, float yaw = 0f, float y = 0f)
            {
                _ort = new Vector3(x, y, z);
                _drehung = Quaternion.Euler(0f, yaw, 0f);
                return this;
            }

            Vector3 P(Vector3 v) => _ort + _drehung * v;

            MeshBuilder Netz(Material m)
            {
                if (!_netze.TryGetValue(m, out var netz)) _netze[m] = netz = new MeshBuilder();
                return netz;
            }

            /// <summary>Viereck von vorne: unten links, unten rechts, oben rechts, oben links. kachel = Meter pro Textur.</summary>
            void Flaeche(Material m, Vector3 a, Vector3 b, Vector3 c, Vector3 d, float kachel)
            {
                float u = kachel > 0f ? (b - a).magnitude / kachel : 0f, v = kachel > 0f ? (d - a).magnitude / kachel : 0f;
                Netz(m).Quad(P(a), P(b), P(c), P(d), Vector2.zero, new Vector2(u, 0f), new Vector2(u, v), new Vector2(0f, v));
            }

            internal void Quader(Material m, float x, float y, float z, float w, float h, float d, float kachel = 0f, Quaternion? dreh = null)
            {
                var q = dreh ?? Quaternion.identity;
                Vector3 halb = new Vector3(w, h, d) * .5f, mitte = new(x, y, z);
                foreach (var (normale, oben) in Seiten)
                {
                    Vector3 c = mitte + q * Vector3.Scale(normale, halb);
                    Vector3 r = q * Vector3.Scale(Vector3.Cross(oben, -normale), halb), o = q * Vector3.Scale(oben, halb);
                    Flaeche(m, c - r - o, c + r - o, c + r + o, c - r + o, kachel);
                }
            }

            internal void Balken(Material m, Vector3 a, Vector3 b, float dicke) =>
                Quader(m, (a.x + b.x) * .5f, (a.y + b.y) * .5f, (a.z + b.z) * .5f, dicke, dicke, (b - a).magnitude, 0f,
                    Quaternion.FromToRotation(Vector3.forward, b - a));

            /// <summary>Rundstab oder Kegelstumpf von a nach b.</summary>
            internal void Rund(Material m, Vector3 a, Vector3 b, float ra, float rb, int ecken = 12, float kachel = 0f)
            {
                // Eine Spitze mit Radius 0 hätte keine Fläche für die Normale und würde schwarz.
                rb = Mathf.Max(rb, .005f);
                var netz = Netz(m);
                var achse = (b - a).normalized;
                var u = Vector3.Cross(achse, Mathf.Abs(achse.y) > .9f ? Vector3.right : Vector3.up).normalized;
                var v = Vector3.Cross(u, achse);
                float hoehe = kachel > 0f ? (b - a).magnitude / kachel : 0f;
                // Ganze Kacheln rundum, sonst sieht man die Naht.
                float umfang = kachel > 0f ? Mathf.Max(1f, Mathf.Round(2f * Mathf.PI * Mathf.Max(ra, rb) / kachel)) : 0f;
                Vector3 Kreis(int i) { float w = i * 2f * Mathf.PI / ecken; return u * Mathf.Cos(w) + v * Mathf.Sin(w); }
                for (int i = 0; i < ecken; i++)
                {
                    Vector3 p = Kreis(i), q = Kreis(i + 1);
                    float s = umfang * i / ecken, t = umfang * (i + 1) / ecken;
                    netz.Quad(P(a + p * ra), P(a + q * ra), P(b + q * rb), P(b + p * rb),
                        new Vector2(s, 0f), new Vector2(t, 0f), new Vector2(t, hoehe), new Vector2(s, hoehe));
                    if (rb > .01f) netz.Triangle(P(b), P(b + q * rb), P(b + p * rb));
                    if (ra > .01f) netz.Triangle(P(a), P(a + p * ra), P(a + q * ra));
                }
            }

            /// <summary>Drehkörper um die Hochachse: Radius und Höhe je Ring, für Kuppeln, Zwiebeltürme und Kessel.</summary>
            internal void Profil(Material m, float x, float z, int ecken, params (float r, float y)[] ringe)
            {
                for (int i = 1; i < ringe.Length; i++)
                    Rund(m, new Vector3(x, ringe[i - 1].y, z), new Vector3(x, ringe[i].y, z), ringe[i - 1].r, ringe[i].r, ecken);
            }

            /// <summary>Liegende Scheibe nach vorn, z. B. Uhr, Rosette oder Rundfenster.</summary>
            internal void Scheibe(Material m, float x, float y, float z, float radius, float dicke = .1f, int ecken = 20) =>
                Rund(m, new Vector3(x, y, z + dicke * .5f), new Vector3(x, y, z - dicke * .5f), radius, radius, ecken);

            internal void Blatt(Material m, Vector3 mitte, Vector3 radien, System.Random rng = null) =>
                LowPoly.Blob(Netz(m), P(mitte), radien, rng);

            /// <summary>Satteldach mit First entlang Z und Giebelflächen an beiden Enden. y = Traufe.</summary>
            internal void Satteldach(Material dach, Material giebel, float x, float y, float z, float w, float h, float d, float ueberstand = .5f, float kachel = 2f)
            {
                float winkel = Mathf.Atan2(h, w * .5f), schraege = Mathf.Sqrt(w * w * .25f + h * h) + ueberstand;
                foreach (float s in new[] { -1f, 1f })
                {
                    float versatz = ueberstand * .5f;
                    Quader(dach, x + s * (w * .25f + Mathf.Cos(winkel) * versatz), y + h * .5f - Mathf.Sin(winkel) * versatz + .1f, z,
                        schraege, .22f, d + ueberstand * 2f, kachel, Quaternion.Euler(0f, 0f, -s * winkel * Mathf.Rad2Deg));
                    Vector3 a = new(x - s * w * .5f, y, z + s * d * .5f), c = new(x + s * w * .5f, y, z + s * d * .5f), b = new(x, y + h, z + s * d * .5f);
                    // s = -1 ist die Vorderseite: dort liegt a rechts, also Ecken tauschen.
                    Netz(giebel).Triangle(P(c), P(b), P(a), Vector2.zero, new Vector2(w * .5f, h) / 3f, new Vector2(w / 3f, 0f));
                }
            }

            /// <summary>Zeltdach mit Streifen in zwei Farben.</summary>
            internal void Zeltdach(Material a, Material b, float x, float y, float z, float w, float h, float d, int streifen = 6)
            {
                var spitze = new Vector3(x, y + h, z);
                foreach (var (normale, oben) in Seiten)
                {
                    if (normale.y != 0f) continue;
                    Vector3 halb = new(w * .5f, 0f, d * .5f), c = new Vector3(x, y, z) + Vector3.Scale(normale, halb);
                    Vector3 r = Vector3.Scale(Vector3.Cross(oben, -normale), halb);
                    for (int i = 0; i < streifen; i++)
                        Netz(i % 2 == 0 ? a : b).Triangle(P(c + r * (2f * i / streifen - 1f)), P(spitze), P(c + r * (2f * (i + 1) / streifen - 1f)));
                }
            }

            /// <summary>Fensterraster aus den Fassadentexturen, leuchtet nachts. Nur ganze Achsen und Geschosse.</summary>
            internal void Fassade(string typ, Color farbe, float x, float unten, float z, float w, float h)
            {
                var f = FacadeTextures.Get(typ);
                float u = Mathf.Max(1f, Mathf.Round(w / f.tileWidth * 8f)) / 8f, v = Mathf.Max(1f, Mathf.Round(h / f.tileHeight * 8f)) / 8f;
                Netz(WorldMaterials.Facade(typ, farbe)).Quad(P(new(x - w * .5f, unten, z)), P(new(x + w * .5f, unten, z)),
                    P(new(x + w * .5f, unten + h, z)), P(new(x - w * .5f, unten + h, z)),
                    Vector2.zero, new Vector2(u, 0f), new Vector2(u, v), new Vector2(0f, v));
            }

            internal void Fenster(float x, float y, float z, float w, float h, Color rahmen, float sprosse = 1.5f)
            {
                var holz = WorldMaterials.Get(rahmen);
                Quader(holz, x, y, z, w, h, .14f);
                Quader(Schaufensterglas, x, y, z - .06f, w - .18f, h - .18f, .06f);
                int felder = Mathf.Max(1, Mathf.RoundToInt(w / sprosse));
                for (int i = 1; i < felder; i++) Quader(holz, x - w * .5f + i * w / felder, y, z - .1f, .07f, h - .1f, .05f);
                Quader(holz, x, y - h * .5f - .03f, z - .1f, w + .16f, .08f, .3f);
            }

            /// <summary>Hohes Fenster mit Rundbogen.</summary>
            internal void Bogenfenster(float x, float unten, float z, float w, float h, Material rahmen)
            {
                float r = w * .5f, gerade = h - r;
                Quader(rahmen, x, unten + gerade * .5f, z, w + .3f, gerade + .3f, .12f);
                Scheibe(rahmen, x, unten + gerade, z, r + .15f, .12f);
                Quader(Schaufensterglas, x, unten + gerade * .5f, z - .06f, w, gerade, .06f);
                Scheibe(Schaufensterglas, x, unten + gerade, z - .06f, r, .06f);
                Quader(rahmen, x, unten + h * .5f, z - .1f, .07f, h, .04f);
            }

            internal void Tuer(float x, float z, float w, float h, Color rahmen)
            {
                Fenster(x, h * .5f, z, w, h, rahmen, w > 1.8f ? w * .5f : 9f);
                Quader(WorldMaterials.Get(Metall), x + w * .5f - .25f, h * .45f, z - .15f, .06f, .5f, .07f);
            }

            internal void Rolltor(float x, float z, float w, float h, Color farbe, float unten = 0f)
            {
                Quader(WorldMaterials.Get(Ink), x, unten + h * .5f + .1f, z, w + .4f, h + .2f, .16f);
                Quader(Muster(Surface.RollerDoor, farbe), x, unten + h * .5f, z - .08f, w, h, .1f, 2f);
            }

            internal void Schild(string text, float x, float y, float z, float w, float h, Material tafel, Color schrift)
            {
                if (tafel != null) Quader(tafel, x, y, z, w, h, .14f);
                var halter = new GameObject("Schriftzug").transform;
                halter.SetParent(wurzel, false);
                halter.SetLocalPositionAndRotation(P(new Vector3(x, y, z - .1f)), _drehung);
                Sign(halter, text, 0f, 0f, 0f, h * .2f);
                var mesh = halter.GetComponentInChildren<TextMesh>();
                mesh.color = schrift;
                mesh.alignment = TextAlignment.Center;
                // Passt die Schrift in die Tafel ein.
                mesh.gameObject.AddComponent<WorldSign>().boardSize = new Vector2(w, h);
            }

            internal void Lampe(float x, float y, float z, float w = .5f) =>
                Quader(WorldMaterials.Glow(Ivory, new Color(1f, .86f, .58f), true), x, y, z, w, .16f, .24f);

            internal void Dach(float x, float oben, float z, float w, float d, Color farbe)
            {
                Quader(Muster(Surface.Roof, farbe), x, oben + .1f, z, w, .2f, d, 5f);
                var kante = WorldMaterials.Get(Color.Lerp(farbe, Ink, .5f));
                foreach (float s in new[] { -1f, 1f })
                {
                    Quader(kante, x, oben + .25f, z + s * d * .5f, w + .3f, .5f, .3f);
                    Quader(kante, x + s * w * .5f, oben + .25f, z, .3f, .5f, d);
                }
            }

            internal void Lueftung(float x, float unten, float z)
            {
                Quader(WorldMaterials.Get(Steel), x, unten + .6f, z, 2.6f, 1.2f, 1.6f);
                Quader(Muster(Surface.RollerDoor, Ink), x, unten + .6f, z - .82f, 2.2f, .9f, .06f, 1f);
            }

            /// <summary>Unsichtbarer Kollisionskörper für begehbare Hindernisse.</summary>
            internal void Fest(float x, float y, float z, float w, float h, float d)
            {
                var go = new GameObject("Hindernis");
                go.transform.SetParent(wurzel, false);
                go.transform.SetLocalPositionAndRotation(P(new Vector3(x, y, z)), _drehung);
                go.AddComponent<BoxCollider>().size = new Vector3(w, h, d);
            }

            internal Transform Fertig()
            {
                foreach (var (material, netz) in _netze)
                {
                    var go = new GameObject(wurzel.name + " " + material.name, typeof(MeshFilter), typeof(MeshRenderer));
                    go.transform.SetParent(wurzel, false);
                    go.GetComponent<MeshFilter>().sharedMesh = netz.ToMesh(CityMesher.BuildingMeshPrefix + wurzel.name);
                    go.GetComponent<MeshRenderer>().sharedMaterial = material;
                }
                return wurzel;
            }
        }

        static Material Schaufensterglas => WorldMaterials.Glow(Glass, new Color(.93f, .71f, .4f));

        static void Aus(GameObject teil) => teil.GetComponent<Renderer>().enabled = false;

        /// <summary>Texturiert einen Würfel in echten Metern, damit Ziegel auf allen Seiten gleich groß sind.</summary>
        static void Wand(GameObject cube, Material material, float kachel)
        {
            var s = cube.transform.localScale;
            var mb = new MeshBuilder();
            LowPoly.Box(mb, Vector3.down * .5f, Vector3.one);
            for (int i = 0; i < mb.uvs.Count; i++)
                mb.uvs[i] = Vector2.Scale(mb.uvs[i], new Vector2(Mathf.Abs(mb.normals[i].z) > .5f ? s.x : s.z, s.y) / kachel);
            cube.GetComponent<MeshFilter>().sharedMesh = mb.ToMesh(CityMesher.BuildingMeshPrefix + cube.name);
            cube.GetComponent<Renderer>().sharedMaterial = material;
        }
    }
}
