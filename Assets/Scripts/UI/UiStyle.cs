using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

namespace Deutschland.UI
{
    /// <summary>
    /// Look der Oberfläche: Comic. Helles Papier mit dicken Tinten-Umrissen, harte Schlagschatten,
    /// Knöpfe mit sichtbarer Kante (Tiefe), Schrift wie von Hand geschrieben, Überschriften in Comic-Lettern.
    /// Alle Formen (Karten, Pillen, Kreise, Symbole, Rasterpunkte) entstehen beim Start als kleine Texturen
    /// mit eingebautem Umriss, es braucht also keine Bilddateien.
    /// Schriften: Resources/Grafik/Schrift (Fließtext) und Resources/Grafik/Titel (Überschriften).
    /// </summary>
    public static class UiStyle
    {
        // ---------- Farben ----------
        /// <summary>Tinte: Umrisse, Schatten und Text.</summary>
        public static readonly Color Ink = new Color(0.12f, 0.1f, 0.17f);
        /// <summary>Papier: Grundfarbe aller Karten.</summary>
        public static readonly Color Paper = new Color(1f, 0.965f, 0.89f);
        public static readonly Color Card = new Color(1f, 0.965f, 0.89f, 0.95f);
        public static readonly Color CardStrong = new Color(1f, 0.965f, 0.89f, 1f);
        public static readonly Color Text = new Color(0.12f, 0.1f, 0.17f);
        public static readonly Color TextMuted = new Color(0.4f, 0.36f, 0.45f);
        /// <summary>Hervorhebung im Text (auf Papier lesbar, darum kräftiges Orange statt Gelb).</summary>
        public static readonly Color Accent = new Color(0.85f, 0.36f, 0.02f);
        /// <summary>Dunkler Hintergrund für Vollbild-Seiten (Figurenwahl, Credits), mit Rasterpunkten.</summary>
        public static readonly Color Backdrop = new Color(0.14f, 0.2f, 0.34f, 0.92f);
        /// <summary>Heller Text auf dem dunklen Hintergrund.</summary>
        public static readonly Color TextOnDark = new Color(1f, 0.98f, 0.93f);

        public static readonly Color Green = new Color(0.36f, 0.8f, 0.34f);
        public static readonly Color Blue = new Color(0.3f, 0.62f, 0.96f);
        public static readonly Color Coral = new Color(0.93f, 0.3f, 0.26f);
        public static readonly Color Sun = new Color(1f, 0.8f, 0.2f);
        public static readonly Color Sky = new Color(0.48f, 0.78f, 1f);
        public static readonly Color Grass = new Color(0.55f, 0.85f, 0.3f);

        // Knopf-Flächen. Die Kante darunter ist dieselbe Farbe, nur dunkler.
        public static readonly Color ButtonNormal = new Color(1f, 0.975f, 0.92f);
        public static readonly Color ButtonHover = new Color(1f, 0.9f, 0.55f);
        public static readonly Color ButtonSelected = new Color(1f, 0.8f, 0.24f);
        public static readonly Color ButtonPressed = new Color(1f, 0.64f, 0.22f);
        public static readonly Color ButtonDisabled = new Color(0.84f, 0.82f, 0.8f);
        public static readonly Color BarBack = new Color(0.9f, 0.86f, 0.77f);

        /// <summary>Dicke der Umrisse in Pixeln bei 1080p.</summary>
        public const int Line = 4;
        /// <summary>Versatz des harten Schlagschattens.</summary>
        public const float ShadowOffset = 6f;

        // ---------- Schrift ----------
        static Font _font, _titleFont;

        /// <summary>
        /// Handschrift für alles Lesbare: Resources/Grafik/Schrift (Patrick Hand, OFL),
        /// sonst eine Systemschrift in dem Stil, sonst die eingebaute.
        /// </summary>
        public static Font Font
        {
            get
            {
                if (_font != null) return _font;
                _font = Resources.Load<Font>("Grafik/Schrift");
                if (_font == null) _font = OsFont("Patrick Hand", "Comic Neue", "Comic Sans MS", "Chalkboard SE", "Segoe Print", "Trebuchet MS");
                if (_font == null) _font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
                return _font;
            }
        }

        /// <summary>Comic-Lettern für große Überschriften: Resources/Grafik/Titel (Bangers, OFL), sonst die Handschrift.</summary>
        public static Font TitleFont
        {
            get
            {
                if (_titleFont != null) return _titleFont;
                _titleFont = Resources.Load<Font>("Grafik/Titel");
                if (_titleFont == null) _titleFont = Font;
                return _titleFont;
            }
        }

        static Font OsFont(params string[] names)
        {
            try { return Font.CreateDynamicFontFromOSFont(names, 32); }
            catch (Exception) { return null; }
        }

