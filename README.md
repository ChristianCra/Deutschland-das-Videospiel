# Deutschland - Meme World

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
| V | Zug von der Vape: 20 s schneller laufen, danach 30 s Pause (nur mit Vape im Inventar) |
| E | Sprechen, untersuchen, Dialog weiter |
| 1, 2, … | Antwort im Dialog wählen |
| P | Offene Bußgelder bezahlen |
| F5 / F9 | Schnellspeichern / Schnellladen |
| F8 | Fehler melden |
| Esc | Pausenmenü, im Menü zurück |
| E (am eigenen Auto) | Einsteigen, im Stand aussteigen |
| W / S | Gas / Bremse, im Stand rückwärts |
| A / D | Lenken |
| Leertaste | Handbremse |
| N | Autoradio an/aus |
| T | An der Tankstelle volltanken, beim TÖV Hauptuntersuchung |
| R | Pannenhilfe bei leerem Tank (80 €) |
| M | Stadtkarte |
| F | Fraktionsübersicht |
| B | Besitzübersicht (Immobilien, Unternehmen, Monatsabrechnung) |
| Charakterauswahl | Maus oder Pfeile blättern, 1–8 direkt wählen, Enter bestätigen, Esc zurück |
| Menüs | Maus, Pfeile/WASD und Enter, Gamepad Steuerkreuz/A/B |

## Was in Phase 1 drin ist

- **Charakterauswahl** mit 8 spielbaren Figuren. Jede gehört einer Fraktion an und startet mit eigenen Boni und Fraktionsruf (Daten in `world.json` → `playableCharacters`).
- **HUD** mit Kontostand, Alman-Level, Flensburg-Punkten, Bußgeldern, Ruf und Fraktionsruf, dazu Quest-Tracker und Meldungen.
- **NPCs und Dialoge**: Begrüßung, Smalltalk, Quest-Angebot mit Annehmen/Ablehnen, Hinweis bei fehlenden Voraussetzungen.
- **Datengetriebenes Quest-System**: Trigger, Voraussetzungen, Ziele der Reihe nach, Belohnungen und Folgequests kommen komplett aus `quests.json`.
- **Speichern/Laden** als JSON in `Application.persistentDataPath/spielstand.json`. Einmalig nutzbare Quest-Objekte behalten ihren Benutzungsstand.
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
- **Polizeiverfolgung** mit vier Stufen: Zweimal bei Rot gehen, Unfall oder Raserei rufen Oberwachtmeister Zollstock auf dem Damenfahrrad, wer es übertreibt, bekommt bis zu drei Streifenwagen. Wer lange genug außer Sicht bleibt, ist sie los. Wer gefasst wird, bekommt Papierkram und ein Bußgeld. Werte in `ordnung.json`.
- **Baustellen**: Nordring gesperrt („seit 2011“), A 0815 auf 60 km/h verengt.
- **Unfälle**: zufällig im KI-Verkehr oder durch den Spieler. Schuld hat, wer schneller war: Selbstbeteiligung 150 €, ohne Versicherung 1.500 €.
- **Tankstellen**: „Tanke am Rhein“ und „Autohof Zur Ewigen Baustelle“ mit schwankenden Spritpreisen.
- **A 0815** östlich der Stadt, mit unbegrenztem Abschnitt.
- Der Spielstand speichert jetzt auch die Garage (Version 2). Spielstände aus Phase 1 bekommen beim Laden das Startauto.

## Was in Phase 3 dazukommt: Flensburg, Bußgeld, Alman-Level, Führerschein, TÖV

- **Bußgeldkatalog** in `ordnung.json`: jeder Verstoß kostet Euro, ggf. Flensburg-Punkte, Fahrverbot und Alman-Level. Tempo nach Stufen, innerorts strenger als außerorts.
- **Flensburg**: Punkte werden nach Ablauf getilgt (1 Punkt nach 30 Minuten Spielzeit). Ab 4 Punkten kommt eine Ermahnung, ab 6 eine Verwarnung, bei 8 ist der Führerschein weg.
- **Führerschein**: Jede Figur startet mit Klasse B. Klasse C (LKW) und T (Traktor) gibt es bei der **Fahrschule Bremsweg** am Nordring: Theorieprüfung (5 Fragen, 1 Fehler erlaubt), dann Prüfungsfahrt im Fahrschulwagen. Ein Verstoß bei der Prüfung heißt durchgefallen.
- **Fahrverbot und Entzug**: Fahren geht technisch immer. Erwischt werden (Blitzer, Kontrolle, Unfall) kostet 1.500 € und 3 Punkte. Nach dem Entzug: Sperrfrist, MPU („Idiotentest“), dann Klasse B neu machen.
- **Fahreignungsseminar** bei der Fahrschule: 1 Punkt weniger, bis 5 Punkte.
- **Mahnungen**: Offene Bußgelder werden alle 5 Minuten angemahnt, nach der dritten Mahnung pfändet der Gerichtsvollzieher.
- **Alman-Level** mit Rängen (Lebenskünstler bis Oberalman). Hoch durch vorbildliches Fahren, pünktliches Zahlen, bestandene Prüfungen und TÖV. Runter durch Verstöße und Mahnungen. Ab Level 50 drückt die Polizei bei Mängeln ein Auge zu.
- **TÖV** (Prüfstelle West an der Westallee): mit dem eigenen Auto auf den Hof, [T] drücken. Hauptuntersuchung 140 €, Plakette für 24 Monate. Zu schlechter Zustand heißt Mängel, Reparatur vor Ort möglich. Das Startauto muss nach 2 Monaten hin. Überzogene Plaketten kosten bei der Polizeikontrolle (ab 2 Monaten 15 €, ab 8 Monaten 60 € und 1 Punkt).
- HUD zeigt Alman-Rang, Punktestufe und Führerschein, der Tacho zusätzlich TÖV und fehlende Fahrerlaubnis.
- Spielstand Version 3 mit Fahrerakte. Ältere Spielstände bekommen Klasse B und eine leere Akte.

