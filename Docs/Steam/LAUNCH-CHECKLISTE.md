# Launch-Checkliste: Steam-Beta

Was technisch im Repo vorbereitet ist und was nur Christian selbst machen kann. Reihenfolge = Empfehlung.
Zeitbedarf grob: 1 Abend für Konto und Formulare, dann **mindestens 30 Tage Wartezeit** ab Zahlung der Gebühr bis zum frühesten Release. Die Beta mit Keys geht schon vorher.

## Schon erledigt (im Repo)

- [x] Steamworks.NET eingebettet, `SteamManager` startet Steam und schickt die 27 Erfolge
- [x] Windows-Build per Menü oder `Tools\build_windows.bat`
- [x] SteamPipe-Skripte und `Tools\steam_upload.bat`, Platzhalter-ID 480, `Tools/steam_ids.py` zum Umstellen
- [x] Store-Texte Deutsch/Englisch, Tags, Systemanforderungen → [Store-Texte.md](Store-Texte.md)
- [x] Grafik-Maße und Checkliste → [Store-Grafiken.md](Store-Grafiken.md)
- [x] Rechtliche Prüfliste → [Rechtliches.md](Rechtliches.md)
- [x] Antworten für den Inhaltsfragebogen → [Altersfreigabe.md](Altersfreigabe.md)
- [x] Anleitung Beta-Branch und Playtest → [Beta-und-Playtest.md](Beta-und-Playtest.md)
- [x] Anleitung Build und Upload → [Build-und-Upload.md](Build-und-Upload.md)

## Phase 1: Konto und Geld (nur Christian)

- [ ] **Steamworks-Konto**: partner.steamgames.com → „Steamworks beitreten“. Mit dem eigenen Steam-Konto anmelden. Steam Guard über die **Steam-App** (Handy) muss aktiv sein.
- [ ] **Vertrag**: Steam Distribution Agreement digital unterschreiben. Als Privatperson oder Firma. Name, Adresse.
- [ ] **Identität bestätigen**: Ausweis-Foto hochladen, dauert ein paar Tage.
- [ ] **Bankdaten**: IBAN und BIC für Auszahlungen.
- [ ] **Steuer-Interview** (US-Formular, in Steamworks geführt): Als Privatperson in Deutschland ergibt das ein W-8BEN. Deutsche **Steuer-ID** angeben, dann greift das Doppelbesteuerungsabkommen und die USA behalten 0 % statt 30 % ein.
- [ ] **Steam-Direct-Gebühr**: 100 US-Dollar pro Spiel (nicht erstattbar, aber wird ab 1.000 $ Umsatz zurückgezahlt). Danach bekommt das Spiel seine **App-ID**. Ab der Zahlung laufen **30 Tage**, vorher darf das Spiel nicht erscheinen.
- [ ] **Gewerbe/Steuern**: Wer in Deutschland regelmäßig verkauft, braucht in der Regel ein Gewerbe (Gewerbeamt, ca. 20–60 €) und meldet sich beim Finanzamt (Fragebogen zur steuerlichen Erfassung, Kleinunternehmerregelung möglich). Für eine kostenlose Beta noch nicht nötig, vor dem Verkauf schon. Im Zweifel kurz Steuerberatung fragen.

## Phase 2: App einrichten (Christian, mit den Anleitungen)

