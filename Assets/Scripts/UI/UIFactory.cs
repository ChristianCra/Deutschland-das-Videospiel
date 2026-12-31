using UnityEngine;
using UnityEngine.UI;

namespace Deutschland.UI
{
    /// <summary>
    /// Baut einfache uGUI-Elemente im Code, damit der Prototyp ohne Prefabs auskommt.
    /// Farben, Schrift und Formen kommen aus <see cref="UiStyle"/>.
    /// </summary>
    public static class UIFactory
    {
        public static Font DefaultFont => UiStyle.Font;

        public static readonly Color PanelColor = UiStyle.Card;
        /// <summary>Akzent für Hervorhebungen im Text (kräftiges Orange, auf Papier lesbar).</summary>
        public static readonly Color Gold = UiStyle.Accent;
        /// <summary>Warnfarbe (Koralle).</summary>
        public static readonly Color Red = UiStyle.Coral;

        public static Canvas CreateCanvas(string name, int sortOrder)
        {
            var go = new GameObject(name, typeof(RectTransform), typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster));
            var canvas = go.GetComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.pixelPerfect = true; // Sonst liegt Schrift zwischen den Pixeln und wird unscharf.
            canvas.sortingOrder = sortOrder;
            var scaler = go.GetComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1920, 1080);
            scaler.matchWidthOrHeight = 0.5f;
            return canvas;
        }

        /// <param name="rounded">false für Flächen ohne Rundung (Bildschirm abdunkeln, Karte).</param>
        public static RectTransform Panel(Transform parent, string name, Vector2 anchorMin, Vector2 anchorMax, Vector2 pivot, Vector2 position, Vector2 size, Color color, bool rounded = true)
        {
            var go = new GameObject(name, typeof(RectTransform), typeof(Image));
            go.transform.SetParent(parent, false);
            var rt = (RectTransform)go.transform;
            rt.anchorMin = anchorMin;
            rt.anchorMax = anchorMax;
            rt.pivot = pivot;
            rt.anchoredPosition = position;
            rt.sizeDelta = size;
            var img = UiStyle.Shape(go.GetComponent<Image>(), rounded ? UiStyle.Rounded : null, color);
            // Sichtbare Karten bekommen den harten Comic-Schatten.
            if (rounded && color.a > 0.5f) UiStyle.Pop(img);
            return rt;
        }

        /// <summary>Text, der sein Eltern-Rechteck mit Innenabstand ausfüllt.</summary>
        public static Text Label(Transform parent, string name, int fontSize, TextAnchor alignment, Color color, float padding = 16f)
        {
            var go = new GameObject(name, typeof(RectTransform), typeof(Text));
            go.transform.SetParent(parent, false);
            var rt = (RectTransform)go.transform;
            rt.anchorMin = Vector2.zero;
            rt.anchorMax = Vector2.one;
            rt.offsetMin = new Vector2(padding, padding);
            rt.offsetMax = new Vector2(-padding, -padding);
            var text = go.GetComponent<Text>();
            text.font = DefaultFont;
            text.fontSize = fontSize;
            text.alignment = alignment;
            text.color = color;
            text.supportRichText = true;
            text.horizontalOverflow = HorizontalWrapMode.Wrap;
            text.verticalOverflow = VerticalWrapMode.Overflow;
            text.raycastTarget = false;
            UiStyle.Lettering(text);
            return text;
        }

        public static string Hex(Color c) => ColorUtility.ToHtmlStringRGB(c);

        public static void GameTitle(Transform parent)
        {
            var title = new GameObject("Deutschland – meme world", typeof(RectTransform),
                typeof(RawImage), typeof(AspectRatioFitter));
            title.transform.SetParent(parent, false);
            var image = title.GetComponent<RawImage>();
            image.texture = Resources.Load<Texture2D>("Grafik/Spieltitel");
            image.raycastTarget = false;

            var fitter = title.GetComponent<AspectRatioFitter>();
            fitter.aspectRatio = (float)image.texture.width / image.texture.height;
            fitter.aspectMode = AspectRatioFitter.AspectMode.FitInParent;
        }

        /// <summary>Flaches Symbol aus <see cref="UiStyle.Icon"/>, eingefärbt.</summary>
        public static Image Icon(Transform parent, string icon, Color color, float size)
        {
            var go = new GameObject("Symbol " + icon, typeof(RectTransform), typeof(Image), typeof(LayoutElement));
            go.transform.SetParent(parent, false);
            var img = go.GetComponent<Image>();
            img.sprite = UiStyle.Icon(icon);
            img.color = color;
            img.preserveAspect = true;
            img.raycastTarget = false;
            ((RectTransform)go.transform).sizeDelta = new Vector2(size, size);
            var le = go.GetComponent<LayoutElement>();
            le.preferredWidth = le.minWidth = size;
            le.preferredHeight = le.minHeight = size;
            return img;
        }
    }
}