## Was in Phase 4 dazukommt: Open-World-Bezirke

- **Karte 4 × 4 km** in `map.json`: neun Bezirke (Innenstadt, Altstadt, Regierungsviertel, Finanzviertel, Industriehafen, Bahnhofsviertel, Wohnviertel, Bayerndorf, Schanzendorf), dazwischen Umland mit Feldern, im Westen der Rhein.
- **Kachel-Streaming** (`WorldStreamer`): 16 × 16 Kacheln à 250 m. Um den Spieler sind 3 × 3 Kacheln voll geladen (Collider, Bäume, Container, Quest-Zonen), bis 3 Kacheln weit stehen die Häuser als zusammengefasstes Modell (LOD), dahinter wird entladen.
- **Bezirks-Generator** (`TileGenerator`): Häuser je Bezirk nach Stil (Raster, Größe, Höhe, Farben, Dichte). Gleicher Seed = gleiche Stadt. Straßen, Wahrzeichen, Rhein und die handgebaute Prototyp-Ecke bleiben frei.
- **24 Wahrzeichen** aus Grundformen, darunter Dom, Rheinpromenade und Karneval (Altstadt), Hafenbecken, Kräne, Stahlwerk und Logistikzentrum (Industriehafen), Hauptbahnhof mit Gleisen (Bahnhofsviertel), dazu Bundestag-Parodie, Fernsehturm, Bankenplatz, Stadion, Brauerei, Burg und Skisprungschanze. Viele haben Quest-Zonen (`hauptbahnhof`, `stadion`, `regionalbahnhof`, …).
- **Straßennetz** erweitert: Altstadtring, Rheinbrücke, Regierungsallee, Bankenallee, Nordring, Hafenzubringer und Kaistraße, Bahnhofstraße, Wohnallee, A 0815 bis zum Stadion, Landstraßen nach Bayerndorf und Schanzendorf. Drei neue Ampeln, zwei neue Blitzer, eine neue Kontrolle am Bahnhof.
- **Bezirkswechsel** zeigt eine Einblendung und meldet die Bezirks-ID an die Quests (`reach_area` auf `industriehafen`, `finanzviertel` usw. funktioniert jetzt).
- **Stadtkarte** auf M mit Bezirken, Rhein, Straßen, Wahrzeichen und Spielerposition.
- KI-Verkehr entsteht im Umkreis von 450 m um den Spieler und wird außer Sicht nachgezogen (14 Autos).
- Handgebaute Kacheln: Eine Szene `Kachel_{x}_{z}` in den Build Settings wird beim vollen Laden der Kachel additiv geladen.

## Was in Phase 5 dazukommt: Charaktere, Missionen, Fraktionen

- **`content.json`**: wo Figuren, Quest-Zonen und Quest-Objekte in der offenen Welt stehen. Der `ContentSpawner` baut sie beim Start, der Bezirks-Generator lässt dort Platz.
- **Alle 34 Quests sind spielbar**, verteilt über die Bezirke: Kaffeekrieg an der Weststraße, Tech-Viertel und Rechenzentrum im Finanzviertel, Chez Reboot in der Altstadt, Bürgeramt und Archiv im Regierungsviertel, Stahlwerk und Kai im Hafen, Hauptbahnhof und Stellwerk, Stadion und Sportplatz Bayerndorf.
- **Der Knaller**, Casino-Entertainer und Streamer, im neuen **Casino Goldene Kugel** (Bahnhofsviertel) mit drei Quests: Die Knaller-Show, Stromausfall im Casino, Das Charity-Turnier (Titel „Ehrenknaller“).
- **Glücksrad** im Casino: 20 € Einsatz, Spielgeld, mit Jackpot und Pausenbrot als Trostpreis.
- **35 Figuren in der Welt**, auch die Politik-Satire im Regierungsviertel, König Maggus in Bayerndorf, Bruder Martin am Dom und Statisten (Kundschaft, Casino-Gäste, Stahlarbeiter).
- **Fraktionsränge** (Unbekannt, Bekanntes Gesicht, Stammgast, Vertrauter, Ehrenmitglied bzw. der Endtitel der Fraktion). Pro Rang gibt es 10 % mehr Geld für Quests dieser Fraktion.
- **Fraktionsvorteile**: Polizei (Bußgeldrabatt, Kulanz bei Kontrollen), Bürokratie (TÖV billiger), Industrie (Werksrabatt beim Tanken), Internet-Legenden und Fußball (mehr Ruf pro Quest), Casino (bessere Chancen am Glücksrad).
- **Rivalen**: Ruf bei der Polizei kostet Ruf beim Fußball und umgekehrt, ebenso Bürokratie und Internet-Legenden.
- **Quest-Tracker zeigt die Richtung** zum aktuellen Ziel („420 m Nordost“).
- **Fraktionsübersicht** auf F mit Ruf, Rang, Vorteilen und Rivalen.

