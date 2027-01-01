# Sounds

Erzeugt mit ElevenLabs (Text-to-Sound v3). Dateien: `Assets/StreamingAssets/Sounds/<name>.ogg`.
Abgespielt über `Audio/Sfx.cs` (`Sfx.Play("name")`), Lautstärke über Optionen → Effekte.

| Name | Wann | Beschreibung |
|---|---|---|
| `ui_klick` | Knopf gedrückt (Maus, Enter) | Holz-Plopp |
| `ui_hover` | Maus über Knopf | leises Papier-Ticken |
| `meldung` | jede Meldung oben im HUD | zwei Marimba-Töne |
| `geld` | Kontostand steigt | Kasse mit Münzen |
| `bussgeld` | Verkehrsverstoß mit Bußgeld | Stempel plus trauriges Posaunen-Wah-Wah |
| `blitzer` | Blitzer löst aus | Kondensator-Pfeifen und Blitz |
| `quest_fertig` | Quest abgeschlossen | kurze Blaskapellen-Fanfare |
| `alman_aufstieg` | Alman-Level steigt | Akkordeon-Tusch |
| `motor` | Schleife, solange der Spieler fährt (Tonhöhe nach Tempo) | Kleinwagen im Leerlauf |
| `hupe` | Taste H im Auto | Doppel-Hupe |
| `tuer` | Ein- und Aussteigen | Autotür |
| `tanken` | Tanken | Zapfpistole |
| `reparatur` | TÖV-Plakette, Reparatur | Ratsche, Hammer, Ding |
| `schritte` | Schleife beim Laufen (schneller beim Sprinten) | Turnschuhe auf Pflaster |
| `vape` | Vape-Zug (V) | Ziehen und langes Ausatmen |
| `sirene` | Polizeikontrolle wird besetzt (in der Nähe) | Martinshorn |
| `telefon` | Anruf nach Quest-Abschluss | Klingelton |
| `crash` | Unfall mit dem Auto | Blech-Bonk |
| `casino_rad` | Glücksrad im Casino | Ratschen, wird langsamer |
| `karte` | Karte öffnen und schließen (M) | Papier rascheln |
| `krater` | Lautsprecher an Schradinus' E-Rollator, alle 25–50 s, wenn man in der Nähe ist | **Eigene Aufnahme von Christian**, liegt noch nicht bei (siehe unten) |

### Krater-Lautsprecher (Schradinus)

Den Originalton aus dem 9Live-Clip legen wir nicht ins Repo (Urheberrecht). Deine eigene Aufnahme kommt nach
`Assets/StreamingAssets/Sounds/krater.mp3` (`.ogg` oder `.wav` gehen auch). Willst du Abwechslung, leg zusätzlich
`krater_2.mp3` und `krater_3.mp3` daneben, dann wird zufällig gemischt. Ohne Datei bleibt der Lautsprecher stumm,
die gelbe „KRATER!“-Blase und der Chat-Spam kommen trotzdem. Pausen, Blasentext und Chat stehen in
`content.json` → `rollatorFahrten`.

Einen Effekt austauschen: Datei mit gleichem Namen ersetzen. Neue Effekte in `Sfx.Names` eintragen.

## Musik

Alle Dateien in `Assets/StreamingAssets/Musik/` laufen nacheinander in Schleife.
`stadtbummel`, `letzte_strassenbahn`, `rheinlicht` und `Orte/bass_im_sauerkraut` hat Christian selbst gemacht.
