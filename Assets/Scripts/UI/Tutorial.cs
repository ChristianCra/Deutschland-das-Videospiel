using System;
using Deutschland.Core;
using Deutschland.Player;
using UnityEngine;
using UnityEngine.UI;

namespace Deutschland.UI
{
    /// <summary>
    /// Kurzes Tutorial beim neuen Spiel: eine Comic-Karte links zeigt immer eine Aufgabe,
    /// die nächste kommt, sobald man sie erledigt hat. Lässt sich überspringen und in den Optionen abschalten.
    /// Läuft nur nach "Neues Spiel", nicht nach dem Laden.
    /// </summary>
    public class Tutorial : MonoBehaviour
    {
        class Step
        {
            public string title;
            public Func<string> text;
            public Func<bool> done;
        }

        public static Tutorial Instance { get; private set; }
        public bool IsRunning => _index >= 0;

        Canvas _canvas;
        RectTransform _card;
        Text _title, _body;
        Image[] _dots;
        Step[] _steps;
        int _index = -1;
        float _stepStart;
        Vector3 _startPos;
        float _driven;
        Vector3 _lastCarPos;
        bool _talked, _mapOpened, _saved;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void ResetStatics() => Instance = null;

        /// <summary>Nach "Neues Spiel" aufrufen. Startet nur, wenn das Tutorial in den Optionen an ist.</summary>
        public static void BeginIfWanted()
        {
            if (!GameSettings.Tutorial) return;
            if (Instance == null) Instance = new GameObject("Tutorial").AddComponent<Tutorial>();
            Instance.Begin();
        }

        public static void Stop()
        {
            if (Instance != null) Instance.Finish(false);
        }

        void Awake()
        {
            Build();
            GameEvents.TalkedTo += OnTalked;
            KeyBindings.Changed += RefreshStepText;
            _steps = new[]
            {
                new Step { title = "Laufen", text = () => $"Lauf ein Stück mit [{KeyBindings.Label(GameKey.Forward)}] [{KeyBindings.Label(GameKey.Left)}] [{KeyBindings.Label(GameKey.Backward)}] [{KeyBindings.Label(GameKey.Right)}]. Mit [{KeyBindings.Label(GameKey.Sprint)}] sprintest du.",
                           done = () => Player != null && Vector3.Distance(Flat(Player.transform.position), Flat(_startPos)) > 6f },
                new Step { title = "Reden", text = () => $"Geh zu einer Person mit Namensschild und drück [{KeyBindings.Label(GameKey.Interact)}].",
                           done = () => _talked },
                new Step { title = "Quest", text = () => "Nimm eine Quest an. Sie steht dann rechts oben auf der Quest-Karte.",
                           done = () => GameManager.Instance != null && GameManager.Instance.Quests != null && HasActiveQuest() },
                new Step { title = "Karte", text = () => $"Öffne die Stadtkarte mit [{KeyBindings.Label(GameKey.Map)}]. Unter der Quest steht, wo es hingeht.",
                           done = () => _mapOpened },
                new Step { title = "Auto", text = () => $"Steig in ein Auto, das dir gehört: hingehen und [{KeyBindings.Label(GameKey.Interact)}] drücken.",
                           done = () => PlayerDriver.Instance != null && PlayerDriver.Instance.IsDriving },
                new Step { title = "Fahren", text = () => "Fahr los. Rechts unten steht das Tempolimit. Wer zu schnell ist, wird geblitzt.",
                           done = () => _driven > 150f || Time.unscaledTime - _stepStart > 25f },
                new Step { title = "Speichern", text = () => $"Speichern geht mit [{KeyBindings.Label(GameKey.Save)}] oder im Menü mit [Esc]. Viel Spaß, und denk an die Mülltrennung.",
                           done = () => _saved || Time.unscaledTime - _stepStart > 14f },
            };
            BuildDots();
            _canvas.gameObject.SetActive(false);
        }

        void OnDestroy()
        {
            GameEvents.TalkedTo -= OnTalked;
            KeyBindings.Changed -= RefreshStepText;
            if (Instance == this) Instance = null;
        }

        void OnTalked(string id) => _talked = true;

        static PlayerController Player => GameManager.Instance != null ? GameManager.Instance.player : null;
        static Vector3 Flat(Vector3 v) => new Vector3(v.x, 0f, v.z);

        static bool HasActiveQuest()
        {
            foreach (var q in GameManager.Instance.Quests.ActiveQuests) return true;
            return false;
        }

        void Begin()
        {
            _talked = _mapOpened = _saved = false;
            _driven = 0f;
            _startPos = Player != null ? Player.transform.position : Vector3.zero;
            _canvas.gameObject.SetActive(true);
            Show(0);
        }