        /// <summary>
        /// Schrift-Feinschliff: Handschrift hat hohe Zeilen, darum etwas enger.
        /// Helle Schrift bekommt einen Tinten-Umriss wie Comic-Lettern, dunkle Schrift bleibt ohne Effekt.
        /// </summary>
        public static void Lettering(Text t)
        {
            if (t == null) return;
            if (t.font == Font) t.lineSpacing = 0.9f;
            var old = t.GetComponent<Shadow>();
            bool light = t.color.r * 0.3f + t.color.g * 0.59f + t.color.b * 0.11f > 0.6f;
            if (!light)
            {
                if (old != null) UnityEngine.Object.Destroy(old);
                return;
            }
            if (old != null) return;
            var o = t.gameObject.AddComponent<Outline>();
            o.effectColor = Ink;
            o.effectDistance = new Vector2(1f, -1f);
        }

        /// <summary>Überschrift in Comic-Lettern, leicht schräg wie von Hand gesetzt.</summary>
        public static void Title(Text t, float tilt = 1.5f)
        {
            if (t == null) return;
            t.font = TitleFont;
            t.fontStyle = FontStyle.Normal;
            t.lineSpacing = 1f;
            if (Math.Abs(tilt) > 0.01f) t.rectTransform.localRotation = Quaternion.Euler(0f, 0f, tilt);
        }

        // ---------- Formen ----------
        static Sprite _rounded, _roundedSmall, _pill, _pillPlain, _circle, _halftone;
        static readonly Dictionary<string, Sprite> _icons = new Dictionary<string, Sprite>();

        /// <summary>Karte mit runden Ecken und Tinten-Umriss, als 9-Slice.</summary>
        public static Sprite Rounded => _rounded != null ? _rounded : (_rounded = RoundedSprite(64, 16, Line));
        /// <summary>Kleine Rundung für Tasten und Balken.</summary>
        public static Sprite RoundedSmall => _roundedSmall != null ? _roundedSmall : (_roundedSmall = RoundedSprite(32, 8, 3));
        /// <summary>Pille mit Umriss: Enden komplett rund.</summary>
        public static Sprite Pill => _pill != null ? _pill : (_pill = RoundedSprite(64, 31, Line));
        /// <summary>Pille ohne Umriss, für Balken-Füllungen.</summary>
        public static Sprite PillPlain => _pillPlain != null ? _pillPlain : (_pillPlain = RoundedSprite(64, 31, 0));
        public static Sprite Circle => _circle != null ? _circle : (_circle = Icon("kreis"));
        /// <summary>Comic-Rasterpunkte zum Kacheln (Image.Type.Tiled).</summary>
        public static Sprite Halftone => _halftone != null ? _halftone : (_halftone = HalftoneSprite(24));

        /// <summary>Bild auf eine Form setzen. Sliced, damit Ecken und Umriss bei jeder Größe gleich bleiben.</summary>
        public static Image Shape(Image img, Sprite sprite, Color color)
        {
            img.sprite = sprite;
            img.type = sprite != null && sprite.border != Vector4.zero ? Image.Type.Sliced : Image.Type.Simple;
            img.color = color;
            return img;
        }

        /// <summary>Harter Schlagschatten in Tinte nach rechts unten, wie im Comic.</summary>
        public static void Pop(Graphic g, float offset = ShadowOffset)
        {
            if (g == null || g.GetComponent<Shadow>() != null) return;
            var s = g.gameObject.AddComponent<Shadow>();
            s.effectColor = new Color(Ink.r, Ink.g, Ink.b, 0.9f);
            s.effectDistance = new Vector2(offset, -offset);
        }

        /// <summary>Rasterpunkte über eine Fläche legen (für dunkle Vollbild-Hintergründe).</summary>
        public static Image Dots(Transform parent, Color color)
        {
            var go = new GameObject("Rasterpunkte", typeof(RectTransform), typeof(Image));
            go.transform.SetParent(parent, false);
            var rt = (RectTransform)go.transform;
            rt.anchorMin = Vector2.zero;
            rt.anchorMax = Vector2.one;
            rt.offsetMin = rt.offsetMax = Vector2.zero;
            rt.SetAsFirstSibling();
            var img = go.GetComponent<Image>();
            img.sprite = Halftone;
            img.type = Image.Type.Tiled;
            img.color = color;
            img.raycastTarget = false;
            return img;
        }

