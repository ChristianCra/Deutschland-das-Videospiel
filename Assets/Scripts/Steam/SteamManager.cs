#if STEAMWORKS_NET && !ITCH_BUILD && (UNITY_STANDALONE_WIN || UNITY_STANDALONE_LINUX || UNITY_STANDALONE_OSX)
#define STEAM_AKTIV
#endif

using System.Collections.Generic;
using UnityEngine;
#if STEAM_AKTIV
using Steamworks;
#endif

namespace Deutschland.Steam
{
    /// <summary>
    /// Startet Steamworks beim Spielstart, hält die Callbacks am Laufen und schickt freigeschaltete
    /// Erfolge (alltag.json → erfolge, Feld steamId) an Steam. Läuft Steam nicht oder fehlt Steamworks.NET,
    /// spielt das Spiel ganz normal weiter, Erfolge landen dann nur in erfolge.json.
    ///
    /// Steamworks.NET liegt als eingebettetes Paket in Packages/com.rlabrecque.steamworks.net und setzt
    /// beim Öffnen des Projekts das Define STEAMWORKS_NET. Ohne das Define ist diese Klasse eine leere Hülle.
    /// </summary>
    public sealed class SteamManager : MonoBehaviour
    {
        public static SteamManager Instance { get; private set; }

        /// <summary>true, wenn Steam läuft und SteamAPI.Init geklappt hat.</summary>
        public static bool Bereit { get; private set; }

        /// <summary>Steam-Name des Spielers, sonst leer.</summary>
        public static string SpielerName { get; private set; } = "";

        readonly HashSet<string> _offeneErfolge = new HashSet<string>();
        bool _abgeglichen;
        float _bisNaechsterVersuch;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void ResetStatics()
        {
            Instance = null;
            Bereit = false;
            SpielerName = "";
        }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
        static void Starten()
        {
            if (Instance != null) return;
            var go = new GameObject("Steam");
            DontDestroyOnLoad(go);
            go.AddComponent<SteamManager>();
        }

        void Awake()
        {
            if (Instance != null && Instance != this) { Destroy(gameObject); return; }
            Instance = this;
#if STEAM_AKTIV
            Initialisieren();
#else
            Debug.Log("[Steam] Steamworks.NET nicht aktiv (Define STEAMWORKS_NET fehlt oder keine Desktop-Plattform). Spiel läuft ohne Steam.");
#endif
            Deutschland.Alltag.Erfolge.Freigeschaltet += OnErfolg;
        }

        void OnDestroy()
        {
            Deutschland.Alltag.Erfolge.Freigeschaltet -= OnErfolg;
            if (Instance != this) return;
            Instance = null;
#if STEAM_AKTIV
            if (Bereit) SteamAPI.Shutdown();
#endif
            Bereit = false;
        }

        void OnErfolg(Deutschland.Alltag.ErfolgData e) => Merken(e.steamId);

        void Update()
        {
#if STEAM_AKTIV
            if (!Bereit) return;
            SteamAPI.RunCallbacks();

            // Einmal pro Sitzung alle lokal freigeschalteten Erfolge nachreichen (z. B. nach Neuinstallation
            // oder wenn sie offline freigeschaltet wurden).
            if (!_abgeglichen)
            {
                var alltag = Deutschland.Alltag.AlltagSystem.Instance;
                if (alltag != null && alltag.Erfolge != null)
                {
                    foreach (var e in alltag.Erfolge.AlleFreigeschalteten()) Merken(e.steamId);
                    _abgeglichen = true;
                }
            }

            _bisNaechsterVersuch -= Time.unscaledDeltaTime;
            if (_bisNaechsterVersuch > 0f || _offeneErfolge.Count == 0) return;
            _bisNaechsterVersuch = 2f;
            Senden();
#endif
        }

        void Merken(string steamId)
        {
            if (!string.IsNullOrEmpty(steamId)) _offeneErfolge.Add(steamId);
        }

#if STEAM_AKTIV
        void Initialisieren()
        {
            if (!Packsize.Test())
                Debug.LogError("[Steam] Falsche Steamworks.NET-Version für diese Plattform.");
            if (!DllCheck.Test())
                Debug.LogError("[Steam] steam_api64.dll fehlt oder ist veraltet.");

#if !UNITY_EDITOR
            // Nicht über Steam gestartet? Dann startet Steam das Spiel selbst neu (und prüft den Besitz).
            if (SteamKonfig.NeustartUeberSteam && !SteamKonfig.IstPlatzhalter)
            {
                try
                {
                    if (SteamAPI.RestartAppIfNecessary(new AppId_t(SteamKonfig.AppId)))
                    {
                        Application.Quit();
                        return;
                    }
                }
                catch (System.DllNotFoundException ex)
                {
                    Debug.LogError("[Steam] steam_api64.dll nicht gefunden: " + ex.Message);
                    return;
                }
            }
#endif
            try
            {
                var ergebnis = SteamAPI.InitEx(out string fehler);
                Bereit = ergebnis == ESteamAPIInitResult.k_ESteamAPIInitResult_OK;
                if (!Bereit)
                {
                    Debug.LogWarning($"[Steam] Kein Steam ({ergebnis}): {fehler}. Spiel läuft ohne Steam weiter.");
                    return;
                }
            }
            catch (System.DllNotFoundException ex)
            {
                Debug.LogWarning("[Steam] steam_api64.dll nicht gefunden: " + ex.Message);
                return;
            }

            SpielerName = SteamFriends.GetPersonaName();
            Debug.Log($"[Steam] Bereit. App {SteamUtils.GetAppID()}, Spieler {SpielerName}, Sprache {SteamApps.GetCurrentGameLanguage()}, Branch {AktuellerBranch()}.");
        }

        static string AktuellerBranch()
        {
            return SteamApps.GetCurrentBetaName(out string name, 64) ? name : "default";
        }

        void Senden()
        {
            // Mit der Spacewar-Platzhalter-ID gibt es unsere Erfolge nicht. Erst mit echter App-ID senden.
            if (SteamKonfig.IstPlatzhalter) { _offeneErfolge.Clear(); return; }

            bool geaendert = false;
            var erledigt = new List<string>();
            foreach (var id in _offeneErfolge)
            {
                // Liefert false, solange Steam die Werte des Spielers noch nicht geladen hat
                // oder der API-Name im Steamworks-Backend fehlt. Dann später nochmal.
                if (SteamUserStats.GetAchievement(id, out bool schonDa) && schonDa) { erledigt.Add(id); continue; }
                if (SteamUserStats.SetAchievement(id)) { erledigt.Add(id); geaendert = true; }
            }
            foreach (var id in erledigt) _offeneErfolge.Remove(id);
            if (geaendert) SteamUserStats.StoreStats();
        }
#endif
    }
}