## Was in Phase 6 dazukommt: Wirtschaft, Unternehmen, Immobilien, passive Einnahmen

- **`wirtschaft.json`**: 8 Immobilien und 9 Unternehmen in der ganzen Stadt, jeweils als Gebäude mit Makler-Schild (blau = Immobilie, gelb = Unternehmen). [E] am Schild zeigt Preis und Ertrag und bietet Kaufen, Verkaufen und Ausbauen an.
- **Immobilien**: von der Einzimmerwohnung am Bahnhof (8.000 €) bis zum Penthouse im Finanzviertel (150.000 €, ab 25 Ruf bei der Industrie). Miete minus Nebenkosten jeden Monat, der Marktwert steigt langsam. Manchmal fällt die Miete aus (Mietnomaden). Verkauf zum Marktwert minus 10 % Maklerprovision.
- **Unternehmen**: Döner-Imbiss, Späti, Waschanlage an der A 0815, Taxi-Zentrale, Biergarten, Kleinanzeigen-Lager. Dazu drei, die Quests freischalten: Kaffee-Kartell-Filiale (Kaffeekrieg), Restaurant Zur goldenen Currywurst (Das Alman-Menü), Casino-VIP-Lounge (Das Turnier). Alle brauchen einen **Gewerbeschein**: aus der Quest „Antrag genehmigt“ oder für 300 € am Gewerbeamt-Schalter im Bürgeramt.
- **Ausbauten** wie Leuchtreklame, Lieferdienst-App, Siebträger, Sternekoch oder monatlicher Knaller-Auftritt: mehr Umsatz, etwas mehr laufende Kosten.
- **Monatsabrechnung** jeden Spielmonat (10 Minuten): Miete, Umsatz mit zufälligen Ereignissen (Influencer-Hype, Baustelle vor der Tür, Grillwetter, Bahnstreik, Hygienekontrolle, Betriebsprüfung ...), 25 % an das Finanzamt, 18 € Rundfunkbeitrag. Unternehmen bringen jeden Monat etwas Fraktionsruf.
- **Passive Einnahmen**: Dividende für die Firmenanteile aus „Die Übernahme“, Zinsen auf den Kontostand nach der Freischaltung „passives_einkommen“.
- **Besitzübersicht** auf B mit Vermögen, geschätztem Monatsgewinn und der letzten Abrechnung.
- Spielstand Version 4 mit Besitz. Ältere Spielstände starten ohne Besitz.

## Eigenes Zuhause

- **Einziehen**: Jede gekaufte Wohnung oder jedes Haus (außer der Lagerhalle) hat eine **Haustür** neben dem Makler-Schild. Solange du nicht selbst drin wohnst, wohnt dort ein Mieter (Herr Krawutschke, Familie Schulte-Brömmelkamp, Vereinsvorstand Horst ...). Klingeln, „Selbst einziehen“, und schon bist du drin. Die Miete fällt dann weg, die Nebenkosten bleiben (steht so auch in der Monatsabrechnung). Billigster Einstieg: Schrebergarten Parzelle 12 für 3.000 €, Wohnen in der Laube ist laut Satzung natürlich verboten.
- **Innenraum** mit niedriger Vorderwand, damit die Kamera reinschaut. Fünf Grundrisse: Einzimmer, Altbau, Haus mit Garten, Penthouse, Gartenlaube. Beim Einzug liegen da nur Isomatte, Campingstuhl und unbeschriftete Umzugskartons.
- **Einrichten**: [E] an einem Stellplatz (Bett, Sitzplatz, Tisch, Schrank, Deko, Garten) öffnet den Möbelkatalog. 25 Möbel von Klappsofa vom Sperrmüll über Schrankwand Eiche rustikal, Kuckucksuhr, Röhrender Hirsch und Röhrenfernseher bis zu Gartenzwerg-Armee, Jägerzaun und Grillstation „Wurstkönig 3000“. Austauschen, ins Lager räumen oder bei Kleinanzeigen verkaufen („Was letzte Preis?“, 40 % vom Kaufpreis). Spießige Möbel geben beim ersten Kauf Alman-Level.
- **Gemütlichkeit**: Summe aller Möbel, Stufen von „Wie im Rohbau“ bis „Eiche-rustikal-Olymp“.
- **Schlafen** am Bett: ab 20 Uhr bis 7 Uhr morgens, tagsüber ein Nickerchen von 2 Stunden. Die Zeit wird vorgespult (Monatsabrechnung, Mahnungen und Fahrzeugkosten laufen mit), nach einer ganzen Nacht wird automatisch gespeichert und es gibt je nach Gemütlichkeit einen Buff: „Rücken“ (langsamer), „Ausgeschlafen“ oder „Wie ein Baby geschlafen“.
- **Leitz-Ordner** „Wichtige Unterlagen“ neben der Tür: Abheften = speichern (Schnellspeicher oder Platz 1 bis 3), Überblick über Gemütlichkeit und Lager, Ausziehen.
- Umzug: Die Möbel aus dem alten Zuhause wandern ins Lager und lassen sich im neuen wieder aufstellen. Wird das Zuhause verkauft, landen sie ebenfalls im Lager. Wer drinnen speichert, steht nach dem Laden vor der Haustür.
- Daten in **`wohnen.json`**, eigene Möbelmodelle über grafik.json mit der ID `moebel_<id>` (sonst Platzhalter aus Grundformen).

