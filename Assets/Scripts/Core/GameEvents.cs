using System;
using UnityEngine;

namespace Deutschland.Core
{
    /// <summary>
    /// Zentraler Event-Bus. Welt-Objekte melden, was passiert ist,
    /// das Quest-System und die UI hören zu. So kennen sich die Systeme nicht direkt.
    /// </summary>
    public static class GameEvents
    {
        public static event Action<string> AreaEntered;
        public static event Action<string> Interacted;
        public static event Action<string> ItemCollected;
        public static event Action<string> TalkedTo;
        public static event Action<string> BuffGranted;
        public static event Action<string> Toast;
        public static event Action<string> SilentToast;
        public static event Action StatsChanged;
        public static event Action QuestsChanged;
        /// <summary>Eine Quest ist abgeschlossen (ID). Statisch, weil der QuestManager beim Laden neu entsteht.</summary>
        public static event Action<string> QuestFinished;
        /// <summary>Verkehrsverstoß des Spielers (ID, Bußgeld in €). Phase 3 hängt hier Flensburg-Punkte an.</summary>
        public static event Action<string, int> TrafficViolation;

        public static void RaiseAreaEntered(string areaId) => AreaEntered?.Invoke(areaId);
        public static void RaiseInteracted(string eventId) => Interacted?.Invoke(eventId);
        public static void RaiseItemCollected(string itemId) => ItemCollected?.Invoke(itemId);
        public static void RaiseTalkedTo(string characterId) => TalkedTo?.Invoke(characterId);
        public static void RaiseBuffGranted(string buffId) => BuffGranted?.Invoke(buffId);
        public static void RaiseToast(string message) => Toast?.Invoke(message);
        public static void RaiseSilentToast(string message) => SilentToast?.Invoke(message);
        public static void RaiseStatsChanged() => StatsChanged?.Invoke();
        public static void RaiseQuestsChanged() => QuestsChanged?.Invoke();
        public static void RaiseQuestFinished(string questId) => QuestFinished?.Invoke(questId);
        public static void RaiseTrafficViolation(string violationId, int euro) => TrafficViolation?.Invoke(violationId, euro);

        // Statische Events überleben sonst einen Play-Mode-Start ohne Domain Reload.
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void ResetStatics()
        {
            AreaEntered = null;
            Interacted = null;
            ItemCollected = null;
            TalkedTo = null;
            BuffGranted = null;
            Toast = null;
            SilentToast = null;
            StatsChanged = null;
            QuestsChanged = null;
            QuestFinished = null;
            TrafficViolation = null;
        }
    }
}
