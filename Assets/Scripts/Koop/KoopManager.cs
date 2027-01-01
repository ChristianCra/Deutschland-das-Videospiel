#if STEAMWORKS_NET && (UNITY_STANDALONE_WIN || UNITY_STANDALONE_LINUX || UNITY_STANDALONE_OSX)
#define STEAM_AKTIV
#endif

using System.Collections.Generic;
using System.Net;
using System.Net.Sockets;
using Deutschland.Alltag;
using Deutschland.Core;
using Deutschland.Player;
using Deutschland.Steam;
using Deutschland.UI;
using Deutschland.Vehicles;
using Deutschland.World;
using UnityEngine;

namespace Deutschland.Koop
{
    /// <summary>
    /// Koop, erste Stufe: Jeder spielt seinen eigenen Spielstand (Geld, Quests, Firmen, Verkehr), sieht aber die
    /// anderen zu Fuß und im Auto und kann bei ihnen mitfahren. Uhr und Wetter kommen vom Gastgeber.
    /// Ohne Verbindung tut diese Klasse nichts.
    /// </summary>
    public class KoopManager : MonoBehaviour
    {
        public static KoopManager Instance { get; private set; }

        /// <summary>Spieler insgesamt, dich eingeschlossen.</summary>
        public const int MaxSpieler = 4;
        const float SendeAbstand = 0.05f;
        const float SpielerTimeout = 8f;
        const string NamePref = "koop.name";

        /// <summary>Verbunden oder offen für andere. Dann hält das Pausenmenü die Zeit nicht an.</summary>
        public static bool Aktiv => Instance != null && Instance._netz != null;
        /// <summary>Sitzt als Beifahrer im Auto eines Mitspielers (auch im Frame des Ein- und Aussteigens, damit E nicht doppelt zählt).</summary>
        public static bool FaehrtMit => Instance != null && (Instance._bei != null || Time.frameCount == Instance._wechselFrame);

        public readonly List<Mitspieler> Spieler = new List<Mitspieler>();
        public KoopNetz Netz => _netz;
        /// <summary>Letzte Nachricht fürs Menü, z. B. warum die Verbindung weg ist.</summary>
        public string Meldung { get; private set; } = "";
        /// <summary>Ändert sich mit allem, was das Koop-Menü zeigt.</summary>
        public string MenueStand => $"{_netz?.Info}|{Meldung}|{string.Join("|", Spieler.ConvertAll(m => m.Stand.name + m.Stand.imSpiel + (m.Auto != null)))}";

        KoopNetz _netz;
        uint _id, _nummer;
        byte _hupe;
        float _naechstesPaket, _alleinSeit;
        bool _uhrGestellt;
        Mitspieler _bei;
        int _wechselFrame = -1;
        float _naechsterHinweis;
        Renderer[] _versteckt = new Renderer[0];

        void Awake() => Instance = this;

        void Start()
        {
            GameManager.Instance.GameStarted += UhrNeuStellen;
#if STEAM_AKTIV
            if (!SteamManager.Bereit) return;
            _einladung = Steamworks.Callback<Steamworks.GameLobbyJoinRequested_t>.Create(e => SteamBeitreten(e.m_steamIDLobby.m_SteamID));
            // Einladung angenommen, während das Spiel zu war: Steam startet es mit der Lobby als Argument.
            var args = System.Environment.GetCommandLineArgs();
            int i = System.Array.IndexOf(args, "+connect_lobby");
            if (i >= 0 && i + 1 < args.Length && ulong.TryParse(args[i + 1], out ulong lobby)) SteamBeitreten(lobby);
#endif
        }

        void OnDestroy()
        {
            Trennen();
            if (GameManager.Instance != null) GameManager.Instance.GameStarted -= UhrNeuStellen;
#if STEAM_AKTIV
            _einladung?.Dispose();
#endif
            if (Instance == this) Instance = null;
        }

        void UhrNeuStellen() => _uhrGestellt = false;

        // ---------- Verbinden ----------

#if STEAM_AKTIV
        Steamworks.Callback<Steamworks.GameLobbyJoinRequested_t> _einladung;

        public void SteamOeffnen() => Starten(() => new SteamNetz(0));
        public void SteamBeitreten(ulong lobby) => Starten(() => new SteamNetz(lobby));
#endif

