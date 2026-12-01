using System;
using System.Collections;
using System.IO;
using Deutschland.Core;
using Deutschland.Npcs;
using UnityEngine;
using UnityEngine.UI;

namespace Deutschland.UI
{
    /// <summary>Ein Bild des Intros: Comic-Panel plus eine Erzählerzeile.</summary>
    [Serializable]
    public class IntroPanel
    {
        public string id;
        /// <summary>Kleine Überschrift über dem Panel.</summary>
        public string kapitel;
        /// <summary>Comic-Lautwort im Panel, z. B. "PIIIEP!".</summary>
        public string geraeusch;
        /// <summary>Symbole aus <see cref="UiStyle.Icon"/>, die die Szene zeichnen.</summary>
        public string[] symbole;
        /// <summary>Hintergrundfarbe des Panels als #RRGGBB.</summary>
        public string farbe;
        /// <summary>Was der Erzähler sagt, zugleich der Untertitel.</summary>
        public string text;
    }

    [Serializable]
    public class IntroDaten
    {
        /// <summary>Ordner unter StreamingAssets/Stimmen.</summary>
        public string sprecher = "erzaehler";
        public IntroPanel[] panels = new IntroPanel[0];

        public static string Pfad => Path.Combine(Application.streamingAssetsPath, "Data", "intro.json");

        public static IntroDaten Laden()
        {
            try
            {
                if (File.Exists(Pfad)) return JsonUtility.FromJson<IntroDaten>(File.ReadAllText(Pfad)) ?? new IntroDaten();
            }
            catch (Exception e)
            {
                Debug.LogError("[Intro] intro.json kaputt: " + e.Message);
            }
            return new IntroDaten();
        }
    }

    /// <summary>
    /// Intro nach "Neues Spiel": Comic-Panels nacheinander, ein Erzähler spricht dazu, unten stehen Untertitel.
    /// Texte und Panels kommen aus StreamingAssets/Data/intro.json, die Stimme aus
    /// StreamingAssets/Stimmen/erzaehler/&lt;id&gt;.mp3. Fehlt eine Datei, läuft das Panel nach Lesezeit weiter.
    /// Eigene Bilder: Resources/Intro/&lt;id&gt;.png ersetzt die gezeichnete Szene.
    /// Leertaste/Enter/Klick = weiter, Esc = überspringen. In den Optionen abschaltbar und erneut ansehbar.
    /// </summary>
    public class IntroSequenz : MonoBehaviour
    {
        /// <summary>True, solange das Intro läuft (Menüs ignorieren dann ihre Tasten).</summary>
        public static bool Laeuft => _instance != null;

        /// <summary>Frame, in dem das Intro zuletzt endete. Der Esc-Druck zum Überspringen soll im Menü nicht noch einmal wirken.</summary>
        public static int EndeFrame { get; private set; } = -10;

        static IntroSequenz _instance;

        IntroDaten _daten;
        Action _fertig;
        int _index = -1;
        float _panelStart, _dauer;
        int _startFrame;
        bool _audioGeladen;
        Coroutine _laden;

        Canvas _canvas;
        AudioSource _audio;
        RectTransform _panel, _szene, _wortBox;
        Image _szeneFarbe;
        RawImage _bild;
        Text _kapitel, _wort, _untertitel, _zaehler;
        Image _fortschritt;
        Image[] _symbole = new Image[0];

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void ResetStatics()
        {
            _instance = null;
            EndeFrame = -10;
        }

        /// <summary>Gibt es ein Intro mit mindestens einem Panel?</summary>
        public static bool Vorhanden => IntroDaten.Laden().panels.Length > 0;

        /// <summary>Intro abspielen, danach (auch nach Überspringen) <paramref name="fertig"/> aufrufen.</summary>
        public static void Abspielen(Action fertig)
        {
            var daten = IntroDaten.Laden();
            if (daten.panels.Length == 0 || _instance != null)
            {
                fertig?.Invoke();
                return;
            }
            _instance = new GameObject("Intro").AddComponent<IntroSequenz>();
            _instance._daten = daten;
            _instance._fertig = fertig;
            _instance.Bauen();
            _instance.Zeige(0);
        }

