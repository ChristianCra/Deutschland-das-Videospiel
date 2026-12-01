using UnityEngine;
using UnityEngine.UI;

namespace Deutschland.UI
{
    /// <summary>
    /// Hauptmenü-Hintergrund: weichgezeichnetes Cover füllt den Bildschirm, das Cover selbst steht
    /// als schräges Comic-Poster rechts neben der Menüspalte.
    /// Grafiken: Resources/Grafik/MenuHintergrund (16:9) und Resources/Grafik/Cover (Hochformat),
    /// erzeugt mit Tools/steam_grafiken.py. Fehlen sie, bleibt wie bisher die Stadt im Hintergrund.
    /// </summary>
    public partial class MenuSystem
    {
        static Sprite _cover, _hintergrund;
        static bool _coverGeladen;

        static void LadeCover()
        {
            if (_coverGeladen) return;
            _coverGeladen = true;
            _cover = Resources.Load<Sprite>("Grafik/Cover");
            _hintergrund = Resources.Load<Sprite>("Grafik/MenuHintergrund");
        }

        void CoverHintergrund()
        {
            LadeCover();
            if (_hintergrund != null)
            {
                var bg = Bild(_root, "Cover-Hintergrund", _hintergrund);
                bg.anchorMin = Vector2.zero;
                bg.anchorMax = Vector2.one;
                bg.sizeDelta = Vector2.zero;
                var fit = bg.gameObject.AddComponent<AspectRatioFitter>();
                fit.aspectMode = AspectRatioFitter.AspectMode.EnvelopeParent;
                fit.aspectRatio = _hintergrund.rect.width / _hintergrund.rect.height;
            }
            if (_cover == null) return;

            // Poster: rechts, fast volle Höhe, dicke Tintenkante wie die Knöpfe, leicht schräg.
            float h = 960f;
            float w = h * _cover.rect.width / _cover.rect.height;
            var rahmen = UIFactory.Panel(_root, "Cover-Rahmen", new Vector2(1f, 0.5f), new Vector2(1f, 0.5f), new Vector2(1f, 0.5f),
                new Vector2(-170f, 0f), new Vector2(w + 16f, h + 16f), UiStyle.Ink, false);
            rahmen.localRotation = Quaternion.Euler(0f, 0f, -2.5f);
            var schatten = rahmen.gameObject.AddComponent<Shadow>();
            schatten.effectColor = new Color(0f, 0f, 0f, 0.55f);
            schatten.effectDistance = new Vector2(10f, -10f);
            var bild = Bild(rahmen, "Cover", _cover);
            bild.anchorMin = bild.anchorMax = new Vector2(0.5f, 0.5f);
            bild.sizeDelta = new Vector2(w, h);
        }

        static RectTransform Bild(Transform parent, string name, Sprite sprite)
        {
            var go = new GameObject(name, typeof(RectTransform), typeof(Image));
            go.transform.SetParent(parent, false);
            var img = go.GetComponent<Image>();
            img.sprite = sprite;
            img.preserveAspect = true;
            img.raycastTarget = false;
            return (RectTransform)go.transform;
        }
    }
}