## Menüs (vor Phase 7)

- **Hauptmenü** beim Start, über der Stadt: Fortsetzen (letzter Spielstand), Neues Spiel, Spiel laden, Optionen, Credits, Beenden.
- **Charakterauswahl** mit Maus und Tastatur, Porträtfläche in der Figurenfarbe, Zurück ins Hauptmenü.
- **Pausenmenü** auf Esc: die Zeit steht. Weiterspielen, Speichern, Laden, Optionen, Hauptmenü, Beenden (die letzten beiden fragen nach).
- **Speicherplätze**: Schnellspeicher (F5/F9, wie bisher `spielstand.json`), drei freie Plätze und ein automatischer Spielstand alle 5 Minuten Spielzeit (`GameManager.autosaveSeconds`). Die Liste zeigt Figur, Kontostand, Spielzeit und Datum.
- **Optionen** (in den PlayerPrefs, unabhängig vom Spielstand): Lautstärken, Qualitätsstufe, Vollbild, Auflösung, VSync, Bildratenbegrenzung, Sichtweite, Schatten, Nachbearbeitung, Kameraabstand, Tastenhinweise im HUD (gehen nach fünf Minuten Spielzeit einmal von selbst aus), Tastenbelegung zum Nachlesen.
- **Credits** laufen durch und kommen aus `StreamingAssets/Data/credits.txt` (`#` und `##` sind Überschriften).
- Alte Szenen bekommen Menü und EventSystem beim Start automatisch. Neu bauen schadet trotzdem nicht.

## Grafik (vor Phase 7)

Einheitlicher, stilisierter Low-Poly-Look, komplett im Code gebaut. Nach dem Update einmal **Deutschland → Prototyp-Szene bauen**, damit Gehwege, Wasser, Nachbearbeitung und die Material-Vorlagen in der Szene landen. Mehr in [Docs/Grafik.md](Docs/Grafik.md).

- **Häuser mit Fassaden**: Fensterraster je Bezirk (Altbau, Büro-Glas, Platte, Amt, Lagerhalle, Bauernhaus), halb heruntergelassene Rollläden, Flachdächer mit Brüstung und Aufbauten, Satteldächer mit Schornstein in Altstadt und Dörfern. Steuerbar über `fassade`, `dach`, `dachFarben` in `map.json → styles`.
- **Straßenraum**: Gehwege innerorts, Straßenlaternen, Bänke und Mülleimer, Leitpfosten an Landstraße und Autobahn.
- **Bäume**: Laub- und Nadelbäume aus Low-Poly-Formen, Anteil Nadelbäume je Stil.
- **Rhein** glänzt und fließt nach Norden.
- **Tag und Nacht**: Ein Spieltag dauert 24 Minuten. Sonne, Mond, Himmel, Umgebungslicht und Nebel aus `grafik.json`. Nachts leuchten Fenster, Laternen, Scheinwerfer und Rücklichter. Uhrzeit im HUD.
- **Nachbearbeitung**: Bloom, Farbkorrektur, Vignette (eingebaute Render-Pipeline), in den Optionen abschaltbar.
- **Asset-Pakete (CC0)**: Modelle nach `Assets/Resources/Modelle/` legen und in `grafik.json → modelle` eintragen, dann ersetzen sie Bäume, Laternen, Bänke, Mülleimer, Leitpfosten, Container oder Fahrzeuge. Menü **Deutschland → Modelle aus Asset-Paketen prüfen** zeigt, was gefunden wird. Aktive Pakete erscheinen in den Credits.

## Mr. Geils Fjord Mastang und die Vape

- **Story-Mission „Geklaut, aber geil“** bei Mr. Geil im Tech-Viertel (jetzt seine erste Quest): Sein Fjord Mastang (blau, weiße Rennstreifen) wurde geklaut. Im Hafen suchen, mit E sicherstellen, beim TÖV reparieren lassen, an der Tankstelle volltanken und zurück zu Mr. Geil. Bis zur Rückgabe steht das Auto als Leihgabe in deiner Garage, ohne Versicherung und Wartung. Danach parkt es vor dem Tech-Bunker.
- Quest-Autos stehen in `traffic.json → parkedVehicles` mit `"mode": "quest"`. Sie melden `gefunden:<id>`, `repariert:<id>` (Plakette beim TÖV) und `vollgetankt:<id>`, die man in `quests.json` als `interact`-Ziele nutzt. Details in [Docs/Datenformat.md](Docs/Datenformat.md).
- **Vape**: Gratisprobe am Vape-Automaten neben der Tankstelle am Rhein. Taste V gibt einen Zug: 20 Sekunden schneller laufen (Buff `vape_zug` in `world.json`), eine Dampfwolke und einen Spruch. Danach 30 Sekunden Pause.
- Der Name ist erfunden, damit keine fremde Marke im Spiel steckt.

## Dialoge und Stimmen

