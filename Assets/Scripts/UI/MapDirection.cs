using UnityEngine;
using UnityEngine.UI;

namespace Deutschland.UI
{
    public sealed class MapDirection : MaskableGraphic
    {
        protected override void OnPopulateMesh(VertexHelper mesh)
        {
            mesh.Clear();
            Circle(0.82f, new Color32(255, 219, 104, 170));
            Circle(0.67f, new Color32(19, 27, 35, 245));
            Draw(new Color32(19, 27, 35, 255), 1f);
            Draw(color, 0.79f);

            void Circle(float scale, Color32 tint)
            {
                const int segments = 24;
                var extent = rectTransform.rect.size * (0.5f * scale);
                int start = mesh.currentVertCount;
                mesh.AddVert(Vector2.zero, tint, Vector2.zero);
                for (int i = 0; i < segments; i++)
                {
                    float angle = i * (2f * Mathf.PI / segments);
                    mesh.AddVert(new Vector2(Mathf.Sin(angle) * extent.x, Mathf.Cos(angle) * extent.y), tint, Vector2.zero);
                    mesh.AddTriangle(start, start + 1 + i, start + 1 + (i + 1) % segments);
                }
            }

            void Draw(Color32 tint, float scale)
            {
                var extent = rectTransform.rect.size * (0.5f * scale);
                int start = mesh.currentVertCount;
                mesh.AddVert(new Vector2(0f, extent.y * 1.11f), tint, Vector2.zero);
                mesh.AddVert(new Vector2(extent.x * .57f, -extent.y * .52f), tint, Vector2.zero);
                mesh.AddVert(new Vector2(0f, -extent.y * .27f), tint, Vector2.zero);
                mesh.AddVert(new Vector2(-extent.x * .57f, -extent.y * .52f), tint, Vector2.zero);
                mesh.AddTriangle(start, start + 1, start + 2);
                mesh.AddTriangle(start, start + 2, start + 3);
            }
        }
    }
}