        void OnDestroy()
        {
            if (_instance == this) _instance = null;
        }

        void Update()
        {
            if (_index < 0) return;
            // Der Tastendruck, der das Intro gestartet hat, zählt nicht schon als "weiter".
            if (Time.frameCount <= _startFrame + 1) { Animieren(); return; }

            if (InputReader.PausePressed || InputReader.BackPressed) { Beenden(); return; }
            if (InputReader.AdvancePressed) { Weiter(); return; }

            Animieren();
            if (_audioGeladen && _audio.isPlaying) return;
            if (Time.unscaledTime - _panelStart >= _dauer) Weiter();
        }

        // ---------- Ablauf ----------

        void Zeige(int i)
        {
            _index = i;
            if (i == 0) _startFrame = Time.frameCount;
            var p = _daten.panels[i];
            _panelStart = Time.unscaledTime;
            // Ohne Sprachdatei: Lesezeit, etwa 14 Zeichen pro Sekunde, mindestens 3,5 s.
            _dauer = Mathf.Max(3.5f, (p.text ?? "").Length / 14f + 1.2f);
            _audioGeladen = false;

            _kapitel.text = p.kapitel ?? "";
            _wort.text = p.geraeusch ?? "";
            _wortBox.gameObject.SetActive(!string.IsNullOrEmpty(p.geraeusch));
            _untertitel.text = p.text ?? "";
            _zaehler.text = (i + 1) + " / " + _daten.panels.Length;

            _szeneFarbe.color = Farbe(p.farbe);
            var tex = Resources.Load<Texture2D>("Intro/" + p.id);
            _bild.texture = tex;
            _bild.gameObject.SetActive(tex != null);
            SymboleSetzen(tex != null ? null : p.symbole);

            // Panels kippen abwechselnd leicht, wie auf eine Seite geklebt.
            _panel.localRotation = Quaternion.Euler(0f, 0f, i % 2 == 0 ? -1.2f : 1.4f);
            _wortBox.localRotation = Quaternion.Euler(0f, 0f, i % 2 == 0 ? 6f : -5f);

            _audio.Stop();
            if (_laden != null) StopCoroutine(_laden);
            _laden = StartCoroutine(StimmeLaden(_daten.sprecher + "/" + p.id, i));
        }

        IEnumerator StimmeLaden(string key, int fuer)
        {
            AudioClip clip = null;
            yield return Stimmen.Laden(key, c => clip = c);
            _laden = null;
            if (clip == null || fuer != _index) yield break;
            _audio.volume = GameSettings.Voice01;
            _audio.clip = clip;
            _audio.Play();
            _audioGeladen = true;
            // Nach dem Satz noch kurz stehen lassen.
            _dauer = Time.unscaledTime - _panelStart + clip.length + 0.7f;
        }

        void Weiter()
        {
            if (_index + 1 >= _daten.panels.Length) Beenden();
            else Zeige(_index + 1);
        }

        void Beenden()
        {
            if (_index < 0) return;
            _index = -1;
            EndeFrame = Time.frameCount;
            if (_audio != null) _audio.Stop();
            var fertig = _fertig;
            _fertig = null;
            Destroy(gameObject);
            _instance = null;
            fertig?.Invoke();
        }

        // ---------- Aussehen ----------

        void Bauen()
        {
            MenuKit.EnsureEventSystem();
            _audio = gameObject.AddComponent<AudioSource>();
            _audio.playOnAwake = false;
            _audio.spatialBlend = 0f;
            _audio.ignoreListenerPause = true;

            _canvas = UIFactory.CreateCanvas("Intro Canvas", 70);
            _canvas.transform.SetParent(transform, false);
            var root = _canvas.transform;

            // Hintergrund: dunkle Seite mit Rasterpunkten. Ein Klick irgendwohin blättert weiter.
            var bg = UIFactory.Panel(root, "Hintergrund", Vector2.zero, Vector2.one, new Vector2(0.5f, 0.5f), Vector2.zero, Vector2.zero,
                new Color(UiStyle.Backdrop.r, UiStyle.Backdrop.g, UiStyle.Backdrop.b, 1f), false);
            UiStyle.Dots(bg, new Color(1f, 1f, 1f, 0.06f));
            var klick = bg.gameObject.AddComponent<Button>();
            klick.transition = Selectable.Transition.None;
            klick.navigation = new Navigation { mode = Navigation.Mode.None };
            klick.onClick.AddListener(Weiter);

            UiStyle.FlagAccent(bg, new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0f, -30f));