- Antworten im Dialog sind **klickbare Felder** über dem Dialogfenster. Zahlentasten gehen weiter. Ein Klick ins Fenster blättert weiter, genau wie E, Leertaste oder Enter.
- **Stimmen**: Jede NPC-Zeile sucht eine MP3 unter `Assets/StreamingAssets/Stimmen/<figur>/<zeile>.mp3`, z. B. `mr_geil/greeting_1.mp3`. Fehlt die Datei, bleibt die Zeile stumm. Die Spielfigur spricht nicht.
- Die Liste aller Zeilen mit Dateinamen steht in [Docs/Sprachzeilen.md](Docs/Sprachzeilen.md) (auch als `.csv` für Excel). Nach Textänderungen neu erzeugen: **Deutschland → Sprachzeilen-Liste erzeugen** oder `python Tools/sprachzeilen.py`. Schon vorhandene MP3s bekommen dort einen Haken.
- Lautstärke der Stimmen: **Optionen → Stimmen**.

## Tutorial

Nach **Neues Spiel** führt eine Comic-Karte links durch die ersten Schritte: laufen, mit jemandem reden, Quest annehmen, Karte öffnen, ins Auto steigen, fahren, speichern. Die nächste Aufgabe kommt, sobald die aktuelle erledigt ist. **Überspringen** beendet es, in den Optionen lässt es sich ganz abschalten (`UI/Tutorial.cs`).

## Figuren und Animationen

Eigene Modelle nach `Assets/Resources/Figuren/<id>.fbx` legen, dann ersetzen sie die Kapseln. Mit Animator setzt das Spiel `Tempo`, `Sprint`, `Redet` und `Vape`, eine Vorlage gibt es im Menü **Deutschland → Animator-Vorlage für Figuren**. Ohne Modell wackeln die Kapseln im Comic-Stil. Anleitung: `Docs/Figuren.md`.

## Bahn

An vier Bahnhöfen (Hauptbahnhof, Altstadt, Regionalbahnhof, Dorfbahnhof) steht ein roter Fahrkartenautomat der Deutschen Bummelbahn. Zu Fuß mit **E**: Ziel wählen, der Preis richtet sich nach der Entfernung. Jede Fahrt würfelt: pünktlich, verspätet (mit Grund von der Anzeigetafel), Zugausfall (25 % zurück) oder Schienenersatzverkehr. Jede Fahrt bringt +1 Ruf bei der Bahn. Quests können auf `bahnfahrt`, `bahnfahrt:<ziel>` und `bahnausfall` warten. Daten: `traffic.json → bahn`.

## Fehler melden

**Optionen → Fehler melden** oder **F8** (auch mitten im Spiel). Zuerst entsteht ein Bildschirmfoto ohne Menü, dann ein Formular: Art des Fehlers, Beschreibung, Bildschirmfoto und Spielstand an/aus.

- **Bericht speichern** legt einen Ordner unter `<persistentDataPath>/Fehlerberichte/<Datum_Uhrzeit>/` an: `bericht.txt` (Beschreibung, Ort, Figur, aktive Quests, System), `konsole.txt` (letzte 300 Konsolenzeilen mit Stacktraces), `bildschirm.png` und der neueste Spielstand.
- **Auf GitHub melden** speichert genauso und öffnet ein vorausgefülltes Issue im Repo (`UI/BugReporter.cs → IssueUrl`), dazu den Ordner, damit man das Bild hineinziehen kann.
- Während man tippt, lösen Tasten keine Spielaktionen aus. Esc verlässt erst das Textfeld, das Getippte bleibt.

## Sound

- **Soundeffekte** (mit ElevenLabs erzeugt) für Knöpfe, Meldungen, Geld, Bußgeld, Blitzer, Quest-Abschluss, Alman-Level, Motor (Tonhöhe nach Tempo), Hupe (H), Türen, Tanken, TÖV, Schritte, Vape, Sirene, Anrufe, Unfälle, Glücksrad und Karte. Liste: `Docs/Sounds.md`, Dateien unter `Assets/StreamingAssets/Sounds/`.
- **Autoradio** (N im Auto): „Dose Live“ mit Schradinus und Monti. Zwischen den Beiträgen läuft die Musik, beim Reden wird sie leiser. Texte und Musikpause in `radio.json`, Aufnahmen unter `Stimmen/<figur>/radio_<nr>.mp3`. Anruf und Lied liegen nur lokal in `Stimmen/radio_lokal/` (nicht im Repo); fehlen sie, fällt die Sendung aus.
- **Musik**: Dateien in `Assets/StreamingAssets/Musik/` laufen nacheinander in Schleife.
- Lautstärken für Musik, Effekte und Stimmen in den Optionen.

## Oberfläche

Comic-Stil (`UI/UiStyle.cs`): helle Papier-Karten mit dicken Tinten-Umrissen und hartem Schlagschatten, Schrift wie von Hand geschrieben, Überschriften in Comic-Lettern, Symbole mit Umriss und Rasterpunkte auf dunklen Hintergründen. Alle Formen entstehen beim Start im Code.

