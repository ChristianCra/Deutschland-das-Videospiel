# Datenformat

Alle Spieldaten liegen in `Assets/StreamingAssets/Data` und werden mit Unitys `JsonUtility` gelesen. Deshalb: keine Dictionaries, nur Objekte und Arrays.

## quests.json

```json
{
  "id": "die_goldene_bohne",
  "title": "Die goldene Bohne",
  "giverId": "tassenbaron",
  "faction": "internet_legenden",
  "summary": "Kurzbeschreibung für das Quest-Angebot",
  "prototype": true,
  "trigger": { "type": "enter_area", "target": "kaffeehaus" },
  "requirements": [ { "stat": "ruf", "op": ">=", "value": 5 } ],
  "objectives": [ { "id": "hafen", "description": "Hafen besuchen", "type": "reach_area", "targetId": "industriehafen", "count": 1 } ],
  "reward": { "money": 500, "almanLevel": 0, "ruf": 0, "factionRep": [ { "faction": "kaffee", "amount": 10 } ],
              "items": [], "buffs": ["espresso"], "titles": [], "unlocks": [] },
  "nextQuestId": "kaffeekrieg",
  "dialogue": { "offer": [], "accept": [], "decline": [], "inProgress": [], "complete": [] }
}
```

| Feld | Werte |
| --- | --- |
| `trigger.type` | `none` (sofort frei), `enter_area` (Gebiet `target` betreten), `quest_completed` (Quest `target` fertig), `talk_to_giver` (Questgeber ansprechen) |
| `requirements[].stat` | `kontostand`, `almanLevel`, `flensburgPunkte`, `ruf`, `bussgelder`, `level`, `rep:<fraktion>` |
| `requirements[].op` | `>=`, `<=`, `>`, `<`, `==` |
| `objectives[].type` | `reach_area` (AreaTrigger.areaId), `interact` (WorldInteractable.eventId), `collect_item` (Item-ID), `talk_to` (Charakter-ID) |

Ziele werden der Reihe nach erledigt. `count` gibt an, wie oft ein Ziel ausgelöst werden muss (z. B. 5 Falschparker). Ist ein Dialog-Array leer, nutzt das Spiel einen Standardsatz.

## characters.json

| Feld | Bedeutung |
| --- | --- |
| `id` | Eindeutige ID, wird von `NPC.characterId` und Quests referenziert |
| `category` | `questgeber`, `nebenfigur`, `meme_npc`, `politik`, `historisch` |
| `greeting` | Zeilen beim ersten Treffen |
| `idleLines` | Smalltalk danach, der Reihe nach |
| `abilities` | Meme-Fähigkeiten für spätere Kampf-/Event-Systeme |
| `questIds` | Quests in der Reihenfolge, in der die Figur sie anbietet |

## world.json

- `startStats`, `startFactionRep`: Startwerte für jedes neue Spiel. Der Start-Polizeiruf von 11 sorgt dafür, dass *Falschparker* (Voraussetzung Polizeiruf > 10) im Prototyp für alle Figuren spielbar ist.
- `playableCharacters`: Figuren der Charakterauswahl mit `faction`, Boni (`kontostandBonus`, `almanLevelBonus`, `rufBonus`), `startFactionRep` für die eigene Fraktion, `color` (Hex) und `perk` (Text, Mechanik folgt später).
- `factions`, `districts`, `vehicles` (Versicherung/Wartung), `items`, `buffs` (`speedMultiplier`, `duration` in Sekunden), `jobs`, `tickets`, `railEvents`, `ratings`.
