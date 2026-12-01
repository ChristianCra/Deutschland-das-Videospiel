using System;
using Deutschland.Core;
using Deutschland.UI;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace Deutschland.Alltag
{
    /// <summary>
    /// Fenster für Minispiele: Titel, Spielfeld, Infozeile und Knopfleiste im Comic-Stil.
    /// Solange es offen ist, steht die Spielfigur still. Rücktaste oder "Aufhören" schließt.
    /// </summary>
    public abstract class MinispielFenster : MonoBehaviour
    {
        public static MinispielFenster Offen { get; private set; }

        protected RectTransform Panel, Feld, Knoepfe;
        protected Text Titel, Info;
        Canvas _canvas;

        public static T Oeffnen<T>(string titel) where T : MinispielFenster
        {
            if (Offen != null) return null;
            MenuKit.EnsureEventSystem();
            var go = new GameObject("Minispiel " + titel);
            var w = go.AddComponent<T>();
            w.Baue(titel);
            Offen = w;
            var gm = GameManager.Instance;
            if (gm != null && gm.player != null) gm.player.InputLocked = true;
            return w;
        }

        void Baue(string titel)
        {
            _canvas = UIFactory.CreateCanvas("Minispiel", 60);
            _canvas.transform.SetParent(transform, false);
            var dim = UIFactory.Panel(_canvas.transform, "Abdunkeln", Vector2.zero, Vector2.one, new Vector2(0.5f, 0.5f), Vector2.zero, Vector2.zero, new Color(0f, 0f, 0f, 0.45f), rounded: false);
            dim.offsetMin = dim.offsetMax = Vector2.zero;
            Panel = UIFactory.Panel(_canvas.transform, "Fenster", new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(1240f, 820f), UiStyle.CardStrong);

            var titelBox = new GameObject("Titel", typeof(RectTransform)).GetComponent<RectTransform>();
            titelBox.SetParent(Panel, false);
            MenuKit.Stretch(titelBox, 24, 14, 24, 820 - 80);
            Titel = UIFactory.Label(titelBox, "Text", 40, TextAnchor.MiddleLeft, UiStyle.Text, 4f);
            UiStyle.Title(Titel);
            Titel.text = titel;

            Feld = new GameObject("Feld", typeof(RectTransform)).GetComponent<RectTransform>();
            Feld.SetParent(Panel, false);
            MenuKit.Stretch(Feld, 30, 90, 30, 190);

            var infoBox = new GameObject("Info", typeof(RectTransform)).GetComponent<RectTransform>();
            infoBox.SetParent(Panel, false);
            MenuKit.Stretch(infoBox, 30, 820 - 180, 30, 96);
            Info = UIFactory.Label(infoBox, "Text", 24, TextAnchor.MiddleCenter, UiStyle.Text, 4f);

            Knoepfe = new GameObject("Knöpfe", typeof(RectTransform), typeof(HorizontalLayoutGroup)).GetComponent<RectTransform>();
            Knoepfe.SetParent(Panel, false);
            MenuKit.Stretch(Knoepfe, 30, 820 - 86, 30, 22);
            var h = Knoepfe.GetComponent<HorizontalLayoutGroup>();
            h.spacing = 14f;
            h.childControlWidth = h.childControlHeight = true;
            h.childForceExpandWidth = true;
            h.childForceExpandHeight = false;
            h.childAlignment = TextAnchor.MiddleCenter;
        }

        protected Button Knopf(string label, Action onClick)
        {
            var b = MenuKit.AddButton(Knoepfe, label, onClick, 58f, 24);
            var t = MenuKit.LabelOf(b);
            if (t != null) t.alignment = TextAnchor.MiddleCenter;
            return b;
        }

        protected void LeereKnoepfe()
        {
            for (int i = Knoepfe.childCount - 1; i >= 0; i--) Destroy(Knoepfe.GetChild(i).gameObject);
        }

        /// <summary>Einfaches farbiges Rechteck oder Kreis im Spielfeld (Mitte = 0,0).</summary>
        protected Image Form(Transform parent, Vector2 pos, Vector2 size, Color color, bool kreis = false, string name = "Form")
        {
            var go = new GameObject(name, typeof(RectTransform), typeof(Image));
            go.transform.SetParent(parent, false);
            var rt = (RectTransform)go.transform;
            rt.anchorMin = rt.anchorMax = rt.pivot = new Vector2(0.5f, 0.5f);
            rt.anchoredPosition = pos;
            rt.sizeDelta = size;
            var img = UiStyle.Shape(go.GetComponent<Image>(), kreis ? UiStyle.Circle : UiStyle.RoundedSmall, color);
            img.raycastTarget = false;
            return img;
        }

        protected Text Schrift(Transform parent, Vector2 pos, Vector2 size, int fontSize, string text, Color color)
        {
            var go = new GameObject("Schrift", typeof(RectTransform));
            go.transform.SetParent(parent, false);
            var rt = (RectTransform)go.transform;
            rt.anchorMin = rt.anchorMax = rt.pivot = new Vector2(0.5f, 0.5f);
            rt.anchoredPosition = pos;
            rt.sizeDelta = size;
            var t = UIFactory.Label(rt, "Text", fontSize, TextAnchor.MiddleCenter, color, 0f);
            t.text = text;
            return t;
        }

        protected virtual void Update()
        {
            var gm = GameManager.Instance;
            if (gm != null && gm.Paused) return;
            if (AlltagInput.Down("Backspace") || gm == null || gm.InCharacterSelect) Schliessen();
        }

        public void Schliessen()
        {
            if (Offen == this) Offen = null;
            var gm = GameManager.Instance;
            if (gm != null && gm.player != null && !gm.InCharacterSelect)
                gm.player.InputLocked = Dialogue.DialogueManager.Instance != null && Dialogue.DialogueManager.Instance.IsOpen;
            Destroy(gameObject);
        }

        void OnDestroy()
        {
            if (Offen == this) Offen = null;
        }
    }

    /// <summary>Klick ins Spielfeld mit Position in lokalen Koordinaten des Felds (Mitte = 0,0).</summary>
    public class FeldKlick : MonoBehaviour, IPointerDownHandler
    {
        public Action<Vector2> Klick;

        public void OnPointerDown(PointerEventData e)
        {
            var rt = (RectTransform)transform;
            if (RectTransformUtility.ScreenPointToLocalPointInRectangle(rt, e.position, e.pressEventCamera, out var local))
                Klick?.Invoke(local - rt.rect.center);
        }
    }
}
