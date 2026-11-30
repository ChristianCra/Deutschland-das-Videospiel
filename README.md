# Deutschland – Das Videospiel

Satirisches Open-World-RPG mit Deutschland-Bezug. Unity 6, C#.

> Gameplay vor Grafik. Content vor Technik. Humor vor Realismus. Deutschland vor GTA.

## Schnellstart

1. Unity Hub öffnen, **Add → Add project from disk**, diesen Ordner wählen und eine Unity-6-Version (6000.x) auswählen.
2. Falls Unity fragt, ob das neue Input System aktiviert werden soll: **Yes** (der Code läuft aber auch mit dem alten Input Manager).
3. Im Menü **Deutschland → Prototyp-Szene bauen** klicken. Die Szene wird unter `Assets/Scenes/Prototyp.unity` gespeichert.
4. **Play** drücken, eine Figur wählen, loslaufen.

Optional: **Deutschland → Daten prüfen** kontrolliert, ob alle IDs in den JSON-Dateien zueinander passen.

## Steuerung

| Taste | Aktion |
| --- | --- |
| WASD / Pfeile | Laufen |
| Shift | Rennen |
| E | Sprechen, untersuchen, Dialog weiter |
| 1, 2, … | Antwort im Dialog wählen |
| P | Offene Bußgelder bezahlen |
| F5 / F9 | Speichern / Laden |
| E (am eigenen Auto) | Einsteigen, im Stand aussteigen |
| W / S | Gas / Bremse, im Stand rückwärts |
| A / D | Lenken |
| Leertaste | Handbremse |
| T | An der Tankstelle volltanken |
| R | Pannenhilfe bei leerem Tank (80 €) |
| Charakterauswahl | ← → blättern, 1–8 direkt wählen, Enter bestätigen |

## Was in Phase 1 drin ist

- **Charakterauswahl** mit 8 spielbaren Figuren. Jede gehört einer Fraktion an und startet mit eigenen Boni und Fraktionsruf (Daten in `world.json` → `playableCharacters`).
- **HUD** mit Kontostand, Alman-Level, Flensburg-Punkten, Bußgeldern, Ruf und Fraktionsruf, dazu Quest-Tracker und Meldungen.
- **NPCs und Dialoge**: Begrüßung, Smalltalk, Quest-Angebot mit Annehmen/Ablehnen, Hinweis bei fehlenden Voraussetzungen.
- **Datengetriebenes Quest-System**: Trigger, Voraussetzungen, Ziele der Reihe nach, Belohnungen und Folgequests kommen komplett aus `quests.json`.
- **Speichern/Laden** als JSON in `Application.persistentDataPath/spielstand.json`.
- **Rote-Ampel-Gesetz**: Wer bei Rot über den Zebrastreifen geht, zahlt 5 € und verliert Alman-Level.
- **Zwei spielbare Quests** in der Prototyp-Szene:
  - *Die goldene Bohne* (Tassenbaron im Kaffeehaus): zum Hafen, Container 17 öffnen, Bohne zurückbringen. Belohnung 500 €, Kaffee-Ruf, Espresso-Buff.
  - *Falschparker* (Oberwachtmeister Zollstock): 5 Falschparker erfassen und melden. Belohnung 200 €, Polizeiruf.

Alle anderen 29 Quests stehen schon in `quests.json`. Solange `GameManager.prototypeQuestsOnly` an ist, bietet das Spiel nur Quests mit `"prototype": true` an, weil für den Rest die Orte noch fehlen.

## Was in Phase 2 dazukommt: Fahrzeuge, Verkehr, Tankstellen

- **8 Fahrzeugklassen** (Kleinwagen, Limousine, SUV, Lieferwagen, LKW, Polizei, Taxi, Traktor) mit Tempo, Tank, Verbrauch, Maßen und Preis in `world.json`. Graybox-Modelle entstehen zur Laufzeit.
- **Eigene Autos**: Jede neue Partie startet mit einem Kleinwagen neben dem Kaffeehaus. Beim Händler an der Hafenstraße stehen weitere zum Kauf. Fremde Autos kann man nur ansehen, nicht klauen.
- **Versicherung und Wartung** werden alle 10 Minuten („ein Spielmonat“) abgebucht: Kleinwagen 40/25 €, Limousine 120/100 €, SUV 150/120 €, Lieferwagen 90/75 €, LKW 300/300 €. Kein Geld für die Versicherung heißt unversichert, keine Wartung heißt schlechterer Zustand.
- **Straßennetz als Graph** in `traffic.json`: Knoten, Straßen mit Tempolimit und Straßentyp. Darauf laufen KI, Ampeln, Blitzer und Baustellen. Der Graph kennt schon die 250-m-Kacheln für Phase 4.
- **KI-Verkehr**: fährt rechts, hält sich ans Limit, hält an Ampeln und vor Fußgängern, wendet in Sackgassen.
- **Ampeln** an der Hafenkreuzung und am Zebrastreifen (dort gekoppelt an die Fußgängerampel). Über Rot: 90 €.
- **Blitzer**: Tempo-30-Zone, „hinter dem Busch“ und Blitzeranhänger in der Autobahn-Baustelle. Bußgeld nach Stufen.
- **Staus** entstehen von selbst (Traktor, Unfall, Baustelle) und werden im Verkehrsfunk gemeldet.
- **Polizeikontrolle** in der Hafenstraße: Versicherung und Zustand werden geprüft. Wer durchrast, zahlt.
- **Baustellen**: Nordring gesperrt („seit 2011“), A 0815 auf 60 km/h verengt.
- **Unfälle**: zufällig im KI-Verkehr oder durch den Spieler. Schuld hat, wer schneller war: Selbstbeteiligung 150 €, ohne Versicherung 1.500 €.
- **Tankstellen**: „Tanke am Rhein“ und „Autohof Zur Ewigen Baustelle“ mit schwankenden Spritpreisen.
- **A 0815** östlich der Stadt, mit unbegrenztem Abschnitt.
- Der Spielstand speichert jetzt auch die Garage (Version 2). Spielstände aus Phase 1 bekommen beim Laden das Startauto.

