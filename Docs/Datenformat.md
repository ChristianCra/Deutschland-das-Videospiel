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

`dialogue.acceptAnswer` und `dialogue.declineAnswer` sind die Texte der zwei klickbaren Antwort-Felder beim Quest-Angebot (leer = „Annehmen“/„Ablehnen“). Die Spielfigur spricht nicht, die Antworten sind nur Text.

Eine Dialogzeile, die nur aus `*rülps*` besteht, ist ein Rülpser: Das Spiel spielt dann zufällig `<figur>/ruelpser_1.mp3` bis `_3.mp3` statt einer Sprachzeile.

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
| `fuehrerscheinklasse` | Nötige Klasse aus `ordnung.json` (`B`, `C`, `T`) |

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
| `parkedVehicles` | Geparkte Autos: `mode` `for_sale` (kaufbar), `locked` (nur ansehen) oder `quest` (Quest-Auto, siehe unten). Bei `for_sale` optional `preis` (0 = Listenpreis) und `verkaufZustand` (Standard 90, Gebrauchtwagen weniger) |
| `aiMix` | Gewichtete Fahrzeugklassen für den KI-Verkehr |
| `texts` | Meldungen. In `stau` steht `{0}` für den Straßennamen und `{1}` für den Grund |

Neue Straße: Knoten in `nodes` anlegen, Kante in `edges` eintragen, dann **Deutschland → Prototyp-Szene bauen**. Der Asphalt kommt aus dem Graph, Ampeln, Blitzer und Co. baut der `TrafficManager` beim Start.

### Quest-Autos

Ein Eintrag mit `"mode": "quest"` gehört zu einer Quest (`questId`). Vorher steht er abgeschlossen am Fundort (`x`, `z`, `rotY`) mit `startZustand` (0–100) und `startFuel` (Liter). Ist das aktuelle Ziel `gefunden:<id>`, stellt man ihn mit E sicher. Dann kommt er als Leihgabe in die Garage, ohne Versicherung und Wartung. Die Plakette beim TÖV meldet `repariert:<id>`, ein voller Tank an der Tankstelle `vollgetankt:<id>`. Nach der Quest verschwindet die Leihgabe aus der Garage, und das Auto parkt bei `rueckgabeX`, `rueckgabeZ`, `rueckgabeRotY` mit dem Schild `rueckgabeLabel`.

```json
{ "id": "geil_mastang", "vehicleId": "mastang", "x": 652, "z": 384, "rotY": 75, "mode": "quest",
  "questId": "geklaut_aber_geil", "startZustand": 25, "startFuel": 3,
  "rueckgabeX": 316, "rueckgabeZ": 546, "rueckgabeRotY": 0, "rueckgabeLabel": "Mr. Geils Fjord Mastang" }
```

### Bahn

`bahn` beschreibt die Deutsche Bummelbahn. Jeder Eintrag in `stationen` bekommt einen Fahrkartenautomaten bei `x`, `z` (`rotY`), angekommen wird bei `ankunftX`, `ankunftZ`.

| Feld | Inhalt |
| --- | --- |
| `name`, `fraktion` | Anzeigename, Fraktion für +1 Ruf pro Fahrt |
| `preisGrund`, `preisProKm` | Fahrpreis in € = Grund + km × Satz |
| `puenktlich`, `verspaetung`, `ausfall` | Wahrscheinlichkeiten. Der Rest bis 1 ist Schienenersatzverkehr |
| `verspaetungMin`, `verspaetungMax` | Verspätung in Minuten |
| `erstattungProzent` | Erstattung bei Zugausfall |
| `gruende` | Gründe für Verspätungen, zufällig gezogen |
| `texte` | Meldungen. In `ausfall` steht `{erstattung}` für den Betrag |

Gemeldete Ereignisse: `bahnfahrt`, `bahnfahrt:<stationId>`, `bahnausfall`.

Bußgelder stehen seit Phase 3 im Bußgeldkatalog in `ordnung.json`.

## ordnung.json (Phase 3)

