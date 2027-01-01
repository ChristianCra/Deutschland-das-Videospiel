using System;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.Build;
using UnityEditor.Build.Reporting;
using UnityEngine;

namespace Deutschland.EditorTools
{
    /// <summary>
    /// Windows-Build für Steam. Im Editor: Menü Deutschland → Steam → Windows-Build.
    /// Ohne Editor (Batch): Tools/build_windows.bat, ruft <see cref="BuildWindowsBatch"/> auf.
    /// Ergebnis: Builds/Windows/DeutschlandMemeWorld.exe plus Daten. Diesen Ordner lädt Steam/app_build.vdf hoch.
    /// </summary>
    public static partial class SteamBuild
    {
        public const string Version = "0.9.0-beta";
        public const string ExeName = "DeutschlandMemeWorld.exe";
        public const string Ausgabe = "Builds/Windows";
        const string Szene = "Assets/Scenes/Prototyp.unity";
        const string Define = "STEAMWORKS_NET";
        const string SteamPaket = "com.rlabrecque.steamworks.net";

        [MenuItem("Deutschland/Steam/Windows-Build (Beta)", priority = 40)]
        public static void BuildWindowsMenu() => Bauen(entwicklung: false, batch: false, itch: false);

        [MenuItem("Deutschland/Steam/Windows-Build mit Entwickler-Konsole", priority = 41)]
        public static void BuildWindowsDevMenu() => Bauen(entwicklung: true, batch: false, itch: false);

        [MenuItem("Deutschland/Steam/Build-Ordner öffnen", priority = 42)]
        public static void OrdnerOeffnen()
        {
            Directory.CreateDirectory(Ausgabe);
            EditorUtility.RevealInFinder(Path.GetFullPath(Ausgabe));
        }

        /// <summary>Für die Kommandozeile: Unity.exe -batchmode -quit -projectPath . -executeMethod Deutschland.EditorTools.SteamBuild.BuildWindowsBatch</summary>
        public static void BuildWindowsBatch()
        {
            bool dev = Environment.GetCommandLineArgs().Contains("-entwicklung");
            Bauen(dev, batch: true, itch: false);
        }

        static void Bauen(bool entwicklung, bool batch, bool itch)
        {
            string ausgabe = itch ? ItchAusgabe : Ausgabe;
            if (!File.Exists(Szene))
            {
                if (batch)
                {
                    Debug.LogError($"[Build] {Szene} fehlt. Einmal im Editor Deutschland → Prototyp-Szene bauen ausführen und speichern.");
                    EditorApplication.Exit(2);
                    return;
                }
                if (!EditorUtility.DisplayDialog("Szene fehlt", "Die Prototyp-Szene ist noch nicht gebaut. Jetzt bauen?", "Bauen", "Abbrechen")) return;
                PrototypeSceneBuilder.Build();
                if (!File.Exists(Szene)) return;
            }

            DefineAbgleichen();
            SpielerEinstellungen();

            var optionen = new BuildPlayerOptions
            {
                // Reihenfolge aus den Build-Einstellungen: Ladebildschirm mit Cover zuerst, dann das Spiel.
                scenes = EditorBuildSettings.scenes.Where(x => x.enabled).Select(x => x.path).ToArray(),
                locationPathName = Path.Combine(ausgabe, ExeName),
                target = BuildTarget.StandaloneWindows64,
                targetGroup = BuildTargetGroup.Standalone,
                options = entwicklung ? BuildOptions.Development | BuildOptions.AllowDebugging : BuildOptions.None,
                // Gilt nur für diesen Build, die Projekteinstellungen bleiben unberührt.
                extraScriptingDefines = itch ? new[] { ItchDefine } : null,
            };

            // Alten Build wegräumen, sonst bleiben gelöschte Dateien im Depot liegen.
            if (Directory.Exists(ausgabe)) Directory.Delete(ausgabe, true);
            Directory.CreateDirectory(ausgabe);

            string firma = PlayerSettings.companyName;
            BuildReport report;
            try
            {
                if (itch) PlayerSettings.companyName = ItchFirma;
                report = BuildPipeline.BuildPlayer(optionen);
            }
            finally { PlayerSettings.companyName = firma; }

            var s = report.summary;
            bool ok = s.result == BuildResult.Succeeded;
            string mangel = null;
            if (ok)
            {
                Aufraeumen(ausgabe);
                Lizenzen(ausgabe);
                if (itch) mangel = ItchFertigstellen();
                ok = mangel == null;
            }

            string text = ok
                ? $"Build fertig: {Path.GetFullPath(ausgabe)} ({s.totalSize / (1024 * 1024)} MB, {s.totalTime.TotalSeconds:0} s). Version {Version}."
                : mangel != null ? "itch.io-Build unvollständig: " + mangel
                : $"Build fehlgeschlagen: {s.result}, {s.totalErrors} Fehler. Details in der Konsole.";
            if (ok) Debug.Log("[Build] " + text); else Debug.LogError("[Build] " + text);

            if (batch) EditorApplication.Exit(ok ? 0 : 1);
            else if (ok) EditorUtility.RevealInFinder(Path.GetFullPath(Path.Combine(ausgabe, ExeName)));
            else EditorUtility.DisplayDialog("Build", text, "OK");
        }

