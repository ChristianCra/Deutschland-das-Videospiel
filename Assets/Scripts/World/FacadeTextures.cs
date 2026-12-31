using System.Collections.Generic;
using UnityEngine;

namespace Deutschland.World
{
    /// <summary>
    /// Erzeugt Fassadentexturen im Code: helle Wand (wird per Materialfarbe eingefärbt), dunkle Fenster.
    /// Dazu eine Leuchttextur, in der ein Teil der Fenster nachts warm leuchtet.
    /// Eine Textur deckt 8 × 8 Fensterachsen ab und kachelt über die Wand.
    /// </summary>
    public static class FacadeTextures
    {
        public class Facade
        {
            public Texture2D albedo;
            public Texture2D emission;
            /// <summary>Meter pro Textur-Kachel (8 Achsen breit, 8 Geschosse hoch).</summary>
            public float tileWidth;
            public float tileHeight;
            public float windowWidth, windowBottom, windowTop;
        }

        const int Bays = 8;
        const int Px = 32; // Pixel pro Achse und Geschoss
        const int Size = Bays * Px;

        struct Spec
        {
            public float bay, floor;            // Achsbreite und Geschosshöhe in Metern
            public float winW, winBottom, winTop; // Fenster relativ zur Achse
            public Color glass;
            public float lit;                    // Anteil leuchtender Fenster
            public bool cornice, seams, stripes, beams;
        }

        static readonly Dictionary<string, Facade> _cache = new Dictionary<string, Facade>();

        static Spec SpecFor(string type)
        {
            var glass = new Color(0.16f, 0.19f, 0.24f);
            switch (type)
            {
                case "altbau": return new Spec { bay = 3.2f, floor = 3.4f, winW = 0.42f, winBottom = 0.28f, winTop = 0.82f, glass = glass, lit = 0.45f, cornice = true };
                case "buero": return new Spec { bay = 2.4f, floor = 3.6f, winW = 0.86f, winBottom = 0.14f, winTop = 0.9f, glass = new Color(0.22f, 0.3f, 0.38f), lit = 0.35f };
                case "klinikum": return new Spec { bay = 3f, floor = 3.5f, winW = 0.76f, winBottom = 0.23f, winTop = 0.82f, glass = new Color(0.30f, 0.47f, 0.54f), lit = 0.45f, seams = true };
                case "platte": return new Spec { bay = 3.0f, floor = 2.8f, winW = 0.5f, winBottom = 0.32f, winTop = 0.78f, glass = glass, lit = 0.55f, seams = true };
                case "amt": return new Spec { bay = 4.0f, floor = 4.4f, winW = 0.38f, winBottom = 0.2f, winTop = 0.85f, glass = glass, lit = 0.2f, cornice = true };
                case "lager": return new Spec { bay = 6.0f, floor = 6.0f, winW = 0.7f, winBottom = 0.82f, winTop = 0.92f, glass = glass, lit = 0.15f, stripes = true };
                case "bauernhaus": return new Spec { bay = 3.5f, floor = 3.0f, winW = 0.3f, winBottom = 0.35f, winTop = 0.75f, glass = glass, lit = 0.5f, beams = true };
                default: return new Spec { bay = 4.0f, floor = 3.5f, winW = 0.32f, winBottom = 0.35f, winTop = 0.75f, glass = glass, lit = 0.35f };
            }
        }

        public static Facade Get(string type)
        {
            type = type ?? "";
            if (_cache.TryGetValue(type, out var f) && f.albedo != null) return f;
            var spec = SpecFor(type);
            f = new Facade
            {
                albedo = NewTexture("Fassade " + type),
                emission = NewTexture("Fassade Licht " + type),
                tileWidth = spec.bay * Bays,
                tileHeight = spec.floor * Bays,
                windowWidth = spec.winW,
                windowBottom = spec.winBottom,
                windowTop = spec.winTop
            };
            Paint(spec, f.albedo, f.emission, type.GetHashCode() & 0x7fffffff);
            _cache[type] = f;
            return f;
        }