Flensburg, Bußgeld, Alman-Level, Führerschein und TÖV. Zeiten sind Spielsekunden. Ein Spielmonat dauert `monatSekunden` (600 s), so passt er zur Abrechnung von Versicherung und Wartung.

| Bereich | Inhalt |
| --- | --- |
| `tempoToleranz` | km/h, die vor jeder Messung abgezogen werden |
| `punkte.stufen` | Vormerkung, Ermahnung, Verwarnung, Entzug, jeweils `ab` Punkten, mit `brief` vom Kraftfahrt-Bundesamt |
| `punkte.entzugAb` | Ab so vielen Punkten ist der Führerschein weg (8) |
| `punkte.tilgung` | Tilgungsfrist in Sekunden je nach Punkten des Verstoßes |
| `punkte.seminar` | Fahreignungsseminar: `kosten`, `abzug`, nur bis `maxPunkte`, danach `sperreSekunden` Pause |
| `katalog` | Verstöße mit `euro`, `punkte`, `fahrverbotMonate`, `almanMalus`. Der Code nutzt die IDs `rot_gegangen`, `rotlicht`, `kontrolle_durchbrochen`, `ohne_versicherung`, `maengel`, `unfall`, `ohne_fahrerlaubnis`, `fahrverbot_missachtet`, die TÖV-IDs aus `toev.ueberzogen` und die `violationId` aus `fahndung.stufen` |
| `fahndung` | Polizeiverfolgung, siehe unten |
| `tempoInnerorts`, `tempoAusserorts` | Tempostufen ab `ueber` km/h zu schnell (nach Toleranz). Außerorts gilt für Landstraße und Autobahn |
| `mahnung` | Nach `fristSekunden` offener Bußgelder kommt eine Mahnung (+`gebuehr`, Alman-Malus). Nach `pfaendungAbMahnungen` pfändet der Gerichtsvollzieher. Wer vorher alles zahlt, bekommt `puenktlichBonus` Alman-Level |
| `fuehrerschein` | `startKlassen`, `klassen` (Kosten, Prüfungsroute aus Straßenknoten, Zeitlimit), Theorie- und MPU-Regeln, Sperrfrist nach Entzug, Bonus und Malus |
| `fahrschule` | Lage, Name des Prüfers, Startknoten des Prüfungswagens, `almanKulanzAb` (ab diesem Alman-Level lässt die Polizei Mängel durchgehen) |
| `theorie`, `mpu` | Fragen mit `antworten` und Index der richtigen Antwort (`richtig`, ab 0). Im Spiel werden die Antworten gemischt |
| `almanRaenge` | Titel ab einem Alman-Level, z. B. „Oberalman“ ab 100 |
| `toev` | Prüfstelle: Lage, `kosten`, `intervallMonate`, `startRestMonate` für das Startauto, `mindestZustand`, Reparatur vor Ort, Bußgeldstufen bei Überziehung, Sprüche des Prüfers |
| `texte` | Meldungen. In `mahnung` stehen `{0}` (offen) und `{1}` (Gebühr), in `pfaendung` `{0}`, in `toevUeberzogen` `{0}` (Monate) |

Jeder Verstoß löst `GameEvents.TrafficViolation(id, euro)` aus. Spätere Systeme wie Fraktionen und Quests können daran anknüpfen.

### Polizeiverfolgung

`fahndung` in `ordnung.json` regelt, wann die Polizei einen verfolgt. Die Anzeige im HUD zeigt eine Kelle pro Stufe.

