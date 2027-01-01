using System;
using System.IO;
using System.Linq;
using System.Text;
using System.Text.RegularExpressions;
using UnityEditor;

namespace Deutschland.EditorTools
{
    /// <summary>
    /// Windows-Build für itch.io: ohne Steam, ohne fremde Radio-Aufnahmen, Fehlermeldungen gehen zur Spielseite.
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

            // TV-Mitschnitt und fremdes Lied liegen nur auf Christians PC und dürfen nicht veröffentlicht werden.
            // Ohne sie überspringt das Autoradio die Sendung.
            string radio = Path.Combine(assets, "Stimmen", "radio_lokal");
            if (Directory.Exists(radio)) Directory.Delete(radio, true);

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
    }
}
