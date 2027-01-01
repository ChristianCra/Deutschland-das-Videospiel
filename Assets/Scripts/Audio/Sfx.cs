using System.Collections;
using System.Collections.Generic;
using System.IO;
using Deutschland.Core;
using Deutschland.Player;
using UnityEngine;
using UnityEngine.Networking;

namespace Deutschland.Audio
{
    /// <summary>
    /// Soundeffekte und Musik. Die Dateien liegen unter StreamingAssets/Sounds/&lt;name&gt;.ogg (oder .mp3)
    /// und StreamingAssets/Musik/&lt;stück&gt;.ogg (oder .mp3). Fehlt eine Datei, bleibt es still.
    /// Aufruf von überall: <c>Sfx.Play("geld")</c>. Viele Effekte hängen direkt an Spielereignissen
    /// (Meldungen, Quests, Geld, Alman-Level, Bußgelder), dafür muss niemand etwas aufrufen.
    /// Lautstärken kommen aus den Optionen (Effekte, Musik).
    /// </summary>
    public class Sfx : MonoBehaviour
    {
        public const string Folder = "Sounds";
        public const string MusicFolder = "Musik";

        /// <summary>Alle Effekte, die das Spiel kennt. Liste und Herkunft: Docs/Sounds.md.</summary>
        public static readonly string[] Names =
        {
            "ui_klick", "ui_hover", "meldung", "geld", "bussgeld", "blitzer", "quest_fertig", "alman_aufstieg",
            "motor", "hupe", "tuer", "tanken", "reparatur", "schritte", "vape", "sirene", "telefon", "crash",
            "casino_rad", "karte", "rewout_dj_aus",
            // Lautsprecher an Schradinus' E-Rollator. Eigene Aufnahme von Christian, Varianten _2/_3 optional.
            "krater", "krater_2", "krater_3"
        };

        static Sfx _instance;
        readonly Dictionary<string, AudioClip> _clips = new Dictionary<string, AudioClip>();
        readonly Dictionary<string, float> _lastPlayed = new Dictionary<string, float>();
        readonly List<AudioSource> _pool = new List<AudioSource>();
        AudioSource _engine, _steps, _music, _rewoutMusic;
        BoxCollider _rewoutRoom;
        Autoradio _radio;
        float _rewoutMix;
        readonly List<AudioClip> _musicClips = new List<AudioClip>();
        int _musicIndex;
        float _nextMusic;
        bool _musicMuted;
        readonly Dictionary<AudioSource, (string name, float gain)> _playingEffects = new();

        // Letzter Stand der Werte, um Änderungen hörbar zu machen.
        int _lastMoney = int.MinValue, _lastAlman = int.MinValue;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        static void Bootstrap()
        {
            if (_instance != null) return;
            var go = new GameObject("Sound");
            DontDestroyOnLoad(go);
            _instance = go.AddComponent<Sfx>();
        }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void ResetStatics() => _instance = null;

        // ---------- Öffentliche Aufrufe ----------

        /// <summary>Effekt einmal abspielen (2D). Derselbe Effekt kommt höchstens alle minGap Sekunden.</summary>
        /// <param name="maxSeconds">Nach so vielen Sekunden abbrechen, 0 = ganz abspielen.</param>
        public static void Play(string name, float volume = 1f, float minGap = 0.05f, float maxSeconds = 0f)
        {
            if (_instance != null) _instance.PlayInternal(name, volume, minGap, maxSeconds, null);
        }

        /// <summary>Effekt an einer Stelle in der Welt (leiser, je weiter weg).</summary>
        public static void PlayAt(string name, Vector3 position, float volume = 1f, float minGap = 0.05f)
        {
            if (_instance != null) _instance.PlayInternal(name, volume, minGap, 0f, position);
        }

        public static bool Has(string name) => _instance != null && _instance._clips.ContainsKey(name);

