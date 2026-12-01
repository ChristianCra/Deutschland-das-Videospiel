using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

namespace Deutschland.UI
{
    /// <summary>
    /// Look der Oberfläche: flach, rund, hell und gut lesbar. Durchscheinende dunkle Karten ohne Rahmen,
    /// weiße Schrift mit leichtem Schatten, kräftige Outdoor-Farben als Akzente und flache Symbole.
    /// Alle Formen (abgerundete Karten, Pillen, Kreise, Symbole) entstehen beim Start als kleine Texturen,
    /// es braucht also keine Bilddateien. Eine eigene Schrift kann unter Resources/Grafik/Schrift liegen.
    /// </summary>
    public static class UiStyle
    {
        // ---------- Farben ----------
        /// <summary>Karten und Leisten: dunkles Blaugrau, durchscheinend.</summary>
        public static readonly Color Card = new Color(0.11f, 0.13f, 0.17f, 0.62f);
        public static readonly Color CardStrong = new Color(0.11f, 0.13f, 0.17f, 0.86f);
        public static readonly Color Text = new Color(1f, 1f, 1f, 0.97f);
        public static readonly Color TextMuted = new Color(0.82f, 0.86f, 0.9f, 0.85f);
        public static readonly Color Ink = new Color(0.13f, 0.15f, 0.19f);

        public static readonly Color Green = new Color(0.27f, 0.82f, 0.38f);
        public static readonly Color Blue = new Color(0.26f, 0.64f, 0.98f);
        public static readonly Color Coral = new Color(1f, 0.42f, 0.36f);
        public static readonly Color Sun = new Color(1f, 0.82f, 0.25f);
        public static readonly Color Sky = new Color(0.62f, 0.86f, 1f);
        public static readonly Color Grass = new Color(0.55f, 0.85f, 0.3f);

        public static readonly Color ButtonNormal = new Color(0.11f, 0.13f, 0.17f, 0.78f);
        public static readonly Color ButtonHover = new Color(0.2f, 0.24f, 0.3f, 0.92f);
        public static readonly Color ButtonSelected = new Color(0.2f, 0.52f, 0.86f, 0.96f);
        public static readonly Color ButtonPressed = new Color(0.2f, 0.68f, 0.32f, 1f);
        public static readonly Color ButtonDisabled = new Color(0.11f, 0.13f, 0.17f, 0.4f);
        public static readonly Color BarBack = new Color(0f, 0f, 0f, 0.35f);

        // ---------- Schrift ----------
        static Font _font;

        /// <summary>
        /// Rundliche, gut lesbare Schrift: zuerst Resources/Grafik/Schrift (z. B. eine OFL-Schrift wie Nunito oder Fredoka),
        /// sonst eine passende Systemschrift, sonst die eingebaute.
        /// </summary>
        public static Font Font
        {
            get
            {
                if (_font != null) return _font;
                _font = Resources.Load<Font>("Grafik/Schrift");
                if (_font == null)
                {
                    try
                    {
                        _font = Font.CreateDynamicFontFromOSFont(new[] { "Nunito", "Fredoka", "Arial Rounded MT Bold", "Segoe UI Semibold", "Segoe UI", "Trebuchet MS", "Verdana" }, 32);
                    }
                    catch (Exception)
                    {
                        _font = null;
                    }
                }
                if (_font == null) _font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
                return _font;
            }
        }

        // ---------- Formen ----------
        static Sprite _rounded, _roundedSmall, _pill, _circle;
        static readonly Dictionary<string, Sprite> _icons = new Dictionary<string, Sprite>();

        /// <summary>Karte mit runden Ecken (Radius 18 px bei 1080p), als 9-Slice.</summary>
        public static Sprite Rounded => _rounded != null ? _rounded : (_rounded = RoundedSprite(64, 18));
        /// <summary>Kleine Rundung für Tasten und Balken.</summary>
        public static Sprite RoundedSmall => _roundedSmall != null ? _roundedSmall : (_roundedSmall = RoundedSprite(32, 8));
        /// <summary>Pille: Enden komplett rund.</summary>
        public static Sprite Pill => _pill != null ? _pill : (_pill = RoundedSprite(64, 31));
        public static Sprite Circle => _circle != null ? _circle : (_circle = Icon("kreis"));