            var kapBox = UIFactory.Panel(bg, "Kapitel", new Vector2(0f, 1f), new Vector2(1f, 1f), new Vector2(0.5f, 1f), new Vector2(0f, -48f), new Vector2(0f, 90f), new Color(0, 0, 0, 0), false);
            _kapitel = UIFactory.Label(kapBox, "Text", 58, TextAnchor.MiddleCenter, UiStyle.TextOnDark, 0f);
            UiStyle.Title(_kapitel, 1.5f);
            UiStyle.Lettering(_kapitel);

            // Das Comic-Panel: Papierrahmen, darin die farbige Szene.
            _panel = UIFactory.Panel(bg, "Panel", new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0f, 60f), new Vector2(1180f, 580f), UiStyle.CardStrong);
            _szene = UIFactory.Panel(_panel, "Szene", Vector2.zero, Vector2.one, new Vector2(0.5f, 0.5f), Vector2.zero, Vector2.zero, Color.white);
            _szene.offsetMin = new Vector2(22f, 22f);
            _szene.offsetMax = new Vector2(-22f, -22f);
            var szeneImg = _szene.GetComponent<Image>();
            var schatten = szeneImg.GetComponent<Shadow>();
            if (schatten != null) Destroy(schatten);
            _szeneFarbe = szeneImg;
            UiStyle.Dots(_szene, new Color(1f, 1f, 1f, 0.18f));

            var bildGo = new GameObject("Eigenes Bild", typeof(RectTransform), typeof(RawImage));
            bildGo.transform.SetParent(_szene, false);
            var brt = (RectTransform)bildGo.transform;
            brt.anchorMin = Vector2.zero;
            brt.anchorMax = Vector2.one;
            brt.offsetMin = new Vector2(4f, 4f);
            brt.offsetMax = new Vector2(-4f, -4f);
            _bild = bildGo.GetComponent<RawImage>();
            _bild.raycastTarget = false;

            // Comic-Lautwort oben links, als gelbe Pille mit Umriss.
            _wortBox = UIFactory.Panel(_panel, "Lautwort", new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(40f, -40f), new Vector2(470f, 110f), UiStyle.Sun);
            UiStyle.Shape(_wortBox.GetComponent<Image>(), UiStyle.Pill, UiStyle.Sun);
            _wort = UIFactory.Label(_wortBox, "Text", 64, TextAnchor.MiddleCenter, UiStyle.Ink, 8f);
            UiStyle.Title(_wort, 0f);
            _wort.resizeTextForBestFit = true;
            _wort.resizeTextMinSize = 28;
            _wort.resizeTextMaxSize = 64;

