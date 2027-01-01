using System;
using System.IO;
using System.Linq;
using System.Text;
using System.Text.RegularExpressions;
using UnityEditor;
using UnityEngine;

namespace Deutschland.EditorTools
{
    /// <summary>
    /// Windows-Build für itch.io: ohne Steam, Fehlermeldungen gehen zur Spielseite.
    /// Im Editor: Deutschland → itch.io → Windows-Build. Ohne Editor: Tools/itch_build.bat.
    /// Ergebnis: Builds/Itch/Windows. Die Zieladresse steht als "benutzer/spiel" in Itch/seite.txt.
    /// </summary>
    public static partial class SteamBuild
    {
        public const string ItchAusgabe = "Builds/Itch/Windows";
        const string ItchDefine = "ITCH_BUILD";
        const string ItchSeiteDatei = "Itch/seite.txt";

        /// <summary>Ordnername der Spielstände unter AppData/LocalLow. Nach der Veröffentlichung nicht mehr ändern, sonst sind sie weg.</summary>
        const string ItchFirma = "Deutschland Meme World";

        /// <summary>
        /// Hörer-Anruf und „Cantina Band“ im Autoradio (Stimmen/radio_lokal, liegt nur auf Christians PC).
        /// false = beide bleiben draußen, das Radio überspringt die Sendung.
        /// </summary>
        static readonly bool ItchMitRadioLokal = true;

        const string CreditsLuecke = "[Rechteinhaber eintragen]";

        [MenuItem("Deutschland/itch.io/Windows-Build", priority = 45)]
        public static void BuildItchMenu() => Bauen(entwicklung: false, batch: false, itch: true);

        /// <summary>Für die Kommandozeile, siehe Tools/itch_build.bat.</summary>
        public static void BuildItchBatch() =>
            Bauen(Environment.GetCommandLineArgs().Contains("-entwicklung"), batch: true, itch: true);

        /// <summary>Räumt den Build auf und legt die Beilagen dazu. Gibt einen Mangel zurück oder null, wenn alles passt.</summary>
        static string ItchFertigstellen()
        {
            string daten = Path.Combine(ItchAusgabe, Path.GetFileNameWithoutExtension(ExeName) + "_Data");
            string assets = Path.Combine(daten, "StreamingAssets");

            string radio = Path.Combine(assets, "Stimmen", "radio_lokal");
            if (ItchMitRadioLokal) RadioPruefen(assets);
            else if (Directory.Exists(radio)) Directory.Delete(radio, true);

            foreach (var dll in Directory.GetFiles(ItchAusgabe, "steam_api*.dll", SearchOption.AllDirectories)) File.Delete(dll);

            string seite = File.Exists(ItchSeiteDatei) ? File.ReadAllText(ItchSeiteDatei).Trim() : "";
            if (seite.Length > 0)
            {
                if (!Regex.IsMatch(seite, "^[a-z0-9_-]+/[a-z0-9_-]+$"))
                    return $"In {ItchSeiteDatei} muss benutzer/spiel in Kleinbuchstaben stehen, nicht „{seite}“.";
                File.WriteAllText(Path.Combine(assets, "itch_seite.txt"), seite);
            }

            File.Copy("Itch/LIESMICH.txt", Path.Combine(ItchAusgabe, "LIESMICH.txt"), true);
            File.Copy("Itch/itch.toml", Path.Combine(ItchAusgabe, ".itch.toml"), true);
            // butler liest die Version aus dieser Datei und verträgt kein BOM.
            File.WriteAllText(Path.Combine(ItchAusgabe, "..", "version.txt"), Version, new UTF8Encoding(false));
            return null;
        }

        /// <summary>Fehlt eine Aufnahme, lässt das Radio die ganze Sendung still weg. Deshalb hier melden. Tools/itch_build.bat zeigt die Zeilen an.</summary>
        static void RadioPruefen(string assets)
        {
            string radioJson = File.ReadAllText(Path.Combine(assets, "Data", "radio.json"));
            foreach (Match m in Regex.Matches(radioJson, "\"datei\"\\s*:\\s*\"([^\"]+)\""))
                if (!File.Exists(Path.Combine(assets, "Stimmen", m.Groups[1].Value + ".mp3")))
                    Debug.LogWarning($"[itch.io] WARNUNG: Stimmen/{m.Groups[1].Value}.mp3 fehlt, das Radio überspringt die Sendung.");

            if (File.ReadAllText(Path.Combine(assets, "Data", "credits.txt")).Contains(CreditsLuecke))
                Debug.LogWarning("[itch.io] WARNUNG: In credits.txt fehlt noch der Rechteinhaber der Radio-Aufnahmen.");
        }
    }
}
