using System;
using System.Collections;
using Deutschland.Core;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

namespace Deutschland.UI
{
    public sealed class LoadingScreen : MonoBehaviour
    {
        public const string ScenePath = "Assets/Scenes/Ladebildschirm.unity";
        const string GameScenePath = "Assets/Scenes/Prototyp.unity";
        const float MinimumDisplayTime = 1.2f;
        const float TipInterval = 4f;
        const float ProgressPerSecond = 1.25f;
        const float ScooterWidth = 92f;
        const string NextTipKey = "Ladebildschirm.NaechsterTipp";

        static readonly Func<string>[] Tips =
        {
            () => $"Mit {KeyBindings.Label(GameKey.Map)} öffnest du die Stadtkarte.",
            () => $"Mit {KeyBindings.Label(GameKey.Interact)} sprichst du Leute an und untersuchst Gegenstände.",
            () => $"Mit {KeyBindings.Label(GameKey.Save)} speicherst du schnell. Mit {KeyBindings.Label(GameKey.Load)} lädst du den Spielstand.",
            () => $"Im Auto ziehst du mit {KeyBindings.Label(GameKey.Jump)} die Handbremse."
        };

        [SerializeField] Texture2D collage;

        IEnumerator Start()
        {
            DontDestroyOnLoad(gameObject);
            var canvas = UIFactory.CreateCanvas("Ladebildschirm", 100);
            DontDestroyOnLoad(canvas.gameObject);
            canvas.GetComponent<CanvasScaler>().matchWidthOrHeight = 1f;
            var root = (RectTransform)canvas.transform;

            var backdrop = UIFactory.Panel(root, "Hintergrund", Vector2.zero, Vector2.one,
                new Vector2(0.5f, 0.5f), Vector2.zero, Vector2.zero, UiStyle.Ink, rounded: false);
            var image = new GameObject("Collage", typeof(RectTransform), typeof(RawImage), typeof(AspectRatioFitter));
            image.transform.SetParent(backdrop, false);
            var raw = image.GetComponent<RawImage>();
            raw.texture = collage;
            raw.raycastTarget = false;
            const float wideAspect = 16f / 9f;
            float sourceAspect = (float)collage.width / collage.height;
            float uvWidth = Mathf.Min(1f, wideAspect / sourceAspect);
            float uvHeight = Mathf.Min(1f, sourceAspect / wideAspect);
            raw.uvRect = new Rect((1f - uvWidth) / 2f, (1f - uvHeight) / 2f, uvWidth, uvHeight);
            var fitter = image.GetComponent<AspectRatioFitter>();
            fitter.aspectRatio = wideAspect;
            fitter.aspectMode = AspectRatioFitter.AspectMode.FitInParent;

            var footer = UIFactory.Panel(root, "Ladebereich", new Vector2(0.08f, 0), new Vector2(0.92f, 0),
                new Vector2(0.5f, 0), new Vector2(0, 24), new Vector2(0, 246), UiStyle.Ink);
            var left = new Vector2(0, 0);
            var right = new Vector2(1, 0);
            var bottom = new Vector2(0.5f, 0);
            var labelArea = UIFactory.Panel(footer, "Fortschritt", left, right, bottom,
                new Vector2(0, 200), new Vector2(-48, 34), Color.clear, rounded: false);
            var status = UIFactory.Label(labelArea, "Status", 26, TextAnchor.MiddleLeft, UiStyle.TextOnDark, 0);
            status.text = "Spiel wird geladen";
            var percentage = UIFactory.Label(labelArea, "Prozent", 26, TextAnchor.MiddleRight, UiStyle.Sun, 0);
            percentage.text = "0 %";

            var track = UIFactory.Panel(footer, "Ladebalken", left, right, bottom,
                new Vector2(0, 106), new Vector2(-48, 12), new Color(0.33f, 0.29f, 0.39f), rounded: false);
            var fill = UIFactory.Panel(track, "Füllung", Vector2.zero, Vector2.up,
                new Vector2(0, 0.5f), Vector2.zero, Vector2.zero, UiStyle.Sun, rounded: false);

            var rider = CreateScooter(track);

            var card = UIFactory.Panel(footer, "Tipp-Kachel", left, right, bottom,
                new Vector2(0, 14), new Vector2(-48, 80), UiStyle.Paper);
            var tip = UIFactory.Label(card, "Tipp", 30, TextAnchor.MiddleLeft, UiStyle.Text, 14);
            tip.resizeTextForBestFit = true;
            tip.resizeTextMinSize = 18;
            tip.resizeTextMaxSize = 30;
            int tipIndex = Mathf.Clamp(PlayerPrefs.GetInt(NextTipKey), 0, Tips.Length - 1);
            ShowTip(tip, tipIndex);

            float shownAt = Time.realtimeSinceStartup;
            float nextTipAt = shownAt + TipInterval;
            yield return null;

            var load = SceneManager.LoadSceneAsync(GameScenePath);
            load.allowSceneActivation = false;
            float shownProgress = 0f;
            while (!load.isDone || shownProgress < 1f)
            {
                float targetProgress = load.isDone ? 1f : load.progress;
                shownProgress = Mathf.MoveTowards(shownProgress, targetProgress, Time.unscaledDeltaTime * ProgressPerSecond);
                fill.anchorMax = new Vector2(shownProgress, 1);
                rider.anchorMin = rider.anchorMax = fill.anchorMax;
                rider.anchoredPosition = new Vector2((0.5f - shownProgress) * ScooterWidth, 0);
                percentage.text = $"{Mathf.RoundToInt(shownProgress * 100)} %";
                float now = Time.realtimeSinceStartup;
                if (now >= nextTipAt)
                {
                    tipIndex = (tipIndex + 1) % Tips.Length;
                    ShowTip(tip, tipIndex);
                    nextTipAt = now + TipInterval;
                }
                if (!load.allowSceneActivation && load.progress >= 0.9f && now - shownAt >= MinimumDisplayTime)
                    load.allowSceneActivation = true;
                yield return null;
            }

            Destroy(canvas.gameObject);
            Destroy(gameObject);
        }

        static RectTransform CreateScooter(RectTransform track)
        {
            var scooter = new GameObject("E-Scooter", typeof(RectTransform), typeof(RawImage));
            scooter.transform.SetParent(track, false);
            var image = scooter.GetComponent<RawImage>();
            image.texture = Resources.Load<Texture2D>("Grafik/LadeScooter");
            image.raycastTarget = false;

            var rect = image.rectTransform;
            rect.anchorMin = rect.anchorMax = Vector2.up;
            rect.pivot = new Vector2(0.5f, 0);
            rect.sizeDelta = new Vector2(ScooterWidth, 76f);
            rect.anchoredPosition = new Vector2(ScooterWidth / 2f, 0);
            return rect;
        }

        static void ShowTip(Text label, int index)
        {
            label.text = $"<b>Tipp</b>   {Tips[index]()}";
            try
            {
                PlayerPrefs.SetInt(NextTipKey, (index + 1) % Tips.Length);
            }
            catch (PlayerPrefsException)
            {
                // Der Tipp ist nur Beiwerk: Das Spiel muss auch starten, wenn sich nichts speichern lässt.
            }
        }
    }
}
