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

## Projektstruktur

```
Assets/
  Editor/PrototypeSceneBuilder.cs   Menü "Deutschland": Szene bauen, Daten prüfen, Spielstand löschen
  Scripts/
    Core/       GameManager, GameEvents (Event-Bus), InputReader
    Data/       Datenklassen + GameDatabase (lädt die JSON-Dateien)
    Stats/      PlayerStats, Inventory
    Quests/     QuestManager (reines C#, ohne MonoBehaviour)
    Dialogue/   DialogueManager
    Npcs/       NPC
    Player/     PlayerController, PlayerInteractor, TopDownCamera
    World/      Interactable, WorldInteractable, AreaTrigger, RedLightZone, NameTag
    Save/       SaveSystem
    UI/         HUD, CharacterSelectScreen, UIFactory
  StreamingAssets/Data/
    characters.json   Figuren (Questgeber, Meme-NPCs, Politik-Satire, historische Figuren)
    quests.json       31 Quests aus Missions.md
    world.json        Startwerte, spielbare Figuren, Fraktionen, Bezirke, Fahrzeuge, Items, Buffs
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

## Roadmap

Phase 1 (dieses Gerüst): Charaktersteuerung, Speichern, NPCs, Dialoge. Danach laut Design-Dokument: Fahrzeuge und Verkehr, Flensburg/Bußgeld/Führerschein, Open-World-Bezirke, Fraktionen, Wirtschaft, Steam Alpha.
