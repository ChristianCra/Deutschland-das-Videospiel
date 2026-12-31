using Deutschland.Core;
using Deutschland.Data;
using Deutschland.Vehicles;
using UnityEngine;
using UnityEngine.Rendering;

namespace Deutschland.World
{
    /// <summary>
    /// Tag-Nacht-Wechsel aus grafik.json: Sonne (nachts Mond), Himmelsfarbe, Umgebungslicht und Nebel.
    /// Nachts leuchten Fenster, Laternen und Scheinwerfer. Ein Spieltag dauert standardmäßig 24 Minuten.
    /// Legt bei Bedarf die Nachbearbeitung an der Kamera und die Wasser-Animation an.
    /// </summary>
    public class DayNightCycle : MonoBehaviour
    {
        public static DayNightCycle Instance { get; private set; }

        /// <summary>Uhrzeit 0–24.</summary>
        public float Hour { get; set; } = 9f;
        /// <summary>0 = Tag, 1 = Nacht.</summary>
        public float Night { get; private set; }
        public string ClockText => $"{Mathf.FloorToInt(Hour):00}:{Mathf.FloorToInt(Hour % 1f * 60f):00}";

        TageszeitData _data;
        Light _sun;
        Camera _cam;
        float _nextApply;

        void Awake()
        {
            if (Instance != null && Instance != this) { Destroy(this); return; }
            Instance = this;
        }

        void OnDestroy()
        {
            if (Instance == this) Instance = null;
        }

        void Start()
        {
            var gm = GameManager.Instance;
            _data = gm != null && gm.Database != null ? gm.Database.Grafik.tageszeit : new TageszeitData();
            Hour = Mathf.Repeat(_data.startStunde, 24f);
            _sun = FindSun();
            _cam = Camera.main;
            if (_cam != null && _cam.GetComponent<PostEffects>() == null) _cam.gameObject.AddComponent<PostEffects>();

            // Szenen von vor der Grafik-Phase: Wasser nachträglich animieren.
            var wasser = GameObject.Find("Wasser");
            if (wasser != null && wasser.GetComponent<WaterSurface>() == null) wasser.AddComponent<WaterSurface>();

            RenderSettings.ambientMode = AmbientMode.Trilight;
            ApplyNow();
        }

        static Light FindSun()
        {
            if (RenderSettings.sun != null) return RenderSettings.sun;
            foreach (var l in FindObjectsByType<Light>(FindObjectsSortMode.None))
                if (l.type == LightType.Directional) return l;
            return null;
        }

        void Update()
        {
            if (_data == null) return;
            if (_data.tagSekunden > 0f) Hour = Mathf.Repeat(Hour + Time.deltaTime * 24f / _data.tagSekunden, 24f);
            // Licht und Farben reichen ein paar Mal pro Sekunde, das spart Arbeit bei vielen Materialien.
            if (Time.unscaledTime < _nextApply) return;
            _nextApply = Time.unscaledTime + 0.1f;
            ApplyNow();
        }

        public void SetHour(float hour)
        {
            Hour = Mathf.Repeat(hour, 24f);
            ApplyNow();
        }

