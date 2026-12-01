# Eigene Figuren und Animationen

Solange kein Modell da ist, sind Spieler und NPCs Kapseln, die im Comic-Stil wackeln (hüpfen beim Gehen, atmen im Stand, nicken beim Reden).

## Modell einbinden

1. Modell als FBX (oder Prefab) nach `Assets/Resources/Figuren/<id>.fbx` legen.
   - `<id>` ist die ID aus `characters.json` (NPCs) bzw. `world.json → playableCharacters` (spielbare Figuren), z. B. `mr_geil`.
   - `Assets/Resources/Figuren/standard.fbx` gilt für alle Figuren ohne eigenes Modell.
2. Maßstab: 1 Einheit = 1 Meter, Füße auf Höhe 0, Blick nach +Z.
3. Das Spiel ersetzt die Kapsel durch das Modell. Collider und Steuerung bleiben, Collider im Modell werden entfernt.

## Animationen

1. Menü **Deutschland → Animator-Vorlage für Figuren** legt `Assets/Resources/Figuren/Figur.controller` an.
2. Clips eintragen: im Blend Tree **Bewegung** Stehen (Tempo 0), Gehen (5) und Rennen (8,5), dazu die Zustände **Reden** und **Vape**.
3. Den Controller am Animator des Modells setzen (bei FBX: Prefab-Variante anlegen und dort zuweisen, die Variante unter dem gleichen Namen in `Resources/Figuren` ablegen).

Parameter, die das Spiel jedes Frame setzt (`Characters/FigurRig.cs`):

| Parameter | Typ | Bedeutung |
|---|---|---|
| `Tempo` | float | Laufgeschwindigkeit in m/s |
| `Sprint` | bool | Spieler sprintet |
| `Redet` | bool | ein Dialog ist offen (NPCs: nur in der Nähe des Spielers) |
| `Vape` | trigger | Spieler nimmt einen Zug |

Fehlende Parameter werden einfach übersprungen. Mit Animator wackelt die Figur nicht mehr zusätzlich.

## Montis Dauer-Vape (`dauerVape` in characters.json)

Figuren mit `"dauerVape": true` (Farbe über `vapeFarbe`, Hex) halten immer eine Pod-Vape und nehmen alle 5 bis 11 Sekunden einen Zug: Hand zum Mund, LED glüht, dann pusten sie eine Comic-Dampfwolke aus (`Characters/DauerVape.cs`). Im Moment hat das nur Monti.

Wo die Vape im eigenen Modell sitzt, in dieser Reihenfolge:

1. Ein leeres Objekt namens **`VapeHalter`** irgendwo im Modell, am besten als Kind der rechten Hand. Die Vape sitzt dann genau dort (Mundstück zeigt entlang der lokalen Y-Achse). Das ist der sicherste Weg.
2. Humanoid-Rig: die rechte Hand.
3. Ein Knochen mit üblichem Namen (`RightHand`, `Hand_R`, `hand.R`, `mixamorig:RightHand`, …).
4. Sonst (Kapsel oder Modell ohne Knochen) schwebt die Vape vor dem Körper und fliegt bei jedem Zug selbst zum Mund.

Bei 1 bis 3 löst jeder Zug den Animator-Trigger `Vape` aus, die Handbewegung kommt also aus deinem Vape-Clip. Die Wolke kommt am Kopf-Knochen (`Head`) raus, ohne Kopf-Knochen auf etwa 80 % der Figurenhöhe. Nach einem Modellwechsel dockt die Vape automatisch neu an.
