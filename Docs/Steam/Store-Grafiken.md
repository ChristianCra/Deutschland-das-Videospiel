# Store-Grafiken (Capsules) und Icons

Hochladen in Steamworks → Store-Seite bearbeiten → Grafiken, und → Bibliotheksgrafiken.
Alle Maße in Pixeln, genau so groß liefern (Steam skaliert nicht schön). PNG oder JPG, außer wo anders steht.

**Regeln von Steam für alle Capsules:** Spielname/Logo muss drauf und lesbar sein. Keine Review-Zitate, Preise, Rabatte, Award-Logos oder „Jetzt in der Beta!“-Texte. Kein Text außer dem Logo (Ausnahme: offizieller Untertitel). Keine echten Personen, Marken oder Logos Dritter.

**Finales Cover (2026-12-01):** `Steam/grafiken/Glänzende Deutschland-Meme-Collage mit Glatzkopf.png` (1122 × 1402). Alle Capsules daraus erzeugt `Tools/steam_grafiken.py` nach `Steam/grafiken/` (nur zuschneiden/skalieren, Kunst unverändert; Querformate = Streifen um das Titel-Feld, Ränder mit weichgezeichnetem Cover gefüllt). Gibt es das Cover in höherer Auflösung (4K), einfach `python Tools/steam_grafiken.py pfad/zum/cover.png` neu laufen lassen. Main Capsule (1232 breit) ist aus 1122 Pixeln leicht hochskaliert.

Offen: **Library Hero** (`..._vorlaeufig.jpg`) ist stark hochskaliert und enthält Sprechblasen/Text, braucht ein eigenes breites Motiv ohne Text. **Library Logo** braucht den Schriftzug als freigestellte Ebene (PNG mit Transparenz), der ist im Cover fest eingebacken. Steam erlaubt auf Capsules eigentlich keinen Text außer dem Logo; die Sprechblasen im Bild („*RÜLPS*“, „Bruder! Digga!“) und Aufschriften können beim Review bemängelt werden.

## Store-Seite (Pflicht vor der Veröffentlichung der Seite)

| Grafik | Größe | Wofür | Erledigt |
|---|---|---|---|
| Header Capsule | 920 × 430 | Oben auf der Store-Seite, Empfehlungen | ☑ `header_capsule_920x430.png` |
| Small Capsule | 462 × 174 | Suchergebnisse, Listen. Logo muss auch klein lesbar sein, fast nur Logo | ☑ `small_capsule_462x174.png` |
| Main Capsule | 1232 × 706 | Startseite-Karussell | ☑ `main_capsule_1232x706.png` |
| Vertical Capsule | 748 × 896 | Saisonale Aktionen, Startseite | ☑ `vertical_capsule_748x896.png` |
| Screenshots | mind. 1920 × 1080, 16:9 | Mindestens 5, besser 8–10. Nur echte Spielszenen, keine Mockups | ☐ |
| Page Background | 1438 × 810 | Optional. Ruhiges, dunkles Motiv, Steam legt es blass hinter die Seite | ☑ `page_background_1438x810.jpg` |
| Trailer | 1920 × 1080, MP4/H.264 | Optional für Beta, für Launch sehr empfohlen. 30–90 s, Gameplay in den ersten 5 s | ☐ |

## Bibliothek (Pflicht vor dem ersten Build-Review)

| Grafik | Größe | Hinweis | Erledigt |
|---|---|---|---|
| Library Capsule | 600 × 900 | Hochformat, wie ein Spiele-Cover. Logo drauf | ☑ `library_capsule_600x900.png` |
| Library Header | 920 × 430 | Kann gleich der Header Capsule sein | ☑ `library_header_920x430.png` |
| Library Hero | 3840 × 1240 | Breites Motiv **ohne** Logo und Text. Wichtiges in der Mitte lassen, Ränder werden abgeschnitten | ☐ |
| Library Logo | PNG mit Transparenz, 1280 breit **oder** 720 hoch | Nur das Logo, wird über den Hero gelegt. Position in Steamworks einstellen | ☐ |

## Icons

| Grafik | Größe | Hinweis | Erledigt |
|---|---|---|---|
| Community-Icon | 184 × 184 JPG | Freunde-Liste, Community | ☐ |
| Client-Icon | .ico mit 32 × 32 (gern auch 16, 48, 256) | Taskleiste/Bibliothek. Unter Steamworks → Installation → Client-Icons | ☐ |
| App-Icon im Build | 1024 × 1024 PNG | In Unity: Player Settings → Icon (Default Icon). Wird zur .exe-Grafik | ☐ |

## Erfolge (27 Stück, je 2 Bilder)

| Grafik | Größe | Anzahl |
|---|---|---|
| Erreicht (farbig) | 256 × 256 JPG | 27 |
| Nicht erreicht (grau) | 256 × 256 JPG | 27 |

Tipp: ein Rahmen-Layout im Comic-Stil, pro Erfolg nur das Symbol tauschen (Formular, Zug, Pfandflasche, Mülltonne, Grill, Kegel, Skatkarte, Dackel …). Die grauen Versionen per Graustufen + 50 % Helligkeit aus den farbigen machen. API-Namen und Texte stehen in [../Erfolge.md](../Erfolge.md).

## Für Events und Updates (später)

| Grafik | Größe |
|---|---|
| Event Cover | 800 × 450 |
| Event Header | 1920 × 622 |

## Screenshot-Ideen (was die Seite verkaufen soll)

1. Blitzer löst aus, Bußgeld-Meldung im HUD
2. Dialog mit einer Streamer-Figur, Antwort-Knöpfe sichtbar
3. Stadtkarte (M) mit Bezirken
4. Weihnachtsmarkt bei Nacht mit Schnee
5. Mülltrennung mit Nachbar-Zettel
6. Kegelkeller „Alle Neune“
7. Eigenes Zuhause, eingerichtet
8. A 0815 mit Stau und Baustelle

Screenshots erst machen, wenn Christians Figurenmodelle drin sind. Platzhalter-Figuren nicht auf die Store-Seite.