## Projektstruktur

```
Assets/
  Editor/PrototypeSceneBuilder.cs   Menü "Deutschland": Szene bauen, Daten prüfen, Spielstand löschen
  Scripts/
    Core/       GameManager, GameEvents (Event-Bus), InputReader
    Data/       Datenklassen + GameDatabase (lädt die JSON-Dateien)
    Stats/      PlayerStats, Inventory
    Quests/     QuestManager (reines C#, ohne MonoBehaviour)
    Traffic/    RoadGraph, TrafficManager, TrafficCar (KI), TrafficLight, SpeedCamera, PoliceCheck, ConstructionSite, GasStation
    Vehicles/   Vehicle (Fahrphysik), VehicleFactory, Garage
    Dialogue/   DialogueManager
    Npcs/       NPC
    Player/     PlayerController, PlayerInteractor, PlayerDriver, TopDownCamera
    World/      Interactable, WorldInteractable, AreaTrigger, RedLightZone, NameTag
    Save/       SaveSystem
    UI/         HUD, CharacterSelectScreen, UIFactory
  StreamingAssets/Data/
    characters.json   Figuren (Questgeber, Meme-NPCs, Politik-Satire, historische Figuren)
    quests.json       31 Quests aus Missions.md
    world.json        Startwerte, spielbare Figuren, Fraktionen, Bezirke, Fahrzeuge, Items, Buffs
    traffic.json      Straßengraph, Ampeln, Blitzer, Kontrollen, Baustellen, Tankstellen, Spritpreise, Bußgelder
Docs/Datenformat.md   Felder und erlaubte Werte der JSON-Dateien
```

## Neue Quest hinzufügen

1. Quest in `quests.json` eintragen (Format siehe `Docs/Datenformat.md`).
2. Quest-ID beim Questgeber in `characters.json` unter `questIds` ergänzen.
3. In der Szene die passenden Objekte setzen: `AreaTrigger` mit `areaId` für `reach_area`, `WorldInteractable` mit `eventId` für `interact` oder `grantItemId` für `collect_item`, `NPC` mit `characterId` für `talk_to`.
4. `"prototype": true` setzen, damit sie angeboten wird.

## Inhaltliche Leitplanken

- Reale Politiker nur als Satire mit fiktiven Namen.
- Keine realen Privatpersonen als Zielscheibe. Deshalb sind „Lord von Altschauerberg“ samt Schanzendorf-Quests und der „Köthener Clan“ nicht übernommen. Schanzendorf ist ein normales Dorf mit Burg und Skisprungschanze.
- „Mr. Burns“ heißt **Herr von Eierkopf** (Eierkopf Tower), damit keine fremde Marke im Spiel steckt.
- Das Kapitel 1933–45 ist nicht Teil des Prototyps.

## Bekannte Grenzen

- Benutzte Welt-Objekte (geöffneter Container, erfasste Falschparker) werden nicht im Spielstand gespeichert. Nach dem Laden sind sie wieder benutzbar, zählen aber nur, wenn die passende Quest aktiv ist.
- `GameDatabase` liest Dateien mit `File.ReadAllText`. Für Android/WebGL muss das auf `UnityWebRequest` umgestellt werden.
- Graybox-Grafik aus Würfeln und Kapseln.
- Die KI überholt nicht und wendet in Sackgassen auf der Stelle. Hängt ein KI-Auto 40 Sekunden fest, wird es woanders neu eingesetzt.
- Wer nach einem Unfall schuld ist, entscheidet grob die Geschwindigkeit.
- Flensburg-Punkte und Führerschein fehlen bewusst, sie gehören zu Phase 3.

## Roadmap

Phase 1: Charaktersteuerung, Speichern, NPCs, Dialoge. Phase 2: Fahrzeuge, Verkehr, Tankstellen. Danach laut Design-Dokument: Flensburg/Bußgeld/Führerschein, Open-World-Bezirke, Fraktionen, Wirtschaft, Steam Alpha.
