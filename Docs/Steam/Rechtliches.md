# Rechtliches vor dem Steam-Start

Das hier ist eine Prüfliste, keine Rechtsberatung. Vor dem Verkauf (spätestens vor dem Vollrelease) eine kurze Erstberatung bei einer Kanzlei für Medien-/IT-Recht einplanen. Das kostet meist ein paar hundert Euro und ist bei einem Spiel voller Parodien gut angelegt.

## Ampel

- 🔴 vor der Beta ändern
- 🟡 vor dem Verkauf klären oder ändern
- 🟢 so lassen

## 1. Figuren und Namen

### 🔴 Bernd das Brot

„Bernd das Brot“ ist eine geschützte Figur (KiKA, Rechte bei der ARD/ZDF-Seite und den Urhebern) und ein eingetragener Markenname. Bei uns heißt die Figur genau so, ist ein Kastenbrot, sagt „Mist“ und ist depressiv. Das ist keine Parodie mehr, sondern die Figur selbst. Auf einer Verkaufsplattform ist das das größte Risiko im Spiel (Abmahnung, Steam nimmt die Seite bei einer Beschwerde schnell offline).

Empfehlung: Name, Optik und Spruch so ändern, dass man an Bernd *erinnert* wird, ihn aber nicht *ist*. Vorschläge:
- **Bernd** → „Brotfried“ (schlecht gelauntes Mischbrot, Spruch „Na toll.“)
- „Kurt Kastenbrot“ (Spruch „Och nö.“)
- „Das Graubrot“ (namenlos, Spruch „Muss das sein?“)

Betroffen: `characters.json` (`bernd_brot`), `quests.json` (Quest „Einfach nur Ruhe“), `content.json` (Klingelschild), `Docs/Sprachzeilen.md` und die Sprachaufnahmen. Die ID `bernd_brot` kann bleiben, Spieler sehen sie nicht. Umbenennen ist schnell gemacht, Christian muss nur den Namen wählen. Thorsten Toaster ist eine eigene Erfindung und kann bleiben.

### 🔴 „Moin Leute, Trymacs hier!“

Dreimacs sagt im Spiel den echten Namen des Streamers (`characters.json` → `dreimacs`, Begrüßung und Smalltalk, dazu `Docs/Sprachzeilen.md`). Damit ist die Parodie direkt einer echten Person zugeordnet. Empfehlung: „Moin Leute, Dreimacs hier!“. Vor dem Einsprechen ändern, sonst muss die Aufnahme neu.

### 🟡 Streamer-Parodien (Monti, Mr. Geil, Schradinus, René Reboot, Der Knaller, Reh_Live, Honigkot, Dreimacs, Rewoutside, Lattenarsch)

Satire über Personen des öffentlichen Lebens ist in Deutschland durch die Kunstfreiheit gedeckt, solange
- kein echter Name, kein echtes Foto, kein echtes Logo und kein Kanal-Branding vorkommt,
- die Figur als Überzeichnung erkennbar ist und keine falschen Tatsachen behauptet (z. B. Straftaten),
- nichts aus dem Privat- oder Intimleben kommt (bei Honigkot bleibt das reale Stalking-Thema draußen, wie bisher),
- die Figuren **nicht zur Werbung** benutzt werden: keine Streamer-Figur groß auf Capsules oder im Trailer-Thumbnail, keine Namen in Tags, Store-Text oder Social-Media-Posts („mit MontanaBlack-Parodie!“). Werbung mit der Bekanntheit echter Personen ist der Punkt, an dem Satire am ehesten kippt.

**Stimmen:** Die Sprecher dürfen den Stil nachahmen, aber **keine Stimmklone** der echten Personen (ElevenLabs Voice Cloning mit Clips der Streamer ist unzulässig, verstößt gegen die ElevenLabs-Regeln und das Persönlichkeitsrecht). Eigene Stimme oder neu designte Stimmen.

**Modelle:** Karikatur ja, fotorealistisches Gesicht nein. Christians runde Comic-Figuren passen gut.

### 🟡 Politik-Satire (König Maggus, Lachender Armin, Prof. Dr. Panik-Karl, Heizungs-Robbi, Mutti Eternia, Herr von Eierkopf/CxU)

Politiker müssen deutlich mehr Satire aushalten als Privatleute. Mit erfundenen Namen und erfundener Partei (CxU) gut aufgestellt. Gleiche Regeln wie oben: keine echten Namen, keine Parteilogos, keine erfundenen Zitate, die als echt durchgehen könnten.

### 🟡 Meme-Figuren nach Privatpersonen (Choleriker-Andi, Vorarbeiter Ronny)

„HALT STOP! JETZT REDE ICH!“ und „Kranplätze müssen verdichtet sein“ stammen aus viralen Videos von Privatleuten. Privatpersonen sind stärker geschützt als Prominente. Ein Zitat-Spruch mit erfundenem Namen ist meist in Ordnung, aber die Figuren nicht in der Werbung nutzen und nicht lächerlicher machen, als das Original-Meme schon ist.

### 🟡 Marken in Namen