        /// <summary>
        /// Kleiner Akzent in Schwarz-Rot-Gold: drei kurze Pillen mit Umriss nebeneinander.
        /// anchor/pivot bestimmen die Ecke, pos den Abstand.
        /// </summary>
        public static RectTransform FlagAccent(Transform parent, Vector2 anchor, Vector2 pivot, Vector2 pos, float segment = 34f, float height = 12f)
        {
            var go = new GameObject("Akzent", typeof(RectTransform));
            go.transform.SetParent(parent, false);
            var rt = (RectTransform)go.transform;
            rt.anchorMin = rt.anchorMax = anchor;
            rt.pivot = pivot;
            rt.anchoredPosition = pos;
            rt.sizeDelta = new Vector2(segment * 3f + 12f, height);
            rt.localRotation = Quaternion.Euler(0f, 0f, 2f);
            Color[] colors = { new Color(0.24f, 0.22f, 0.28f), Coral, Sun };
            for (int i = 0; i < 3; i++)
            {
                var seg = new GameObject("Teil" + i, typeof(RectTransform), typeof(Image));
                seg.transform.SetParent(go.transform, false);
                var srt = (RectTransform)seg.transform;
                srt.anchorMin = srt.anchorMax = new Vector2(0, 0.5f);
                srt.pivot = new Vector2(0, 0.5f);
                srt.anchoredPosition = new Vector2(i * (segment + 6f), 0f);
                srt.sizeDelta = new Vector2(segment, height);
                Shape(seg.GetComponent<Image>(), RoundedSmall, colors[i]).raycastTarget = false;
            }
            return rt;
        }

        /// <summary>Alter Name, macht dasselbe wie <see cref="Lettering"/>.</summary>
        public static void Soft(Text t) => Lettering(t);

        /// <summary>Abgerundetes Rechteck: weiße Fläche (zum Einfärben), außen ein Tinten-Umriss der Dicke line.</summary>
        static Sprite RoundedSprite(int size, int radius, int line)
        {
            var tex = NewTexture(size, "Rund " + radius + "/" + line);
            var px = new Color32[size * size];
            float r = radius;
            float h = size / 2f;
            for (int y = 0; y < size; y++)
                for (int x = 0; x < size; x++)
                {
                    float qx = Mathf.Abs(x + 0.5f - h) - (h - r);
                    float qy = Mathf.Abs(y + 0.5f - h) - (h - r);
                    float d = new Vector2(Mathf.Max(qx, 0f), Mathf.Max(qy, 0f)).magnitude + Mathf.Min(Mathf.Max(qx, qy), 0f) - r;
                    px[y * size + x] = InkPixel(d, line);
                }
            tex.SetPixels32(px);
            tex.Apply(false, true);
            float b = Mathf.Min(radius + line + 1, size / 2 - 1);
            return Sprite.Create(tex, new Rect(0, 0, size, size), new Vector2(0.5f, 0.5f), 100f, 0, SpriteMeshType.FullRect, new Vector4(b, b, b, b));
        }

        /// <summary>
        /// Pixel für eine Form mit Umriss. d = Abstand zum Rand in Pixeln (negativ = innen).
        /// Innen weiß, im Randstreifen Tinte, außen durchsichtig, jeweils weich geglättet.
        /// </summary>
        static Color32 InkPixel(float d, float line)
        {
            float a = Mathf.Clamp01(0.5f - d);
            float t = line > 0f ? Mathf.Clamp01(d + line + 0.5f) : 0f;
            var c = Color.Lerp(Color.white, Ink, t);
            return new Color32((byte)(c.r * 255f), (byte)(c.g * 255f), (byte)(c.b * 255f), (byte)(a * 255f));
        }

        static Sprite HalftoneSprite(int size)
        {
            var tex = NewTexture(size, "Raster");
            tex.wrapMode = TextureWrapMode.Repeat;
            var px = new Color32[size * size];
            float h = size / 2f;
            float r = size * 0.18f;
            for (int y = 0; y < size; y++)
                for (int x = 0; x < size; x++)
                {
                    // Punkt in der Mitte plus Viertelpunkte in den Ecken: versetztes Raster.
                    float dc = new Vector2(x + 0.5f - h, y + 0.5f - h).magnitude - r;
                    float dx = Mathf.Min(x + 0.5f, size - x - 0.5f), dy = Mathf.Min(y + 0.5f, size - y - 0.5f);
                    float de = new Vector2(dx, dy).magnitude - r;
                    float a = Mathf.Clamp01(0.5f - Mathf.Min(dc, de));
                    px[y * size + x] = new Color32(255, 255, 255, (byte)(a * 255f));
                }
            tex.SetPixels32(px);
            tex.Apply(false, true);
            return Sprite.Create(tex, new Rect(0, 0, size, size), new Vector2(0.5f, 0.5f), 100f, 0, SpriteMeshType.FullRect);
        }