        /// <summary>Bild auf eine Form setzen. Sliced, damit die Ecken bei jeder Größe gleich bleiben.</summary>
        public static Image Shape(Image img, Sprite sprite, Color color)
        {
            img.sprite = sprite;
            img.type = sprite != null && sprite.border != Vector4.zero ? Image.Type.Sliced : Image.Type.Simple;
            img.color = color;
            return img;
        }

        /// <summary>
        /// Kleiner Akzent in Schwarz-Rot-Gold: drei kurze Pillen nebeneinander, statt schwerer Streifen.
        /// anchor/pivot bestimmen die Ecke, pos den Abstand.
        /// </summary>
        public static RectTransform FlagAccent(Transform parent, Vector2 anchor, Vector2 pivot, Vector2 pos, float segment = 34f, float height = 8f)
        {
            var go = new GameObject("Akzent", typeof(RectTransform));
            go.transform.SetParent(parent, false);
            var rt = (RectTransform)go.transform;
            rt.anchorMin = rt.anchorMax = anchor;
            rt.pivot = pivot;
            rt.anchoredPosition = pos;
            rt.sizeDelta = new Vector2(segment * 3f + 12f, height);
            Color[] colors = { new Color(0.16f, 0.17f, 0.2f), Coral, Sun };
            for (int i = 0; i < 3; i++)
            {
                var seg = new GameObject("Teil" + i, typeof(RectTransform), typeof(Image));
                seg.transform.SetParent(go.transform, false);
                var srt = (RectTransform)seg.transform;
                srt.anchorMin = srt.anchorMax = new Vector2(0, 0.5f);
                srt.pivot = new Vector2(0, 0.5f);
                srt.anchoredPosition = new Vector2(i * (segment + 6f), 0f);
                srt.sizeDelta = new Vector2(segment, height);
                Shape(seg.GetComponent<Image>(), Pill, colors[i]).raycastTarget = false;
            }
            return rt;
        }

        /// <summary>Leichter Schatten unter Text, damit er auch vor hellem Himmel lesbar bleibt.</summary>
        public static void Soft(Text t)
        {
            if (t == null || t.GetComponent<Shadow>() != null) return;
            var s = t.gameObject.AddComponent<Shadow>();
            s.effectColor = new Color(0f, 0f, 0f, 0.45f);
            s.effectDistance = new Vector2(1.5f, -2f);
        }

        static Sprite RoundedSprite(int size, int radius)
        {
            var tex = NewTexture(size, "Rund " + radius);
            var px = new Color32[size * size];
            float r = radius;
            float h = size / 2f;
            for (int y = 0; y < size; y++)
                for (int x = 0; x < size; x++)
                {
                    // Abgerundetes Rechteck über die ganze Textur.
                    float qx = Mathf.Abs(x + 0.5f - h) - (h - r);
                    float qy = Mathf.Abs(y + 0.5f - h) - (h - r);
                    float d = new Vector2(Mathf.Max(qx, 0f), Mathf.Max(qy, 0f)).magnitude + Mathf.Min(Mathf.Max(qx, qy), 0f) - r;
                    byte a = (byte)(Mathf.Clamp01(0.5f - d) * 255f);
                    px[y * size + x] = new Color32(255, 255, 255, a);
                }
            tex.SetPixels32(px);
            tex.Apply(false, true);
            float b = Mathf.Min(radius + 1, size / 2 - 1);
            return Sprite.Create(tex, new Rect(0, 0, size, size), new Vector2(0.5f, 0.5f), 100f, 0, SpriteMeshType.FullRect, new Vector4(b, b, b, b));
        }

        static Texture2D NewTexture(int size, string name) => new Texture2D(size, size, TextureFormat.RGBA32, false)
        {
            name = name,
            wrapMode = TextureWrapMode.Clamp,
            filterMode = FilterMode.Bilinear
        };