| Feld | Inhalt |
| --- | --- |
| `ausloeser` | Welcher Verstoß (`id` aus dem Katalog) wie viele `stufen` bringt. `0.5` heißt erst beim zweiten Mal. Mit `abEuro` zählt er nur ab diesem Bußgeld |
| `vergessenSekunden` | So lange dauert es ohne Verfolgung, bis eine ganze Stufe Verdacht vergessen ist |
| `festhaltenSekunden` | So lange muss ein Verfolger neben einem stehen, bis man gefasst ist |
| `stufen` | Höchstens 4. `name` (Anzeige), `violationId` (Bußgeld, wenn man gefasst wird), `streifen` (Anzahl Streifenwagen), `suchSekunden` (so lange außer Sicht bleiben), `maxKmh` der Streifenwagen, `start` (Meldung) |
| `zurufe`, `gefasstZollstock` | Sätze von Zollstock, Sprachdateien `oberwachtmeister_zollstock/fahndung_zuruf_1` und `fahndung_gefasst_1` usw. |
| `gefasstStreife`, `abgehaengt`, `fahrschule`, `rempler` | Weitere Texte |

Auf Stufe 1 kommt Zollstock auf dem Damenfahrrad, ab Stufe 2 die Streifenwagen. Während eines Gesprächs, eines Minispiels oder einer Reise ruht die Verfolgung. Gespeichert wird sie nicht.

## map.json (Phase 4)

Die Karte. Koordinaten in Metern, die Prototyp-Kreuzung liegt bei (0, 0). `tileSize`, `mapOriginX` und `mapOriginZ` müssen zu `traffic.json → settings` passen.

| Feld | Inhalt |
| --- | --- |
| `mapSize`, `mapOriginX`, `mapOriginZ`, `tileSize` | 4000 m Kantenlänge ab (-2000, -2000), Kacheln à 250 m (16 × 16) |
| `seed` | Startwert für den Generator. Gleicher Seed = gleiche Stadt |
| `streaming` | `loadRadius` (voll geladen), `lodRadius` (nur Häuser), `unloadExtra` (Puffer gegen Flackern), `tilesPerFrame` |
| `handmade` | Rechtecke, in denen der Generator nichts baut (Prototyp-Ecke, Autobahnbaustelle) |
| `river` | Rhein von `minX` bis `maxX` über die ganze Kartenhöhe, mit `color` und Höhe der Ufermauer `bankHeight`. Straßen, die ihn queren, werden zu Brücken |
| `districts` | Bezirke als Rechteck (`minX`, `minZ`, `maxX`, `maxZ`) mit `style` und Bodenfarbe `ground`. Die `id` muss auch in `world.json → districts` stehen. Bei Überlappung gewinnt der erste Eintrag |
| `styles` | Bau-Stile: Raster `step`, Hausgröße `minSize` bis `maxSize`, Höhe `minHeight` bis `maxHeight`, Dichte `fill` (0–1), `colors`, Deko `props` auf leeren Parzellen (`baum`, `container`, `feld` oder leer). `maxSize` darf nicht größer als `step` sein. Grafik: `fassade` (`altbau`, `buero`, `platte`, `amt`, `lager`, `bauernhaus` oder leer), `dach` (`flach` oder `sattel`, Satteldach nur bis `dachMaxHoehe` Meter), `dachFarben`, Anteil Nadelbäume `nadelbaeume` (0–1) |
| `landStyle` | Stil für alles außerhalb der Bezirke |
| `landmarks` | Wahrzeichen: `x`, `z`, `rotY`, Schild (`label`, `labelHeight`), Quest-Zone (`areaId`, `areaSx`, `areaSz`) und `parts` |

Ein Bauteil (`parts`) hat `shape` (`cube`, `cylinder`, `sphere`, `capsule`), Position `x`, `y`, `z` relativ zum Wahrzeichen (`y` = Mitte des Bauteils), Größe `sx`, `sy`, `sz` in Metern (bei Zylindern ist `sy` die echte Höhe), `rotY`, `color` und `collider`.

Wahrzeichen, die größer als zwei Kacheln sind (Gleise, Rheinpromenade, Hafenbecken), stehen immer. Alle anderen gehören zur Kachel, in der ihre Mitte liegt. Ihre Collider und Zonen sind nur aktiv, wenn die Kachel voll geladen ist.