- **Porsche-Chris**: Ein Markenname im Figurennamen. Im Spiel als Satire vertretbar, aber nicht in Store-Text oder Grafiken. Sicherer: „Sportwagen-Chris“ oder „Zuffenhausen-Chris“.
- **Der Vergessliche Schlümpfling**: „Schlumpf“ ist eine geschützte Marke (Peyo/IMPS). „Schlümpfling“ ist nah dran. Wenn die Figur nicht blau ist und keine Zipfelmütze trägt, eher harmlos. Sonst umbenennen (z. B. „Der Vergessliche Zwerg“).
- **Mutti Eternia**: „Eternia“ kommt aus *Masters of the Universe* (Mattel), aber nur als Wortspiel. Harmlos.
- **9Live**: Wird von Schradinus erwähnt. Erwähnen eines Senders ist unproblematisch, Logo oder Jingle nicht.

### 🟢 Erfundene Firmen und Orte

TÖV, Fjord Mastang, A 0815, Casino Goldene Kugel, CxU usw. sind eigene Parodie-Namen. Passt.

## 2. Audio

- 🟢 **Soundeffekte** stammen aus ElevenLabs (Text-to-Sound). Kommerziell nur nutzbar, wenn sie mit einem **bezahlten** ElevenLabs-Abo erzeugt wurden (im kostenlosen Tarif keine kommerzielle Nutzung). Christian: prüfen, mit welchem Tarif die Sounds erzeugt wurden. Falls kostenlos: im Bezahl-Tarif neu erzeugen.
- 🟢 **Krater-Sound**: nur Christians eigene Aufnahme, nie der Original-9Live-Clip (so steht es schon in `Docs/Sounds.md`).
- 🔴 **Musik**: Keine Charts, keine GEMA-Musik, keine „No Copyright“-YouTube-Tracks ohne Lizenzurkunde. Nur selbst gemacht, CC0, oder gekauft mit Lizenz für Spiele. Lizenz in `Lizenzen` in `SteamBuild.cs` eintragen.
- 🟢 **Stimmen**: Christian nimmt selbst auf bzw. erzeugt sie. Wenn andere Leute sprechen: kurze schriftliche Einverständniserklärung (Name, „darf im Spiel und Trailer genutzt werden, auch kommerziell“).

## 3. Schriften und Grafik

- 🟢 Patrick Hand und Bangers: SIL Open Font License, kommerziell erlaubt, Lizenztext liegt als `LIZENZEN.txt` neben dem Spiel.
- 🟢 Grafik im Code gebaut. Wenn CC0-Pakete dazukommen: Quelle im Repo notieren (nicht Pflicht bei CC0, aber sauber).
- 🟡 Cover/Capsules aus ElevenLabs: KI-Bild. Kommerziell nutzbar mit bezahltem Tarif. Muss im Steam-Fragebogen als KI-Inhalt angegeben werden (siehe unten).

## 4. KI-Inhalte bei Steam angeben (Pflicht)

Steam verlangt im Content-Fragebogen eine Angabe zu KI-generierten Inhalten. Ehrlich angeben, sonst droht die Sperre der Seite. Vorschlag für den Text:

> Teile der Soundeffekte, das Cover-Motiv und einige Stimmen wurden mit KI-Werkzeugen (ElevenLabs) erstellt und anschließend ausgewählt und bearbeitet. Programmcode und Texte entstanden mit Unterstützung eines KI-Assistenten und wurden vom Entwickler geprüft. Das Spiel erzeugt während des Spielens keine KI-Inhalte.

English:

> Some sound effects, the cover artwork and some voices were created with AI tools (ElevenLabs) and then selected and edited by the developer. Code and text were written with the help of an AI assistant and reviewed by the developer. The game does not generate any AI content at runtime.

Anpassen, sobald klar ist, welche Stimmen echt eingesprochen sind.

## 5. Öffentliches GitHub-Repo

Das Repo ist öffentlich. Damit kann jeder den kompletten Code, alle Daten und alle Sprachaufnahmen kostenlos herunterladen und das Spiel selbst bauen. Vor dem Verkauf auf **privat** stellen (GitHub → Settings → General → Danger Zone → Change visibility).

Außerdem führt „Auf GitHub melden“ im Fehlermelder (F8) Spieler zum Repo und braucht ein GitHub-Konto. Für die Steam-Beta besser nur „Bericht speichern“ nutzen und Spieler bitten, den Ordner im Steam-Forum zu posten. Kann ich umbauen, wenn gewünscht.

## 6. Pflichtangaben

- **Impressum**: Nicht auf Steam nötig, aber auf jeder eigenen Webseite oder Presse-Seite zum Spiel (Deutschland: § 5 DDG).
- **Datenschutz**: Das Spiel sammelt nichts und schickt nichts ins Internet (außer Steam selbst). In Steamworks kann das Feld für die Datenschutzerklärung leer bleiben. Kommt später Telemetrie dazu, braucht es eine Erklärung.
- **Entwickler/Publisher-Name** auf Steam: echter Name oder Künstlername/Studio-Name. Der Name wird öffentlich angezeigt. Steuerlich bleibt Christian die Person dahinter.
