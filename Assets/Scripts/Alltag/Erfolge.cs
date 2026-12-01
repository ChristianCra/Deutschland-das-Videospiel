using System;
using System.Collections.Generic;
using System.IO;
using System.Text;
using Deutschland.Core;
using UnityEngine;

namespace Deutschland.Alltag
{
    /// <summary>
    /// Erfolge (Achievements) aus alltag.json → erfolge. Freigeschaltete Erfolge gelten für das ganze Spiel,
    /// nicht pro Spielstand (wie bei Steam), und liegen in persistentDataPath/erfolge.json.
    /// Steam-Anbindung: auf <see cref="Freigeschaltet"/> hören und dort SteamUserStats.SetAchievement(e.steamId) aufrufen,
    /// beim Start <see cref="AlleFreigeschalteten"/> einmal abgleichen. Liste für Steamworks: Docs/Erfolge.md.
    /// </summary>
    public class Erfolge
    {
        /// <summary>Ein Erfolg wurde gerade freigeschaltet.</summary>
        public static event Action<ErfolgData> Freigeschaltet;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void ResetStatics() => Freigeschaltet = null;

        [Serializable]
        class Datei
        {
            public List<string> freigeschaltet = new List<string>();
        }

        readonly AlltagSystem _sys;
        readonly HashSet<string> _zaehlerMitErfolg = new HashSet<string>();
        Datei _datei;
        float _bisStatCheck;

        static string Pfad => Path.Combine(Application.persistentDataPath, "erfolge.json");

        ErfolgData[] Liste => _sys.Daten.erfolge.liste;

        public Erfolge(AlltagSystem sys)
        {
            _sys = sys;
            _datei = Lade();
            foreach (var e in Liste) if (!string.IsNullOrEmpty(e.zaehler)) _zaehlerMitErfolg.Add(e.zaehler);
            AlltagSystem.Gezaehlt += OnGezaehlt;
            GameEvents.Interacted += OnInteracted;
            GameEvents.QuestFinished += OnQuest;
            GameEvents.TrafficViolation += OnVerstoss;
            Handy.Apps.Add(new KeyValuePair<string, Func<string>>("Erfolge", HandyText));
        }

        public void Abmelden()
        {
            AlltagSystem.Gezaehlt -= OnGezaehlt;
            GameEvents.Interacted -= OnInteracted;
            GameEvents.QuestFinished -= OnQuest;
            GameEvents.TrafficViolation -= OnVerstoss;
        }

        public bool Hat(string id) => _datei.freigeschaltet.Contains(id);

        /// <summary>Alle schon freigeschalteten Erfolge, z. B. zum Abgleich mit Steam beim Start.</summary>
        public IEnumerable<ErfolgData> AlleFreigeschalteten()
        {
            foreach (var e in Liste) if (Hat(e.id)) yield return e;
        }

        // ---------- Auslöser ----------

        void OnInteracted(string eventId)
        {
            string key = "event:" + eventId;
            if (_zaehlerMitErfolg.Contains(key)) _sys.Zaehle(key);
        }

        void OnQuest(string questId)
        {
            _sys.Zaehle("quests");
            string key = "quest:" + questId;
            if (_zaehlerMitErfolg.Contains(key)) _sys.Zaehle(key);
        }

        void OnVerstoss(string id, int euro) => _sys.Zaehle("verstoesse");

        void OnGezaehlt(string key, int wert)
        {
            foreach (var e in Liste)
                if (e.zaehler == key && wert >= e.ziel) Schalte(e);
        }

        public void Tick(float dt)
        {
            _bisStatCheck -= dt;
            if (_bisStatCheck > 0f) return;
            _bisStatCheck = 2f;
            var gm = GameManager.Instance;
            if (gm == null || gm.Stats == null) return;
            foreach (var e in Liste)
                if (!string.IsNullOrEmpty(e.stat) && !Hat(e.id) && gm.Stats.Get(e.stat) >= e.ziel) Schalte(e);
        }

        void Schalte(ErfolgData e)
        {
            if (Hat(e.id)) return;
            _datei.freigeschaltet.Add(e.id);
            Speichere();
            GameEvents.RaiseToast($"Erfolg freigeschaltet: {e.name}! {e.beschreibung}");
            Freigeschaltet?.Invoke(e);
            if (Handy.Instance != null) Handy.Instance.Poste("@erfolge", $"Erfolg: {e.name}: {e.beschreibung}");
        }

        // ---------- Datei ----------

        static Datei Lade()
        {
            try
            {
                if (File.Exists(Pfad)) return JsonUtility.FromJson<Datei>(File.ReadAllText(Pfad)) ?? new Datei();
            }
            catch (Exception ex)
            {
                Debug.LogWarning("[Erfolge] erfolge.json nicht lesbar: " + ex.Message);
            }
            return new Datei();
        }

        void Speichere()
        {
            try
            {
                File.WriteAllText(Pfad, JsonUtility.ToJson(_datei, true));
            }
            catch (Exception ex)
            {
                Debug.LogWarning("[Erfolge] erfolge.json nicht schreibbar: " + ex.Message);
            }
        }

        // ---------- Handy ----------

        string HandyText()
        {
            int n = 0;
            foreach (var e in Liste) if (Hat(e.id)) n++;
            var sb = new StringBuilder($"<b>Erfolge</b>  {n}/{Liste.Length}\n\n");
            foreach (var e in Liste)
            {
                bool hat = Hat(e.id);
                if (e.geheim && !hat)
                {
                    sb.Append("<color=#9A939F>○ ???  (geheim)</color>\n");
                    continue;
                }
                string fortschritt = "";
                if (!hat && !string.IsNullOrEmpty(e.zaehler) && e.ziel > 1)
                    fortschritt = $" ({Mathf.Min(_sys.State.Get(e.zaehler), e.ziel)}/{e.ziel})";
                sb.Append(hat ? $"<color=#2E7D32>✓ <b>{e.name}</b></color>  {e.beschreibung}\n" : $"<color=#7A7480>○ {e.name}{fortschritt}  {e.beschreibung}</color>\n");
            }
            return sb.ToString();
        }
    }
}