        static Texture2D NewTexture(string name) =>
            new Texture2D(Size, Size, TextureFormat.RGBA32, true)
            {
                name = name,
                wrapMode = TextureWrapMode.Repeat,
                filterMode = FilterMode.Bilinear,
                anisoLevel = 4
            };

        static void Paint(Spec s, Texture2D albedo, Texture2D emission, int seed)
        {
            var a = new Color32[Size * Size];
            var e = new Color32[Size * Size];
            var wall = new Color(0.92f, 0.92f, 0.92f);
            var trim = new Color(0.72f, 0.72f, 0.72f);
            var frame = new Color(0.85f, 0.85f, 0.82f);
            var beam = new Color(0.32f, 0.22f, 0.15f);
            var rng = new System.Random(seed);

            for (int by = 0; by < Bays; by++)
            for (int bx = 0; bx < Bays; bx++)
            {
                bool lit = rng.NextDouble() < s.lit;
                float warm = 0.75f + (float)rng.NextDouble() * 0.25f;
                var light = lit ? new Color(1f * warm, 0.82f * warm, 0.5f * warm) : Color.black;
                // Manche Fenster haben die Rollläden halb unten. Typisch deutsch.
                float shutter = rng.NextDouble() < 0.25 ? 0.3f + (float)rng.NextDouble() * 0.5f : 0f;

                for (int py = 0; py < Px; py++)
                for (int px = 0; px < Px; px++)
                {
                    float u = (px + 0.5f) / Px;
                    float v = (py + 0.5f) / Px;
                    Color c = wall;
                    Color glow = Color.black;

                    if (s.stripes && px % 4 == 0) c = trim;
                    if (s.seams && (px == 0 || py == 0)) c = trim;
                    if (s.cornice && py >= Px - 2) c = trim;
                    if (s.beams && (py <= 1 || px == 0)) c = beam;

                    float x0 = 0.5f - s.winW * 0.5f, x1 = 0.5f + s.winW * 0.5f;
                    if (u >= x0 && u <= x1 && v >= s.winBottom && v <= s.winTop)
                    {
                        float fu = (u - x0) / (x1 - x0);
                        float fv = (v - s.winBottom) / (s.winTop - s.winBottom);
                        bool edge = fu < 0.08f || fu > 0.92f || fv < 0.08f || fv > 0.92f;
                        bool cross = !s.stripes && s.winW < 0.6f && Mathf.Abs(fu - 0.5f) < 0.04f;
                        if (edge || cross) c = frame;
                        else if (fv > 1f - shutter) c = new Color(0.55f, 0.55f, 0.52f);
                        else
                        {
                            // Leichter Verlauf im Glas, damit die Fenster nicht flach wirken.
                            c = Color.Lerp(s.glass, s.glass * 1.6f, fv * 0.5f);
                            glow = light;
                        }
                    }

                    int ix = bx * Px + px;
                    int iy = by * Px + py;
                    a[iy * Size + ix] = c;
                    e[iy * Size + ix] = glow;
                }
            }
            albedo.SetPixels32(a);
            albedo.Apply(true);
            emission.SetPixels32(e);
            emission.Apply(true);
        }

        /// <summary>Wellen fürs Wasser: Graustufen-Rauschen aus einigen Sinuswellen, kachelbar.</summary>
        public static Texture2D Water()
        {
            const int n = 128;
            var tex = new Texture2D(n, n, TextureFormat.RGBA32, true) { name = "Wasser Wellen", wrapMode = TextureWrapMode.Repeat, filterMode = FilterMode.Bilinear };
            var px = new Color32[n * n];
            for (int y = 0; y < n; y++)
            for (int x = 0; x < n; x++)
            {
                float u = x / (float)n * Mathf.PI * 2f, v = y / (float)n * Mathf.PI * 2f;
                float w = Mathf.Sin(u * 3f + v * 2f) * 0.5f + Mathf.Sin(u * 5f - v * 4f) * 0.3f + Mathf.Sin(v * 7f + u) * 0.2f;
                float g = 0.82f + w * 0.12f;
                px[y * n + x] = new Color(g, g, g, 1f);
            }
            tex.SetPixels32(px);
            tex.Apply(true);
            return tex;
        }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void ResetStatics() => _cache.Clear();
    }
}
