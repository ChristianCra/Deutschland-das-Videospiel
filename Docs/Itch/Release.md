# Release auf itch.io

Stand der itch.io-Regeln: 1. Januar 2027. Seitentext: [Seitentext.md](Seitentext.md). Bilder: `Itch/grafiken/`.

## Was der itch.io-Build anders macht

- Steam startet nicht, `steam_api64.dll` fliegt raus.
- Das Autoradio ist komplett dabei, auch der Hörer-Anruf und „Cantina Band“ aus `Stimmen/radio_lokal`. Christian hat die Rechte laut eigener Angabe geklärt (1. Januar 2027). Der Ordner liegt nur auf Christians PC und kommt nicht ins öffentliche Repo. Fehlt dort etwas, warnt der Build.
- Anruf und Lied weglassen: in `SteamBuild.Itch.cs` `ItchMitRadioLokal` auf `false` setzen und neu bauen. Dann auch beide Einträge in `credits.txt` löschen.
- F8 führt nicht zu GitHub. „Auf itch.io melden“ kopiert den Bericht und öffnet die Spielseite. Ohne Adresse in `Itch/seite.txt` bleibt nur „Bericht speichern“.
- Spielstände liegen unter `AppData\LocalLow\Deutschland Meme World\`. Der Name ist ab dem ersten Release fest (`ItchFirma` in `SteamBuild.Itch.cs`). Spielstände aus dem Editor oder dem bisherigen Build tauchen dort nicht auf.

## Ablauf

1. **Seite ausfüllen** (Christian): [ultron-2401.itch.io/deutschland-meme-world](https://ultron-2401.itch.io/deutschland-meme-world) ist angelegt. Werte aus der Tabelle unten eintragen, als **Draft** lassen.
2. **Adresse**: steht in `Itch/seite.txt`. Nur ändern, wenn sich die Seite ändert.
3. **Version** in `Assets/Editor/SteamBuild.cs` prüfen und vor jedem weiteren Upload hochzählen.
4. **Bauen**: Unity schließen, dann `Tools\itch_build.bat`. Ergebnis: `Builds\Itch\DeutschlandMemeWorld-Windows.zip`.
5. **Testen**, siehe unten.
6. **Hochladen**: die zip auf der Seite hochladen und „Windows“ ankreuzen, oder mit butler (siehe unten). Neue Konten haben eine [Größengrenze pro Datei](https://itch.io/docs/creators/getting-started). Lehnt die Seite die zip ab, butler nehmen.
7. **Neue Screenshots** aus diesem Build, damit auch Rennen, Tuning und Koop zu sehen sind.
8. **Veröffentlichen** (Christian): Visibility auf **Public**. Erst dann, wenn Datei, Cover und Text drin sind, denn neue Seiten landen sofort unter „Most Recent“.

### Test vor dem Veröffentlichen

Die zip in einen frischen Ordner entpacken, am besten auf einem zweiten PC ohne Unity und ohne Steam.

- [ ] Start, Intro, Charakterauswahl, neues Spiel
- [ ] Laufen, Auto fahren, eine Quest abschließen
- [ ] Speichern, beenden, neu starten, laden
- [ ] Autoradio: Hörer-Anruf und „Cantina Band“ laufen
- [ ] F8: „Auf itch.io melden“ öffnet die richtige Seite, der Bericht liegt in der Zwischenablage
- [ ] Der Build hat keine Zeile mit `[itch.io] WARNUNG` ausgegeben
- [ ] Koop: zwei PCs an verschiedenen Internetanschlüssen, beide mit der itch.io-Version, Beitritt per Code. Der Koop-Server muss laufen (siehe README)

### Updates mit butler

butler lädt nur Änderungen hoch, und Spieler mit der itch-App bekommen Updates automatisch.

1. [butler](https://itchio.itch.io/butler) für Windows laden, den Inhalt nach `Itch\butler\` entpacken.
2. Einmal `Itch\butler\butler.exe login`, der Browser fragt nach der Freigabe.
3. `Tools\itch_upload.bat test` zeigt, was hochgeladen würde. `Tools\itch_upload.bat` lädt hoch.

butler legt auf der Seite einen eigenen Download an (Kanal `windows`). Eine vorher von Hand hochgeladene zip dann löschen, sonst stehen zwei da.

## Einstellungen der Seite

| Feld | Wert |
|---|---|
| Title | Deutschland - Meme World |
| Project URL | deutschland-meme-world |
| Short description | aus [Seitentext.md](Seitentext.md) |
| Classification | Games |
| Kind of project | Downloadable |
| Release status | In development |
| Pricing | No payments (kostenlos, auch keine Spenden) |
| Uploads | die zip, Häkchen bei Windows |
| Genre | Role Playing |
| Tags | open-world, satire, parody, comedy, driving, life-simulation, 3d, co-op, german, funny |
| AI generation disclosure | **Yes**: Graphics, Sound, Text & Dialog, Code |
| Languages | nur German |
| Inputs | Keyboard, Mouse |
| Multiplayer | Server-based networked multiplayer, 1 bis 4 Spieler |
| Adult content | Nein |
| Community | Comments |
| Visibility | erst Draft, dann Public |

Bei den Tags die Vorschläge von itch.io nehmen, wenn es ein passendes gibt. Keine echten Namen von Streamern, Politikern oder Firmen.

Cover: `cover_1260x1000.png` (doppelte Größe von 630 × 500). Screenshots: `screenshot_1` bis `screenshot_5`. Hintergrund: `hintergrund_1438x810.jpg`. Das Gruppenbild `alle_figuren_2560x1440.jpg` kommt nicht auf die Seite.

Das Cover ist die ganze Collage mit Glatze und „24/7 live“, auf itch.io-Format eingepasst statt beschnitten (Entscheidung Christian, 1. Januar 2027).

## KI-Angabe

- Pflicht ist das Formularfeld nur für Asset-Seiten, bei Spielen ist es empfohlen ([Ankündigung](https://itch.io/t/4309690/generative-ai-disclosure-tagging)). Die [Qualitätsrichtlinien](https://itch.io/docs/creators/quality-guidelines) verlangen aber, dass KI-Nutzung in der Beschreibung steht. Der Absatz ist im Seitentext.
- Die Angabe setzt das Schlagwort „AI Generated“. Wer auf itch.io nach „No AI“ filtert, sieht das Spiel nicht. Eine falsche Angabe kann die Seite aus Suche und Übersicht werfen.

## Vor dem Veröffentlichen klären

- [ ] **Hörer-Anruf**: In `Assets/StreamingAssets/Data/credits.txt` den Platzhalter `[Rechteinhaber eintragen]` ersetzen. Er ist sonst im Spiel zu lesen.
- [x] **Musik**: Die vier Stücke und „Cantina Band“ sind laut Christian eigene Werke (1. Januar 2027), steht in den Credits.
- [ ] **Sichtbarkeit in der Suche**: Die Seite ist sofort per Link erreichbar. In Suche und Übersicht kann sie bei neuen Konten erst nach einer Prüfung auftauchen ([Getting indexed](https://itch.io/docs/creators/getting-indexed)).