        public static void SetRewoutRoom(BoxCollider room)
        {
            if (_instance != null) _instance._rewoutRoom = room;
        }

        // ---------- Ablauf ----------

        void Awake()
        {
            for (int i = 0; i < 10; i++) _pool.Add(NewSource("Effekt " + i, false));
            _engine = NewSource("Motor", true);
            _steps = NewSource("Schritte", true);
            _music = NewSource("Musik", false);
            _rewoutMusic = NewSource("Bass im Sauerkraut", true);
            StartCoroutine(Load(MusicFolder, "Orte/bass_im_sauerkraut", clip => _rewoutMusic.clip = clip));
            foreach (var n in Names) StartCoroutine(Load(Folder, n, clip => _clips[n] = clip));
            StartCoroutine(LoadMusic());
            _radio = gameObject.AddComponent<Autoradio>();

            GameEvents.Toast += OnToast;
            GameEvents.QuestFinished += OnQuestFinished;
            GameEvents.TrafficViolation += OnViolation;
            GameEvents.StatsChanged += OnStatsChanged;
        }

        void OnDestroy()
        {
            GameEvents.Toast -= OnToast;
            GameEvents.QuestFinished -= OnQuestFinished;
            GameEvents.TrafficViolation -= OnViolation;
            GameEvents.StatsChanged -= OnStatsChanged;
        }

        AudioSource NewSource(string name, bool loop)
        {
            var go = new GameObject(name);
            go.transform.SetParent(transform, false);
            var s = go.AddComponent<AudioSource>();
            s.playOnAwake = false;
            s.loop = loop;
            s.spatialBlend = 0f;
            return s;
        }

        void PlayInternal(string name, float volume, float minGap, float maxSeconds, Vector3? position)
        {
            if (string.IsNullOrEmpty(name) || !_clips.TryGetValue(name, out var clip) || clip == null) return;
            float now = Time.unscaledTime;
            if (_lastPlayed.TryGetValue(name, out var last) && now - last < minGap) return;
            _lastPlayed[name] = now;

            float vol = volume;
            if (position.HasValue)
            {
                var listener = Camera.main != null ? Camera.main.transform.position : Vector3.zero;
                float dist = Vector3.Distance(listener, position.Value);
                vol *= Mathf.Clamp01(1f - (dist - 15f) / 120f);
                if (vol < 0.02f) return;
            }

            var src = FreeSource();
            src.clip = clip;
            _playingEffects[src] = (name, vol);
            src.volume = vol * EffectVolume(name);
            // Kleine Tonhöhen-Schwankung, damit Wiederholungen nicht mechanisch klingen.
            src.pitch = name.StartsWith("ui_") ? 1f : Random.Range(0.95f, 1.05f);
            src.Play();
            if (maxSeconds > 0f) StartCoroutine(StopLater(src, clip, maxSeconds));
        }

        AudioSource FreeSource()
        {
            foreach (var s in _pool) if (!s.isPlaying) return s;
            // Alle belegt: den ältesten überschreiben.
            var first = _pool[0];
            _pool.RemoveAt(0);
            _pool.Add(first);
            return first;
        }

        IEnumerator StopLater(AudioSource src, AudioClip clip, float seconds)
        {
            yield return new WaitForSecondsRealtime(seconds);
            if (src.clip == clip && src.isPlaying) src.Stop();
        }

        void Update()
        {
            foreach (var effect in _playingEffects)
                if (effect.Key.isPlaying) effect.Key.volume = effect.Value.gain * EffectVolume(effect.Value.name);
            UpdateEngine();
            UpdateSteps();
            UpdateRewoutMusic();
            UpdateMusic();
        }

        static float EffectVolume(string name)
        {
            if (name.StartsWith("ui_") || name == "karte" || name == "meldung") return GameSettings.Menu01;
            if (name is "motor" or "hupe" or "tuer" or "tanken" or "reparatur" or "sirene" or "crash")
                return GameSettings.Vehicle01;
            if (name == "schritte") return GameSettings.Footstep01;
            return GameSettings.Effects01;
        }

