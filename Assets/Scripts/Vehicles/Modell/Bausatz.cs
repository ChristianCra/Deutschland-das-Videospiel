using System.Collections.Generic;
using UnityEngine;

namespace Deutschland.Vehicles.Modell
{
    /// <summary>
    /// Sammelt die Einzelteile eines Fahrzeugs (Mesh, Lage, Material) und backt sie zu wenigen Meshes:
    /// eins pro Material plus eine Konturlinie. Ein Auto aus 80 Teilen wird so zu einer Handvoll Renderer.
    /// </summary>
    public class Bausatz
    {
        readonly Dictionary<Material, List<CombineInstance>> _teile = new Dictionary<Material, List<CombineInstance>>();
        readonly List<Material> _reihenfolge = new List<Material>();
        readonly List<CombineInstance> _kontur;
        readonly Material _festesMaterial;

        public Bausatz() { _kontur = new List<CombineInstance>(); }

        /// <summary>Teilgruppe mit einem festen Material (z. B. Blinker). Die Kontur landet beim Hauptbausatz.</summary>
        Bausatz(Bausatz haupt, Material fest)
        {
            _kontur = haupt._kontur;
            _festesMaterial = fest;
        }

        public Bausatz Gruppe(Material fest) => new Bausatz(this, fest);

        public bool Leer => _reihenfolge.Count == 0;

        public void Teil(Mesh mesh, Vector3 pos, Quaternion rot, Vector3 skala, Material mat, bool kontur = true)
        {
            if (mesh == null) return;
            mat = _festesMaterial != null ? _festesMaterial : mat;
            var ci = new CombineInstance { mesh = mesh, transform = Matrix4x4.TRS(pos, rot, skala) };
            if (!_teile.TryGetValue(mat, out var list))
            {
                list = new List<CombineInstance>();
                _teile[mat] = list;
                _reihenfolge.Add(mat);
            }
            list.Add(ci);
            if (kontur) _kontur.Add(ci);
        }

        /// <summary>Abgerundeter Kasten. radius wird auf die halbe kleinste Kante begrenzt.</summary>
        public void Kasten(Vector3 mitte, Vector3 groesse, float radius, Material mat, MeshKit.Schraege s = default, Quaternion? rot = null, bool kontur = true)
        {
            Teil(MeshKit.RundKasten(groesse, radius, s), mitte, rot ?? Quaternion.identity, Vector3.one, mat, kontur);
        }

        /// <summary>Stange von a nach b mit quadratischem, rundem Querschnitt.</summary>
        public void Balken(Vector3 a, Vector3 b, float dicke, Material mat, bool kontur = true)
        {
            var d = b - a;
            float len = d.magnitude;
            if (len < 0.001f) return;
            var up = Mathf.Abs(Vector3.Dot(d.normalized, Vector3.up)) > 0.95f ? Vector3.forward : Vector3.up;
            Kasten((a + b) * 0.5f, new Vector3(dicke, dicke, len + dicke * 0.5f), dicke * 0.5f, mat, default, Quaternion.LookRotation(d, up), kontur);
        }

        /// <summary>Drehteil, dessen Achse in Richtung <paramref name="achse"/> zeigt.</summary>
        public void Dreh(Vector2[] profil, Vector3 pos, Vector3 achse, Material mat, float skala = 1f, int segmente = 16, bool kontur = true)
        {
            Teil(MeshKit.Drehteil(profil, segmente), pos, Quaternion.FromToRotation(Vector3.up, achse), Vector3.one * skala, mat, kontur);
        }

        /// <summary>Zylinder: Achse, Durchmesser, Länge.</summary>
        public void Zylinder(Vector3 pos, Vector3 achse, float durchmesser, float laenge, Material mat, int segmente = 14, bool kontur = true)
        {
            Teil(MeshKit.Zylinder(segmente), pos, Quaternion.FromToRotation(Vector3.up, achse), new Vector3(durchmesser, laenge, durchmesser), mat, kontur);
        }

        /// <summary>Kugel bzw. Ei (Kapsel mit voller Rundung).</summary>
        public void Kugel(Vector3 pos, Vector3 groesse, Material mat, bool kontur = true)
        {
            float r = Mathf.Min(groesse.x, Mathf.Min(groesse.y, groesse.z)) * 0.5f;
            Teil(MeshKit.RundKasten(groesse, r, default, 4), pos, Quaternion.identity, Vector3.one, mat, kontur);
        }

        /// <summary>Halber Ring über einem Rad (Radlauf, Kotflügel). Achse = X, Bogen nach oben.</summary>
        public void Radlauf(Vector3 radMitte, float innen, float aussen, float breite, Material mat, bool kontur = true)
        {
            var profil = new[]
            {
                new Vector2(innen, -breite * 0.5f), new Vector2(aussen - 0.02f, -breite * 0.5f), new Vector2(aussen, -breite * 0.5f + 0.02f),
                new Vector2(aussen, breite * 0.5f - 0.02f), new Vector2(aussen - 0.02f, breite * 0.5f), new Vector2(innen, breite * 0.5f)
            };
            // Profil-Y → Fahrzeug-X (Achse), Profil-Z → oben.
            Teil(MeshKit.Drehteil(profil, 12, 180f), radMitte, Quaternion.LookRotation(Vector3.up, Vector3.right), Vector3.one, mat, kontur);
        }

        /// <summary>Backt alles zu einem Mesh mit einem Untermesh pro Material.</summary>
        public Mesh Backen(out Material[] materialien)
        {
            materialien = _reihenfolge.ToArray();
            if (_reihenfolge.Count == 0) return null;
            var proMaterial = new CombineInstance[_reihenfolge.Count];
            for (int i = 0; i < _reihenfolge.Count; i++)
            {
                var einzel = new Mesh { indexFormat = UnityEngine.Rendering.IndexFormat.UInt32 };
                einzel.CombineMeshes(_teile[_reihenfolge[i]].ToArray(), true, true);
                proMaterial[i] = new CombineInstance { mesh = einzel, transform = Matrix4x4.identity };
            }
            var m = new Mesh { name = "Fahrzeug", indexFormat = UnityEngine.Rendering.IndexFormat.UInt32 };
            m.CombineMeshes(proMaterial, false, false);
            m.RecalculateBounds();
            foreach (var ci in proMaterial) Object.Destroy(ci.mesh);
            return m;
        }

        /// <summary>Alle Teile mit Kontur in einem Mesh, Normalen an Kanten gemittelt.</summary>
        public Mesh BackenKontur()
        {
            if (_kontur.Count == 0) return null;
            var roh = new Mesh { indexFormat = UnityEngine.Rendering.IndexFormat.UInt32 };
            roh.CombineMeshes(_kontur.ToArray(), true, true);
            var m = MeshKit.KonturVersion(roh);
            Object.Destroy(roh);
            return m;
        }
    }
}