Der Generator lässt Platz um Straßen (halbe Straßenbreite plus 5 m), um Wahrzeichen (15 m), am Rhein und in den `handmade`-Flächen. Für ein handgebautes Stück Stadt: Rechteck in `handmade` eintragen und eine Szene `Kachel_{x}_{z}` in die Build Settings legen, sie wird beim Betreten der Kachel additiv geladen.

`traffic.json → settings` hat seit Phase 4 zusätzlich `aiSpawnRadius`, `aiDespawnRadius` und `aiMinSpawnDistance` für den KI-Verkehr um den Spieler.

## content.json (Phase 5)

Was in der offenen Welt steht. Der `ContentSpawner` baut alles beim Start, der Bezirks-Generator lässt 15 m Platz drumherum.

| Bereich | Inhalt |
| --- | --- |
| `szene` | IDs, die die handgebaute Prototyp-Szene mitbringt (`areas`, `events`, `items`, `npcs`). Nur für die Datenprüfung |
| `npcs` | Figur aus `characters.json` (`characterId`) mit `x`, `z`, `rotY` und Farbe `color` |
| `areas` | Quest-Zone (`areaId`) mit Mitte `x`, `z` und Größe `sx`, `sz`. `name` wird beim Betreten eingeblendet |
| `objects` | Quest-Objekte, siehe unten |

Ein Objekt hat `id`, `kind` (`objekt`, `gluecksrad` oder `leerer_platz`), `eventId` (für `interact`), `grantItemId` (für `collect_item`), `prompt` (Text nach [E]), `message`, `label` (Schild darüber), `shape`, `color`, Position `x`, `z`, Größe `sx`, `sy`, `sz` (bei Zylindern ist `sy` die echte Höhe), `rotY` und `questId` (nur benutzbar, solange diese Quest aktiv ist). Mehrere gleiche Objekte: `copies` Stück im Kreis mit Radius `spread` oder genau an `positions` (`[{"x":…,"z":…}]`). `repeat` = beliebig oft benutzbar, `hideAfterUse` = verschwindet nach Benutzung.

`leerer_platz` ist ein Schreibtisch mit weggerolltem Stuhl, an dem nie jemand sitzt (Agathas Platz bei Monti). Statt `message` hat er `meldungen`: Texte, die beim Ansehen der Reihe nach kommen. `label` ist das Schild darüber und die Überschrift im Textfenster.

`rollatorFahrten`: Figuren, die auf einem E-Rollator über das Straßennetz fahren und dabei live streamen (Schradinus). Felder: `characterId` (muss in `npcs` stehen, dort ist sein Startplatz), `tempoKmh`, `radius` (m um den Startplatz, 0 = überall), `strassenarten` (`roadType` aus traffic.json, leer = alle), `anhalteAbstand` (hält an, wenn man zu Fuß so nah ist), `schild` (Schrift am Korb), `sound` (Datei in StreamingAssets/Sounds, Varianten `_2`/`_3`), `soundBlase`, `soundPauseMin`/`soundPauseMax` (s), `zuschauer` (Startwert), `chatNamen`, `chat`, `soundChat` (Chat direkt nach dem Sound).

In characters.json gibt es zusätzlich `ambientLines`: Zurufe als Sprechblase, ohne dass man die Figur anspricht (Sprachdateien `<figur>/ambient_<n>.mp3`). Monti ruft so nach Agatha, Schradinus kommentiert seinen Stream.

Die Datenprüfung kontrolliert für jede Quest mit `"prototype": true`, dass Questgeber, Startzone, Zonen, Objekte (auch die Anzahl), Gegenstände und Gesprächspartner wirklich in der Welt stehen. Zonen dürfen auch Wahrzeichen-Zonen aus `map.json` und Bezirks-IDs sein, die meldet der `DistrictTracker` beim Betreten.

## Fraktionen (world.json, Phase 5)

