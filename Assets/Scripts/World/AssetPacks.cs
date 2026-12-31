using System.Collections.Generic;
using Deutschland.Data;
using UnityEngine;

namespace Deutschland.World
{
    /// <summary>
    /// Import-Hook für fertige Modelle (z. B. CC0-Pakete von Kenney oder Quaternius).
    /// Modell als Prefab oder FBX nach Assets/Resources/Modelle/… legen und in grafik.json unter "modelle"
    /// eintragen: { "id": "baum_laub", "resource": "Modelle/Kenney/tree_oak" }.
    /// Das Spiel setzt dann dieses Modell statt der eigenen Low-Poly-Form ein, eingepasst in die Spielgröße.
    /// Fehlt das Modell, bleibt alles wie vorher.
    /// </summary>
    public static class AssetPacks
    {
        static readonly Dictionary<string, ModellData> _byId = new Dictionary<string, ModellData>();
        static readonly Dictionary<string, GameObject> _prefabs = new Dictionary<string, GameObject>();
        static readonly HashSet<string> _missing = new HashSet<string>();
        static bool _ready;

        public static void Init(GrafikDatabase grafik)
        {
            _byId.Clear();
            _prefabs.Clear();
            _missing.Clear();
            _ready = true;
            if (grafik == null || grafik.modelle == null) return;
            foreach (var m in grafik.modelle)
                if (m != null && !string.IsNullOrEmpty(m.id) && !string.IsNullOrEmpty(m.resource)) _byId[m.id] = m;
        }

        static void EnsureReady()
        {
            if (_ready) return;
            var gm = Core.GameManager.Instance;
            Init(gm != null && gm.Database != null ? gm.Database.Grafik : null);
        }

        /// <summary>True, wenn für diese ID ein Modell eingetragen ist und gefunden wird.</summary>
        public static bool Has(string id) => Prefab(id) != null;

        static GameObject Prefab(string id)
        {
            EnsureReady();
            if (string.IsNullOrEmpty(id) || !_byId.TryGetValue(id, out var data)) return null;
            if (_prefabs.TryGetValue(id, out var cached)) return cached;
            var prefab = Resources.Load<GameObject>(data.resource);
            if (prefab == null && _missing.Add(id))
                Debug.LogWarning($"[Grafik] Modell für '{id}' nicht gefunden: Assets/Resources/{data.resource}. Es bleibt bei der eingebauten Form.");
            _prefabs[id] = prefab;
            return prefab;
        }

        /// <summary>
        /// Setzt das Modell für id an localPosition unter parent, gedreht um rotY,
        /// eingepasst in size (Breite, Höhe, Tiefe). Gibt false zurück, wenn es kein Modell gibt.
        /// </summary>
        public static bool TrySpawn(string id, Transform parent, Vector3 localPosition, float rotY, Vector3 size)
        {
            var prefab = Prefab(id);
            if (prefab == null) return false;
            var data = _byId[id];

            // Erst frei im Ursprung, ungedreht: so ist der Umriss der Renderer genau der des Modells.
            var go = Object.Instantiate(prefab, Vector3.zero, Quaternion.identity);
            go.name = id;
            var baseScale = go.transform.localScale;
            // Eigene Kollision haben die Spielobjekte schon. Physik aus dem Modell würde stören.
            foreach (var c in go.GetComponentsInChildren<Collider>(true))
            {
                c.enabled = false;
                Object.Destroy(c);
            }
            foreach (var r in go.GetComponentsInChildren<Rigidbody>(true)) Object.Destroy(r);

            float scale = Mathf.Max(0.0001f, data.skala);
            Vector3 offset = Vector3.zero;

            if (data.einpassen && TryBounds(go, out var b))
            {
                // Gleichmäßig skalieren, sodass das Modell in die Spielgröße passt (Achsen mit 0 zählen nicht).
                float fit = float.MaxValue;
                if (size.x > 0f && b.size.x > 0.001f) fit = Mathf.Min(fit, size.x / b.size.x);
                if (size.y > 0f && b.size.y > 0.001f) fit = Mathf.Min(fit, size.y / b.size.y);
                if (size.z > 0f && b.size.z > 0.001f) fit = Mathf.Min(fit, size.z / b.size.z);
                if (fit == float.MaxValue) fit = 1f;
                scale *= fit;
                // Unterkante auf den Boden, Mitte auf den Punkt.
                offset = -new Vector3(b.center.x, b.min.y, b.center.z) * scale;
            }

            var rot = Quaternion.Euler(0f, rotY + data.drehungY, 0f);
            go.transform.SetParent(parent, false);
            go.transform.localScale = baseScale * scale;
            go.transform.localRotation = rot;
            go.transform.localPosition = localPosition + rot * offset;
            return true;
        }

        /// <summary>Umriss aller Renderer, solange das Modell ungedreht im Ursprung steht.</summary>
        static bool TryBounds(GameObject go, out Bounds bounds)
        {
            bounds = new Bounds();
            bool any = false;
            foreach (var r in go.GetComponentsInChildren<Renderer>(true))
            {
                if (!any) { bounds = r.bounds; any = true; }
                else bounds.Encapsulate(r.bounds);
            }
            return any;
        }

        /// <summary>Für das Editor-Menü: welche Einträge gefunden werden.</summary>
        public static IEnumerable<(string id, string resource, bool found)> Report(GrafikDatabase grafik)
        {
            if (grafik == null || grafik.modelle == null) yield break;
            foreach (var m in grafik.modelle)
                if (m != null) yield return (m.id, m.resource, Resources.Load<GameObject>(m.resource) != null);
        }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void ResetStatics()
        {
            _byId.Clear();
            _prefabs.Clear();
            _missing.Clear();
            _ready = false;
        }
    }
}