        // ---------- Symbole ----------
        /// <summary>
        /// Flaches, einfarbig weißes Symbol (zum Einfärben über Image.color).
        /// Namen: kreis, muenze, schild, stern, ticket, warnung, fuehrerschein, uhr, tropfen, blitz, krug, flagge, pin, auto, haus, haken.
        /// </summary>
        public static Sprite Icon(string name)
        {
            if (_icons.TryGetValue(name, out var s) && s != null) return s;
            Func<Vector2, float> sdf = Shapes(name);
            const int size = 96;
            var tex = NewTexture(size, "Symbol " + name);
            var px = new Color32[size * size];
            float pixel = 2f / size;
            for (int y = 0; y < size; y++)
                for (int x = 0; x < size; x++)
                {
                    var p = new Vector2((x + 0.5f) / size * 2f - 1f, (y + 0.5f) / size * 2f - 1f);
                    float d = sdf(p);
                    byte a = (byte)(Mathf.Clamp01(0.5f - d / pixel) * 255f);
                    px[y * size + x] = new Color32(255, 255, 255, a);
                }
            tex.SetPixels32(px);
            tex.Apply(false, true);
            s = Sprite.Create(tex, new Rect(0, 0, size, size), new Vector2(0.5f, 0.5f), 100f);
            s.name = name;
            _icons[name] = s;
            return s;
        }

        static Func<Vector2, float> Shapes(string name)
        {
            switch (name)
            {
                case "muenze":
                    // Münze mit Prägerand.
                    return p => Sub(Circ(p, Vector2.zero, 0.88f), Sub(Circ(p, Vector2.zero, 0.7f), Circ(p, Vector2.zero, 0.56f)));
                case "schild":
                    return p => Poly(p, new[] { V(-0.72f, 0.78f), V(0f, 0.92f), V(0.72f, 0.78f), V(0.7f, 0f), V(0.4f, -0.55f), V(0f, -0.9f), V(-0.4f, -0.55f), V(-0.7f, 0f) }) - 0.02f;
                case "stern":
                    return p => Poly(p, Star(0.92f, 0.42f)) - 0.03f;
                case "ticket":
                    return p => Sub(Box(p, Vector2.zero, new Vector2(0.88f, 0.55f), 0.12f), Union(Circ(p, V(-0.88f, 0f), 0.2f), Circ(p, V(0.88f, 0f), 0.2f)));
                case "warnung":
                    return p => Sub(Poly(p, new[] { V(0f, 0.9f), V(0.92f, -0.72f), V(-0.92f, -0.72f) }) - 0.06f,
                        Union(Box(p, V(0f, 0.12f), new Vector2(0.08f, 0.34f), 0.06f), Circ(p, V(0f, -0.42f), 0.1f)));
                case "fuehrerschein":
                    return p => Sub(Box(p, Vector2.zero, new Vector2(0.9f, 0.6f), 0.14f),
                        Union(Circ(p, V(-0.42f, 0.08f), 0.2f), Union(Box(p, V(-0.42f, -0.34f), new Vector2(0.28f, 0.12f), 0.1f), Box(p, V(0.38f, 0.12f), new Vector2(0.32f, 0.07f), 0.05f))));
                case "uhr":
                    return p => Union(Sub(Circ(p, Vector2.zero, 0.9f), Circ(p, Vector2.zero, 0.74f)),
                        Union(Capsule(p, Vector2.zero, V(0f, 0.5f), 0.08f), Capsule(p, Vector2.zero, V(0.36f, 0f), 0.08f)));
                case "tropfen":
                    return p => Union(Circ(p, V(0f, -0.3f), 0.58f), Poly(p, new[] { V(0f, 0.95f), V(0.514f, -0.031f), V(0f, -0.3f), V(-0.514f, -0.031f) }));
                case "blitz":
                    return p => Poly(p, new[] { V(0.2f, 0.95f), V(-0.6f, -0.1f), V(-0.05f, -0.1f), V(-0.25f, -0.95f), V(0.6f, 0.15f), V(0.05f, 0.15f) });
                case "krug":
                    return p => Union(Box(p, V(-0.15f, -0.12f), new Vector2(0.5f, 0.68f), 0.12f),
                        Union(Sub(Circ(p, V(0.38f, -0.05f), 0.4f), Circ(p, V(0.38f, -0.05f), 0.22f)),
                              Union(Circ(p, V(-0.42f, 0.62f), 0.26f), Union(Circ(p, V(-0.08f, 0.7f), 0.28f), Circ(p, V(0.24f, 0.6f), 0.22f)))));
                case "flagge":
                    return p => Union(Box(p, V(-0.7f, 0f), new Vector2(0.07f, 0.92f), 0.05f), Poly(p, new[] { V(-0.63f, 0.88f), V(0.85f, 0.88f), V(0.55f, 0.45f), V(0.85f, 0.02f), V(-0.63f, 0.02f) }));
                case "pin":
                    return p => Sub(Union(Circ(p, V(0f, 0.25f), 0.62f), Poly(p, new[] { V(-0.531f, -0.07f), V(0f, 0.25f), V(0.531f, -0.07f), V(0f, -0.95f) })), Circ(p, V(0f, 0.25f), 0.25f));
                case "auto":
                    return p => Union(Union(Box(p, V(0f, -0.12f), new Vector2(0.92f, 0.3f), 0.15f), Box(p, V(-0.05f, 0.32f), new Vector2(0.52f, 0.28f), 0.18f)),
                        Union(Circ(p, V(-0.5f, -0.5f), 0.24f), Circ(p, V(0.5f, -0.5f), 0.24f)));
                case "haus":
                    return p => Union(Poly(p, new[] { V(0f, 0.92f), V(0.92f, 0.1f), V(-0.92f, 0.1f) }), Sub(Box(p, V(0f, -0.4f), new Vector2(0.62f, 0.52f), 0.06f), Box(p, V(0f, -0.62f), new Vector2(0.17f, 0.32f), 0.04f)));
                case "haken":
                    return p => Union(Capsule(p, V(-0.6f, 0f), V(-0.15f, -0.5f), 0.14f), Capsule(p, V(-0.15f, -0.5f), V(0.65f, 0.55f), 0.14f));
                default:
                    return p => Circ(p, Vector2.zero, 0.92f);
            }
        }

