using UnityEngine;

namespace Deutschland.World
{
    /// <summary>
    /// Macht aus einer flachen Fläche Wasser: glänzendes Material mit Wellentextur, die langsam fließt.
    /// Der Rhein fließt nach Norden, wie sich das gehört.
    /// </summary>
    [RequireComponent(typeof(Renderer))]
    public class WaterSurface : MonoBehaviour
    {
        [Tooltip("Meter pro Wellenkachel.")]
        public float waveSize = 14f;
        [Tooltip("Fließgeschwindigkeit in Kacheln pro Sekunde (x, z).")]
        public Vector2 flow = new Vector2(0.004f, 0.02f);

        public bool worldUvs;
        Material _mat;
        Vector2 _offset;

        void Start()
        {
            var r = GetComponent<Renderer>();
            var color = r.sharedMaterial != null ? r.sharedMaterial.color : new Color(0.15f, 0.33f, 0.42f);
            _mat = WorldMaterials.Water(color);
            // Die Fläche ist ein skalierter Würfel: Kacheln aus der Größe in Metern ableiten.
            var s = transform.lossyScale;
            _mat.mainTextureScale = worldUvs ? Vector2.one :
                new Vector2(Mathf.Max(1f, s.x / waveSize), Mathf.Max(1f, s.z / waveSize));
            r.sharedMaterial = _mat;
        }

        void Update()
        {
            if (_mat == null) return;
            _offset += flow * Time.deltaTime;
            _offset.x = Mathf.Repeat(_offset.x, 1f);
            _offset.y = Mathf.Repeat(_offset.y, 1f);
            _mat.mainTextureOffset = _offset;
        }

        void OnDestroy()
        {
            if (_mat != null) Destroy(_mat);
        }
    }
}
