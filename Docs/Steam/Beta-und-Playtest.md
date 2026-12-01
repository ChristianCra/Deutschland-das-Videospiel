# Beta und Playtest auf Steam

Zwei Wege, Leute vor dem Release spielen zu lassen. Für den Anfang reicht Weg A, Weg B kommt dazu, wenn mehr Leute testen sollen.

## Weg A: Geschlossene Beta mit Keys (Freunde, Discord, kleine Gruppe)

1. **Branch anlegen**: Steamworks → App-Verwaltung → SteamPipe → Builds → „Neuen App-Branch erstellen“.
   - Name: `beta`
   - Beschreibung: „Beta-Test“
   - Passwort: optional. Mit Passwort sieht nur, wer es kennt. Ohne Passwort sieht jeder Key-Besitzer den Branch.
2. **Build hochladen**: `Tools\steam_upload.bat` setzt ihn automatisch auf `beta` (siehe [Build-und-Upload.md](Build-und-Upload.md)).
3. **Den Standard-Branch auch bestücken**: Vor dem Release kann es sinnvoll sein, denselben Build per Klick auch auf `default` zu setzen. Dann müssen Tester nichts umstellen.
4. **Keys anfordern**: Steamworks → Benutzer & Berechtigungen → Steam-Keys anfordern. Typ „Beta-Testing“ bzw. Release-Keys, Menge z. B. 20. Keys werden erst nach Freigabe des ersten Builds und der Store-Seite herausgegeben.
5. **Release-Status**: Unter *App-Verwaltung → Veröffentlichen* muss für Key-Besitzer die Option gesetzt sein, dass sie das Spiel vor dem Release spielen dürfen (sonst sehen sie nur „Demnächst“).
6. Tester lösen den Key ein (Steam → Spiele → Produkt auf Steam aktivieren), dann in der Bibliothek: Rechtsklick → Eigenschaften → Betas → `beta` wählen (bzw. Passwort eingeben).

Feedback: In Steamworks ein Community-Forum „Beta-Feedback“ anlegen (Community → Diskussionen). Den F8-Fehlerbericht-Ordner können Tester dort als Zip hochladen.

## Weg B: Steam Playtest (offene Anmeldung)

Steam Playtest ist eine eigene, kostenlose Unter-App. Spieler klicken auf der Store-Seite auf „Zugang anfordern“, Christian lässt sie in Wellen rein. Gut für größere Tests, kostet nichts extra.

1. Steamworks → App-Verwaltung der Haupt-App → **Playtest erstellen**. Steam legt dafür eine neue App-ID an.
2. Die Playtest-App braucht eigene Bibliotheksgrafiken (dieselben wie die Haupt-App gehen) und eigene Startoptionen.
3. Builds für den Playtest: eigene Depot-ID. Für den Upload eine Kopie der VDF-Skripte anlegen:
   - `Steam/scripts/app_build_playtest.vdf` mit der Playtest-App-ID
   - `Steam/scripts/depot_build_playtest.vdf` mit der Playtest-Depot-ID
   - `"SetLive" "default"` geht bei der Playtest-App nicht automatisch, Build danach in Steamworks auf `default` setzen.
4. Im Spiel: Für den Playtest-Build muss die Playtest-App-ID in `SteamKonfig.cs` stehen (sonst schickt `RestartAppIfNecessary` die Leute zur Haupt-App). Einfachster Weg: vor dem Playtest-Build `python Tools/steam_ids.py <PlaytestAppID> <PlaytestDepotID>`, danach zurück. Erfolge gibt es im Playtest nur, wenn sie auch in der Playtest-App angelegt werden.
5. Unter *Playtest → Einstellungen*: Anmeldung öffnen, maximale Spielerzahl, Wellen freischalten.

Der Playtest erscheint erst, wenn die Store-Seite der Haupt-App öffentlich ist („Demnächst“).

## Was Tester wissen sollten (Text für Forum/Discord)

> **Deutschland - Meme World – Beta**
> Danke fürs Testen! Das Spiel ist noch nicht fertig: viele Figuren sind Platzhalter, nicht jede Zeile ist eingesprochen.
> Fehler bitte mit **F8** im Spiel melden → „Bericht speichern“. Der Ordner öffnet sich, bitte als Zip hier im Forum posten.
> Spielstände liegen in `%USERPROFILE%\AppData\LocalLow\…\Deutschland - Meme World\`. Bei Beta-Updates kann ein alter Spielstand kaputtgehen.

## Checkliste vor jedem Beta-Update

- [ ] `Version` in `Assets/Editor/SteamBuild.cs` hochgezählt
- [ ] Deutschland → Daten prüfen: keine Fehler
- [ ] Build einmal selbst gestartet: Menü, neues Spiel, speichern, laden
- [ ] Hochgeladen, in Steamworks unter Builds sichtbar
- [ ] Kurze Patchnotes als Steam-Event („Kleines Update“) gepostet
