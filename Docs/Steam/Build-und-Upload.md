# Build und Upload (SteamPipe)

Alles, was dafür im Repo liegt:

| Datei | Wofür |
|---|---|
| `Packages/com.rlabrecque.steamworks.net/` | Steamworks.NET 2025.164.1 (MIT), eingebettet. Kein Git und kein Download nötig |
| `Assets/Scripts/Steam/SteamManager.cs` | Startet Steam, schickt Erfolge, läuft ohne Steam einfach weiter |
| `Assets/Scripts/Steam/SteamKonfig.cs` | App-ID (noch 480 = Valves Testspiel) |
| `Assets/Editor/SteamBuild.cs` | Menü **Deutschland → Steam → Windows-Build (Beta)** |
| `steam_appid.txt` | App-ID für Steam im Unity-Editor (gehört nicht in den Build, wird beim Build entfernt) |
| `Steam/scripts/app_build.vdf`, `depot_build_windows.vdf` | SteamPipe-Upload-Skripte |
| `Tools/build_windows.bat` | Build ohne offenen Editor |
| `Tools/steam_upload.bat` | Upload mit steamcmd |
| `Tools/steam_ids.py` | Trägt echte App-/Depot-ID überall ein |

## 1. Einmalig: echte IDs eintragen

Sobald die App in Steamworks existiert (siehe Launch-Checkliste), stehen App-ID und Depot-ID unter *App-Verwaltung → SteamPipe → Depots*. Die Depot-ID ist meist App-ID + 1.

```
python Tools/steam_ids.py 1234560 1234561
```

Danach committen.

## 2. Testen im Editor (geht schon jetzt)

1. Steam-Client starten und einloggen.
2. Unity öffnen. Beim ersten Öffnen importiert Unity Steamworks.NET und setzt das Define `STEAMWORKS_NET`. In der Konsole steht dann `[Steam] Define STEAMWORKS_NET gesetzt`.
3. Play drücken. In der Konsole sollte `[Steam] Bereit. App 480, Spieler <Name> ...` stehen. Mit 480 zeigt Steam „Spacewar“ als laufendes Spiel. Das ist richtig so.
4. Ohne laufenden Steam-Client kommt eine Warnung und das Spiel läuft normal weiter.

Erfolge werden mit der Test-ID 480 absichtlich nicht gesendet (Spacewar hat andere). Mit der echten App-ID gehen sie an Steam, sobald sie im Backend angelegt und veröffentlicht sind.

## 3. Build machen

**Im Editor:** Deutschland → Steam → Windows-Build (Beta). Fehlt die Szene, fragt das Menü, ob sie gebaut werden soll. Ergebnis: `Builds/Windows/DeutschlandMemeWorld.exe`. Der Ordner öffnet sich danach.

**Ohne Editor:** Unity schließen, dann im Projektordner:

```
Tools\build_windows.bat
```

Fehlt die Prototyp-Szene in einem frischen Checkout, erzeugt der Batchbuild sie automatisch. Das Build-Protokoll steht unter `Builds/build.log`.

Mit Entwickler-Konsole (zeigt Fehler im Spiel): `Tools\build_windows.bat dev`. Nur zum Testen, nicht hochladen.

Vor dem Upload den Build einmal selbst starten und 10 Minuten spielen: Hauptmenü, neues Spiel, laufen, fahren, speichern, laden, beenden.

Version steht in `Assets/Editor/SteamBuild.cs` (`Version = "0.9.0-beta"`). Vor jedem Upload hochzählen (0.9.1-beta, 0.9.2-beta ...), damit Fehlerberichte zuordenbar sind.

## 4. Hochladen

1. Steamworks SDK herunterladen: partner.steamgames.com → Dokumentation → Steamworks SDK (zip).
2. Aus dem SDK `sdk\tools\ContentBuilder\builder\steamcmd.exe` nach `Steam\steamcmd\` im Projekt kopieren (der Ordner ist in `.gitignore`).
3. Im Projektordner:

```
Tools\steam_upload.bat DEIN_STEAM_LOGIN
```

Beim ersten Mal fragt steamcmd nach Passwort und Steam-Guard-Code. Danach merkt es sich die Anmeldung.

Das Skript lädt `Builds\Windows` hoch und setzt den Build auf den Branch **beta**. Den Branch vorher anlegen (siehe [Beta-und-Playtest.md](Beta-und-Playtest.md)). Ein Steam-Konto mit Zwei-Faktor über die Steam-App ist Pflicht für Uploads.

Ohne Branch hochladen: in `Steam/scripts/app_build.vdf` die Zeile `"SetLive" "beta"` löschen. Der Build taucht dann nur in der Build-Liste auf und lässt sich per Klick auf einen Branch setzen.

## 5. Startoptionen in Steamworks (einmalig)

Steamworks → Installation → Allgemein → Startoptionen:

- Ausführbare Datei: `DeutschlandMemeWorld.exe`
- Betriebssystem: Windows, 64-Bit
- Startoption-Typ: Starten (Standard)

Danach unter *Veröffentlichen* die Änderungen veröffentlichen. Ohne veröffentlichte Startoptionen startet nichts.

## 6. Steam Cloud für Spielstände (empfohlen)

Spielstände und Erfolge liegen in Unitys `persistentDataPath`, unter Windows:
`%USERPROFILE%\AppData\LocalLow\<Company Name>\Deutschland - Meme World\`

Vorher in Unity: Edit → Project Settings → Player → **Company Name** festlegen (z. B. Christians Studio-Name). Wird der Name später geändert, finden Spieler ihre Spielstände nicht mehr. Deshalb vor dem ersten Upload festlegen.

Steamworks → Steam Cloud:
- Byte-Kontingent pro Nutzer: 100 MB, Dateien pro Nutzer: 200
- Auto-Cloud aktivieren, Stammpfad hinzufügen:
  - Stamm: `WinAppDataLocalLow`
  - Unterverzeichnis: `<Company Name>/Deutschland - Meme World`
  - Muster: `*.json`
  - Betriebssystem: Windows
  - Rekursiv: Nein (Fehlerberichte in Unterordnern bleiben lokal)

## Wenn etwas nicht klappt

- **`Define STEAMWORKS_NET` fehlt / SteamManager meldet „nicht aktiv“**: Unity einmal neu starten. Hilft das nicht: Project Settings → Player → Other Settings → Scripting Define Symbols, `STEAMWORKS_NET` für PC eintragen.
- **Kompilierfehler `Steamworks` nicht gefunden**: Ordner `Packages/com.rlabrecque.steamworks.net` fehlt. Aus dem Repo neu holen.
- **„steam_api64.dll nicht gefunden“ im Build**: Die DLL muss neben der .exe bzw. in `DeutschlandMemeWorld_Data/Plugins/x86_64/` liegen. Unity kopiert sie automatisch. Liegt sie nicht da, im Editor die Datei `Packages/com.rlabrecque.steamworks.net/Plugins/steam_api64.dll` anklicken und prüfen, dass Windows x86_64 angehakt ist.
- **Build-Skript findet Unity nicht**: `set UNITY_EXE=C:\Program Files\Unity\Hub\Editor\<Version>\Editor\Unity.exe`, dann nochmal.
- **Upload: „Failed to commit build ... Access denied“**: Das Steam-Konto braucht in Steamworks die Rechte *Bearbeiten App-Metadaten* und *Builds veröffentlichen*.
