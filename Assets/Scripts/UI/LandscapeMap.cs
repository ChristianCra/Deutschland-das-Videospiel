using System.Collections.Generic;
using Deutschland.Data;
using Deutschland.World;
using UnityEngine;

namespace Deutschland.UI
{
    internal static class LandscapeMap
    {
        const int Resolution = 1024;
        static readonly Color32 Building = new Color32(205, 178, 139, 255);
        static readonly Color32 Landmark = new Color32(231, 207, 166, 255);
        static readonly Color32 Shadow = new Color32(78, 70, 53, 255);
        static readonly Color32 Field = new Color32(135, 125, 76, 255);

        public static Texture2D Create(GameDatabase database, WorldStreamer world)
        {
            var map = database.Map;
            var landscape = world.Landscape;
            var pixels = new Color32[Resolution * Resolution];
            float meters = map.mapSize / Resolution;
            for (int z = 0; z < Resolution; z++)
            for (int x = 0; x < Resolution; x++)
                pixels[z * Resolution + x] = landscape.MapColor(map.mapOriginX + (x + 0.5f) * meters,
                    map.mapOriginZ + (z + 0.5f) * meters);

            Vector2 ToPixels(float x, float z) => new Vector2((x - map.mapOriginX) / meters, (z - map.mapOriginZ) / meters);
            void Stamp(Vector3 center, Vector3 size, float yaw, Color32 color, bool shadow)
            {
                var p = ToPixels(center.x, center.z);
                Vector2 half = 0.5f * new Vector2(size.x, size.z) / meters;
                if (shadow)
                {
                    half = Vector2.Max(half, Vector2.one * 0.6f);
                    DrawRect(p + new Vector2(0.7f, -0.75f), half, yaw, Shadow, pixels);
                }
                DrawRect(p, half, yaw, color, pixels);
            }

            var lots = new List<TileGenerator.Building>();
            for (int z = 0; z < map.TilesPerSide; z++)
            for (int x = 0; x < map.TilesPerSide; x++)
            {
                var content = world.GenerateTile(new Vector2Int(x, z));
                lots.AddRange(content.buildings);
                foreach (var f in content.fields)
                    Stamp(f.position, f.size, 0f, Field, false);
            }
            foreach (var b in lots) Stamp(b.center, b.size, 0f, Building, true);
            foreach (var house in Object.FindObjectsByType<FassadenHaus>())
                Stamp(house.transform.position, house.transform.lossyScale, house.transform.eulerAngles.y, Building, true);
            if (database.Wirtschaft != null)
            {
                void StampProperty(BesitzData property) => Stamp(new Vector3(property.x, 0f, property.z),
                    new Vector3(property.sx, property.sy, property.sz), property.rotY, Building, true);
                foreach (var property in database.Wirtschaft.immobilien) StampProperty(property);
                foreach (var business in database.Wirtschaft.unternehmen) StampProperty(business);
            }
            foreach (var landmark in map.landmarks)
            {
                var rotation = Quaternion.Euler(0f, landmark.rotY, 0f);
                foreach (var part in landmark.parts)
                {
                    if (part.sy < 2.2f || Mathf.Min(part.sx, part.sz) < 2.5f) continue;
                    var position = new Vector3(landmark.x, 0f, landmark.z) + rotation * new Vector3(part.x, 0f, part.z);
                    Stamp(position, new Vector3(part.sx, part.sy, part.sz), landmark.rotY + part.rotY, Landmark, true);
                }
            }

            var texture = new Texture2D(Resolution, Resolution, TextureFormat.RGBA32, true)
            {
                name = "Geländerelief und Gebäudegrundrisse",
                wrapMode = TextureWrapMode.Clamp,
                filterMode = FilterMode.Trilinear
            };
            texture.SetPixels32(pixels);
            texture.Apply(true, true);
            return texture;
        }

        static void DrawRect(Vector2 center, Vector2 half, float yaw, Color32 color, Color32[] pixels)
        {
            float s = Mathf.Sin(yaw * Mathf.Deg2Rad), c = Mathf.Cos(yaw * Mathf.Deg2Rad);
            var extent = new Vector2(Mathf.Abs(c) * half.x + Mathf.Abs(s) * half.y,
                Mathf.Abs(s) * half.x + Mathf.Abs(c) * half.y);
            int x0 = Mathf.Max(0, Mathf.FloorToInt(center.x - extent.x)), x1 = Mathf.Min(Resolution - 1, Mathf.FloorToInt(center.x + extent.x));
            int z0 = Mathf.Max(0, Mathf.FloorToInt(center.y - extent.y)), z1 = Mathf.Min(Resolution - 1, Mathf.FloorToInt(center.y + extent.y));
            for (int z = z0; z <= z1; z++)
            for (int x = x0; x <= x1; x++)
            {
                float dx = x + 0.5f - center.x, dz = z + 0.5f - center.y;
                if (Mathf.Abs(c * dx - s * dz) <= half.x && Mathf.Abs(s * dx + c * dz) <= half.y)
                    pixels[z * Resolution + x] = color;
            }
        }
    }
}