        public void LanOeffnen() => Starten(() => new LanNetz(null));

        public void CodeOeffnen() => Starten(() => new CodeNetz(null));

        /// <param name="eingabe">Code aus dem Internet-Koop oder die Adresse eines Gastgebers im Heimnetz.</param>
        public void Beitreten(string eingabe)
        {
            string code = CodeNetz.CodeLesen(eingabe);
            string adresse = (eingabe ?? "").Trim();
            if (code != null) Starten(() => new CodeNetz(code));
            // Ohne die Punkte liest TryParse auch eine bloße Zahl als Adresse.
            else if (adresse.Split('.').Length == 4 && IPAddress.TryParse(adresse, out var ip)) Starten(() => new LanNetz(ip));
            else Meldung = "Das ist kein Code. Er hat fünf Zeichen, zum Beispiel K7WRM.";
        }

        /// <summary>So heißt man bei den anderen: selbst gewählt, sonst wie bei Steam, sonst wie die Spielfigur.</summary>
        public static string EigenerName
        {
            get
            {
                string name = PlayerPrefs.GetString(NamePref, "").Trim();
                if (name == "") name = SteamManager.SpielerName;
                if (string.IsNullOrEmpty(name)) name = GameManager.Instance != null ? GameManager.Instance.PlayerCharacter?.name : null;
                return KoopPaket.NameSauber(name);
            }
            set => PlayerPrefs.SetString(NamePref, value ?? "");
        }

        void Starten(System.Func<KoopNetz> bauen)
        {
            Trennen();
            try { _netz = bauen(); }
            catch (SocketException e)
            {
                Debug.LogWarning("[Koop] " + e);
                Meldung = "Das Netzwerk macht nicht mit. Ist das Spiel auf diesem PC schon einmal offen?";
                return;
            }
            Meldung = "";
            _id = (uint)Random.Range(1, int.MaxValue);
            _nummer = 0;
            _alleinSeit = Time.unscaledTime;
            _uhrGestellt = false;
            ZeitAnpassen();
        }

        /// <summary>Koop verlassen. Das eigene Spiel läuft allein weiter.</summary>
        public void Beenden(string grund = "")
        {
            Trennen();
            Meldung = grund;
            if (grund != "") GameEvents.RaiseToast(grund);
        }

        void Trennen()
        {
            if (_netz == null) return;
            var ende = EigenerStand();
            ende.tschuess = true;
            // Dreimal, weil Pakete verloren gehen dürfen.
            for (int i = 0; i < 3; i++) _netz.Senden(ende.Schreiben());
            _netz.Schliessen();
            _netz = null;
            for (int i = Spieler.Count - 1; i >= 0; i--) Entfernen(Spieler[i]);
            ZeitAnpassen();
        }

        /// <summary>Bei offenem Pausenmenü die Zeit anhalten oder weiterlaufen lassen.</summary>
        static void ZeitAnpassen()
        {
            var gm = GameManager.Instance;
            if (gm != null && gm.Paused) gm.SetPaused(true);
        }

        void Entfernen(Mitspieler m)
        {
            Spieler.Remove(m);
            if (m == null) return;
            m.AutoEntfernen();
            Destroy(m.gameObject);
        }

        // ---------- Ablauf ----------

        void Update()
        {
            if (_netz == null) return;
            var driver = PlayerDriver.Instance;
            var gm = GameManager.Instance;
            if (driver != null && driver.IsDriving && !gm.Paused && InputReader.HornPressed) _hupe++;

            _netz.Empfangen(Annehmen);
            if (Time.unscaledTime >= _naechstesPaket)
            {
                _naechstesPaket = Time.unscaledTime + SendeAbstand;
                _netz.Senden(EigenerStand().Schreiben());
            }

            for (int i = Spieler.Count - 1; i >= 0; i--)
            {
                var m = Spieler[i];
                if (!m.Stand.tschuess && Time.unscaledTime - m.Zuletzt < SpielerTimeout) continue;
                GameEvents.RaiseToast($"{m.Stand.name} ist nicht mehr dabei.");
                Entfernen(m);
            }

            if (Spieler.Count > 0 || _netz.Host) _alleinSeit = Time.unscaledTime;
            if (_netz.Fehler != null) Beenden(_netz.Fehler);
            else if (Time.unscaledTime - _alleinSeit > _netz.Geduld) Beenden("Der Gastgeber antwortet nicht.");
        }