        /// <summary>Motor läuft, solange der Spieler fährt. Tonhöhe folgt dem Tempo.</summary>
        void UpdateEngine()
        {
            var driver = PlayerDriver.Instance;
            var car = driver != null && driver.IsDriving ? driver.Current : null;
            bool on = car != null && !car.OutOfFuel && Time.timeScale > 0f && _clips.TryGetValue("motor", out var clip) && clip != null;
            if (!on)
            {
                if (_engine.isPlaying) _engine.Stop();
                return;
            }
            if (_engine.clip != _clips["motor"]) _engine.clip = _clips["motor"];
            if (!_engine.isPlaying) _engine.Play();
            float t = Mathf.Clamp01(Mathf.Abs(car.SpeedKmh) / Mathf.Max(60f, car.Data != null ? car.Data.maxSpeedKmh : 160f));
            _engine.pitch = Mathf.Lerp(0.8f, 1.9f, t);
            _engine.volume = GameSettings.Vehicle01 * Mathf.Lerp(0.35f, 0.6f, t);

            if (InputReader.HornPressed) Play("hupe", 0.9f, 0.4f);
        }

        /// <summary>Schritte, solange die Figur zu Fuß läuft.</summary>
        void UpdateSteps()
        {
            var gm = GameManager.Instance;
            var pc = gm != null ? gm.player : null;
            var driver = PlayerDriver.Instance;
            bool walking = pc != null && pc.isActiveAndEnabled && (driver == null || !driver.IsDriving)
                           && pc.HorizontalSpeed > 0.8f && Time.timeScale > 0f
                           && _clips.TryGetValue("schritte", out var clip) && clip != null;
            if (!walking)
            {
                if (_steps.isPlaying) _steps.Stop();
                return;
            }
            if (_steps.clip != _clips["schritte"]) _steps.clip = _clips["schritte"];
            if (!_steps.isPlaying) _steps.Play();
            _steps.pitch = pc.HorizontalSpeed > pc.walkSpeed + 0.5f ? 1.35f : 1f;
            _steps.volume = GameSettings.Footstep01 * 0.45f;
        }

        /// <summary>Musikstücke aus StreamingAssets/Musik nacheinander, in Schleife.</summary>
        void UpdateRewoutMusic()
        {
            var gm = GameManager.Instance;
            bool inside = gm != null && !gm.InCharacterSelect && gm.player != null && _rewoutRoom != null
                && _rewoutRoom.bounds.Contains(gm.player.transform.position);
            var quest = gm != null ? gm.Quests?.GetState("einfach_nur_ruhe") : null;
            bool switchedOff = quest != null && (quest.objectiveIndex > 0 || quest.status == Deutschland.Quests.QuestStatus.Completed);
            bool audible = inside && !switchedOff && _rewoutMusic.clip != null && GameSettings.Studio01 > 0f;

            if (inside && switchedOff && _rewoutMusic.isPlaying)
            {
                _rewoutMusic.Stop();
                Play("rewout_dj_aus", 0.65f);
            }
            _rewoutMix = Mathf.MoveTowards(_rewoutMix, audible ? 1f : 0f, Time.unscaledDeltaTime * 4f);
            _rewoutMusic.volume = _rewoutMix * GameSettings.Studio01 * 0.55f;
            if (audible && !_rewoutMusic.isPlaying) _rewoutMusic.Play();
            if (_rewoutMix == 0f && _rewoutMusic.isPlaying) _rewoutMusic.Stop();
        }

