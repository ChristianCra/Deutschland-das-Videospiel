using System;
using System.Collections.Generic;
using System.Linq;
using Deutschland.Core;
using Deutschland.Data;
using Deutschland.Factions;
using Deutschland.Stats;
using UnityEngine;

namespace Deutschland.Quests
{
    public enum QuestStatus { Locked, Active, Completed }

    /// <summary>Laufzeit-Zustand einer Quest. Wird im Spielstand gespeichert.</summary>
    [Serializable]
    public class QuestRuntime
    {
        public string questId;
        public QuestStatus status = QuestStatus.Locked;
        /// <summary>Trigger aus der Questdatei erfüllt (z. B. Gebiet betreten)?</summary>
        public bool triggered;
        public int objectiveIndex;
        public int progress;
    }

    /// <summary>
    /// Datengetriebenes Quest-System. Liest QuestData aus quests.json,
    /// hört auf GameEvents und schaltet Ziele der Reihe nach weiter.
    /// Reines C# ohne MonoBehaviour, damit es sich leicht testen lässt.
    /// </summary>
    public class QuestManager
    {
        readonly GameDatabase _db;
        readonly PlayerStats _stats;
        readonly Inventory _inventory;
        readonly Dictionary<string, QuestRuntime> _states = new Dictionary<string, QuestRuntime>();

        /// <summary>Wenn true, werden nur Quests mit "prototype": true angeboten (die anderen haben noch keine Szene).</summary>
        public bool PrototypeOnly { get; set; }

        public event Action<QuestData> QuestStarted;
        public event Action<QuestData> QuestCompleted;

        public QuestManager(GameDatabase db, PlayerStats stats, Inventory inventory, List<QuestRuntime> saved = null)
        {
            _db = db;
            _stats = stats;
            _inventory = inventory;

            foreach (var q in db.Quests.quests)
            {
                var state = new QuestRuntime { questId = q.id, triggered = q.trigger == null || q.trigger.type == "none" };
                _states[q.id] = state;
            }
            if (saved != null)
                foreach (var s in saved)
                    if (_states.ContainsKey(s.questId)) _states[s.questId] = s;
            // Folgequests, die es beim Abschluss der Vorgängerquest im Spielstand noch nicht gab.
            foreach (var q in db.Quests.quests)
                if (q.trigger != null && q.trigger.type == "quest_completed" && GetState(q.trigger.target)?.status == QuestStatus.Completed)
                    _states[q.id].triggered = true;
        }

        public void Bind()
        {
            GameEvents.AreaEntered += OnAreaEntered;
            GameEvents.Interacted += OnInteracted;
            GameEvents.ItemCollected += OnItemCollected;
            GameEvents.TalkedTo += OnTalkedTo;
        }

        public void Unbind()
        {
            GameEvents.AreaEntered -= OnAreaEntered;
            GameEvents.Interacted -= OnInteracted;
            GameEvents.ItemCollected -= OnItemCollected;
            GameEvents.TalkedTo -= OnTalkedTo;
        }

        public List<QuestRuntime> ExportStates() => _states.Values.ToList();

        public QuestRuntime GetState(string questId) => _states.TryGetValue(questId, out var s) ? s : null;

        public IEnumerable<QuestData> ActiveQuests =>
            _db.Quests.quests.Where(q => GetState(q.id)?.status == QuestStatus.Active);

        public IEnumerable<QuestData> CompletedQuests =>
            _db.Quests.quests.Where(q => GetState(q.id)?.status == QuestStatus.Completed);

        public QuestObjective CurrentObjective(QuestData quest)
        {
            var s = GetState(quest.id);
            if (s == null || s.status != QuestStatus.Active) return null;
            return s.objectiveIndex < quest.objectives.Length ? quest.objectives[s.objectiveIndex] : null;
        }

        public bool RequirementsMet(QuestData quest)
        {
            if (quest.requirements == null) return true;
            foreach (var c in quest.requirements)
                if (!_stats.Meets(c)) return false;
            return true;
        }

        /// <summary>Lesbarer Text für die erste nicht erfüllte Voraussetzung.</summary>
        public string DescribeUnmet(QuestData quest)
        {
            if (quest.requirements == null) return null;
            foreach (var c in quest.requirements)
            {
                if (_stats.Meets(c)) continue;
                string label = c.stat != null && c.stat.StartsWith("rep:")
                    ? "Ruf bei " + _db.FactionName(c.stat.Substring(4))
                    : PlayerStats.StatLabel(c.stat);
                return $"{label} {c.op} {c.value} (du hast {_stats.Get(c.stat)})";
            }
            return null;
        }

        /// <summary>Quest ist freigeschaltet, Voraussetzungen erfüllt und noch nicht begonnen.</summary>
        public bool IsAvailable(QuestData quest)
        {
            var s = GetState(quest.id);
            if (PrototypeOnly && !quest.prototype) return false;
            return s != null && s.status == QuestStatus.Locked && s.triggered && RequirementsMet(quest);
        }

        /// <summary>Wird vom NPC aufgerufen, bevor er seine Quests anbietet.</summary>
        public void NotifyTalkedToGiver(string characterId)
        {
            foreach (var q in _db.Quests.quests)
                if (q.giverId == characterId && q.trigger != null && q.trigger.type == "talk_to_giver")
                    GetState(q.id).triggered = true;
        }

        public bool Accept(string questId)
        {
            var quest = _db.GetQuest(questId);
            if (quest == null || !IsAvailable(quest)) return false;
            var s = GetState(questId);
            s.status = QuestStatus.Active;
            s.objectiveIndex = 0;
            s.progress = 0;
            QuestStarted?.Invoke(quest);
            GameEvents.RaiseToast($"Neue Quest: {quest.title}");
            GameEvents.RaiseQuestsChanged();
            CheckObjectiveAlreadyDone(quest);
            return true;
        }

