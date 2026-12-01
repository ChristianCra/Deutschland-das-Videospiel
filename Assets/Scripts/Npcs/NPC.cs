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
                var lines = finishesQuest && waiting.dialogue.complete.Length > 0
                    ? Lines(waiting.dialogue.complete, waiting.id + "_complete")
                    : new List<DialogueLine> { new DialogueLine(DisplayName, "Ah, gut, dass du da bist.", Voice("allgemein_gut_dass_du_da_bist")) };
                dm.Show(lines, null, () => GameEvents.RaiseTalkedTo(characterId));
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
                        ? Lines(q.dialogue.inProgress, q.id + "_inProgress")
                        : new List<DialogueLine> { new DialogueLine(DisplayName, $"Wie läuft es mit \"{q.title}\"?", "-") };
                    dm.Show(reminder);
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
                        new DialogueLine(DisplayName, "Ich hätte da was für dich. Aber noch nicht.", Voice("allgemein_noch_nicht")),
                        new DialogueLine("Hinweis", $"Voraussetzung für \"{q.title}\": {unmet}", "-")
                    });
                    return;
                }
                break; // Spätere Quests sind erst recht noch gesperrt.
            }

            // 5. Begrüßung beim ersten Treffen, danach Smalltalk.
            List<DialogueLine> talk;
            if (!gm.HasMet(characterId) || Data.idleLines.Length == 0)
            {
                talk = Lines(Data.greeting, "greeting");
            }
            else
            {
                int i = _idleIndex % Data.idleLines.Length;
                talk = Lines(new[] { Data.idleLines[i] }, $"idle_{i + 1}", false);
                _idleIndex++;
            }
            gm.MarkMet(characterId);
            dm.Show(talk, null, () => GameEvents.RaiseTalkedTo(characterId));
        }

        void OfferQuest(QuestData q, GameManager gm)
        {
            var lines = new List<DialogueLine>();
            if (!gm.HasMet(characterId)) lines.AddRange(Lines(Data.greeting, "greeting"));
            gm.MarkMet(characterId);

            if (q.dialogue.offer.Length > 0)
                lines.AddRange(Lines(q.dialogue.offer, q.id + "_offer"));
            else
                lines.Add(new DialogueLine(DisplayName, q.summary, "-"));
            lines.Add(new DialogueLine("Quest", $"{q.title}: {q.summary}", "-"));

            var choices = new List<DialogueChoice>
            {
                new DialogueChoice(string.IsNullOrEmpty(q.dialogue.acceptAnswer) ? "Annehmen" : q.dialogue.acceptAnswer, () =>
                {
                    gm.Quests.Accept(q.id);
                    if (q.dialogue.accept.Length > 0) DialogueManager.Instance.Show(Lines(q.dialogue.accept, q.id + "_accept"));
                }),
                new DialogueChoice(string.IsNullOrEmpty(q.dialogue.declineAnswer) ? "Ablehnen" : q.dialogue.declineAnswer, () =>
                {
                    if (q.dialogue.decline.Length > 0) DialogueManager.Instance.Show(Lines(q.dialogue.decline, q.id + "_decline"));
                })
            };
            DialogueManager.Instance.Show(lines, choices);
        }

        /// <summary>Zeilen mit Sprachdatei "&lt;figur&gt;/&lt;key&gt;_1", "_2", ... (siehe Docs/Sprachzeilen.md).</summary>
        List<DialogueLine> Lines(string[] texts, string key, bool numbered = true)
        {
            var list = new List<DialogueLine>();
            for (int i = 0; i < texts.Length; i++)
            {
                // Rülpser sind eigene Zeilen mit eigener Audiodatei: "<figur>/ruelpser_1" bis "_3", zufällig.
                bool ruelps = texts[i].Trim() == RuelpsMarker;
                list.Add(new DialogueLine(DisplayName, texts[i], Voice(ruelps ? $"ruelpser_{UnityEngine.Random.Range(1, RuelpserAnzahl + 1)}" : numbered ? $"{key}_{i + 1}" : key)));
            }
            return list;
        }

        /// <summary>Eine Dialogzeile, die nur aus diesem Text besteht, spielt einen Rülpser statt einer Sprachzeile.</summary>
        public const string RuelpsMarker = "*rülps*";
        public const int RuelpserAnzahl = 3;

        /// <summary>Pfad der Sprachdatei dieser Figur, relativ zu StreamingAssets/Stimmen, ohne .mp3.</summary>
        string Voice(string key) => characterId + "/" + key;
    }
}