        static Texture2D NewTexture(int size, string name) => new Texture2D(size, size, TextureFormat.RGBA32, false)
        {
            name = name,
            wrapMode = TextureWrapMode.Clamp,
            filterMode = FilterMode.Bilinear
        };

        // ---------- Symbole ----------
        /// <summary>
        /// Comic-Symbol: weiße Fläche (zum Einfärben über Image.color) mit Tinten-Umriss.
        /// Namen: kreis, muenze, schild, stern, ticket, warnung, fuehrerschein, uhr, tropfen, blitz, krug, flagge, pin, auto, haus, haken,
        /// fürs Intro außerdem fax, wlan, sprechblase, webcam, bagger, muell.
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
                    // Umriss 4 von 96 Pixeln, wie mit Filzstift nachgezogen.
                    px[y * size + x] = InkPixel(sdf(p) / pixel, 4f);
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
                case "kelle":
                    // Anhaltekelle: runde Scheibe mit Ring und Griff.
                    return p => Union(Sub(Circ(p, V(0f, 0.3f), 0.6f), Sub(Circ(p, V(0f, 0.3f), 0.44f), Circ(p, V(0f, 0.3f), 0.3f))),
                        Box(p, V(0f, -0.6f), new Vector2(0.11f, 0.32f), 0.05f));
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
                // Für das Intro:
                case "fax":
                    // Gerät mit Papier oben und Hörer an der Seite.
                    return p => Union(Union(Sub(Box(p, V(0f, -0.3f), new Vector2(0.9f, 0.42f), 0.12f), Box(p, V(0.35f, -0.25f), new Vector2(0.3f, 0.08f), 0.04f)),
                        Box(p, V(-0.2f, 0.4f), new Vector2(0.46f, 0.36f), 0.04f)), Circ(p, V(0.55f, 0.32f), 0.18f));
                case "wlan":
                    return p => Union(Circ(p, V(0f, -0.62f), 0.15f),
                        Union(Sub(Sub(Circ(p, V(0f, -0.62f), 0.62f), Circ(p, V(0f, -0.62f), 0.42f)), Poly(p, new[] { V(0f, -0.62f), V(-1.2f, -0.1f), V(-1.2f, -1.2f), V(1.2f, -1.2f), V(1.2f, -0.1f) })),
                              Sub(Sub(Circ(p, V(0f, -0.62f), 1.12f), Circ(p, V(0f, -0.62f), 0.9f)), Poly(p, new[] { V(0f, -0.62f), V(-1.2f, -0.1f), V(-1.2f, -1.2f), V(1.2f, -1.2f), V(1.2f, -0.1f) }))));
                case "sprechblase":
                    return p => Union(Box(p, V(0f, 0.15f), new Vector2(0.9f, 0.62f), 0.3f), Poly(p, new[] { V(-0.45f, -0.3f), V(-0.05f, -0.3f), V(-0.6f, -0.92f) }));
                case "webcam":
                    return p => Union(Sub(Circ(p, V(0f, 0.18f), 0.7f), Sub(Circ(p, V(0f, 0.18f), 0.36f), Circ(p, V(0f, 0.18f), 0.16f))),
                        Union(Box(p, V(0f, -0.62f), new Vector2(0.18f, 0.2f), 0.04f), Box(p, V(0f, -0.84f), new Vector2(0.55f, 0.1f), 0.06f)));
                case "bagger":
                    // Kette, Kabine und ein Arm mit Schaufel.
                    return p => Union(Union(Box(p, V(-0.25f, -0.7f), new Vector2(0.62f, 0.18f), 0.16f), Box(p, V(-0.3f, -0.2f), new Vector2(0.42f, 0.3f), 0.06f)),
                        Union(Capsule(p, V(0.05f, 0f), V(0.6f, 0.55f), 0.09f), Union(Capsule(p, V(0.6f, 0.55f), V(0.82f, -0.25f), 0.08f),
                              Poly(p, new[] { V(0.62f, -0.2f), V(0.95f, -0.2f), V(0.88f, -0.55f), V(0.6f, -0.45f) }))));
                case "muell":
                    // Mülltonne mit Deckel und Rädern.
                    return p => Union(Union(Poly(p, new[] { V(-0.6f, 0.45f), V(0.6f, 0.45f), V(0.48f, -0.78f), V(-0.48f, -0.78f) }) - 0.03f,
                        Box(p, V(0f, 0.6f), new Vector2(0.72f, 0.12f), 0.06f)), Union(Circ(p, V(-0.4f, -0.82f), 0.14f), Circ(p, V(0.4f, -0.82f), 0.14f)));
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
            _font = _titleFont = null;
            _rounded = _roundedSmall = _pill = _pillPlain = _circle = _halftone = null;
            _icons.Clear();
        }
    }
}