- **HUD**: oben links Ressourcen als kleine Pillen mit Symbol (Geld, Alman-Level, Ruf, Flensburg-Punkte und Bußgelder nur wenn nötig, Uhrzeit), darunter Figur, Fraktion und Führerschein. Oben Mitte Balken: im Auto grünes Schild für den Zustand und blauer Tank, zu Fuß ein gelber Balken für Espresso, Vape und Co. Oben rechts die Quest-Karte. Unten links die Tasten als Tastenkappen, unten rechts der Tacho mit Tempolimit-Schild.
- **Knöpfe mit Tiefe**: Unter jeder Knopf-Fläche liegt eine dunklere Kante. Mit der Maus drüber hebt sich die Fläche gerade an, beim Klick (oder Enter) drückt sie sich auf die Kante.
- **Menüs, Dialoge, Karte, Fraktionen, Besitz** nutzen dieselben Karten, Knöpfe und Farben. Schwarz-Rot-Gold bleibt als kleiner Akzent.
- **Schriften**: `Assets/Resources/Grafik/Schrift.ttf` ist Patrick Hand (Handschrift, gut lesbar), `Titel.ttf` ist Bangers (Comic-Lettern für Überschriften und Tacho). Beide stehen unter der SIL Open Font License, Lizenztext in `Schriften-OFL.txt`. Andere Schrift: Datei gleichen Namens ersetzen.

## Alltag: Wetter, Jahreszeiten, Feste, Mülltrennung, Nachbarn

- **Kalender**: Jeder Spieltag hat Wochentag und Datum, ein Monat dauert 2 Spieltage (`alltag.json` → `kalender`). Neue Partien starten im Mai. Datum, Wetter und Temperatur stehen oben rechts unter der Quest-Karte.
- **Tagesabläufe**: `tagesablauf.json` legt pro Figur Uhrzeit und Ort fest. In Sichtweite gehen sie zu Fuß, sonst werden sie umgesetzt. Mit `zuhause` sind sie im Haus, `x`/`z` ist dann die Tür zum Klingeln. Wer auf ein Questgespräch wartet, bleibt stehen. Ohne Eintrag bleibt die Figur an ihrem Platz.
- **Wetter nach Jahreszeit**: Sonne, Hitzewelle, Wolken, Niesel, Regen, Gewitter (Blitze), Nebel (kurze Sicht) und Schnee. Regen und Schnee fallen als Partikel um den Spieler, Wolken dämpfen das Licht. Bei Frost nach Regen oder Schnee gibt es **Glatteis**: längere Bremswege, schwammige Lenkung, das Auto zieht zur Seite. Regen und Schnee machen die Straße schon etwas rutschig.
- **Weihnachtsmarkt** in der Altstadt am Ring (nur im Dezember, 11–22 Uhr): Glühwein, Feuerzangenbowle, Bratwurst, Reibekuchen, gebrannte Mandeln, Kinderpunsch, Räuchermännchen, Schwibbogen. Buden stehen nur in der Saison.
- **Sommerfest** am Südring (Juni bis August, 12–22 Uhr, fällt bei Gewitter aus): Bierwagen, Kuchenbuffet vom Turnverein und ein Grill. **Grillen**: Wurst auflegen, nach etwa 6 Sekunden mit [E] wenden. Zu früh roh, zu spät verkohlt. Einen Kugelgrill gibt es auch im Vorgarten an der Südallee 7.
- **Mülltrennung**: Unterwegs liegt Müll herum (Pizzakarton, Joghurtbecher, Kassenbon, kaputtes Trinkglas ...). [E] hebt auf (bis zu 5 Teile), an den Wertstoffinseln an der Südallee und in der Wohnstraße wählt man an der Tonne, was rein soll. Richtig = Alman +1, falsch und gesehen = 35 € Verwarngeld, Alman −2 und ein Zettel im Treppenhaus. Nach jedem Wurf steht da, wo es wirklich hingehört.
- **Nachbarn**: Mittagsruhe (werktags 13–15 Uhr), Nachtruhe (22–7 Uhr), Sonntagsruhe. Wer dann hupt (H), Rasen mäht, Altglas einwirft oder grillt, bekommt oft einen Zettel. Beschwerden eskalieren: Hausverwaltung, Ordnungsamt (55 €), Anwaltsschreiben (250 €), Hausversammlung (500 €). Am **Schwarzen Brett** der Südallee 7 liest man die Zettel und kann für 15 € Kuchen backen (2 Beschwerden weniger). Rasenmähen außerhalb der Ruhezeit gibt Alman +2. Im Industriehafen stört sich niemand.
- Spielstand: neues Feld `alltag`, keine Versionsänderung. Ältere Stände starten mit frischem Kalender.

## Alltag: Minispiele, Handy, Dackel, Erfolge