        // ---------- Distanzfelder (negativ = innen) ----------
        static Vector2 V(float x, float y) => new Vector2(x, y);
        static float Union(float a, float b) => Mathf.Min(a, b);
        static float Sub(float a, float b) => Mathf.Max(a, -b);
        static float Circ(Vector2 p, Vector2 c, float r) => (p - c).magnitude - r;

        static float Box(Vector2 p, Vector2 c, Vector2 half, float radius)
        {
            var q = new Vector2(Mathf.Abs(p.x - c.x), Mathf.Abs(p.y - c.y)) - half + new Vector2(radius, radius);
            return new Vector2(Mathf.Max(q.x, 0f), Mathf.Max(q.y, 0f)).magnitude + Mathf.Min(Mathf.Max(q.x, q.y), 0f) - radius;
        }

        static float Capsule(Vector2 p, Vector2 a, Vector2 b, float r)
        {
            Vector2 pa = p - a, ba = b - a;
            float h = Mathf.Clamp01(Vector2.Dot(pa, ba) / Vector2.Dot(ba, ba));
            return (pa - ba * h).magnitude - r;
        }

        /// <summary>Vorzeichenbehafteter Abstand zu einem Polygon (beliebig, auch nicht konvex).</summary>
        static float Poly(Vector2 p, Vector2[] v)
        {
            float d = Vector2.Dot(p - v[0], p - v[0]);
            float s = 1f;
            for (int i = 0, j = v.Length - 1; i < v.Length; j = i, i++)
            {
                Vector2 e = v[j] - v[i];
                Vector2 w = p - v[i];
                Vector2 b = w - e * Mathf.Clamp01(Vector2.Dot(w, e) / Vector2.Dot(e, e));
                d = Mathf.Min(d, Vector2.Dot(b, b));
                bool c1 = p.y >= v[i].y, c2 = p.y < v[j].y, c3 = e.x * w.y > e.y * w.x;
                if ((c1 && c2 && c3) || (!c1 && !c2 && !c3)) s = -s;
            }
            return s * Mathf.Sqrt(d);
        }

        static Vector2[] Star(float outer, float inner)
        {
            var pts = new Vector2[10];
            for (int i = 0; i < 10; i++)
            {
                float a = Mathf.PI / 2f + i * Mathf.PI / 5f;
                float r = i % 2 == 0 ? outer : inner;
                pts[i] = new Vector2(Mathf.Cos(a) * r, Mathf.Sin(a) * r - 0.06f);
            }
            return pts;
        }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void ResetStatics()
        {
            _font = null;
            _rounded = _roundedSmall = _pill = _circle = null;
            _icons.Clear();
        }
    }
}
