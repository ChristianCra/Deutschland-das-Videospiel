using System.Collections.Generic;
using Deutschland.Core;
using Deutschland.Data;
using Deutschland.Dialogue;
using Deutschland.Player;
using Deutschland.World;
using UnityEngine;

namespace Deutschland.Npcs
{
    /// <summary>
    /// Figur aus characters.json. Entscheidet beim Ansprechen, was gesagt wird:
    /// 1. Questziel "mit mir sprechen" offen → Abschluss-Dialog
    /// 2. Quest verfügbar → Angebot mit Annehmen/Ablehnen
    /// 3. Quest läuft → Erinnerung
    /// 4. Quest gesperrt → Hinweis auf fehlende Voraussetzung
    /// 5. sonst Begrüßung bzw. Smalltalk
    /// </summary>
    public class NPC : Interactable
    {
        [Tooltip("ID aus characters.json, z. B. 'tassenbaron'.")]
        public string characterId;

        CharacterData _data;
        int _idleIndex;

        public CharacterData Data
        {
            get
            {
                if (_data == null && GameManager.Instance != null) _data = GameManager.Instance.Database.GetCharacter(characterId);
                return _data;
            }
        }

        string DisplayName => Data != null ? Data.name : characterId;

        public override string Prompt => $"Sprechen mit {DisplayName}";

        void Start()
        {
            var nameTag = GetComponent<NameTag>();
            if (nameTag == null) nameTag = gameObject.AddComponent<NameTag>();
            nameTag.text = DisplayName;
            if (Data == null) Debug.LogWarning($"[NPC] Unbekannte characterId '{characterId}' an {name}.");
        }

        public override void Interact(PlayerInteractor player)
        {
            var gm = GameManager.Instance;
            var dm = DialogueManager.Instance;
            if (gm == null || dm == null || Data == null) return;

            var quests = gm.Quests;
            quests.NotifyTalkedToGiver(characterId);

            // 1. Ein aktives Questziel wartet auf ein Gespräch mit dieser Figur.
            var waiting = quests.QuestWaitingForTalk(characterId);
            if (waiting != null)
            {
                bool finishesQuest = quests.GetState(waiting.id).objectiveIndex == waiting.objectives.Length - 1;
                var text = finishesQuest && waiting.dialogue.complete.Length > 0
                    ? waiting.dialogue.complete
                    : new[] { "Ah, gut, dass du da bist." };
                dm.Show(Lines(text), null, () => GameEvents.RaiseTalkedTo(characterId));
                gm.MarkMet(characterId);
                return;
            }

            // 2.-4. Quests dieser Figur in der Reihenfolge aus characters.json.
            foreach (var questId in Data.questIds)
            {
                var q = gm.Database.GetQuest(questId);
                var state = quests.GetState(questId);
                if (q == null || state == null) continue;

                if (state.status == Quests.QuestStatus.Active)
                {
                    var reminder = q.dialogue.inProgress.Length > 0
                        ? q.dialogue.inProgress
                        : new[] { $"Wie läuft es mit \"{q.title}\"?" };
                    dm.Show(Lines(reminder));
                    return;
                }

                if (state.status == Quests.QuestStatus.Completed) continue;
                if (quests.PrototypeOnly && !q.prototype) break; // Quest hat noch keine Szene.

                if (quests.IsAvailable(q))
                {
                    OfferQuest(q, gm);
                    return;
                }

                string unmet = quests.DescribeUnmet(q);
                if (state.triggered && unmet != null)
                {
                    dm.Show(new[]
                    {
                        new DialogueLine(DisplayName, "Ich hätte da was für dich. Aber noch nicht."),
                        new DialogueLine("Hinweis", $"Voraussetzung für \"{q.title}\": {unmet}")
                    });
                    return;
                }
                break; // Spätere Quests sind erst recht noch gesperrt.
            }

            // 5. Begrüßung beim ersten Treffen, danach Smalltalk.
            string[] talk;
            if (!gm.HasMet(characterId) || Data.idleLines.Length == 0)
            {
                talk = Data.greeting;
            }
            else
            {
                talk = new[] { Data.idleLines[_idleIndex % Data.idleLines.Length] };
                _idleIndex++;
            }
            gm.MarkMet(characterId);
            dm.Show(Lines(talk), null, () => GameEvents.RaiseTalkedTo(characterId));
        }

        void OfferQuest(QuestData q, GameManager gm)
        {
            var lines = new List<DialogueLine>();
            if (!gm.HasMet(characterId))
                foreach (var g in Data.greeting) lines.Add(new DialogueLine(DisplayName, g));
            gm.MarkMet(characterId);

            if (q.dialogue.offer.Length > 0)
                foreach (var o in q.dialogue.offer) lines.Add(new DialogueLine(DisplayName, o));
            else
                lines.Add(new DialogueLine(DisplayName, q.summary));
            lines.Add(new DialogueLine("Quest", $"{q.title}: {q.summary}"));

            var choices = new List<DialogueChoice>
            {
                new DialogueChoice("Annehmen", () =>
                {
                    gm.Quests.Accept(q.id);
                    if (q.dialogue.accept.Length > 0) DialogueManager.Instance.Show(Lines(q.dialogue.accept));
                }),
                new DialogueChoice("Ablehnen", () =>
                {
                    if (q.dialogue.decline.Length > 0) DialogueManager.Instance.Show(Lines(q.dialogue.decline));
                })
            };
            DialogueManager.Instance.Show(lines, choices);
        }

        List<DialogueLine> Lines(string[] texts)
        {
            var list = new List<DialogueLine>();
            foreach (var t in texts) list.Add(new DialogueLine(DisplayName, t));
            return list;
        }
    }
}