            // Untertitel unten: Papierkarte mit Handschrift.
            var sub = UIFactory.Panel(bg, "Untertitel", new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), new Vector2(0f, 96f), new Vector2(1320f, 150f), UiStyle.Card);
            _untertitel = UIFactory.Label(sub, "Text", 34, TextAnchor.MiddleCenter, UiStyle.Text, 26f);

            // Fortschritt als dünner Balken unter dem Untertitel.
            var bar = UIFactory.Panel(bg, "Fortschritt", new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), new Vector2(0f, 62f), new Vector2(600f, 14f), UiStyle.BarBack);
            UiStyle.Shape(bar.GetComponent<Image>(), UiStyle.Pill, UiStyle.BarBack);
            var fill = UIFactory.Panel(bar, "Füllung", Vector2.zero, new Vector2(0f, 1f), new Vector2(0f, 0.5f), Vector2.zero, Vector2.zero, UiStyle.Green, false);
            _fortschritt = UiStyle.Shape(fill.GetComponent<Image>(), UiStyle.PillPlain, UiStyle.Green);

            var zBox = UIFactory.Panel(bg, "Zähler", new Vector2(0f, 0f), new Vector2(0f, 0f), new Vector2(0f, 0f), new Vector2(40f, 24f), new Vector2(200f, 50f), new Color(0, 0, 0, 0), false);
            _zaehler = UIFactory.Label(zBox, "Text", 24, TextAnchor.MiddleLeft, UiStyle.TextOnDark, 0f);

            // Knöpfe unten rechts, damit es auch nur mit der Maus geht.
            var knoepfe = MenuKit.Row(bg, "Knöpfe", 50f, 12f);
            knoepfe.anchorMin = knoepfe.anchorMax = new Vector2(1f, 0f);
            knoepfe.pivot = new Vector2(1f, 0f);
            knoepfe.anchoredPosition = new Vector2(-36f, 20f);
            knoepfe.sizeDelta = new Vector2(540f, 50f);
            MenuKit.AddButton(knoepfe, "Weiter [Leertaste]", Weiter, 50f, 22);
            MenuKit.AddButton(knoepfe, "Überspringen [Esc]", Beenden, 50f, 22);
            MenuKit.ClearSelection();
        }

        void SymboleSetzen(string[] namen)
        {
            foreach (var s in _symbole) if (s != null) Destroy(s.gameObject);
            namen = namen ?? new string[0];
            _symbole = new Image[namen.Length];
            float groesse = namen.Length <= 1 ? 280f : namen.Length == 2 ? 230f : 190f;
            float abstand = groesse + 50f;
            float start = -(namen.Length - 1) * abstand / 2f;
            for (int i = 0; i < namen.Length; i++)
            {
                var img = UIFactory.Icon(_szene, namen[i], i % 2 == 0 ? UiStyle.Paper : UiStyle.ButtonHover, groesse);
                var rt = img.rectTransform;
                rt.anchorMin = rt.anchorMax = rt.pivot = new Vector2(0.5f, 0.5f);
                rt.anchoredPosition = new Vector2(start + i * abstand, -30f);
                UiStyle.Pop(img, 8f);
                _symbole[i] = img;
            }
        }

        void Animieren()
        {
            float t = Time.unscaledTime - _panelStart;
            // Panel springt rein: kurz zu groß, dann ruhig.
            float pop = t < 0.35f ? Mathf.Lerp(0.86f, 1f, EaseOutBack(t / 0.35f)) : 1f;
            _panel.localScale = new Vector3(pop, pop, 1f);
            float wort = t < 0.45f ? Mathf.Lerp(0.2f, 1f, EaseOutBack(Mathf.Clamp01((t - 0.1f) / 0.35f))) : 1f + Mathf.Sin(t * 3f) * 0.02f;
            _wortBox.localScale = new Vector3(wort, wort, 1f);
            for (int i = 0; i < _symbole.Length; i++)
            {
                if (_symbole[i] == null) continue;
                // Leichtes Wippen, versetzt pro Symbol.
                float y = -30f + Mathf.Sin(t * 2.2f + i * 1.3f) * 10f;
                var rt = _symbole[i].rectTransform;
                rt.anchoredPosition = new Vector2(rt.anchoredPosition.x, y);
                rt.localRotation = Quaternion.Euler(0f, 0f, Mathf.Sin(t * 1.7f + i) * 4f);
            }
            float anteil = (_index + Mathf.Clamp01(t / Mathf.Max(0.1f, _dauer))) / _daten.panels.Length;
            var frt = _fortschritt.rectTransform;
            frt.anchorMax = new Vector2(Mathf.Clamp01(anteil), 1f);
            frt.offsetMax = Vector2.zero;
        }

        static float EaseOutBack(float x)
        {
            x = Mathf.Clamp01(x);
            const float c1 = 1.70158f, c3 = c1 + 1f;
            return 1f + c3 * Mathf.Pow(x - 1f, 3f) + c1 * Mathf.Pow(x - 1f, 2f);
        }

        static Color Farbe(string hex) =>
            !string.IsNullOrEmpty(hex) && ColorUtility.TryParseHtmlString(hex, out var c) ? c : UiStyle.Sky;
    }
}
