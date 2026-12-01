using System;
using System.Collections.Generic;
using UnityEngine;

namespace Deutschland.Core
{
    /// <summary>
    /// Optionen aus dem Menü (Audio, Grafik, Steuerung). Liegen in den PlayerPrefs,
    /// also unabhängig vom Spielstand, und werden beim Start und nach jeder Änderung angewendet.
    /// </summary>
    public static class GameSettings
    {
        /// <summary>Nach jeder Änderung, z. B. damit HUD oder Kamera reagieren.</summary>
        public static event Action Changed;

        // ---------- Audio (0–100) ----------
        public static int MasterVolume { get => Get("audio.master", 80); set => Set("audio.master", Mathf.Clamp(value, 0, 100)); }
        public static int MusicVolume { get => Get("audio.musik", 70); set => Set("audio.musik", Mathf.Clamp(value, 0, 100)); }
        public static int EffectsVolume { get => Get("audio.effekte", 80); set => Set("audio.effekte", Mathf.Clamp(value, 0, 100)); }
        public static int VoiceVolume { get => Get("audio.stimmen", 90); set => Set("audio.stimmen", Mathf.Clamp(value, 0, 100)); }

        /// <summary>Lautstärke für Musikquellen, schon mit Master verrechnet ist sie über AudioListener.</summary>
        public static float Music01 => MusicVolume / 100f;
        public static float Effects01 => EffectsVolume / 100f;
        public static float Voice01 => VoiceVolume / 100f;

        // ---------- Grafik ----------
        public static int QualityLevel { get => Get("grafik.qualitaet", -1); set => Set("grafik.qualitaet", value); }
        public static bool Fullscreen { get => Get("grafik.vollbild", 1) == 1; set => Set("grafik.vollbild", value ? 1 : 0); }
        /// <summary>Index in <see cref="Resolutions"/>, -1 = aktuelle Auflösung.</summary>
        public static int ResolutionIndex { get => Get("grafik.aufloesung", -1); set => Set("grafik.aufloesung", value); }
        public static bool VSync { get => Get("grafik.vsync", 1) == 1; set => Set("grafik.vsync", value ? 1 : 0); }
        /// <summary>0 = unbegrenzt, sonst 30/60/120/144.</summary>
        public static int FpsLimit { get => Get("grafik.fps", 0); set => Set("grafik.fps", value); }
        /// <summary>Sichtweite der Kamera in Metern.</summary>
        public static int ViewDistance { get => Get("grafik.sichtweite", 1500); set => Set("grafik.sichtweite", value); }
        public static bool Shadows { get => Get("grafik.schatten", 1) == 1; set => Set("grafik.schatten", value ? 1 : 0); }
        /// <summary>Nachbearbeitung (Farbe, Bloom, Vignette), sobald die Grafik-Phase sie mitbringt.</summary>
        public static bool PostProcessing { get => Get("grafik.post", 1) == 1; set => Set("grafik.post", value ? 1 : 0); }

        // ---------- Steuerung ----------
        /// <summary>Tutorial nach "Neues Spiel" zeigen.</summary>
        public static bool Tutorial { get => Get("tutorial.an", 1) == 1; set => Set("tutorial.an", value ? 1 : 0); }
        /// <summary>Erzähler-Intro vor der Figurenwahl bei "Neues Spiel" zeigen.</summary>
        public static bool Intro { get => Get("intro.an", 1) == 1; set => Set("intro.an", value ? 1 : 0); }
        public static bool ShowControlHints { get => Get("steuerung.hinweise", 1) == 1; set => Set("steuerung.hinweise", value ? 1 : 0); }
        /// <summary>Grundabstand der Kamera in Prozent (Nah 80, Normal 100, Weit 130).</summary>
        public static int CameraDistance { get => Get("steuerung.kamera", 100); set => Set("steuerung.kamera", Mathf.Clamp(value, 50, 200)); }
        public static float CameraDistance01 => CameraDistance / 100f;

        public static readonly int[] FpsSteps = { 0, 30, 60, 120, 144 };
        public static readonly int[] ViewSteps = { 800, 1200, 1500, 2000, 2500 };
        public static readonly int[] CameraSteps = { 80, 100, 130 };

        static Resolution[] _resolutions;

        /// <summary>Verfügbare Auflösungen ohne doppelte Bildwiederholraten, kleinste zuerst.</summary>
        public static Resolution[] Resolutions
        {
            get
            {
                if (_resolutions != null) return _resolutions;
                var seen = new HashSet<long>();
                var list = new List<Resolution>();
                foreach (var r in Screen.resolutions)
                    if (seen.Add(((long)r.width << 32) | (uint)r.height)) list.Add(r);
                _resolutions = list.ToArray();
                return _resolutions;
            }
        }

        static int Get(string key, int fallback) => PlayerPrefs.GetInt(key, fallback);

        static void Set(string key, int value)
        {
            PlayerPrefs.SetInt(key, value);
            PlayerPrefs.Save();
            Apply();
        }

        /// <summary>Alle Einstellungen auf Unity übertragen.</summary>
        public static void Apply()
        {
            AudioListener.volume = MasterVolume / 100f;

            int q = QualityLevel;
            if (q >= 0 && q < QualitySettings.names.Length && QualitySettings.GetQualityLevel() != q)
                QualitySettings.SetQualityLevel(q, true);
            QualitySettings.vSyncCount = VSync ? 1 : 0;
            Application.targetFrameRate = FpsLimit > 0 ? FpsLimit : -1;
            QualitySettings.shadows = Shadows ? ShadowQuality.All : ShadowQuality.Disable;

            if (!Application.isEditor)
            {
                var mode = Fullscreen ? FullScreenMode.FullScreenWindow : FullScreenMode.Windowed;
                var res = Resolutions;
                int i = ResolutionIndex;
                if (i >= 0 && i < res.Length) Screen.SetResolution(res[i].width, res[i].height, mode);
                else if (Screen.fullScreenMode != mode) Screen.fullScreenMode = mode;
            }

            var cam = Camera.main;
            if (cam != null) cam.farClipPlane = ViewDistance;

            Changed?.Invoke();
        }

        /// <summary>Nächster Wert aus einer Liste, rundum.</summary>
        public static int Step(int[] steps, int current, int dir)
        {
            int i = Array.IndexOf(steps, current);
            if (i < 0) i = 0;
            return steps[(i + dir + steps.Length) % steps.Length];
        }

        public static void ResetAll()
        {
            foreach (var key in new[] { "audio.master", "audio.musik", "audio.effekte", "grafik.qualitaet", "grafik.vollbild", "grafik.aufloesung",
                         "grafik.vsync", "grafik.fps", "grafik.sichtweite", "grafik.schatten", "grafik.post", "steuerung.hinweise", "steuerung.kamera" })
                PlayerPrefs.DeleteKey(key);
            PlayerPrefs.Save();
            Apply();
        }
    }
}
