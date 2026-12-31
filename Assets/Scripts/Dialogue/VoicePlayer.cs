using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Text;
using Deutschland.Core;
using UnityEngine;
using UnityEngine.Networking;

namespace Deutschland.Dialogue
{
    /// <summary>
    /// Spielt Sprachaufnahmen zu Dialogzeilen ab. Die Dateien liegen als MP3 unter
    /// StreamingAssets/Stimmen/&lt;figur&gt;/&lt;zeile&gt;.mp3. Fehlt eine Datei, bleibt es still, sonst passiert nichts.
    /// Welche Dateien es gibt, steht in Docs/Sprachzeilen.md (Menü: Deutschland → Sprachzeilen-Liste erzeugen).
    /// </summary>
    public class VoicePlayer : MonoBehaviour
    {
        public const string Folder = "Stimmen";

        AudioSource _source;
        Coroutine _loading;
        readonly Dictionary<string, AudioClip> _cache = new Dictionary<string, AudioClip>();
        readonly HashSet<string> _missing = new HashSet<string>();

        void Awake()
        {
            _source = gameObject.AddComponent<AudioSource>();
            _source.playOnAwake = false;
            _source.spatialBlend = 0f;
        }

        public void Play(DialogueLine line)
        {
            Stop();
            string key = string.IsNullOrEmpty(line.voice) ? AutoKey(line.speaker, line.text) : line.voice;
            if (string.IsNullOrEmpty(key) || key == "-") return;
            if (_cache.TryGetValue(key, out var clip) && clip != null)
            {
                PlayClip(clip);
                return;
            }
            if (_missing.Contains(key)) return;
            string path = Path.Combine(Application.streamingAssetsPath, Folder, key + ".mp3");
            // Auf dem PC liegt StreamingAssets als normaler Ordner vor, so sparen wir die Anfrage für fehlende Dateien.
            if (!path.Contains("://") && !File.Exists(path))
            {
                _missing.Add(key);
                return;
            }
            _loading = StartCoroutine(Load(key, path));
        }

        public void Stop()
        {
            if (_loading != null) StopCoroutine(_loading);
            _loading = null;
            if (_source != null) _source.Stop();
        }

        void PlayClip(AudioClip clip)
        {
            _source.volume = GameSettings.Voice01;
            _source.clip = clip;
            _source.Play();
        }

        void Update()
        {
            if (_source.isPlaying) _source.volume = GameSettings.Voice01;
        }

        IEnumerator Load(string key, string path)
        {
            string uri = path.Contains("://") ? path : "file://" + path;
            using (var req = UnityWebRequestMultimedia.GetAudioClip(uri, AudioType.MPEG))
            {
                yield return req.SendWebRequest();
                _loading = null;
                if (req.result != UnityWebRequest.Result.Success)
                {
                    _missing.Add(key);
                    yield break;
                }
                var clip = DownloadHandlerAudioClip.GetContent(req);
                if (clip == null)
                {
                    _missing.Add(key);
                    yield break;
                }
                clip.name = key;
                _cache[key] = clip;
                PlayClip(clip);
            }
        }

        /// <summary>
        /// Dateiname für Zeilen ohne festen Schlüssel (z. B. TÖV-Prüfer, Fahrschule):
        /// "sonstige/&lt;sprecher&gt;/&lt;anfang des textes&gt;". Hinweise und Quest-Titel bleiben stumm.
        /// </summary>
        public static string AutoKey(string speaker, string text)
        {
            if (string.IsNullOrEmpty(speaker) || string.IsNullOrEmpty(text)) return null;
            if (speaker == "Hinweis" || speaker == "Quest") return null;
            return "sonstige/" + Slug(speaker, 40) + "/" + Slug(text, 60);
        }

        /// <summary>Kleinbuchstaben, Umlaute ausgeschrieben, alles andere zu "_".</summary>
        public static string Slug(string s, int max)
        {
            var sb = new StringBuilder();
            bool underscore = false;
            foreach (char raw in s.ToLowerInvariant())
            {
                string add;
                switch (raw)
                {
                    case 'ä': add = "ae"; break;
                    case 'ö': add = "oe"; break;
                    case 'ü': add = "ue"; break;
                    case 'ß': add = "ss"; break;
                    default:
                        add = (raw >= 'a' && raw <= 'z') || (raw >= '0' && raw <= '9') ? raw.ToString() : null;
                        break;
                }
                if (add == null)
                {
                    if (!underscore && sb.Length > 0) { sb.Append('_'); underscore = true; }
                    continue;
                }
                sb.Append(add);
                underscore = false;
                if (sb.Length >= max) break;
            }
            return sb.ToString().TrimEnd('_');
        }
    }
}
