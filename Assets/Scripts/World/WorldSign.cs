using Deutschland.Vehicles.Modell;
using UnityEngine;
using UnityEngine.Rendering;

namespace Deutschland.World
{
    [RequireComponent(typeof(TextMesh))]
    public sealed class WorldSign : MonoBehaviour
    {
        public Vector2 boardSize;
        TextMesh _text;
        MeshRenderer _renderer;

        void Awake()
        {
            _text = GetComponent<TextMesh>();
            _renderer = GetComponent<MeshRenderer>();
            _renderer.sharedMaterial = Fahrzeugmodelle.SchriftMaterial(_text.font);
            _renderer.shadowCastingMode = ShadowCastingMode.Off;
        }

        void LateUpdate()
        {
            var size = _renderer.bounds.size;
            float width = Vector3.Dot(new Vector3(Mathf.Abs(transform.right.x), 0f, Mathf.Abs(transform.right.z)), size);
            if (width <= 0.001f || size.y <= 0.001f) return;
            _text.characterSize *= Mathf.Min(1f, 0.90f * boardSize.x / width, 0.82f * boardSize.y / size.y);
            enabled = false;
        }
    }
}