| Feld | Inhalt |
| --- | --- |
| `factionRanks` | Ränge für alle Fraktionen: `ab` Ruf, `titel`. Der höchste Rang zeigt den `endTitle` der Fraktion, falls gesetzt. Unter 0 Ruf heißt es „Unerwünscht“ |
| `factions[].perks` | Vorteile ab `ab` Ruf mit `id`, `wert` und `text`. Bekannte IDs: `bussgeld_rabatt` (Anteil, 0.2 = 20 %), `kontrolle_kulanz`, `toev_rabatt` (Anteil), `tanken_rabatt` (€ pro Liter), `casino_glueck` (zusätzliche Gewinnchance), `ruf_bonus` (Ruf pro Quest). Gibt es denselben Vorteil mehrfach, zählt der höchste freigeschaltete Wert |
| `factions[].rivalen` | Wer bei dieser Fraktion Ruf gewinnt, verliert die Hälfte davon bei jedem Rivalen |

Quest-Belohnungen in Euro steigen um 10 % pro Rang bei der Fraktion der Quest (`quests.json → faction`).

## wirtschaft.json (Phase 6)

Abgerechnet wird einmal pro Spielmonat (`monatSekunden`, 0 = wie `ordnung.json`, also 600 s).

| Feld | Inhalt |
| --- | --- |
| `steuersatz` | Anteil des Finanzamts an positiven Gewinnen (Miete und Unternehmen) |
| `rundfunkbeitrag` | Pauschale pro Monat, sobald man etwas besitzt |
| `maklerProvision` | Anteil, der beim Verkauf einer Immobilie abgeht |
| `unternehmenRueckkauf` | Unternehmen werden zu diesem Anteil von Kaufpreis plus Ausbauten zurückgekauft |
| `gewerbeamt` | Schalter für den Gewerbeschein: `x`, `z`, `kosten`, `itemId`, `name` |
| `immobilien` | siehe unten, zusätzlich `typ`, `miete`, `nebenkosten`, `wertsteigerung` (Anteil pro Monat), `ausfallChance` |
| `unternehmen` | siehe unten, zusätzlich `typ`, `umsatzMin`, `umsatzMax`, `kosten`, `fraktion` und `rufProMonat` (Ruf pro Monat Besitz), `ausbauten` (IDs in Kaufreihenfolge) |
| `ausbauten` | `id`, `name`, `kosten`, `umsatzBonus` (Anteil), `kostenProMonat`, `text` |
| `personal`, `maxPersonal` | Bewerber: `id`, `name`, `text`, `lohn` (Anteil am mittleren Umsatz), `umsatz` (mehr Kundschaft), `service` (0 bis 1, macht hohe Preise erträglich), `krank` (Chance pro Monat, Lohn läuft weiter). Jeder arbeitet nur in einem Unternehmen |
| `preise` | Preisstufen mit `id`, `name`, `faktor`. Eine braucht `faktor` 1, sie gilt ohne Auswahl und in alten Spielständen |
| `ereignisse` | Pro Unternehmen und Monat höchstens eins: `typen` (leer = alle), `chance`, `faktor` auf den Umsatz, einmalige `gebuehr`, `text` |
| `dividenden` | Feste Einnahme pro Monat, solange `itemId` im Inventar liegt |
| `zinsen` | Ab Freischaltung `brauchtUnlock`: `satz` auf den Kontostand, höchstens `maximum` |
| `texte` | Bezeichnungen und `maklerSprueche` |

Gemeinsame Felder für Immobilien und Unternehmen: `id`, `name`, `district`, `beschreibung`, Gebäudemitte `x`, `z`, Größe `sx`, `sy`, `sz`, `rotY`, `schildRichtung` (Seite des Makler-Schilds in Grad, 180 = Süden), `color`, `kaufpreis` und Voraussetzungen `brauchtItem`, `brauchtUnlock` (aus `quests.json → reward.unlocks`), `brauchtFraktion` mit `brauchtRuf`.

## stadt.json (Stadtorte)

Was man in der Stadt erledigen kann. Die Gebäude (Bäckerei, Supermarkt, Autohaus, Krankenhaus, Feuerwache, Schule, Park ...) sind Wahrzeichen in `map.json`, jeweils mit eigener Zone für spätere Quests. Der `StadtSpawner` baut alles beim Start, der Bezirks-Generator lässt dort Platz.