- **Kegeln** im Kegelkeller „Alle Neune“ an der Weststraße (3 €): 5 Würfe in die Vollen. Erst zielen, dann Kraft, jeweils mit Leertaste stoppen. Ab 30 Holz gibt es Geld, ab 38 den Titel Kegelkönig.
- **Skat** am Stammtisch daneben mit Heinz und Günther (2 € Einsatz pro Spiel): Spiel ansagen (Kreuz, Pik, Herz, Karo, Grand) oder passen. Gereizt wird nicht, der Skat wird automatisch gedrückt, sonst echte Regeln: Bedienpflicht, Buben-Trümpfe, 61 Augen, Spitzen, Schneider. Abgerechnet wird mit 10 Cent pro Punkt.
- **Schützenfest-Schießen** an der Schießbude am Festplatz Bayerndorf (5 €): 10 Scheiben, die schrumpfen, mit der Maus treffen. Ab 80 Ringen Schützenkönig.
- Minispiele schließt man mit der Rücktaste oder „Aufhören“.
- **Handy** auf **Tab**: Meme-Feed (füllt sich von selbst und reagiert auf Quests, Blitzer, alle Neune, Nachbarn ...), Quests, Konto, Wetter mit Ruhezeiten und Festen, Zettel der Hausgemeinschaft, Erfolge.
- **Dackel** aus dem Tierheim „Wuff & Weg“ an der Südallee (120 € Schutzgebühr, 10 € Hundesteuer im Monat): Name aussuchen, er läuft hinterher, fährt im Auto mit, bringt ab und zu Müll zum Trennen. Braucht Gassi (zu Fuß gehen) und Futter (Tierheim), sonst bellt er, auch in der Ruhezeit. **G** ruft und streichelt. Eigenes Modell: `Assets/Resources/Figuren/dackel` (mit Animator bekommt es `Tempo`).
- **Erfolge**: 27 Stück, von „Formular A ausgefüllt“ und „Pünktlicher Zug gesehen“ bis „Grand mit Vieren“. Liste mit Steam-API-Namen und Anleitung für Steamworks: `Docs/Erfolge.md`.

## Koop

Bis zu vier Leute laufen und fahren zusammen durch die Stadt: Hauptmenü oder Pause → **Koop**. Einer öffnet ein Spiel und bekommt einen Code, die anderen tippen ihn ein. Im selben WLAN geht es auch ohne Internet mit der Adresse des Gastgebers, mit Steam zusätzlich über die Freundesliste.

- **Jeder behält seinen Spielstand.** Geld, Quests, Firmen, Verkehr und Passanten laufen bei jedem für sich. Gemeinsam sind Uhr und Wetter, die bestimmt der Gastgeber.
- **E** an einem Auto mit Mitspieler: mitfahren. Im Koop-Menü kann man zu einem Mitspieler reisen. Auf der Karte sind sie blaue Pfeile.
- In der Pause läuft die Zeit weiter, solange Koop an ist.
- Geparkte Autos der anderen sieht man noch nicht, nur gefahrene.
- **Code**: `Assets/Scripts/Koop/`. `KoopPaket` ist das Format. Wer es ändert, zählt `Version` hoch, dann bekommen Spieler mit alter Version eine klare Meldung.
- **Koop-Server**: `Server/koop_server.py` reicht die Pakete weiter und läuft auf `games.vennovations.de`, UDP-Port 27028, im Ordner `~/koop-server`. Er speichert nichts. Die IP-Adresse kennt er nur, solange jemand verbunden ist, das gehört in die Datenschutzangaben. Starten: `docker compose up -d`, testen: `python Server/koop_server.py --test`. Die Adresse im Spiel steht in `CodeNetz.cs`.

## Steam

Alles für die Steam-Beta liegt in [`Docs/Steam/`](Docs/Steam/). Anfangen mit der [Launch-Checkliste](Docs/Steam/LAUNCH-CHECKLISTE.md).

- **Steamworks.NET** ist als Paket eingebettet (`Packages/com.rlabrecque.steamworks.net`). `SteamManager` startet Steam beim Spielstart und schickt freigeschaltete Erfolge. Ohne Steam läuft das Spiel normal.
- **App-ID** steht in `Assets/Scripts/Steam/SteamKonfig.cs` und ist bis zur echten App die 480 (Valves Testspiel). Umstellen mit `python Tools/steam_ids.py <AppID> <DepotID>`.
- **Build**: Deutschland → Steam → Windows-Build (Beta), oder `Tools\build_windows.bat`. Ergebnis in `Builds/Windows/`.
- **Upload**: `Tools\steam_upload.bat <Steam-Login>` lädt per SteamPipe hoch und setzt den Build auf den Branch `beta`.

## itch.io

`Tools\itch_build.bat` baut die Version ohne Steam und packt sie als zip. Ablauf, Einstellungen und Seitentext: [`Docs/Itch/Release.md`](Docs/Itch/Release.md).

## Projektstruktur

