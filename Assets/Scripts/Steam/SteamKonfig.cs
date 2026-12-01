namespace Deutschland.Steam
{
    /// <summary>
    /// Steam-IDs an einer Stelle. Solange Christian noch keine eigene App bei Steamworks hat,
    /// steht hier 480 (Valves Testspiel "Spacewar"). Damit lässt sich die Anbindung schon testen.
    /// Echte IDs eintragen: python Tools/steam_ids.py &lt;AppID&gt; &lt;DepotID&gt;
    /// (setzt diese Datei, steam_appid.txt und die SteamPipe-Skripte in Steam/ gleichzeitig).
    /// </summary>
    public static class SteamKonfig
    {
        /// <summary>App-ID aus Steamworks. 480 = Platzhalter (Spacewar).</summary>
        public const uint AppId = 480;

        /// <summary>480 ist nur zum Testen. Mit dem Platzhalter werden keine Erfolge gesetzt und kein Neustart über Steam erzwungen.</summary>
        public static bool IstPlatzhalter => AppId == 480;

        /// <summary>
        /// Im fertigen Build: Wurde das Spiel nicht über Steam gestartet, startet Steam es neu (und prüft dabei, ob man es besitzt).
        /// Für die Beta an lassen. Für DRM-freie Builds (z. B. itch.io) aus.
        /// </summary>
        public const bool NeustartUeberSteam = true;
    }
}
