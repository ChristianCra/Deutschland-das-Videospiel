using UnityEngine;

namespace Deutschland.Player
{
    /// <summary>
    /// Dampfwolke nach einem Vape-Zug: ein paar weiße Kugeln, die aufsteigen, größer werden und verblassen.
    /// Ohne Partikelsystem, damit sie mit jedem Shader und ohne Asset funktioniert.
    /// </summary>
    public class VapeCloud : MonoBehaviour
    {
        const int Puffs = 7;
        const float Lifetime = 2.2f;

        Transform[] _puffs;
        Vector3[] _drift;
        Material _mat;
        float _age;
        float _size = 1f;
        Vector3 _wind = Vector3.zero;

        /// <param name="size">1 = normaler Zug, größer = dickere Wolke.</param>
        /// <param name="wind">Zusätzliche Drift in m/s, z. B. Blickrichtung beim Ausatmen.</param>
        public static void Spawn(Vector3 position, float size = 1f, Vector3 wind = default)
        {
            var go = new GameObject("Vape-Wolke");
            go.transform.position = position;
            var cloud = go.AddComponent<VapeCloud>();
            cloud._size = Mathf.Max(0.1f, size);
            cloud._wind = wind;
        }

        void Start()
        {
            _mat = new Material(World.WorldMaterials.Get(new Color(0.92f, 0.95f, 1f)));
            MakeTransparent(_mat);
            _puffs = new Transform[Puffs];
            _drift = new Vector3[Puffs];
            var mesh = World.WorldMaterials.SphereMesh;
            for (int i = 0; i < Puffs; i++)
            {
                var p = new GameObject("Dampf");
                p.transform.SetParent(transform, false);
                p.transform.localPosition = Random.insideUnitSphere * 0.15f * _size;
                p.transform.localScale = Vector3.one * Random.Range(0.15f, 0.3f) * _size;
                p.AddComponent<MeshFilter>().sharedMesh = mesh;
                var r = p.AddComponent<MeshRenderer>();
                r.sharedMaterial = _mat;
                r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
                _puffs[i] = p.transform;
                _drift[i] = new Vector3(Random.Range(-0.5f, 0.5f), Random.Range(0.4f, 0.9f), Random.Range(-0.5f, 0.5f)) + _wind;
            }
        }

        void Update()
        {
            _age += Time.deltaTime;
            float t = _age / Lifetime;
            if (t >= 1f)
            {
                Destroy(gameObject);
                return;
            }
            for (int i = 0; i < Puffs; i++)
            {
                _puffs[i].localPosition += _drift[i] * Time.deltaTime;
                _puffs[i].localScale += Vector3.one * (0.6f * _size * Time.deltaTime);
            }
            var c = _mat.color;
            c.a = 0.75f * (1f - t);
            _mat.color = c;
        }

        void OnDestroy()
        {
            if (_mat != null) Destroy(_mat);
        }

        /// <summary>Standard-Shader auf "Fade" stellen (eingebaute Pipeline). Andere Shader bleiben deckend und schrumpfen nur weg.</summary>
        static void MakeTransparent(Material m)
        {
            if (!m.HasProperty("_Mode")) return;
            m.SetFloat("_Mode", 2f);
            m.SetInt("_SrcBlend", (int)UnityEngine.Rendering.BlendMode.SrcAlpha);
            m.SetInt("_DstBlend", (int)UnityEngine.Rendering.BlendMode.OneMinusSrcAlpha);
            m.SetInt("_ZWrite", 0);
            m.DisableKeyword("_ALPHATEST_ON");
            m.EnableKeyword("_ALPHABLEND_ON");
            m.DisableKeyword("_ALPHAPREMULTIPLY_ON");
            m.renderQueue = (int)UnityEngine.Rendering.RenderQueue.Transparent;
        }
    }
}