```
Assets/
  Editor/PrototypeSceneBuilder.cs   Menü "Deutschland": Szene bauen, Daten prüfen, Spielstand löschen
  Editor/SteamBuild.cs              Menü "Deutschland → Steam": Windows-Build für Steam
  Scripts/
    Core/       GameManager, GameEvents (Event-Bus), InputReader
    Data/       Datenklassen + GameDatabase (lädt die JSON-Dateien)
    Stats/      PlayerStats, Inventory
    Quests/     QuestManager (reines C#, ohne MonoBehaviour)
    Factions/   FactionSystem (Ränge, Vorteile, Rivalen)
    Economy/    Wirtschaft (Kauf, Verkauf, Monatsabrechnung), BesitzSchild, GewerbeamtSchalter, WirtschaftSpawner
    Wohnen/     Zuhause (Einziehen, Möbel, Gemütlichkeit), ZuhauseWelt (Haustüren, Innenraum, Schlafen), Haustuer, InnenTuer, MoebelPlatz, Leitzordner
    Law/        Bussgeldstelle (Katalog, Punkte, Führerschein, Mahnungen), DriverRecord, Fahrschule, Pruefungsfahrt, Quiz, ToevStation
    Traffic/    RoadGraph, TrafficManager, TrafficCar (KI), TrafficLight, SpeedCamera, PoliceCheck, ConstructionSite, GasStation
    Vehicles/   Vehicle (Fahrphysik), VehicleFactory, Garage
    Dialogue/   DialogueManager
    Npcs/       NPC
    Player/     PlayerController, PlayerInteractor, PlayerDriver, TopDownCamera
    World/      Interactable, WorldInteractable, AreaTrigger, RedLightZone, NameTag, WorldStreamer, TileGenerator, DistrictTracker, ContentSpawner, CasinoWheel, QuestLocator,
                CityMesher, LowPoly, FacadeTextures, WorldMaterials, DayNightCycle, PostEffects, WaterSurface, AssetPacks (Grafik)
    Save/       SaveSystem
    Steam/      SteamManager (Steamworks, Erfolge), SteamKonfig (App-ID)
    UI/         HUD, CharacterSelectScreen, MapScreen, FactionScreen, BesitzScreen, UIFactory, MenuSystem, MenuKit
  Resources/Grafik/                 PostFX.shader, Material-Vorlagen (vom Szenen-Builder)
  StreamingAssets/Data/
    characters.json   Figuren (Questgeber, Meme-NPCs, Politik-Satire, historische Figuren)
    quests.json       34 Quests (31 aus Missions.md, 3 vom Knaller)
    world.json        Startwerte, spielbare Figuren, Fraktionen, Bezirke, Fahrzeuge, Items, Buffs
    traffic.json      Straßengraph, Ampeln, Blitzer, Kontrollen, Baustellen, Tankstellen, Spritpreise
    ordnung.json      Bußgeldkatalog, Flensburg, Führerschein, Theorie- und MPU-Fragen, Alman-Ränge, TÖV
    map.json          Karte: Kacheln, Streaming, Bezirke, Bau-Stile, Rhein, Wahrzeichen
    content.json      Figuren, Quest-Zonen und Quest-Objekte in der Welt
    wirtschaft.json   Immobilien, Unternehmen, Ausbauten, Ereignisse, Steuern, Dividenden, Zinsen
    wohnen.json       Bewohnbare Immobilien, Grundrisse, Möbel, Gemütlichkeit, Schlafen
    radio.json        Sendungen im Autoradio
    tagesablauf.json  Tagesabläufe der Figuren: Uhrzeit, Ort, zu Hause
Docs/Datenformat.md   Felder und erlaubte Werte der JSON-Dateien
```

## Neue Quest hinzufügen

1. Quest in `quests.json` eintragen (Format siehe `Docs/Datenformat.md`).
2. Quest-ID beim Questgeber in `characters.json` unter `questIds` ergänzen.
3. In `content.json` Questgeber (`npcs`), Zonen (`areas`) und Objekte (`objects`) platzieren. Objekte bekommen `questId`, damit sie nur während der Quest benutzbar sind.
4. `"prototype": true` setzen, damit sie angeboten wird. **Deutschland → Daten prüfen** meldet, wenn ein Ziel nirgends in der Welt steht.

## Inhaltliche Leitplanken

- Reale Politiker nur als Satire mit fiktiven Namen.
- Keine realen Privatpersonen als Zielscheibe. Der Drachenlord in Schanzendorf ist abgesprochen: Der Spieler hilft ihm nur, echter Name und echter Ort kommen nicht vor. Der „Köthener Clan“ ist nicht übernommen.
- „Mr. Burns“ heißt **Herr von Eierkopf** (Eierkopf Tower), damit keine fremde Marke im Spiel steckt.
- Das Kapitel 1933–45 ist nicht Teil des Prototyps.

## Bekannte Grenzen

- `GameDatabase` liest Dateien mit `File.ReadAllText`. Für Android/WebGL muss das auf `UnityWebRequest` umgestellt werden.
- Figuren sind noch Kapseln, Wahrzeichen und kaufbare Gebäude noch einfache Quader.
- Musik und Soundeffekte fehlen noch, die Lautstärkeregler für Musik und Effekte sind schon da.
- Tasten lassen sich noch nicht neu belegen.
- Die KI überholt nicht und wendet in Sackgassen auf der Stelle. Hängt ein KI-Auto 40 Sekunden fest, wird es woanders neu eingesetzt.
- Wer nach einem Unfall schuld ist, entscheidet grob die Geschwindigkeit.
- Probezeit für Fahranfänger und Bewährungsauflagen gibt es noch nicht.
- Das Fahren ohne Führerschein fällt nur bei Blitzer, Kontrolle oder Unfall auf.
- Die Stadt ist flach, Häuser sind Quader. Straßen sind gerade Abschnitte zwischen Knoten, Kreuzungen ohne eigene Fläche.
- Figuren stehen fest an ihrem Platz und haben keinen Tagesablauf.
- Unternehmen laufen von selbst. Personal, Öffnungszeiten und Preise kann man noch nicht einstellen.

## Roadmap

Phase 1: Charaktersteuerung, Speichern, NPCs, Dialoge. Phase 2: Fahrzeuge, Verkehr, Tankstellen. Phase 3: Flensburg, Bußgeld, Alman-Level, Führerschein (plus TÖV). Phase 4: Open-World-Bezirke mit Kachel-Streaming. Phase 5: Charaktere, Missionen, Fraktionen (plus Der Knaller). Phase 6: Wirtschaft, Unternehmen, Immobilien, passive Einnahmen. Danach laut Design-Dokument: Phase 7, Steam Alpha.
