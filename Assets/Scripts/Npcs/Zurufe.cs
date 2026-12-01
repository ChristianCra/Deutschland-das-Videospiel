using System.Collections;
using System.Collections.Generic;
using System.IO;
using Deutschland.Core;
using Deutschland.Dialogue;
using Deutschland.Player;
using UnityEngine;
using UnityEngine.Networking;

namespace Deutschland.Npcs
{
    /// <summary>
    /// Figur ruft ab und zu etwas, ohne dass man sie anspricht: Sprechblase über dem Kopf plus Sprachdatei
    /// StreamingAssets/Stimmen/&lt;figur&gt;/ambient_&lt;n&gt;.mp3 (Texte: ambientLines in characters.json).
    /// Nur wenn der Spieler in der Nähe ist und kein Dialog offen ist.
    /// </summary>
    public class Zurufe : MonoBehaviour
    {
        public string characterId;
        public string[] zeilen = new string[0];
        public float reichweite = 22f;
        public float pauseMin = 14f, pauseMax = 28f;
        public float blasenHoehe = 2.9f;

        int _index;
        float _naechste;
        AudioSource _quelle;
        Sprechblase _blase;

        void Start()
        {
            _index = zeilen.Length > 0 ? Random.Range(0, zeilen.Length) : 0;
            _naechste = Time.time + Random.Range(3f, pauseMin);
            _quelle = gameObject.AddComponent<AudioSource>();
            _quelle.playOnAwake = false;
            _quelle.spatialBlend = 0f;
        }

        void Update()
        {
            if (zeilen == null || zeilen.Length == 0 || Time.time < _naechste) return;
            float abstand = AbstandZumSpieler(transform.position);
            var dm = DialogueManager.Instance;
            if (abstand > reichweite || (dm != null && dm.IsOpen) || Time.timeScale == 0f)
            {
                _naechste = Time.time + 1.5f;
                return;
            }
            int i = _index % zeilen.Length;
            _index++;
            float dauer = Sage(zeilen[i], characterId + "/ambient_" + (i + 1));
            _naechste = Time.time + dauer + Random.Range(pauseMin, pauseMax);
        }

        /// <summary>Sofort etwas rufen (z. B. vom E-Rollator). Gibt zurück, wie lange die Blase steht.</summary>
        public float Sage(string text, string stimme)
        {
            if (_blase != null) _blase.Schliessen();
            float dauer = Mathf.Clamp(1.5f + text.Length * 0.06f, 3f, 8f);
            _blase = Sprechblase.Zeige(transform, text, blasenHoehe, dauer, new Color(1f, 0.98f, 0.92f), new Color(0.1f, 0.09f, 0.08f));
            if (!string.IsNullOrEmpty(stimme)) StartCoroutine(Abspielen(stimme));
            return dauer;
        }

        IEnumerator Abspielen(string key)
        {
            AudioClip clip = null;
            yield return Stimmen.Laden(key, c => clip = c);
            if (clip == null || _quelle == null) yield break;
            // Leiser, je weiter der Spieler weg ist.
            float abstand = AbstandZumSpieler(transform.position);
            _quelle.volume = GameSettings.Voice01 * Mathf.Clamp01(1.15f - abstand / Mathf.Max(1f, reichweite * 1.3f));
            _quelle.clip = clip;
            _quelle.Play();
        }

        /// <summary>Abstand (flach) zur Spielfigur bzw. zum Auto, in dem sie sitzt.</summary>
        public static float AbstandZumSpieler(Vector3 von)
        {
            if (!SpielerPosition(out var p)) return float.MaxValue;
            p.y = von.y;
            return Vector3.Distance(von, p);
        }

        public static bool SpielerPosition(out Vector3 position)
        {
            position = Vector3.zero;
            var driver = PlayerDriver.Instance;
            if (driver != null && driver.IsDriving && driver.Current != null)
            {
                position = driver.Current.transform.position;
                return true;
            }
            var gm = GameManager.Instance;
            if (gm == null || gm.player == null) return false;
            position = gm.player.transform.position;
            return true;
        }

        public static bool SpielerZuFuss
        {
            get
            {
                var driver = PlayerDriver.Instance;
                return driver == null || !driver.IsDriving;
            }
        }
    }

    /// <summary>Lädt Sprachdateien aus StreamingAssets/Stimmen für Zurufe und Stream-Sprüche, mit Cache.</summary>
    public static class Stimmen
    {
        static readonly Dictionary<string, AudioClip> _cache = new Dictionary<string, AudioClip>();
        static readonly HashSet<string> _fehlt = new HashSet<string>();

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void Zuruecksetzen()
        {
            _cache.Clear();
            _fehlt.Clear();
        }

        public static IEnumerator Laden(string key, System.Action<AudioClip> fertig)
        {
            if (_cache.TryGetValue(key, out var vorhanden) && vorhanden != null)
            {
                fertig(vorhanden);
                yield break;
            }
            if (_fehlt.Contains(key)) yield break;
            string path = Path.Combine(Application.streamingAssetsPath, VoicePlayer.Folder, key + ".mp3");
            if (!path.Contains("://") && !File.Exists(path))
            {
                _fehlt.Add(key);
                yield break;
            }
            string uri = path.Contains("://") ? path : "file://" + path;
            using (var req = UnityWebRequestMultimedia.GetAudioClip(uri, AudioType.MPEG))
            {
                yield return req.SendWebRequest();
                if (req.result != UnityWebRequest.Result.Success)
                {
                    _fehlt.Add(key);
                    yield break;
                }
                var clip = DownloadHandlerAudioClip.GetContent(req);
                if (clip == null)
                {
                    _fehlt.Add(key);
                    yield break;
                }
                clip.name = key;
                _cache[key] = clip;
                fertig(clip);
            }
        }
    }
}