        void Show(int index)
        {
            _index = index;
            _stepStart = Time.unscaledTime;
            var s = _steps[index];
            _title.text = $"TUTORIAL {index + 1}/{_steps.Length}: {s.title.ToUpperInvariant()}";
            RefreshStepText();
            for (int i = 0; i < _dots.Length; i++)
                _dots[i].color = i < index ? UiStyle.Green : i == index ? UiStyle.Sun : UiStyle.BarBack;
        }

        void RefreshStepText()
        {
            if (_index >= 0)
                _body.text = KeyText(_steps[_index].text());
        }

        /// <summary>"[E]" wird fett und orange, damit Tasten auffallen.</summary>
        static string KeyText(string text)
        {
            string accent = UIFactory.Hex(UiStyle.Accent);
            return text.Replace("[", $"<color=#{accent}><b>[").Replace("]", "]</b></color>");
        }

        void Update()
        {
            if (_index < 0 || _index >= _steps.Length) return;
            var gm = GameManager.Instance;
            if (gm == null || gm.InCharacterSelect) return;

            if (InputReader.MapPressed) _mapOpened = true;
            if (InputReader.SavePressed) _saved = true;
            var driver = PlayerDriver.Instance;
            if (driver != null && driver.IsDriving)
            {
                Vector3 p = Flat(driver.Current.transform.position);
                if (_lastCarPos != Vector3.zero) _driven += Vector3.Distance(p, _lastCarPos);
                _lastCarPos = p;
            }
            else _lastCarPos = Vector3.zero;

            // Pausen, Dialoge und Menüs verdecken die Karte nicht, sie läuft einfach weiter.
            if (!_steps[_index].done()) return;
            Audio.Sfx.Play("meldung", 0.7f, 0.2f);
            if (_index + 1 < _steps.Length) Show(_index + 1);
            else Finish(true);
        }

        void Finish(bool completed)
        {
            _index = -1;
            if (_canvas != null) _canvas.gameObject.SetActive(false);
            if (completed)
            {
                Audio.Sfx.Play("quest_fertig");
                GameEvents.RaiseToast("Tutorial geschafft. Ab jetzt bist du auf dich allein gestellt. Wie im echten Amt.");
            }
        }

        // ---------- Aufbau ----------

        void Build()
        {
            _canvas = UIFactory.CreateCanvas("Tutorial Canvas", 11);
            _canvas.transform.SetParent(transform, false);
            _card = UIFactory.Panel(_canvas.transform, "Tutorial", new Vector2(0, 1), new Vector2(0, 1), new Vector2(0, 1),
                new Vector2(24, -150), new Vector2(470, 200), UiStyle.CardStrong);
            _card.localRotation = Quaternion.Euler(0f, 0f, 1f);

            var badge = UIFactory.Panel(_card, "Kopf", new Vector2(0, 1), new Vector2(0, 1), new Vector2(0, 0.5f),
                new Vector2(18, 0), new Vector2(380, 44), UiStyle.Sun);
            UiStyle.Shape(badge.GetComponent<Image>(), UiStyle.Pill, UiStyle.Sun);
            badge.localRotation = Quaternion.Euler(0f, 0f, -2f);
            _title = UIFactory.Label(badge, "Titel", 24, TextAnchor.MiddleLeft, UiStyle.Ink, 0f);
            ((RectTransform)_title.transform).offsetMin = new Vector2(18, 0);
            UiStyle.Title(_title, 0f);

            _body = UIFactory.Label(_card, "Text", 24, TextAnchor.UpperLeft, UiStyle.Text, 22f);
            ((RectTransform)_body.transform).offsetMax = new Vector2(-22, -34);
            ((RectTransform)_body.transform).offsetMin = new Vector2(22, 60);

            var hint = UIFactory.Label(_card, "Überspringen", 17, TextAnchor.LowerRight, UiStyle.Ink, 0f);
            hint.text = "Esc: Tutorial überspringen";
            var hintRect = (RectTransform)hint.transform;
            hintRect.offsetMin = new Vector2(0, 16);
            hintRect.offsetMax = new Vector2(-18, 0);
        }

        void BuildDots()
        {
            _dots = new Image[_steps.Length];
            for (int i = 0; i < _steps.Length; i++)
            {
                var go = new GameObject("Punkt" + i, typeof(RectTransform), typeof(Image));
                go.transform.SetParent(_card, false);
                var rt = (RectTransform)go.transform;
                rt.anchorMin = rt.anchorMax = rt.pivot = new Vector2(0, 0);
                rt.anchoredPosition = new Vector2(22 + i * 26, 22);
                rt.sizeDelta = new Vector2(18, 18);
                _dots[i] = UiStyle.Shape(go.GetComponent<Image>(), UiStyle.Circle, UiStyle.BarBack);
                _dots[i].raycastTarget = false;
            }
        }
    }
}