| Bereich | Inhalt |
| --- | --- |
| `werkstaetten` | Autowerkstatt: `id`, `name`, `meister`, Hofmitte `x`, `z`, `rotY` (Halle liegt hinter dem Hof). Mit dem eigenen Auto auf den Hof, anhalten, [T]. `preisProProzent` je Prozentpunkt Zustand. Mit Rechnung: 100 %, Alman +1. Ohne Rechnung: `ohneRechnungRabatt` billiger, nur bis `ohneRechnungZiel`, Alman −1. Unter `notduerftigZiel` gibt es „Nur das Nötigste“. Bei vollem Zustand: Inspektion für `inspektionPreis`. Sprüche: `begruessung`, `fertig`, `ohneRechnung`, `nichtsKaputt` |
| `haltestellen` | Bushaltestelle: `id`, `name`, `x`, `z`, `rotY` (lokales +Z zeigt von der Straße weg). [E] am Fahrkartenautomaten |
| `buslinien` | `id`, `name` („Linie 1 …“), `farbe`, `haltestellen` (IDs). Man fährt ohne Umsteigen zu jeder Haltestelle einer Linie, die hier hält |
| `bus` | Preise (`einzelfahrt`, `deutschlandticketPreis`, `ticketItemId`), Wartezeit `warteMin`/`warteMax` (Sekunden), `verspaetungChance`/`verspaetungSekunden`, `ausfallChance`/`ausfallSekunden`, `kontrolleChance`, `schwarzfahrStrafe` (kommt zu den offenen Bußgeldern), `abbruchRadius` (wer weiter wegläuft, verpasst den Bus), Sprecher `automat`, `fahrer`, `kontrolleur` und Sprüche |
| `laeden` | Theke: `id`, `name`, `verkaeufer`, `label`, Position, Form wie bei Quest-Objekten, `begruessung` und `angebote` |
| `pfand` | Pfandflaschen am Straßenrand (`positionen`), `itemId`, `centProFlasche`, `ablehnChance`, `respawnSekunden`, `ablehnSprueche`. Abgabe im Laden mit der Aktion `pfand_abgeben` |
| `zwerge` | 50 versteckte Gartenzwerge (`orte` mit `id`, `x`, `y`, `z`, `rotY`), `belohnung` pro Zwerg, `sprueche`, `meilensteine` (`anzahl`, `geld`, `titel`, `text`). Gefundene stehen im Spielstand als Zähler `zwerg_<id>`, deshalb IDs nicht umbenennen. Das Handy zeigt den Stand pro Viertel |
| `rennen` | Rennen mit Startertafel: `id`, `name`, `sprecher`, `text`, `x`, `z`, `rotY` (Tafel), `fahrzeug` (geliehen, leer = eigenes Auto) und `fahrzeugKmh`, `genehmigt` (false = Polizei fährt normal mit), `preisgeld` für Gold (Silber die Hälfte, Bronze ein Drittel), `radius` der Kontrollpunkte, `punkte` (`x`, `z`; der erste ist der Start, der letzte das Ziel). Mit `gegner` (`name`, `fahrzeug`, `kmh`) zählt der Platz, sonst die Zeiten `gold`, `silber`, `bronze` in Sekunden. Bestzeiten stehen im Spielstand |
| `tuning` | Umbauten in allen Werkstätten: `lackPreis`, `farben` (`name`, `hex`), `teile` mit `id`, `name`, `wirkung`, `preise` (ein Preis pro Stufe) und `sprueche` (einer pro Stufe). Was ein Teil bewirkt, steht im Code: `motor`, `bremsen`, `reifen` in `Vehicle.cs`, `spoiler`, `neon` in `Anbauteile.cs`. Farbe und Teile stehen beim Auto im Spielstand, deshalb IDs nicht umbenennen |