        static void SpielerEinstellungen()
        {
            PlayerSettings.productName = SpielName.Name;
            PlayerSettings.bundleVersion = Version;
            // Steam-Overlay braucht einen Grafik-Kontext, Vollbild-Fenster ist am unkompliziertesten.
            PlayerSettings.fullScreenMode = FullScreenMode.FullScreenWindow;
            PlayerSettings.runInBackground = true;
            PlayerSettings.visibleInBackground = true;
            PlayerSettings.resizableWindow = true;
            // Steam prüft Besitz selbst. Ein Unity-Splash mit Logo ist bei Unity 6 Personal optional.
            PlayerSettings.SplashScreen.showUnityLogo = false;
        }

        /// <summary>Lizenztexte, die mit dem Spiel ausgeliefert werden müssen. Im Spiel selbst gibt es keine Credits.</summary>
        static void Lizenzen(string ausgabe) => File.WriteAllText(Path.Combine(ausgabe, "LIZENZEN.txt"),
            "SCHRIFTEN\n\n" + File.ReadAllText("Assets/Resources/Grafik/Schriften-OFL.txt").Trim() +
            "\n\n\nSTEAMWORKS.NET\n\n" + File.ReadAllText($"Packages/{SteamPaket}/LICENSE.md").Trim() + "\n");

        /// <summary>Ordner, die Unity neben den Build legt, aber nicht ins Depot gehören.</summary>
        static void Aufraeumen(string ausgabe)
        {
            foreach (var dir in Directory.GetDirectories(ausgabe))
            {
                string name = Path.GetFileName(dir);
                if (name.EndsWith("_BurstDebugInformation_DoNotShip") || name.EndsWith("_BackUpThisFolder_ButDontShipItWithYourGame"))
                    Directory.Delete(dir, true);
            }
            // steam_appid.txt gehört nicht in den ausgelieferten Build: Über Steam gestartet weiß Steam die ID selbst.
            string appid = Path.Combine(ausgabe, "steam_appid.txt");
            if (File.Exists(appid)) File.Delete(appid);
        }

        /// <summary>
        /// Steamworks.NET setzt STEAMWORKS_NET nur für die gerade gewählte Plattform. Für den Windows-Build
        /// stellen wir sicher, dass es für Standalone gesetzt ist, und nehmen es raus, wenn das Paket fehlt
        /// (sonst kompiliert SteamManager nicht).
        /// </summary>
        [InitializeOnLoadMethod]
        static void DefineAbgleichen()
        {
            bool paketDa = AppDomain.CurrentDomain.GetAssemblies().Any(a => a.GetName().Name == SteamPaket);
            var ziel = NamedBuildTarget.Standalone;
            var defines = PlayerSettings.GetScriptingDefineSymbols(ziel)
                .Split(';').Where(d => d.Length > 0).ToList();
            bool hat = defines.Contains(Define);
            if (paketDa == hat) return;
            if (paketDa) defines.Add(Define); else defines.Remove(Define);
            PlayerSettings.SetScriptingDefineSymbols(ziel, string.Join(";", defines));
            Debug.Log($"[Steam] Define {Define} {(paketDa ? "gesetzt" : "entfernt")} (Steamworks.NET {(paketDa ? "gefunden" : "fehlt")}).");
        }
    }
}