        void Annehmen(byte[] daten)
        {
            var p = KoopPaket.Lesen(daten);
            if (p == null || p.id == _id) return;
            var m = Spieler.Find(s => s.Stand.id == p.id);
            if (m == null)
            {
                if (p.tschuess || Spieler.Count >= MaxSpieler - 1) return;
                m = new GameObject("Mitspieler " + p.name).AddComponent<Mitspieler>();
                m.Annehmen(p);
                Spieler.Add(m);
                Meldung = "";
                GameEvents.RaiseToast($"{p.name} ist jetzt dabei.");
            }
            else m.Annehmen(p);
            if (p.host && p.imSpiel && !_netz.Host) UhrStellen(p);
        }

        KoopPaket EigenerStand()
        {
            var gm = GameManager.Instance;
            var p = new KoopPaket { id = _id, nummer = ++_nummer, zeit = Time.unscaledTime, host = _netz.Host, hupe = _hupe };
            p.name = EigenerName;
            if (gm == null || gm.InCharacterSelect || gm.player == null) return p;

            p.imSpiel = true;
            p.figur = gm.PlayerCharacter?.id ?? "";
            p.look = gm.PlayerAppearance;
            p.position = gm.player.transform.position;
            p.rotY = gm.player.transform.eulerAngles.y;
            p.beiFahrer = _bei != null ? _bei.Stand.id : 0;
            var heim = Wohnen.ZuhauseWelt.Instance;
            if (heim != null && heim.Drinnen)
            {
                p.versteckt = true;
                p.position = heim.AussenPosition;
            }
            var auto = PlayerDriver.Instance != null ? PlayerDriver.Instance.Current : null;
            if (auto != null)
            {
                p.faehrt = true;
                p.position = auto.transform.position;
                p.rotY = auto.transform.eulerAngles.y;
                p.tempo = auto.SpeedMs;
                p.lenkung = Mathf.Clamp(auto.Steer, -1f, 1f);
                p.bremst = auto.Brake > 0.05f || auto.Handbrake;
                p.fahrzeug = auto.Data.id;
                p.kennung = auto.Record?.instanceId ?? "";
                p.lack = auto.Record?.lack ?? "";
                p.tuning = auto.Record?.tuning != null ? string.Join(",", auto.Record.tuning) : "";
            }
            if (DayNightCycle.Instance != null) p.stunde = DayNightCycle.Instance.Hour;
            p.wetter = AlltagSystem.Instance?.State.wetter ?? "";
            return p;
        }

        /// <summary>Uhr und Wetter vom Gastgeber übernehmen, ohne dass beim Gast ein Kalendertag zu viel vergeht.</summary>
        void UhrStellen(KoopPaket p)
        {
            var gm = GameManager.Instance;
            var tag = DayNightCycle.Instance;
            var alltag = AlltagSystem.Instance;
            if (tag == null || alltag == null || gm.InCharacterSelect || gm.AblaufLaeuft) return;
            float versatz = Mathf.DeltaAngle(tag.Hour * 15f, p.stunde * 15f) / 15f;
            if (!_uhrGestellt || Mathf.Abs(versatz) > 0.1f)
            {
                // Eine zurückgestellte Uhr zählt sonst als Mitternacht.
                if (!_uhrGestellt || versatz < 0f) alltag.State.letzteStunde = -1f;
                tag.SetHour(p.stunde);
                _uhrGestellt = true;
            }
            if (p.wetter != alltag.State.wetter && alltag.Daten.Wetter(p.wetter) != null) alltag.Wetter.Wechseln(p.wetter);
        }

        // ---------- Mitfahren und hinreisen ----------

        /// <summary>Null, wenn man gerade zu einem Mitspieler kann, sonst der Grund.</summary>
        static string Hindernis()
        {
            var gm = GameManager.Instance;
            if (gm == null || gm.InCharacterSelect || gm.player == null) return "Erst ein Spiel starten.";
            if (PlayerDriver.Instance != null && PlayerDriver.Instance.IsDriving) return "Erst aus dem eigenen Auto aussteigen.";
            if (gm.AblaufLaeuft || gm.player.IsClimbing || Stadt.BusReise.Wartet || Wohnen.ZuhauseWelt.Instance?.Drinnen == true ||
                MinispielFenster.Offen != null || Dialogue.DialogueManager.Instance?.IsOpen == true) return "Gerade geht das nicht.";
            return null;
        }

