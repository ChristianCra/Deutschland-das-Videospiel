# Grafik

Ziel: ein einheitlicher, stilisierter Low-Poly-Look, der ohne externe Modelle funktioniert und sich später Stück für Stück mit CC0-Paketen aufwerten lässt.

## Was im Code entsteht

| Teil | Wo | Steuerung |
| --- | --- | --- |
| Häuser mit Fensterraster, Flach- oder Satteldach | `World/CityMesher.cs`, `World/FacadeTextures.cs` | `map.json → styles`: `fassade`, `dach`, `dachMaxHoehe`, `dachFarben`, `colors` |
| Laternen, Bänke, Mülleimer, Leitpfosten | `World/TileGenerator.cs` (Platz), `CityMesher` (Form) | `grafik.json → strassenDeko` |
| Laub- und Nadelbäume | `CityMesher`, `World/LowPoly.cs` | `map.json → styles.nadelbaeume` |
| Rhein | `World/WaterSurface.cs` | Farbe aus `map.json → river.color` |
| Tag und Nacht, Nebel | `World/DayNightCycle.cs` | `grafik.json → tageszeit` |
| Bloom, Farbe, Vignette | `World/PostEffects.cs`, `Resources/Grafik/PostFX.shader` | `grafik.json → nachbearbeitung`, Optionen → Nachbearbeitung |
| Scheinwerfer und Rücklichter | `Vehicles/VehicleFactory.cs` | – |

Alle Häuser und Details einer Kachel werden pro Material zu einem Mesh zusammengefasst. Fenster, Laternen und Autolichter leuchten über das Emission-Material, gesteuert von `WorldMaterials.SetNight`.

### Stile der Bezirke

| Bezirk | Fassade | Dach |
| --- | --- | --- |
| Innenstadt, Bahnhofsviertel | Altbau mit Gesims | flach |
| Altstadt | Altbau | Satteldach, rote Ziegel |
| Regierungsviertel | Amt (hohe Fenster) | flach |
| Finanzviertel | Büro-Glas | flach |
| Industriehafen | Lagerhalle (Wellblech, Fensterband) | flach |
| Wohnviertel | Platte (Fugen) | flach |
| Bayerndorf, Schanzendorf | Bauernhaus (Balken) | Satteldach |

## Oberfläche

`UI/UiStyle.cs` legt den Comic-Stil fest: Farben (Papier, Tinte, Akzente), Schriften, Formen und Symbole. Karten, Pillen und Kreise sind kleine Texturen aus dem Code (9-Slice) mit eingebautem Tinten-Umriss (`UiStyle.Line`), `UiStyle.Pop` gibt den harten Schlagschatten, `UiStyle.Dots` legt Rasterpunkte über Hintergründe. Knöpfe baut `MenuKit.AddButton` aus Kante und Fläche, `ComicButton` bewegt die Fläche. Die Symbole (Münze, Schild, Stern, Ticket, Warnung, Führerschein, Uhr, Tropfen, Blitz, Krug, Flagge, Pin, Auto, Haus, Haken) entstehen als Distanzfelder und lassen sich über `Image.color` einfärben. Schriften: `Assets/Resources/Grafik/Schrift.ttf` (Fließtext) und `Titel.ttf` (Überschriften).

## Render-Pipeline

Das Projekt läuft in der eingebauten Render-Pipeline (es gibt kein URP-Paket im Manifest). Die Nachbearbeitung nutzt deshalb `OnRenderImage` mit einem eigenen Shader statt URP-Volumes. Ein Umstieg auf URP ist möglich, braucht aber Schritte im Editor (Paket, Pipeline-Asset, Materialien umstellen). Die Laufzeit-Materialien nehmen automatisch den Lit-Shader der aktiven Pipeline. Nur die Nachbearbeitung müsste dann als URP-Volume neu gebaut werden.

`Prototyp-Szene bauen` legt `Assets/Resources/Grafik/Welt.mat` und `Leuchte.mat` an. Sie sorgen dafür, dass der Build die Shader-Varianten mit Leuchten enthält. Ohne sie leuchten Fenster im Editor trotzdem, im fertigen Build eventuell nicht.

## Asset-Pakete einbinden (CC0)

Empfehlungen. Alle stehen nach Angabe der Autoren unter CC0, die Lizenzdatei im Download bitte trotzdem kurz prüfen.

| Paket | Wofür | Link |
| --- | --- | --- |
| Kenney City Kit (Commercial) | Hochhäuser, Läden | https://kenney.nl/assets/city-kit-commercial |
| Kenney City Kit (Suburban) | Wohnhäuser, Zäune, Bäume | https://kenney.nl/assets/city-kit-suburban |
| Kenney Car Kit | Autos, Polizei, Taxi, Lieferwagen | https://kenney.nl/assets/car-kit |
| Kenney Nature Kit | Bäume, Büsche, Steine | https://kenney.nl/assets/nature-kit |
| Quaternius Ultimate Nature Pack | Bäume, Pflanzen | https://quaternius.com |
| Quaternius Cars Pack | Autos | https://quaternius.com |

So geht's:

1. Paket herunterladen, die FBX- oder GLB-Dateien (GLB braucht das glTFast-Paket) nach `Assets/Resources/Modelle/<Paket>/` kopieren.
2. In `StreamingAssets/Data/grafik.json` unter `modelle` eintragen, z. B.:

   ```json
   "modelle": [
     { "id": "baum_laub", "resource": "Modelle/Kenney/tree_oak" },
     { "id": "fahrzeug_kleinwagen", "resource": "Modelle/Kenney/hatchback-sports", "drehungY": 180 }
   ]
   ```

3. Beim Paket unter `pakete` `"aktiv": true` setzen. Verlangt die Lizenz eine Namensnennung, den Text in `Lizenzen` in `SteamBuild.cs` ergänzen.
4. **Deutschland → Modelle aus Asset-Paketen prüfen** zeigt in der Konsole, welche Einträge gefunden werden.

Das Modell wird gleichmäßig in die Spielgröße eingepasst (Unterkante auf den Boden, Mitte auf den Punkt). Schaut es falsch herum, hilft `drehungY`. Mit `"einpassen": false` bleibt die Originalgröße mal `skala`. Collider und Rigidbodies aus dem Modell werden entfernt, die Spielobjekte haben eigene.

Ersetzbare IDs: `baum_laub`, `baum_nadel`, `laterne`, `bank`, `muelleimer`, `leitpfosten`, `container`, `fahrzeug_kleinwagen`, `fahrzeug_limousine`, `fahrzeug_suv`, `fahrzeug_lieferwagen`, `fahrzeug_lkw`, `fahrzeug_polizei`, `fahrzeug_taxi`, `fahrzeug_traktor`.

Häuser bleiben prozedural, weil ihre Größe pro Parzelle gewürfelt wird. Figuren (Spieler, NPCs) sind noch Kapseln. Beides wäre der nächste Schritt.
