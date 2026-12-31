using UnityEngine;

namespace Deutschland.World
{
    /// <summary>Schwebender Name über einer Figur, schaut immer zur Kamera.</summary>
    public class NameTag : MonoBehaviour
    {
        public string text;
        public float height = 2.6f;
        public Color color = Color.white;

        TextMesh _mesh;
        Transform _cam;

        void Start()
        {
            var go = new GameObject("NameTag");
            go.transform.SetParent(transform, false);
            go.transform.localPosition = Vector3.up * height;
            _mesh = go.AddComponent<TextMesh>();
            var font = Resources.Load<Font>("Grafik/Schrift") ?? Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            _mesh.font = font;
            _mesh.GetComponent<MeshRenderer>().sharedMaterial = Vehicles.Modell.Fahrzeugmodelle.SchriftMaterial(font);
            _mesh.text = text;
            _mesh.color = color;
            _mesh.anchor = TextAnchor.LowerCenter;
            _mesh.alignment = TextAlignment.Center;
            _mesh.characterSize = 0.041f;
            _mesh.fontSize = 96;
            if (Camera.main != null) _cam = Camera.main.transform;
        }

        public void SetText(string value)
        {
            text = value;
            if (_mesh != null) _mesh.text = value;
        }

        void LateUpdate()
        {
            if (_mesh == null || _cam == null) return;
            _mesh.transform.rotation = _cam.rotation;
        }
    }
}