        /// <summary>Zum Mitspieler springen: zu Fuß daneben, sonst direkt auf den Beifahrersitz.</summary>
        public bool Hinreisen(Mitspieler m)
        {
            string grund = m == null || !m.Stand.imSpiel ? "Da ist gerade niemand." : Hindernis();
            if (grund != null) { Meldung = grund; return false; }
            Aussteigen(force: true);
            if (m.Auto != null) { Mitfahren(m); return true; }
            GameManager.Instance.player.Teleport(m.Stand.position - Quaternion.Euler(0f, m.Stand.rotY, 0f) * Vector3.forward * 1.5f + Vector3.up * 0.3f);
            return true;
        }

        public void Mitfahren(Mitspieler m)
        {
            string grund = Hindernis();
            if (grund != null) { GameEvents.RaiseToast(grund); return; }
            if (_bei != null || m == null || m.Auto == null) return;
            var player = GameManager.Instance.player;
            _bei = m;
            _wechselFrame = Time.frameCount;
            Audio.Sfx.Play("tuer", 0.8f, 0.3f);
            player.enabled = false;
            player.GetComponent<CharacterController>().enabled = false;
            // Nur sichtbare Teile merken, wie beim eigenen Auto.
            _versteckt = System.Array.FindAll(player.GetComponentsInChildren<Renderer>(true), r => r.enabled);
            foreach (var r in _versteckt) r.enabled = false;
            if (Kamera != null) Kamera.target = m.Auto.transform;
            GameEvents.RaiseToast($"Du fährst bei {m.Stand.name} mit.");
        }

        static TopDownCamera Kamera => Camera.main != null ? Camera.main.GetComponent<TopDownCamera>() : null;

        /// <summary>Beifahrer aussteigen lassen. force = auch in voller Fahrt (Laden, Verbindung weg, Fahrer steigt aus).</summary>
        public void Aussteigen(bool force)
        {
            if (_bei == null) return;
            var auto = _bei.Auto;
            if (!force && auto.SpeedKmh > 8f)
            {
                if (Time.time > _naechsterHinweis) GameEvents.RaiseToast("Erst wenn das Auto steht.");
                _naechsterHinweis = Time.time + 2f;
                return;
            }
            var player = GameManager.Instance.player;
            _bei = null;
            _wechselFrame = Time.frameCount;
            if (player == null) return;
            player.Teleport(PlayerDriver.FreierPlatz(auto));
            player.enabled = true;
            foreach (var r in _versteckt) if (r != null) r.enabled = true;
            if (Kamera != null)
            {
                Kamera.target = player.transform;
                Kamera.zoom = 1f;
            }
        }

        /// <summary>Wohin man beim Aussteigen käme, fürs Speichern während der Mitfahrt. Null, wenn man nicht mitfährt.</summary>
        public Vector3? Ausstieg => _bei != null ? PlayerDriver.FreierPlatz(_bei.Auto) : (Vector3?)null;

        public bool FaehrtMitBei(Mitspieler m) => _bei != null && _bei == m;

        void LateUpdate()
        {
            if (_bei == null) return;
            var gm = GameManager.Instance;
            gm.player.transform.SetPositionAndRotation(_bei.Auto.transform.position + Vector3.up, _bei.Auto.transform.rotation);
            if (Kamera != null) Kamera.zoom = Mathf.Lerp(Kamera.zoom, 1f + Mathf.Clamp01(_bei.Auto.SpeedKmh / 120f) * 0.8f, Time.deltaTime * 2f);
            if (gm.Paused || Dialogue.DialogueManager.Instance?.BlocksInput == true) return;
            if (HUD.Instance != null) HUD.Instance.SetPrompt(_bei.Auto.SpeedKmh < 8f ? $"[{KeyBindings.Label(GameKey.Interact)}] Aussteigen" : null);
            if (InputReader.InteractPressed && Time.frameCount != _wechselFrame) Aussteigen(force: false);
        }
    }
}