- [ ] App-ID und Depot-ID ablesen (App-Verwaltung → SteamPipe → Depots), dann `python Tools/steam_ids.py <AppID> <DepotID>` und committen. Oder mir die IDs schicken, dann mache ich das.
- [ ] In Unity: Player Settings → **Company Name** festlegen (bestimmt den Speicherort der Spielstände, später nicht mehr ändern).
- [ ] **Startoptionen**: `DeutschlandMemeWorld.exe`, Windows 64-Bit ([Build-und-Upload.md](Build-und-Upload.md#5-startoptionen-in-steamworks-einmalig)). Veröffentlichen.
- [ ] **Steam Cloud** (Auto-Cloud) einrichten ([Build-und-Upload.md](Build-und-Upload.md#6-steam-cloud-für-spielstände-empfohlen)).
- [ ] **Erfolge**: Steamworks → Stats & Erfolge → Erfolge. Alle 27 aus [../Erfolge.md](../Erfolge.md) mit genau dem API-Namen (`ACH_...`), Name und Beschreibung anlegen, `ACH_HAUSVERSAMMLUNG` als „versteckt“. Je zwei Icons hochladen. Dann **veröffentlichen** (sonst funktionieren sie nicht).
- [ ] **Branch `beta`** anlegen ([Beta-und-Playtest.md](Beta-und-Playtest.md)).

## Phase 3: Spiel fertig machen (Christian)

- [ ] **Figurenmodelle** einbauen (Christian macht sie selbst, keine Asset-Store-Figuren)
- [ ] **Stimmen** aufnehmen: Liste in `Docs/Sprachzeilen.md`. Vorher die 🔴-Punkte aus [Rechtliches.md](Rechtliches.md) entscheiden (Bernd das Brot umbenennen, „Trymacs hier“ ersetzen), damit nichts doppelt aufgenommen werden muss
- [ ] **Krater-Sound** selbst aufnehmen (`Assets/StreamingAssets/Sounds/krater.mp3`)
- [ ] **Musik**: nur eigene oder lizenzierte Stücke, Lizenztexte im Build in `LIZENZEN.txt`
- [ ] **ElevenLabs-Tarif prüfen**: Sounds/Cover kommerziell nur mit bezahltem Abo
- [ ] **App-Icon** (1024 × 1024) in Player Settings
- [ ] **GitHub-Repo auf privat** stellen, bevor das Spiel Geld kostet

## Phase 4: Store-Seite (Christian)

- [ ] Texte aus [Store-Texte.md](Store-Texte.md) einfügen, Sprachen: nur Deutsch (Oberfläche, Vollvertonung, Untertitel)
- [x] Finales Cover eingebaut, Capsules erzeugt (`Steam/grafiken/`, `Tools/steam_grafiken.py`). Offen: Library Hero ohne Text, Library Logo freigestellt ([Store-Grafiken.md](Store-Grafiken.md))
- [ ] Mindestens 5 Screenshots (erst mit echten Figuren)
- [ ] Trailer (optional für Beta)
- [ ] **Inhaltsfragebogen** und **KI-Angabe** ausfüllen ([Altersfreigabe.md](Altersfreigabe.md))
- [ ] Preis festlegen (oder kostenlos für Playtest). **Entscheidung:** Beta als
  - kostenloser Playtest / Keys (empfohlen für den Anfang), oder
  - bezahltes **Early Access** (dann zusätzlich den Early-Access-Fragebogen ausfüllen: was fehlt, wie lange, Preisplanung)
- [ ] Seite zur Prüfung einreichen (Review dauert meist 3–5 Werktage)
- [ ] Nach Freigabe: Seite als „Demnächst“ veröffentlichen. Sie muss **mindestens 2 Wochen** sichtbar sein, bevor das Spiel erscheinen darf. Ab jetzt sammeln sich Wunschlisten

## Phase 5: Build und Beta (Christian, Upload-Skript liegt bereit)

- [ ] Build machen: Deutschland → Steam → Windows-Build (Beta)
- [ ] Build selbst 10 Minuten testen
- [ ] `Tools\steam_upload.bat DEIN_LOGIN` (steamcmd aus dem Steamworks SDK nach `Steam\steamcmd\`)
- [ ] Build zur Prüfung einreichen (App-Verwaltung → Veröffentlichen → Zur Prüfung). Ebenfalls 3–5 Werktage
- [ ] Nach Freigabe: Keys anfordern oder Playtest öffnen ([Beta-und-Playtest.md](Beta-und-Playtest.md))
- [ ] Forum „Beta-Feedback“ anlegen, Tester-Text posten

## Phase 6: Vor dem echten Release (später)

- [ ] Rechtliche Erstberatung (Medien-/IT-Recht) zu den Parodien
- [ ] 🟡-Punkte aus [Rechtliches.md](Rechtliches.md) abarbeiten
- [ ] Systemanforderungen auf echtem schwachem PC prüfen
- [ ] Release-Datum frühestens 30 Tage nach Gebühr und 2 Wochen nach „Demnächst“

## Was ich (Claude) noch übernehmen kann, wenn gewünscht

- Echte IDs eintragen, sobald Christian sie schickt
- Bernd das Brot und Dreimacs-Spruch umbenennen, sobald Christian Namen wählt
- Fehlermelder für Steam umbauen (ohne GitHub-Link)
- Erfolgs-Icons als Vorlage im Comic-Stil entwerfen
- Capsules aus dem Cover zuschneiden, sobald es im Projektordner liegt
