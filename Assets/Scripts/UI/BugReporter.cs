using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;
using Deutschland.Core;
using UnityEngine;

namespace Deutschland.UI
{
    /// <summary>
    /// Fehlerberichte: merkt sich die letzten Konsolenzeilen, macht ein Bildschirmfoto und speichert alles
    /// unter persistentDataPath/Fehlerberichte/&lt;Zeitpunkt&gt;/. Auf Wunsch öffnet es ein vorausgefülltes GitHub-Issue.
    /// Die Oberfläche dazu steht in MenuSystem.Fehler.cs (Optionen → Fehler melden, oder F8).
    /// </summary>
    public static class BugReporter
    {
        /// <summary>Hier landen Meldungen über „Auf GitHub melden“.</summary>
        public const string IssueUrl = "https://github.com/ChristianCra/Deutschland-das-Videospiel/issues/new";
        public const string FolderName = "Fehlerberichte";

        public static readonly string[] Categories = { "Absturz oder Hänger", "Grafik", "Quest oder Dialog", "Steuerung", "Fahrzeug oder Verkehr", "Ton", "Menü", "Sonstiges" };

        const int MaxLines = 300;
        static readonly Queue<string> _log = new Queue<string>();
        static readonly object _lock = new object();
        static int _errors;

        /// <summary>Bildschirmfoto ohne Menü, aufgenommen beim Öffnen des Formulars.</summary>
        public static Texture2D Shot { get; private set; }

        public static int ErrorCount { get { lock (_lock) return _errors; } }

        public static string Root => Path.Combine(Application.persistentDataPath, FolderName);

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void Bootstrap()
        {
            lock (_lock) { _log.Clear(); _errors = 0; }
            Application.logMessageReceivedThreaded -= OnLog;
            Application.logMessageReceivedThreaded += OnLog;
        }

        static void OnLog(string message, string stack, LogType type)
        {
            bool bad = type == LogType.Error || type == LogType.Exception || type == LogType.Assert;
            string line = $"[{DateTime.Now:HH:mm:ss}] {Kind(type)} {message}";
            if (bad && !string.IsNullOrEmpty(stack)) line += "\n    " + stack.Trim().Replace("\n", "\n    ");
            lock (_lock)
            {
                if (bad) _errors++;
                _log.Enqueue(line);
                while (_log.Count > MaxLines) _log.Dequeue();
            }
        }

        static string Kind(LogType t) =>
            t == LogType.Exception ? "AUSNAHME" : t == LogType.Error || t == LogType.Assert ? "FEHLER" : t == LogType.Warning ? "Warnung" : "Info";

        static string[] LogLines() { lock (_lock) return _log.ToArray(); }

        /// <summary>Muss am Ende eines Frames laufen (nach WaitForEndOfFrame), sonst fehlt das Bild.</summary>
        public static void CaptureNow()
        {
            DropShot();
            try { Shot = ScreenCapture.CaptureScreenshotAsTexture(); }
            catch (Exception e) { Debug.LogWarning("Fehlerbericht: kein Bildschirmfoto möglich. " + e.Message); }
        }

        public static void DropShot()
        {
            if (Shot != null) UnityEngine.Object.Destroy(Shot);
            Shot = null;
        }

        // ---------- Inhalt ----------

        public static string SystemInfoText()
        {
            var sb = new StringBuilder();
            sb.AppendLine($"Spielversion: {Application.version} (Unity {Application.unityVersion})");
            sb.AppendLine($"System: {SystemInfo.operatingSystem}");
            sb.AppendLine($"Prozessor: {SystemInfo.processorType}, {SystemInfo.processorCount} Kerne, {SystemInfo.systemMemorySize} MB RAM");
            sb.AppendLine($"Grafik: {SystemInfo.graphicsDeviceName} ({SystemInfo.graphicsDeviceVersion}), {SystemInfo.graphicsMemorySize} MB");
            string quality = QualitySettings.names.Length > 0 ? QualitySettings.names[QualitySettings.GetQualityLevel()] : "–";
            sb.AppendLine($"Bild: {Screen.width} × {Screen.height}, {(Screen.fullScreen ? "Vollbild" : "Fenster")}, Qualität {quality}");
            return sb.ToString();
        }

        public static string GameStateText()
        {
            var gm = GameManager.Instance;
            var sb = new StringBuilder();
            if (gm == null) { sb.AppendLine("Kein laufendes Spiel."); return sb.ToString(); }
            if (gm.InCharacterSelect) { sb.AppendLine("Im Hauptmenü / Charakterauswahl."); return sb.ToString(); }
            var s = gm.Stats;
            if (s != null)
            {
                sb.AppendLine($"Figur: {s.playerCharacterId} ({s.playerFaction})");
                sb.AppendLine($"Kontostand {s.kontostand} €, Alman level {s.almanLevel}, Flensburg {s.flensburgPunkte}, Ruf {s.ruf}");
            }
            if (gm.player != null)
            {
                var p = gm.player.transform.position;
                sb.AppendLine($"Position: x {p.x:0}, y {p.y:0}, z {p.z:0}");
            }
            sb.AppendLine($"Spielzeit: {TimeSpan.FromSeconds(gm.PlayTime):hh\\:mm\\:ss}");
            if (gm.Quests != null)
            {
                var active = gm.Quests.ActiveQuests.Select(q => $"{q.title} ({q.id})").ToList();
                sb.AppendLine("Aktive Quests: " + (active.Count > 0 ? string.Join(", ", active) : "keine"));
            }
            return sb.ToString();
        }