        void UpdateMusic()
        {
            if (_musicClips.Count == 0) return;
            _music.volume = GameSettings.Music01 * 0.6f * (1f - _rewoutMix) * (_radio.Lied ? 0f : _radio.Spricht ? 0.3f : 1f);
            if (GameSettings.Music01 == 0f)
            {
                if (_music.isPlaying)
                {
                    _music.Pause();
                    _musicMuted = true;
                }
                return;
            }
            if (_music.isPlaying) return;
            if (_musicMuted)
            {
                _musicMuted = false;
                _music.UnPause();
                _nextMusic = Time.unscaledTime + _music.clip.length - _music.time + GapBetweenTracks();
                return;
            }
            if (Time.unscaledTime < _nextMusic) return;
            _music.clip = _musicClips[_musicIndex % _musicClips.Count];
            _musicIndex++;
            _music.Play();
            _nextMusic = Time.unscaledTime + _music.clip.length + GapBetweenTracks();
        }

        float GapBetweenTracks() => _musicClips.Count == 1 ? 45f : 8f;

        // ---------- Spielereignisse ----------

        void OnToast(string message) => Play("meldung", 0.55f, 0.6f);

        void OnQuestFinished(string questId) => Play("quest_fertig", 1f, 0.5f);

        void OnViolation(string id, int euro)
        {
            if (euro > 0) Play("bussgeld", 0.9f, 1f);
        }

        void OnStatsChanged()
        {
            var gm = GameManager.Instance;
            var s = gm != null ? gm.Stats : null;
            if (s == null) return;
            // Beim ersten Mal (Spielstart, Laden) nur merken.
            if (_lastMoney != int.MinValue)
            {
                if (s.kontostand > _lastMoney) Play("geld", 0.8f, 0.4f);
                if (s.almanLevel > _lastAlman) Play("alman_aufstieg", 1f, 1f);
            }
            _lastMoney = s.kontostand;
            _lastAlman = s.almanLevel;
        }

        /// <summary>Nach Laden oder neuem Spiel: Werte neu merken, damit kein Geld-Sound kommt.</summary>
        public static void ResetTracking()
        {
            if (_instance == null) return;
            _instance._lastMoney = int.MinValue;
            _instance._lastAlman = int.MinValue;
        }

        // ---------- Laden ----------

        static string FindFile(string folder, string name)
        {
            foreach (var ext in new[] { ".ogg", ".mp3", ".wav" })
            {
                string p = Path.Combine(Application.streamingAssetsPath, folder, name + ext);
                if (p.Contains("://") || File.Exists(p)) return p;
            }
            return null;
        }

        static AudioType TypeOf(string path)
        {
            string ext = Path.GetExtension(path).ToLowerInvariant();
            return ext == ".ogg" ? AudioType.OGGVORBIS : ext == ".wav" ? AudioType.WAV : AudioType.MPEG;
        }

        IEnumerator Load(string folder, string name, System.Action<AudioClip> done)
        {
            string path = FindFile(folder, name);
            if (path == null) yield break;
            yield return LoadPath(path, done);
        }

        static IEnumerator LoadPath(string path, System.Action<AudioClip> done)
        {
            string uri = path.Contains("://") ? path : "file://" + path;
            using (var req = UnityWebRequestMultimedia.GetAudioClip(uri, TypeOf(path)))
            {
                yield return req.SendWebRequest();
                if (req.result != UnityWebRequest.Result.Success) yield break;
                var clip = DownloadHandlerAudioClip.GetContent(req);
                if (clip == null) yield break;
                clip.name = Path.GetFileNameWithoutExtension(path);
                done(clip);
            }
        }

        IEnumerator LoadMusic()
        {
            string dir = Path.Combine(Application.streamingAssetsPath, MusicFolder);
            if (dir.Contains("://") || !Directory.Exists(dir)) yield break;
            var files = new List<string>();
            foreach (var f in Directory.GetFiles(dir))
            {
                string ext = Path.GetExtension(f).ToLowerInvariant();
                if (ext == ".ogg" || ext == ".mp3" || ext == ".wav") files.Add(f);
            }
            files.Sort();
            foreach (var f in files) yield return LoadPath(f, clip => _musicClips.Add(clip));
        }
    }
}