        public void ApplyNow()
        {
            if (_data == null) return;
            var k = Sample(Hour);
            Night = k.nacht;

            Color sky = Hex(k.himmel, new Color(0.62f, 0.75f, 0.85f));
            if (_cam == null) _cam = Camera.main;
            if (_cam != null)
            {
                _cam.clearFlags = CameraClearFlags.SolidColor;
                _cam.backgroundColor = sky;
            }

            RenderSettings.ambientSkyColor = Hex(k.umgebungOben, Color.gray);
            RenderSettings.ambientEquatorColor = Hex(k.umgebungHorizont, Color.gray);
            RenderSettings.ambientGroundColor = Hex(k.umgebungUnten, Color.gray);

            RenderSettings.fog = _data.nebel;
            if (_data.nebel)
            {
                RenderSettings.fogMode = FogMode.Linear;
                RenderSettings.fogColor = sky;
                float far = GameSettings.ViewDistance;
                RenderSettings.fogEndDistance = Mathf.Min(_data.nebelEnde, far);
                RenderSettings.fogStartDistance = Mathf.Min(_data.nebelStart, RenderSettings.fogEndDistance * 0.5f);
            }

            if (_sun != null)
            {
                _sun.color = Hex(k.sonne, Color.white);
                _sun.intensity = k.sonnenStaerke * Mathf.Lerp(0.74f, 1f, Night);
                _sun.shadowStrength = Mathf.Lerp(0.85f, 0.35f, Night);
                _sun.transform.rotation = SunRotation(Hour, Night);
            }

            WorldMaterials.SetNight(Night);
        }

        /// <summary>
        /// Tagsüber wandert die Sonne von Ost über Süd nach West. Nachts übernimmt der Mond:
        /// fest am Himmel, damit die Stadt nicht von unten beleuchtet wird.
        /// </summary>
        static Quaternion SunRotation(float hour, float night)
        {
            float phase = Mathf.Clamp01((hour - 5.5f) / 15f);
            float elevation = 8f + Mathf.Sin(phase * Mathf.PI) * 52f;
            float azimuth = -110f + phase * 220f;
            var sun = Quaternion.Euler(elevation, azimuth, 0f);
            var moon = Quaternion.Euler(40f, 150f, 0f);
            float w = Mathf.SmoothStep(0f, 1f, (night - 0.45f) / 0.4f);
            return Quaternion.Slerp(sun, moon, w);
        }

        TageszeitFarbe Sample(float hour)
        {
            var f = _data.farben;
            if (f == null || f.Length == 0) return new TageszeitFarbe();
            if (f.Length == 1) return f[0];
            // Stützpunkt davor und danach suchen, über Mitternacht hinweg.
            int before = f.Length - 1;
            for (int i = 0; i < f.Length; i++)
                if (f[i].stunde <= hour) before = i;
            int after = (before + 1) % f.Length;
            float h0 = f[before].stunde;
            float h1 = f[after].stunde;
            if (h1 <= h0) h1 += 24f;
            float h = hour < h0 ? hour + 24f : hour;
            float t = Mathf.Clamp01((h - h0) / Mathf.Max(0.001f, h1 - h0));
            return Lerp(f[before], f[after], Mathf.SmoothStep(0f, 1f, t));
        }

        static TageszeitFarbe Lerp(TageszeitFarbe a, TageszeitFarbe b, float t) => new TageszeitFarbe
        {
            himmel = "#" + ColorUtility.ToHtmlStringRGB(Color.Lerp(Hex(a.himmel, Color.gray), Hex(b.himmel, Color.gray), t)),
            sonne = "#" + ColorUtility.ToHtmlStringRGB(Color.Lerp(Hex(a.sonne, Color.white), Hex(b.sonne, Color.white), t)),
            sonnenStaerke = Mathf.Lerp(a.sonnenStaerke, b.sonnenStaerke, t),
            umgebungOben = "#" + ColorUtility.ToHtmlStringRGB(Color.Lerp(Hex(a.umgebungOben, Color.gray), Hex(b.umgebungOben, Color.gray), t)),
            umgebungHorizont = "#" + ColorUtility.ToHtmlStringRGB(Color.Lerp(Hex(a.umgebungHorizont, Color.gray), Hex(b.umgebungHorizont, Color.gray), t)),
            umgebungUnten = "#" + ColorUtility.ToHtmlStringRGB(Color.Lerp(Hex(a.umgebungUnten, Color.gray), Hex(b.umgebungUnten, Color.gray), t)),
            nacht = Mathf.Lerp(a.nacht, b.nacht, t)
        };

        static Color Hex(string hex, Color fallback) => VehicleFactory.ParseColor(hex, fallback);
    }
}
