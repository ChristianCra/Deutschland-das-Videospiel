using System.Collections;
using System.IO;
using Deutschland.Core;
using Deutschland.Data;
using Deutschland.Dialogue;
using Deutschland.Npcs;
using Deutschland.Player;
using Deutschland.UI;
using UnityEngine;

namespace Deutschland.Audio
{
    /// <summary>
    /// Autoradio: Solange der Spieler fährt, kommen die Beiträge aus radio.json der Reihe nach,
    /// dazwischen läuft die normale Musik. Aussteigen oder Ausschalten bricht den Beitrag ab.
    /// </summary>
    public class Autoradio : MonoBehaviour
    {
        const float ErsterBeitrag = 4f;
        const float TitelSekunden = 6f;

        AudioSource _quelle;
        int _naechste;
        bool _ruht;

        /// <summary>Gerade wird geredet, die Musik soll leiser sein.</summary>
        public bool Spricht { get; private set; }

        /// <summary>Im Radio läuft ein Lied, die normale Musik soll schweigen.</summary>
        public bool Lied { get; private set; }

        static bool Faehrt => PlayerDriver.Instance != null && PlayerDriver.Instance.IsDriving;
        static bool An => Faehrt && GameSettings.Radio;

        void Awake()
        {
            // Eigenes Objekt, damit der Lautsprecher-Filter nur das Radio trifft.
            var go = new GameObject("Autoradio");
            go.transform.SetParent(transform, false);
            _quelle = go.AddComponent<AudioSource>();
            _quelle.playOnAwake = false;
            _quelle.spatialBlend = 0f;
            go.AddComponent<AudioHighPassFilter>().cutoffFrequency = 300f;
            go.AddComponent<AudioLowPassFilter>().cutoffFrequency = 5500f;
            StartCoroutine(Senden());
        }

        void Update()
        {
            _quelle.volume = Lied ? GameSettings.Music01 : GameSettings.Voice01;
            var dialog = DialogueManager.Instance;
            bool ruht = Time.timeScale == 0f || (dialog != null && dialog.IsOpen);
            if (ruht != _ruht)
            {
                _ruht = ruht;
                if (ruht) _quelle.Pause();
                else _quelle.UnPause();
            }
            if (!ruht && Faehrt && InputReader.RadioPressed)
            {
                GameSettings.Radio = !GameSettings.Radio;
                GameEvents.RaiseSilentToast($"{GameManager.Instance.Database.Radio.sender}: {(GameSettings.Radio ? "an" : "aus")}");
            }
        }

        IEnumerator Senden()
        {
            float pause = ErsterBeitrag;
            while (true)
            {
                yield return null;
                if (!An) pause = ErsterBeitrag;
                else if (!_ruht) pause -= Time.deltaTime;
                var radio = GameManager.Instance != null ? GameManager.Instance.Database?.Radio : null;
                if (!An || pause > 0f || radio == null || radio.sendungen.Length == 0) continue;

                var sendung = radio.sendungen[_naechste++ % radio.sendungen.Length];
                if (!Vollstaendig(sendung)) continue;
                Spricht = true;
                foreach (var zeile in sendung.zeilen)
                {
                    yield return Sprich(zeile);
                    if (!An) break;
                }
                Spricht = false;
                pause = radio.musikSekunden;
            }
        }

        static bool Vollstaendig(RadioSendung sendung)
        {
            foreach (var zeile in sendung.zeilen)
                if (!string.IsNullOrEmpty(zeile.datei) &&
                    !File.Exists(Path.Combine(Application.streamingAssetsPath, VoicePlayer.Folder, zeile.datei + ".mp3"))) return false;
            return true;
        }

        IEnumerator Sprich(RadioZeile zeile)
        {
            AudioClip clip = null;
            yield return Stimmen.Laden(string.IsNullOrEmpty(zeile.datei) ? $"{zeile.figur}/radio_{zeile.nr}" : zeile.datei, c => clip = c);
            // Fehlt die Aufnahme, bleibt der Text so lange stehen, wie man zum Lesen braucht.
            float rest = clip != null ? clip.length + 0.2f : 1.5f + zeile.text.Length * 0.06f;
            while (_ruht && An) yield return null;
            if (clip != null && An)
            {
                _quelle.clip = clip;
                _quelle.Play();
            }
            Lied = zeile.lied;
            float titelBis = zeile.lied ? rest - TitelSekunden : 0f;
            string name = GameManager.Instance.Database.GetCharacter(zeile.figur)?.name ?? zeile.figur;
            while (An && rest > 0f)
            {
                if (!_ruht) rest -= Time.unscaledDeltaTime;
                HUD.Instance?.SetRadio(_ruht || rest < titelBis ? null : $"<b>{name}:</b> {zeile.text}");
                yield return null;
            }
            _quelle.Stop();
            Lied = false;
            HUD.Instance?.SetRadio(null);
        }
    }
}