        // Bereits gesammelte Gegenstände auf das neue Sammelziel anrechnen.
        void CheckObjectiveAlreadyDone(QuestData quest)
        {
            var obj = CurrentObjective(quest);
            if (obj == null || obj.type != "collect_item") return;
            int missingProgress = _inventory.Count(obj.targetId) - GetState(quest.id).progress;
            if (missingProgress > 0) Advance(quest, missingProgress);
        }

        internal void ReconcileCollectionProgress()
        {
            foreach (var quest in ActiveQuests.ToList()) CheckObjectiveAlreadyDone(quest);
        }

        internal bool WaitsForArea(string areaId)
        {
            foreach (var q in _db.Quests.quests)
            {
                var obj = CurrentObjective(q);
                if (obj != null && obj.type == "reach_area" && obj.targetId == areaId) return true;
            }
            return false;
        }

        void OnAreaEntered(string areaId)
        {
            foreach (var q in _db.Quests.quests)
            {
                var s = GetState(q.id);
                if (!s.triggered && q.trigger != null && q.trigger.type == "enter_area" && q.trigger.target == areaId)
                {
                    s.triggered = true;
                    GameEvents.RaiseQuestsChanged();
                }
            }
            Progress("reach_area", areaId);
        }

        void OnInteracted(string eventId) => Progress("interact", eventId);
        void OnItemCollected(string itemId) => Progress("collect_item", itemId);
        void OnTalkedTo(string characterId) => Progress("talk_to", characterId);

        /// <summary>
        /// True, wenn das Gespräch mit dieser Figur gerade ein Questziel erfüllt.
        /// Der NPC nutzt das, um den Abschluss-Dialog zu zeigen.
        /// </summary>
        public QuestData QuestWaitingForTalk(string characterId)
        {
            foreach (var q in ActiveQuests)
            {
                var obj = CurrentObjective(q);
                if (obj != null && obj.type == "talk_to" && obj.targetId == characterId && HasObjectiveItem(obj)) return q;
            }
            return null;
        }

        internal bool HasObjectiveItem(QuestObjective objective) =>
            string.IsNullOrEmpty(objective.consumeItemId) || _inventory.Count(objective.consumeItemId) >= Math.Max(1, objective.consumeItemCount);

        void Progress(string type, string targetId)
        {
            // ToList, weil Advance den Zustand ändern kann.
            foreach (var q in ActiveQuests.ToList())
            {
                var obj = CurrentObjective(q);
                if (obj != null && obj.type == type && obj.targetId == targetId
                    && (string.IsNullOrEmpty(obj.consumeItemId) || _inventory.Remove(obj.consumeItemId, Math.Max(1, obj.consumeItemCount))))
                    Advance(q, 1);
            }
        }

        void Advance(QuestData quest, int amount)
        {
            var s = GetState(quest.id);
            var obj = CurrentObjective(quest);
            if (obj == null) return;

            s.progress += amount;
            if (s.progress < Math.Max(1, obj.count))
            {
                GameEvents.RaiseToast($"{obj.description}: {s.progress}/{obj.count}");
                GameEvents.RaiseQuestsChanged();
                return;
            }

            s.objectiveIndex++;
            s.progress = 0;
            if (s.objectiveIndex >= quest.objectives.Length)
            {
                Complete(quest);
                return;
            }
            GameEvents.RaiseToast($"Ziel erledigt: {obj.description}");
            GameEvents.RaiseQuestsChanged();
            CheckObjectiveAlreadyDone(quest);
        }

        void Complete(QuestData quest)
        {
            var s = GetState(quest.id);
            s.status = QuestStatus.Completed;
            int almanGain = Math.Max(1, quest.reward?.almanLevel ?? 0);
            _stats.AddAlman(almanGain);
            GrantReward(quest);

            foreach (var other in _db.Quests.quests)
                if (other.trigger != null && other.trigger.type == "quest_completed" && other.trigger.target == quest.id)
                    GetState(other.id).triggered = true;

            GameEvents.RaiseToast($"Quest abgeschlossen: {quest.title}. Alman level +{almanGain}.");
            QuestCompleted?.Invoke(quest);
            GameEvents.RaiseQuestFinished(quest.id);
            GameEvents.RaiseQuestsChanged();
        }

        void GrantReward(QuestData quest)
        {
            var r = quest.reward;
            if (r == null) return;
            // Phase 5: Höherer Rang bei der Fraktion der Quest = mehr Geld, Internet-Ruhm = mehr Ruf.
            int money = r.money > 0 ? Mathf.RoundToInt(r.money * FactionSystem.QuestMoneyMultiplier(_db, _stats, quest.faction)) : r.money;
            if (money != 0) _stats.AddMoney(money);
            if (money > r.money) GameEvents.RaiseToast($"Fraktionsbonus: +{money - r.money} €");
            int ruf = r.ruf + Mathf.RoundToInt(FactionSystem.Perk(_db, _stats, "ruf_bonus"));
            if (ruf != 0) _stats.AddRuf(ruf);
            foreach (var rep in r.factionRep) FactionSystem.GiveRep(_db, _stats, rep.faction, rep.amount);
            foreach (var t in r.titles) _stats.AddTitle(t);
            foreach (var u in r.unlocks) _stats.AddUnlock(u);
            foreach (var i in r.items) _inventory.Add(i);
            foreach (var b in r.buffs) GameEvents.RaiseBuffGranted(b);
        }
    }
}
