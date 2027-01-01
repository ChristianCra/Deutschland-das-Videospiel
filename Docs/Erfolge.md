# Erfolge (Steam-Achievements)

Definiert in `Assets/StreamingAssets/Data/alltag.json` → `erfolge.liste`, ausgewertet von `Assets/Scripts/Alltag/Erfolge.cs`.
Freigeschaltete Erfolge gelten fürs ganze Spiel (nicht pro Spielstand) und liegen in `persistentDataPath/erfolge.json`.

## Steam anbinden

Erledigt: `Assets/Scripts/Steam/SteamManager.cs` hört auf `Erfolge.Freigeschaltet`, setzt den Erfolg per `SteamUserStats.SetAchievement(steamId)` und gleicht beim Start alle lokal freigeschalteten Erfolge ab (z. B. nach Neuinstallation oder wenn offline gespielt wurde). Klappt das Setzen noch nicht (Steam hat die Spielerdaten noch nicht geladen, API-Name fehlt im Backend), versucht er es alle 2 Sekunden erneut.

Im Steamworks-Backend je Zeile unten einen Erfolg mit dem API-Namen aus der ersten Spalte anlegen, Geheime als „versteckt“ markieren, je zwei 256 × 256-Icons hochladen und veröffentlichen. Mit der Platzhalter-App-ID 480 werden keine Erfolge gesendet. Mehr in `Docs/Steam/`.

Neue Erfolge: in `alltag.json` eintragen (mit `steamId`), hier in die Liste und im Steamworks-Backend anlegen.

## Auslöser

- `zaehler`: Alltags-Zähler, z. B. `muell_richtig`, `kegeln_alle_neune`. Dazu automatisch `quests` (abgeschlossene Quests), `verstoesse` (Verkehrsverstöße), `quest:<id>` und `event:<eventId>` (jedes Quest-Event, z. B. `event:formular_a`, `event:pfand_abgegeben`, `event:bahn_puenktlich`).
- `stat`: Wert aus den Spielerwerten (`kontostand`, `almanLevel`, `ruf`, `flensburgPunkte`) als Mindestwert.

## Liste