Ein Angebot hat `name`, `preis`, optional `itemId` (Gegenstand), `buffId` (Tempo-Buff), `alman`, `ruf`, `nurEinmal` (nur solange man `itemId` nicht hat), `text` (Antwort des Verkäufers) und `aktion`: `pfand_abgeben`, `bussgelder_zahlen` oder `auto_verkaufen` (Händler kauft ein eigenes Auto: Listenpreis × `faktor` × Zustandsabschlag, geliehene und das gerade gefahrene Auto nicht).

Für Quests (Ziel-Typ `interact`, beliebig oft): `bus:<haltestelle>` beim Aussteigen, `werkstatt:<id>` nach jeder Reparatur, `laden:<id>` nach jedem Kauf, `pfand_abgegeben`, `auto_verkauft`. Werkstätten melden bei Quest-Autos außerdem `repariert:<parkedId>`, genau wie der TÖV.

## wohnen.json (Eigenes Zuhause)

Optional. Fehlt die Datei, gibt es keine Haustüren.

- `schlafenAb`, `schlafenBis`, `aufwachStunde`: Ab `schlafenAb` Uhr (oder vor `schlafenBis`) schläft man bis `aufwachStunde`, sonst Nickerchen von `nickerchenStunden`.
- `innenHoehe`: Die Innenräume entstehen beim Betreten so viele Meter über dem Gebäude.
- `kleinanzeigenAnteil`: Anteil des Kaufpreises beim Verkauf eines Möbelstücks.
- `wohnungen[]`: `immobilie` (ID aus wirtschaft.json), `grundriss`, `tapete`, `boden` (Hex-Farben), `umgebung` (`garten` oder `treppenhaus`), `mieter`, `mieterSprueche[]`, `einzugText`.
- `grundrisse[]`: `id`, `breite`, `tiefe`, `wandHoehe`, optional `garten` (Tiefe) und `gartenBreite`. `plaetze[]` mit `id`, `art` (`bett`, `sitz`, `tisch`, `schrank`, `deko`, `garten`), `x`, `z` relativ zur Raummitte (z positiv = hintere Wand, die Tür ist vorne rechts), `rotY` (90 = an der rechten Wand, -90 = links) und optional `start` (Möbel beim Einzug).
- `moebel[]`: `id`, `name`, `art`, `preis` (0 = Gratis-Kram, wird beim Wegräumen weggeworfen), `gemuetlichkeit`, `alman` (nur beim ersten Kauf), `text`, `teile[]` aus Grundformen (`form`: `box`, `zylinder`, `kugel`; Mitte `x`, `y`, `z`, Größe `sx`, `sy`, `sz`, `farbe`, `leuchtet`). Die Vorderseite zeigt nach -z. Ein Modell in grafik.json mit der ID `moebel_<id>` ersetzt die Teile.
- `stufen[]`: `ab` (Gemütlichkeit), `name`, `buff` (ID aus world.json, nach einer ganzen Nacht), `text`.

Gespeichert wird das Zuhause im Spielstand unter `zuhause` (Wohnsitz, Belegung der Plätze, Lager). Ältere Spielstände starten ohne Zuhause.

## grafik.json (Grafik)

Optional. Fehlt die Datei, gelten die Standardwerte aus `GrafikData.cs`.

| Feld | Inhalt |
| --- | --- |
| `tageszeit.tagSekunden` | Echte Sekunden pro Spieltag (Standard 1440 = 24 Minuten, 0 = Zeit steht) |
| `tageszeit.startStunde` | Uhrzeit beim Start |
| `tageszeit.farben` | Stützpunkte nach `stunde`: `himmel`, `sonne`, `sonnenStaerke`, `umgebungOben`/`umgebungHorizont`/`umgebungUnten`, `nacht` (0 Tag bis 1 Nacht, steuert die Lichter). Dazwischen wird weich gemischt, auch über Mitternacht |
| `tageszeit.nebel`, `nebelStart`, `nebelEnde` | Nebel in Himmelsfarbe, endet spätestens an der Sichtweite aus den Optionen |
| `nachbearbeitung` | `belichtung`, `kontrast`, `saettigung`, `waerme` (-1 bis 1), `vignette`, `bloomSchwelle`, `bloomStaerke` |
| `strassenDeko` | `laternenAbstand` in Metern, `laternenAn` (Straßentypen), `moebelChance` für Bank oder Mülleimer an einer Laterne. Landstraße und Autobahn bekommen Leitpfosten |
| `modelle` | Ersatzmodelle: `id`, `resource` (Pfad unter `Assets/Resources` ohne Endung), `skala`, `drehungY`, `einpassen`. IDs: `baum_laub`, `baum_nadel`, `laterne`, `bank`, `muelleimer`, `leitpfosten`, `container`, `fahrzeug_{id}` |
| `pakete` | Asset-Pakete mit `name`, `autor`, `lizenz`, `url`, `aktiv`. Aktive stehen in den Credits |

