# Deutschland – Das Videospiel · Handoff für Claude

Stand 31. Dezember 2026 · Unity-Projekt für Windows x64

## Wo du wieder einsteigst

Du hast am frühen Unity-Prototyp mitgearbeitet. Seitdem ist daraus eine datengetriebene 3D-Open-World-Satire mit Top-down-Kamera, Comic-Oberfläche und neun Bezirken geworden. Der Spielkern ist weiterhin, Figuren zu treffen, absurde Aufträge zu erledigen und sich zwischen Straßenverkehr, Ämtern und Nachbarschaft einen Ruf aufzubauen. Die ursprüngliche Leitlinie gilt weiter: „Gameplay vor Grafik. Content vor Technik. Humor vor Realismus. Deutschland vor GTA.“

**Der aktuelle Quellstand liegt im lokalen Projektordner.** `main` und der lokal bekannte Stand von `origin/main` zeigen auf `dd6ae1e` vom 1. Dezember 2026 (Merge von PR #24). Beim Erstellen dieses Handoffs waren 81 versionierte Dateien geändert und 2.519 Dateien unversioniert. Zu diesen lokalen Dateien zählen die beiden Unity-Szenen, `ProjectSettings/`, neue C#-Skripte, Figuren-Prefabs, Modelle, Stimmen und die zugehörigen `.meta`-Dateien. Ein frischer Clone von `dd6ae1e` enthält diese Arbeit nicht.

- **Wenn du den lokalen Ordner hast**, arbeite auf dieser Kopie. Beginne mit `git status --short` und prüfe vor Änderungen die relevanten Diffs sowie unversionierte Dateien. Unity-Assets und ihre `.meta`-Dateien gehören zusammen, weil die Szenen und Prefabs über deren GUIDs aufeinander verweisen.
- **Wenn du nur GitHub hast**, brauchst du für den Wiedereinstieg einen Snapshot oder Branch mit dem lokalen Stand. Ein Windows-Build kann beim Vergleich des Spielverhaltens helfen. Für die Weiterentwicklung brauchst du die Unity-Quellen einschließlich `Assets/`, `Packages/` und `ProjectSettings/`.
- Die [README](../README.md) beschreibt die Entwicklung in Phasen. Einige Angaben sind überholt. Die lokale Fassung enthält beispielsweise 50 Quest-Datensätze, umbelegbare Tasten, Figurenmodelle und Audio. Für Details gelten die aktuellen Szenen, Daten und Skripte.

## Projekt öffnen und starten

1. Öffne den vorhandenen Projektordner über Unity Hub mit **Unity 6000.6.11f1**. Die genaue Version steht in [ProjectVersion.txt](../ProjectSettings/ProjectVersion.txt). Das Projekt verwendet die Built-in Render Pipeline, uGUI und das Unity Input System. [manifest.json](../Packages/manifest.json) enthält die Paketversionen.
2. Öffne für den schnellen Einstieg [Prototyp.unity](../Assets/Scenes/Prototyp.unity), drücke Play und wähle **Neues Spiel**. Für den Start wie im Windows-Build öffne [Ladebildschirm.unity](../Assets/Scenes/Ladebildschirm.unity). Dieser lädt den Prototyp asynchron. Die Build-Reihenfolge ist Ladebildschirm, dann Prototyp. Sie steht in [EditorBuildSettings.asset](../ProjectSettings/EditorBuildSettings.asset).
3. Nutze **Deutschland → Daten prüfen**, wenn du JSON-Daten oder Quest-Verknüpfungen änderst. Der Befehl ruft `GameDatabase.Validate()` auf. **Deutschland → Prototyp-Szene bauen** erzeugt die Szenenbasis neu, speichert `Prototyp.unity` und setzt die Build-Szenenliste. Prüfe bei einem Neubau zuerst vorhandene Szenenänderungen. Für reine Straßendatenänderungen gibt es **Deutschland → Straßen aktualisieren**. Die Befehle stehen im [PrototypeSceneBuilder](../Assets/Editor/PrototypeSceneBuilder.cs).
4. Standardtasten für den ersten Test sind **WASD** zum Laufen und Fahren, **E** zum Interagieren, **M** für die Karte, **Tab** für das Handy, **Esc** für Pause und **F5/F9** für Schnellspeichern und Schnellladen. Die umbelegbaren Aktionen stehen in [KeyBindings.cs](../Assets/Scripts/Core/KeyBindings.cs).

## Spielstand der Entwicklung

| Bereich | Was im lokalen Projekt steckt |
| --- | --- |
| Welt | 4 × 4 km, neun Bezirke, 250-m-Kacheln mit Streaming. Dazu Rhein, Hafen, A 0815, Schanzendorf und Bezirke mit unterschiedlichen Baustilen. In den Daten stehen 47 Wahrzeichen. |
| Figuren und Quests | 8 spielbare Figuren, 43 Figuren-Datensätze, 51 NPC-Platzierungen und 50 Quests. Die Szene verwendet weiterhin `prototypeQuestsOnly`, und alle 50 lokalen Quest-Einträge tragen `prototype: true`. Die Zahlen beschreiben den Datenstand. |
| Verkehr und Ordnung | Eigene Fahrzeuge, KI-Verkehr, Tankstellen und Werkstätten. Ampeln, Blitzer, Bußgelder, Flensburg, Führerschein und TÖV spielen mit dem Alman-Level zusammen. Bus und Bahn ergänzen das Straßennetz. |
| Wirtschaft und Alltag | Fraktionsruf und Vorteile, Immobilien und Unternehmen, Wohnungseinrichtung, Spielmonatsabrechnung, Wetter, Feste, Mülltrennung, Nachbarn, Handy, Minispiele und Dackel. |
| Präsentation | Comic-Menüs, Ladebildschirm, Tutorial, Karte mit Minimap und Routenlogik, 3D-Figuren, Dialogstimmen, Musik und Effekte. |

## Wo du Änderungen machst

| Aufgabe | Einstieg und zugehörige Daten |
| --- | --- |
| Spielstart oder spielweiter Zustand | [GameManager.cs](../Assets/Scripts/Core/GameManager.cs) lädt die Daten, initialisiert Charakter, Statistiken, Inventar, Quests, Garage und weitere Spielsysteme. [GameEvents.cs](../Assets/Scripts/Core/GameEvents.cs) vermittelt unter anderem Quest-, Status- und UI-Ereignisse. |
| Quest oder Dialog ändern | [quests.json](../Assets/StreamingAssets/Data/quests.json) enthält Ziele, Voraussetzungen, Belohnungen und Folgequests. Verknüpfe die Quest in [characters.json](../Assets/StreamingAssets/Data/characters.json) mit dem Questgeber. [content.json](../Assets/StreamingAssets/Data/content.json) platziert NPCs, Ziele und Interaktionsobjekte. [QuestManager.cs](../Assets/Scripts/Quests/QuestManager.cs) verarbeitet den Fortschritt. Siehe [Datenformat.md](Datenformat.md). |
| Straße, Kartenroute oder Ort ändern | [traffic.json](../Assets/StreamingAssets/Data/traffic.json) enthält den Straßengraphen und Verkehrsdaten, [map.json](../Assets/StreamingAssets/Data/map.json) die Bezirke und Wahrzeichen und [stadt.json](../Assets/StreamingAssets/Data/stadt.json) Läden, Buslinien und Werkstätten. Einstieg im Code sind [WorldStreamer.cs](../Assets/Scripts/World/WorldStreamer.cs), [RoadGraph.cs](../Assets/Scripts/Traffic/RoadGraph.cs), [MapScreen.cs](../Assets/Scripts/UI/MapScreen.cs) und [QuestRoute.cs](../Assets/Scripts/UI/QuestRoute.cs). Bei neuen Verbindungen Straßengeometrie, Kollision und Kartenroute zusammen prüfen. |
| NPC-Modell oder Laufanimation korrigieren | [ContentSpawner.cs](../Assets/Scripts/World/ContentSpawner.cs) setzt die Figuren anhand ihrer IDs. [NPC.cs](../Assets/Scripts/Npcs/NPC.cs) steuert Bewegung und Interaktion, [FigurRig.cs](../Assets/Scripts/Characters/FigurRig.cs) lädt die Figur aus `Resources/Figuren/<id>`, richtet das Modell aus und treibt den Animator bzw. die Ersatzpose an. Der Animator erhält bei vorhandenen Parametern `Tempo`, `Sprint`, `Redet` und `Vape`. Details in [Figuren.md](Figuren.md). |
| Stimmen oder Sound zuordnen | [VoicePlayer.cs](../Assets/Scripts/Dialogue/VoicePlayer.cs) erwartet MP3s unter `Assets/StreamingAssets/Stimmen/<figur>/<zeile>.mp3`. Fehlende Dateien ergeben stumme Zeilen. Nach Dialogänderungen die Zuordnung mit **Deutschland → Sprachzeilen-Liste erzeugen** prüfen. [Sfx.cs](../Assets/Scripts/Audio/Sfx.cs) betreut Effekte und Musik. Siehe [Sprachzeilen.md](Sprachzeilen.md) und [Sounds.md](Sounds.md). |
| UI, Spielstände oder Optionen anfassen | [MenuSystem.cs](../Assets/Scripts/UI/MenuSystem.cs), [HUD.cs](../Assets/Scripts/UI/HUD.cs) und [UiStyle.cs](../Assets/Scripts/UI/UiStyle.cs) sind die Einstiege. [SaveSystem.cs](../Assets/Scripts/Save/SaveSystem.cs) schreibt JSON unter `Application.persistentDataPath`. Save-Schema ist Version 4, mit Schnellspeicher, drei manuellen Plätzen und Autosave. Optionen und Tastenbelegung liegen in `PlayerPrefs`. Beim Ändern der Datenstruktur mit einem älteren Spielstand testen. |

Behalte technische IDs wie `mr_geil` und Quest-Ziel-IDs stabil, wenn du Anzeigenamen oder Dialogtexte änderst. Sie verknüpfen Daten, Prefabs, Stimmen und Spielstände. Bei neuen Inhalten den deutschen Alltag und die fiktiven Namen als kreative Leitplanken der README verwenden.

## Seit dem frühen Claude-Stand besonders relevant

- **Mr. Geil:** Das lokale [Prefab](../Assets/Resources/Figuren/mr_geil.prefab) verweist über die Unity-GUID auf [das Modell in NPC-Detail](../Assets/Art/NPC-Detail/mr_geil.fbx). Daneben existiert eine weitere FBX in `Art/Stadtfiguren/`. Der lokale Stimmenordner enthält 52 MP3-Dateien. Die Quest **Geklaut, aber geil** führt über Hafen, TÖV und Tankstelle zurück ins Tech-Viertel. Im Spiel prüfen, welches Modell erscheint, ob es am Boden steht und ob Dialog und Quest funktionieren.
- **Monti und Schradinus:** [Montis Prefab](../Assets/Resources/Figuren/monti.prefab) referenziert [Monti-Comic.fbx](../Assets/Art/Stadtfiguren/Monti-Comic.fbx). Für Schradinus liegt ein [Prefab](../Assets/Resources/Figuren/schradinus.prefab) vor. Im Projekt gibt es außerdem lokale Modelle und Editor-Helfer für Figuren, Rettungsfahrzeuge und den TV-Van. Bei Änderungen zuerst die bestehende Zuordnung im Prefab oder in der Szene prüfen.
- **Historische Spielkorrekturen:** Die Rückmeldungen vom 15./16. Dezember betreffen unter anderem Figuren, Tassenbarons Kaffeehaus, Tankshop, Schanzendorf-Zufahrt, Bushaltestellen und Ruckler bei schnellen Fahrten. Im lokalen Code sind bereits NPC-Bewegung, Kartenrouten, die Schanzendorfer Rheinbrücke und weitere Ortsdetails vorhanden. Die generelle Frage ist damit, ob die jeweiligen Korrekturen im Spiel greifen. Der Patch `Deutschland-Spielkorrekturen.patch` ist ein historischer Bezugspunkt. Ob sämtliche Änderungen daraus im Hauptordner stecken, ist hier ungeprüft.

## Stand der Prüfung und Wiederanlauf

Beim Handoff wurden der lokale Git-Stand, Unity-Version, Szenenreihenfolge, Figurenreferenzen und die Lese­barkeit aller zwölf JSON-Dateien geprüft. Historische lokale Windows-x64-Buildlogs vom 11. und 15. Dezember melden erfolgreiche Builds. Das Projekt hat zusätzlich ein gespeichertes Testarchiv vom 20. Dezember mit dem Namen `Deutschland-Windows-x64-2026-12-20.zip`. Ein neuer Build, die Unity-Datenvalidierung und ein Play-Mode-Lauf wurden für diese Übergabe nicht ausgeführt. Die bisherigen Builds belegen daher nur ihren jeweiligen Stand.

| Reihenfolge | Nächster Test | Erwartetes Ergebnis |
| --- | --- | --- |
| 1 | Bestehendes Projekt importieren, Konsole prüfen, **Daten prüfen**, dann Ladebildschirm und neues Spiel starten. | Keine Compilerfehler, Hauptmenü und Figurenauswahl erreichbar. Neue oder ungeklärte Datenwarnungen festhalten. |
| 2 | Beim Tassenbaron **Die goldene Bohne** abschließen und F5/F9 testen. **Falschparker** als zweiten Questtyp prüfen. | Dialog, Questfortschritt und Belohnung funktionieren. Nach dem Laden bleiben Fortschritt und einmalig benutzte Questobjekte korrekt. Für **Die goldene Bohne** die Rufvoraussetzung beachten. |
| 3 | Mr. Geil und König XXL anschauen, danach einige NPCs im Regierungsviertel beobachten. | Schritte passen zur Bewegung, Füße bleiben plausibel am Boden, Interaktion und Stimmen sind am richtigen NPC. |
| 4 | Einen Wegpunkt nach Schanzendorf setzen und die Strecke über die Brücke fahren. Schnellfahrt und Kachelwechsel beobachten. | Route erscheint in Karte und Minimap. Fahrbahn und Kollision bleiben durchgängig. Ruckler mit Ort, Fahrt und möglichst Unity-Profiler-Aufnahme festhalten. |
| 5 | Einen Windows-x64-Build aus dem überprüften Stand starten. | Ladebildschirm, Menüs, Daten und Audio funktionieren auch außerhalb des Editors. Fehlerberichte lassen sich mit F8 lokal unter `persistentDataPath/Fehlerberichte/` ablegen. |

Die **Steam-Alpha** steht als Phase 7 in der Roadmap. Erfolge sind lokal implementiert, ihre vorgesehenen Steam-API-Namen sind in [Erfolge.md](Erfolge.md) dokumentiert. Eine funktionsfähige Steamworks-Anbindung ist für diesen Stand nicht belegt.

## Nachricht für Claudes nächsten Chat

> Lies zuerst dieses Handoff und prüfe, ob du den vollständigen lokalen Unity-Stand hast. Vergleiche `git status`, `ProjectSettings/ProjectVersion.txt` und die zwei Szenen mit den Angaben hier. Wenn du nur den älteren GitHub-Stand hast, nenne die fehlenden Projektdateien, bevor du mit der Aufgabe beginnst. Arbeite bei vollständigem Zugriff auf der vorhandenen Projektkopie weiter und prüfe den betroffenen Spielablauf im Editor. Meine nächste Aufgabe ist: [hier einsetzen].