| API-Name | Name | Beschreibung | Auslöser | Geheim |
| --- | --- | --- | --- | --- |
| `ACH_FORMULAR_A` | Formular A ausgefüllt | Beim Bürgeramt das Formular A ausgefüllt. Im ersten Anlauf. | Zähler `event:formular_a` ≥ 1 |  |
| `ACH_PUENKTLICHER_ZUG` | Pünktlicher Zug gesehen | Eine Bahnfahrt ohne Verspätung. Fotografier das. | Zähler `event:bahn_puenktlich` ≥ 1 |  |
| `ACH_SEV` | Schienenersatzverkehr | Statt Zug: Bus. Statt Ankunft: Hoffnung. | Zähler `event:bahn_sev` ≥ 1 |  |
| `ACH_PFAND` | Pfandkönig | 10 Mal Pfand abgegeben. | Zähler `event:pfand_abgegeben` ≥ 10 |  |
| `ACH_MUELL_10` | Mülltrenner | 10 Teile richtig getrennt. | Zähler `muell_richtig` ≥ 10 |  |
| `ACH_MUELL_100` | Recycling-Beauftragte*r | 100 Teile richtig getrennt. | Zähler `muell_richtig` ≥ 100 |  |
| `ACH_FALSCHE_TONNE` | Pizzakarton-Rebell | Etwas in die falsche Tonne geworfen. | Zähler `muell_falsch` ≥ 1 |  |
| `ACH_ZETTEL` | Post vom Nachbarn | Den ersten Zettel im Treppenhaus bekommen. | Zähler `beschwerden` ≥ 1 |  |
| `ACH_HAUSVERSAMMLUNG` | Tagesordnungspunkt: Du | 12 Beschwerden. Die Hausversammlung tagt. | Zähler `beschwerden` ≥ 12 | ja |
| `ACH_KUCHEN` | Friedensangebot | Den Nachbarn einen Kuchen gebacken. | Zähler `kuchen` ≥ 1 |  |
| `ACH_RASEN` | Englischer Rasen | 10 Mal den Rasen außerhalb der Ruhezeit gemäht. | Zähler `rasen_gemaeht` ≥ 10 |  |
| `ACH_GRILL` | Grillmeister | 5 Würste perfekt gegrillt. | Zähler `grill_perfekt` ≥ 5 |  |
| `ACH_VERKOHLT` | Grillkohle | Eine Wurst verkohlen lassen. | Zähler `grill_verkohlt` ≥ 1 |  |
| `ACH_GLUEHWEIN` | Mit Schuss | Auf dem Weihnachtsmarkt einen Glühwein getrunken. | Zähler `fest_wm_gluehwein` ≥ 1 |  |
| `ACH_SCHNEE` | Das Land steht still | Den ersten Schnee erlebt. | Zähler `wetter_schnee` ≥ 1 |  |
| `ACH_ALLE_NEUNE` | Alle Neune! | Beim Kegeln alle neun Kegel mit einem Wurf. | Zähler `kegeln_alle_neune` ≥ 1 |  |
| `ACH_KEGELKOENIG` | Kegelkönig | Beim Kegeln die Königswertung geschafft. | Zähler `kegeln_koenig` ≥ 1 |  |
| `ACH_SKAT` | Gut gereizt | Ein Skatspiel als Alleinspieler gewonnen. | Zähler `skat_gewonnen` ≥ 1 |  |
| `ACH_GRAND` | Grand mit Vieren | Einen Grand gewonnen. | Zähler `skat_grand` ≥ 1 |  |
| `ACH_SCHUETZENKOENIG` | Schützenkönig | Beim Schützenfest-Schießen König geworden. | Zähler `schuetzenkoenig` ≥ 1 |  |
| `ACH_DACKEL` | Bester Freund | Einen Dackel aus dem Tierheim adoptiert. | Zähler `dackel_adoptiert` ≥ 1 |  |
| `ACH_GASSI` | Gassi-Profi | 10 km mit dem Dackel Gassi gegangen. | Zähler `dackel_gassi_km` ≥ 10 |  |
| `ACH_HANDY` | Bildschirmzeit | Das Handy 50 Mal aufgemacht. | Zähler `handy_geoeffnet` ≥ 50 |  |
| `ACH_QUESTS_10` | Erledigt | 10 Quests abgeschlossen. | Zähler `quests` ≥ 10 |  |
| `ACH_BLITZER` | Lächeln bitte | Zum ersten Mal einen Verkehrsverstoß kassiert. | Zähler `verstoesse` ≥ 1 |  |
| `ACH_ALMAN_100` | Oberalman | Alman-Level 100 erreicht. | `almanLevel` ≥ 100 |  |
| `ACH_MILLION` | Steuerprüfung kommt | 1.000.000 € auf dem Konto. | `kontostand` ≥ 1000000 |  |
| `ACH_ZWERG` | Zwergenfreund | Den ersten Gartenzwerg befreit. | Zähler `gartenzwerge` ≥ 1 |  |
| `ACH_ZWERGE_25` | Zwergenbeauftragter | 25 Gartenzwerge befreit. | Zähler `gartenzwerge` ≥ 25 |  |
| `ACH_ZWERGE_50` | Zwergenkönig | Alle 50 Gartenzwerge befreit. | Zähler `gartenzwerge` ≥ 50 |  |
| `ACH_RENNEN` | Startnummer 1 | Die erste Medaille bei einem Rennen geholt. | Zähler `rennen_medaillen` ≥ 1 |  |
| `ACH_TRAKTOR` | Herr der Furchen | Den Großen Preis von Bayerndorf gewonnen. | Zähler `rennen_traktor_gold` ≥ 1 |  |
| `ACH_RENNEN_GOLD` | Vollgas-Alman | Gold in allen sechs Rennen. | Zähler `rennen_gold` ≥ 6 |  |
| `ACH_TUNING` | Nicht eingetragen | Das erste Tuningteil eingebaut. | Zähler `tuning_teile` ≥ 1 |  |
| `ACH_TUNING_VOLL` | Tiefer, breiter, lauter | Ein Auto komplett ausgebaut. | Zähler `tuning_voll` ≥ 1 |  |
| `ACH_CHEF` | Arbeitgeber des Monats | Den ersten Menschen eingestellt. | Zähler `personal_eingestellt` ≥ 1 |  |
| `ACH_BETRIEB` | Mittelstand | Alle Stellen in einem Unternehmen besetzt. | Zähler `firma_voll` ≥ 1 |  |
