using UnityEngine;

namespace Deutschland.World
{
    /// <summary>Profile an den Hafencontainern, mit einer gemeinsamen Geometrie in normierter Größe.</summary>
    public sealed class HarborContainerAppearance : MonoBehaviour
    {
        static Mesh _mesh;

        void Start()
        {
            if (_mesh == null)
            {
                var details = new MeshBuilder();
                for (int i = -10; i <= 10; i++)
                {
                    float x = i * 0.044f;
                    LowPoly.Box(details, new Vector3(x, -0.456f, -0.501f), new Vector3(0.012f, 0.912f, 0.028f));
                    LowPoly.Box(details, new Vector3(x, -0.456f, 0.501f), new Vector3(0.012f, 0.912f, 0.028f));
                }
                foreach (float x in new[] { -0.468f, 0.468f })
                    foreach (float z in new[] { -0.484f, 0.484f })
                        LowPoly.Box(details, new Vector3(x, -0.502f, z), new Vector3(0.042f, 1.014f, 0.056f));
                foreach (float z in new[] { -0.491f, 0.491f })
                    LowPoly.Box(details, new Vector3(0f, 0.492f, z), new Vector3(0.98f, 0.025f, 0.036f));
                foreach (float z in new[] { -0.27f, -0.11f, 0.11f, 0.27f })
                    LowPoly.Box(details, new Vector3(0.507f, -0.426f, z), new Vector3(0.022f, 0.852f, 0.022f));
                _mesh = details.ToMesh("Containerprofile");
            }

            var detail = new GameObject("Stahlprofile", typeof(MeshFilter), typeof(MeshRenderer));
            detail.transform.SetParent(transform, false);
            detail.GetComponent<MeshFilter>().sharedMesh = _mesh;
            detail.GetComponent<MeshRenderer>().sharedMaterial = GetComponent<Renderer>().sharedMaterial;
        }
    }
}