        static string Body(string category, string text, bool forWeb)
        {
            var sb = new StringBuilder();
            sb.AppendLine(forWeb ? "### Was ist passiert?" : "WAS IST PASSIERT?");
            sb.AppendLine(text.Trim());
            sb.AppendLine();
            sb.AppendLine(forWeb ? $"**Art:** {category}" : $"Art: {category}");
            sb.AppendLine();
            sb.AppendLine(forWeb ? "### Spielstand" : "SPIELSTAND");
            sb.Append(GameStateText());
            sb.AppendLine();
            sb.AppendLine(forWeb ? "### System" : "SYSTEM");
            sb.Append(SystemInfoText());
            return sb.ToString();
        }

        // ---------- Speichern ----------

        /// <summary>Schreibt den Bericht in einen neuen Ordner und gibt dessen Pfad zurück, oder null bei Fehlern.</summary>
        public static string Save(string category, string text, bool withShot, bool withSave)
        {
            try
            {
                string dir = Path.Combine(Root, DateTime.Now.ToString("yyyy-MM-dd_HH-mm-ss"));
                Directory.CreateDirectory(dir);
                File.WriteAllText(Path.Combine(dir, "bericht.txt"), Body(category, text, false), Encoding.UTF8);
                File.WriteAllText(Path.Combine(dir, "konsole.txt"), string.Join("\n", LogLines()), Encoding.UTF8);
                if (withShot && Shot != null)
                    File.WriteAllBytes(Path.Combine(dir, "bildschirm.png"), Shot.EncodeToPNG());
                if (withSave)
                {
                    string save = NewestSave();
                    if (save != null) File.Copy(save, Path.Combine(dir, Path.GetFileName(save)), true);
                }
                return dir;
            }
            catch (Exception e)
            {
                Debug.LogWarning("Fehlerbericht konnte nicht gespeichert werden: " + e.Message);
                return null;
            }
        }

        static string NewestSave()
        {
            try
            {
                var files = Directory.GetFiles(Application.persistentDataPath, "spielstand*.json");
                return files.Length == 0 ? null : files.OrderByDescending(f => File.GetLastWriteTimeUtc(f)).First();
            }
            catch { return null; }
        }

        /// <summary>Öffnet das vorausgefüllte Issue im Browser. Bild und Dateien hängt man dort per Ziehen an.</summary>
        public static void OpenGitHub(string category, string text, string savedDir)
        {
            string title = Shorten(text.Trim().Replace("\n", " "), 70);
            var sb = new StringBuilder(Body(category, text, true));
            var errors = LogLines().Where(l => l.Contains("FEHLER") || l.Contains("AUSNAHME")).Reverse().Take(3).Reverse().ToArray();
            if (errors.Length > 0)
            {
                sb.AppendLine();
                sb.AppendLine("### Letzte Fehler in der Konsole");
                sb.AppendLine("```");
                foreach (var e in errors) sb.AppendLine(Shorten(e, 600));
                sb.AppendLine("```");
            }
            if (savedDir != null)
            {
                sb.AppendLine();
                sb.AppendLine("_Bildschirmfoto, ganze Konsole und Spielstand liegen im Ordner des Berichts. Bitte hier hineinziehen._");
            }
            // Browser schneiden zu lange Adressen ab.
            string body = Shorten(sb.ToString(), 5000);
            string url = $"{IssueUrl}?labels=bug&title={Uri.EscapeDataString("[" + category + "] " + title)}&body={Uri.EscapeDataString(body)}";
            Application.OpenURL(url);
        }

        public static void OpenFolder(string dir)
        {
            if (string.IsNullOrEmpty(dir)) dir = Root;
            try { Directory.CreateDirectory(dir); } catch { }
            Application.OpenURL(new Uri(dir).AbsoluteUri);
        }

        // ---------- itch.io ----------

        static string _itchSeite;

        /// <summary>Adresse der Spielseite im itch.io-Build, sonst leer. Der Build legt "benutzer/spiel" in StreamingAssets ab.</summary>
        public static string ItchSeite
        {
            get
            {
                if (_itchSeite != null) return _itchSeite;
                _itchSeite = "";
#if ITCH_BUILD
                try
                {
                    string datei = Path.Combine(Application.streamingAssetsPath, "itch_seite.txt");
                    if (File.Exists(datei))
                    {
                        string[] teile = File.ReadAllText(datei).Trim().Split('/');
                        if (teile.Length == 2) _itchSeite = $"https://{teile[0]}.itch.io/{teile[1]}";
                    }
                }
                catch (Exception e) { Debug.LogWarning("itch.io-Seite nicht lesbar: " + e.Message); }
#endif
                return _itchSeite;
            }
        }

        /// <summary>Legt den Bericht in die Zwischenablage und öffnet die Spielseite. Eingefügt wird er dort als Kommentar.</summary>
        public static void OpenItch(string category, string text)
        {
            GUIUtility.systemCopyBuffer = Body(category, text, false);
            Application.OpenURL(ItchSeite);
        }

        static string Shorten(string s, int max) => s.Length <= max ? s : s.Substring(0, max - 1) + "…";
    }
}