## alltag.json (Alltag)

Wird von `Alltag/AlltagSystem.cs` selbst geladen, nicht über die GameDatabase.

- `kalender`: `tageProMonat`, `startMonat` (1–12), Namen der Monate und Wochentage, `jahreszeiten` mit Monaten, Temperaturbereich (`tempMin`, `tempMax`) und Wettergewichten (`wetter`: `id`, `gewicht`).
- `wetter`: `wechselMin`/`wechselMax` in Sekunden, `glatteisAbGrad`, `glatteisMeldungen`, `arten` mit `niederschlag` (`regen`, `schnee` oder leer), `staerke` 0–1, `licht` (Faktor fürs Sonnenlicht), `sicht` (Faktor für die Nebelweite), `gewitter`, `tempOffset`, `festeFallenAus`, `meldungen`.
- `feste.feste`: `monate`, `vonUhr`, `bisUhr`, `eroeffnung`, `angebote` (`ort` = ID der Bude, `preis`, `buff` aus world.json, `alman`, `ruf`, `text`). `feste.grill`: `garzeit`, `fenster`, `preis`, `buff`, Sprüche.
- `muell`: `tonnen` (`id`, `name`, `farbe`, `laut` = Einwerfen ist Lärm), `teile` (`tonne` = richtige Tonne, `chance`, `erklaerung`), Mengen und Strafen.
- `nachbarn`: `ruhezeiten` (`tage` 0 = Montag, leer = täglich; `von`/`bis` dürfen über Mitternacht gehen), `eskalation` (ab n Beschwerden), `nachbarn` (Unterschriften), `zettel` (`grund`: hupe, rasen, altglas, grill, muell, dackel, kegeln, allgemein).
- `orte`: Objekte in der Welt. `kind`: `tonne` (`param` = Tonnen-ID), `bude`/`festdeko`/`grill` (`param` = Fest-ID, beim Grill leer = immer), `brett`, `rasen`, `deko`. Position `x`/`z`, Maße `sx`/`sy`/`sz`, `shape`, `farbe`, `label`. Die Orte liegen 6–7 m neben Straßen, dort baut der Stadtgenerator keine Häuser.
- `minispiele`: `kegeln` (Preis, Würfe, Schwellen und Preise), `skat` (Gegnernamen, Einsatz, `euroProPunkt`, Sprüche), `schiessen` (Preis, Schuss, Sekunden pro Scheibe, Schwellen, Preise). Orte: `kind` `kegelbahn`, `skat`, `schiessbude`.
- `handy`: `taste`, `postsAlle` (Sekunden), `posts` (`konto`, `text`), `ereignisse` (`ereignis` = `quest`, `verstoss` oder ein Zähler wie `kegeln_alle_neune`; `{x}` = Wert, `{figur}` = Spielfigur), `wetterSprueche`.
- `dackel`: `taste`, `schutzgebuehr`, `hundesteuer`, `futterPreis`, `hungerProSekunde`, `gassiProMeter`, `fundMin`/`fundMax`, `namen`, `streichelSprueche` (`{name}`). Ort: `kind` `tierheim`.
- `erfolge.liste`: siehe `Docs/Erfolge.md`.
