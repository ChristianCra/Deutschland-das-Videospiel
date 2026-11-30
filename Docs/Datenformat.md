# Datenformat

Alle Spieldaten liegen in `Assets/StreamingAssets/Data` und werden mit Unitys `JsonUtility` gelesen. Deshalb: keine Dictionaries, nur Objekte und Arrays.

## quests.json

```json
{
  "id": "die_goldene_bohne",
  "title": "Die goldene Bohne",
  "giverId": "tassenbaron",
  "faction": "internet_legenden",
  "summary": "Kurzbeschreibung für das Quest-Angebot",
  "prototype": true,
  "trigger": { "type": "enter_area", "target": "kaffeehaus" },
  "requirements": [ { "stat": "ruf", "op": ">=", "value": 5 } ],
  "objectives": [ { "id": "hafen", "description": "Hafen besuchen", "type": "reach_area", "targetId": "industriehafen", "count": 1 } ],
  "reward": { "money": 500, "almanLevel": 0, "ruf": 0, "factionRep": [ { "faction": "kaffee", "amount": 10 } ],
              "items": [], "buffs": ["espresso"], "titles": [], "unlocks": [] },
  "nextQuestId": "kaffeekrieg",
  "dialogue": { "offer": [], "accept": [], "decline": [], "inProgress": [], "complete": [] }
}
```

| Feld | Werte |
| --- | --- |
| `trigger.type` | `none` (sofort frei), `enter_area` (Gebiet `target` betreten), `quest_completed` (Quest `target` fertig), `talk_to_giver` (Questgeber ansprechen) |
| `requirements[].stat` | `kontostand`, `almanLevel`, `flensburgPunkte`, `ruf`, `bussgelder`, `level`, `rep:<fraktion>` |
| `requirements[].op` | `>=`, `<=`, `>`, `<`, `==` |
| `objectives[].type` | `reach_area` (AreaTrigger.areaId), `interact` (WorldInteractable.eventId), `collect_item` (Item-ID), `talk_to` (Charakter-ID) |

Ziele werden der Reihe nach erledigt. `count` gibt an, wie oft ein Ziel ausgelöst werden muss (z. B. 5 Falschparker). Ist ein Dialog-Array leer, nutzt das Spiel einen Standardsatz.

## characters.json

| Feld | Bedeutung |
| --- | --- |
| `id` | Eindeutige ID, wird von `NPC.characterId` und Quests referenziert |
| `category` | `questgeber`, `nebenfigur`, `meme_npc`, `politik`, `historisch` |
| `greeting` | Zeilen beim ersten Treffen |
| `idleLines` | Smalltalk danach, der Reihe nach |
| `abilities` | Meme-Fähigkeiten für spätere Kampf-/Event-Systeme |
| `questIds` | Quests in der Reihenfolge, in der die Figur sie anbietet |

## world.json

- `startStats`, `startFactionRep`: Startwerte für jedes neue Spiel. Der Start-Polizeiruf von 11 sorgt dafür, dass *Falschparker* (Voraussetzung Polizeiruf > 10) im Prototyp für alle Figuren spielbar ist.
- `playableCharacters`: Figuren der Charakterauswahl mit `faction`, Boni (`kontostandBonus`, `almanLevelBonus`, `rufBonus`), `startFactionRep` für die eigene Fraktion, `color` (Hex) und `perk` (Text, Mechanik folgt später).
- `factions`, `districts`, `vehicles` (siehe unten), `items`, `buffs` (`speedMultiplier`, `duration` in Sekunden), `jobs`, `tickets`, `railEvents`, `ratings`.

### vehicles (world.json)

| Feld | Bedeutung |
| --- | --- |
| `versicherung`, `wartung` | Kosten in € pro Abrechnungszeitraum (`traffic.json` → `settings.costIntervalSeconds`, Standard 600 s = „ein Spielmonat“) |
| `kaufpreis` | Preis beim Händler, `0` = nicht käuflich (Polizei, Taxi, Traktor) |
| `maxSpeedKmh`, `beschleunigung` | Höchstgeschwindigkeit in km/h, Beschleunigung in m/s² |
| `tankLiter`, `verbrauchL100km`, `kraftstoff` | Tankgröße, Verbrauch, `benzin` oder `diesel` (Preis in `traffic.json` → `fuelPrices`) |
| `laenge`, `breite`, `hoehe`, `masse` | Maße in m und Masse in kg für Graybox-Modell und Physik |
| `farbe`, `beschreibung` | Lackfarbe (Hex) und Text beim Ansehen |

## traffic.json (Phase 2)

Alle Positionen sind Weltkoordinaten in Metern (`x`, `z`), unabhängig von einer Szene. So passen die Daten später zum Kachel-Streaming der 4 × 4 km Karte (Phase 4, `settings.tileSize` = 250 m, `RoadGraph.TileOf`).

| Bereich | Inhalt |
| --- | --- |
| `settings` | Kacheln, Fahrspur-Abstand, Haltelinie, Richtgeschwindigkeit, Anzahl KI-Autos, Startauto, Abrechnungszeitraum, Selbstbeteiligung, Pannenhilfe, Unfall- und Stau-Parameter |
| `nodes` | Straßenknoten: `id`, `name`, `x`, `z` |
| `edges` | Straßen zwischen zwei Knoten: `from`, `to`, `speedLimit` (km/h, `0` = unbegrenzt), `roadType` (`innerorts`, `landstrasse`, `autobahn`), `oneWay`, `width`, `district` |
| `trafficLights` | Ampel an `nodeId`. Zwei Phasen (X-Achse, dann Z-Achse) mit `greenSeconds`/`yellowSeconds`. `followPedestrianLight`: richtet sich nach der Fußgängerampel |
| `speedCameras` | Blitzer auf `edgeId` an `x`/`z`. `speedLimit` `0` = Limit der Straße inklusive Baustelle |
| `policeChecks` | Kontrolle auf `edgeId`, abwechselnd `activeSeconds` besetzt und `pauseSeconds` frei |
| `constructionSites` | Baustelle auf `edgeId`. `mode`: `closed` (gesperrt) oder `narrowed` (Tempolimit `speedLimit`) |
| `fuelPrices`, `fuelFluctuation` | Grundpreis pro Kraftstoff, Schwankung (`amplitude` in €, `periodSeconds`) |
| `gasStations` | Tankstellen mit `priceOffset` (Autohof teurer) und `slogan` |
| `parkedVehicles` | Geparkte Autos: `mode` `for_sale` (kaufbar) oder `locked` (nur ansehen) |
| `aiMix` | Gewichtete Fahrzeugklassen für den KI-Verkehr |
| `fines` | Bußgelder in €: `rotlicht`, `speedTolerance`, `speedTiers` (ab `overKmh` zu schnell), `maengel`, `ohneVersicherung`, `kontrolleDurchbrochen` |
| `texts` | Meldungen. In `stau` steht `{0}` für den Straßennamen und `{1}` für den Grund |

Neue Straße: Knoten in `nodes` anlegen, Kante in `edges` eintragen, dann **Deutschland → Prototyp-Szene bauen**. Der Asphalt kommt aus dem Graph, Ampeln, Blitzer und Co. baut der `TrafficManager` beim Start.

Flensburg-Punkte und Führerschein gehören laut Roadmap zu Phase 3. Jeder Verstoß löst schon jetzt `GameEvents.TrafficViolation(id, euro)` aus, daran hängt Phase 3 die Punkte.
