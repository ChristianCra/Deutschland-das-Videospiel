using Deutschland.Core;
using Deutschland.Player;
using UnityEngine;

namespace Deutschland.World
{
    /// <summary>
    /// Allgemeines Objekt in der Welt: Container, Falschparker, Formular, Feuer ...
    /// Meldet eventId an das Quest-System (Ziel-Typ "interact") und kann einen Gegenstand geben.
    /// </summary>
    public class WorldInteractable : Interactable
    {
        [Tooltip("ID für Questziele vom Typ 'interact', z. B. 'falschparker' oder 'container_17'.")]
        public string eventId;

        [Tooltip("Text nach [E].")]
        public string promptText = "Untersuchen";

        [Tooltip("Optional: Gegenstand, den man bekommt (Ziel-Typ 'collect_item').")]
        public string grantItemId;

        [TextArea] public string message;

        [Tooltip("Nur benutzbar, wenn das aktuelle Ziel dieser Quest zu Objekt oder Gegenstand passt. Leer = kein Questziel nötig.")]
        public string requiredActiveQuestId;

        public string requiredParkedVehicleId;
        public bool oneShot = true;
        public bool hideAfterUse;

        [Tooltip("Optional: Renderer, der nach Benutzung grau wird.")]
        public Renderer markRenderer;

        public int useLimit = 1;
        int _used;
        Color? _unusedColor;
        internal int UseCount => _used;
        internal GameObject ShowAfterUse { get; set; }

        internal void RestoreUseCount(int count)
        {
            _used = Mathf.Clamp(count, 0, useLimit);
            ShowUseState(_used >= useLimit);
        }

        void ShowUseState(bool usedUp)
        {
            if (markRenderer != null && (usedUp || _unusedColor.HasValue))
            {
                var material = markRenderer.material;
                _unusedColor ??= material.color;
                material.color = usedUp ? Color.gray : _unusedColor.Value;
            }
            if (ShowAfterUse != null) ShowAfterUse.SetActive(usedUp);
            if (hideAfterUse) gameObject.SetActive(!usedUp);
        }

        public override string Prompt => promptText;

        public override bool CanInteract
        {
            get
            {
                if (!base.CanInteract || (oneShot && _used >= useLimit)) return false;
                if (string.IsNullOrEmpty(requiredActiveQuestId)) return true;
                var gm = GameManager.Instance;
                var quest = gm?.Database?.GetQuest(requiredActiveQuestId);
                var objective = quest != null ? gm.Quests?.CurrentObjective(quest) : null;
                if (objective == null || !gm.Quests.HasObjectiveItem(objective)) return false;

                return (objective.type == "interact" && objective.targetId == eventId)
                    || (objective.type == "collect_item" && objective.targetId == grantItemId);
            }
        }

        public override void Interact(PlayerInteractor player)
        {
            if (!CanInteract) return;
            if (!string.IsNullOrEmpty(requiredParkedVehicleId)
                && Traffic.TrafficManager.Instance?.IsLoanParkedNear(requiredParkedVehicleId, transform.position, 6f) != true)
            {
                GameEvents.RaiseToast("Stell das Questfahrzeug zuerst hier ab.");
                return;
            }
            if (oneShot) _used++;

            if (!string.IsNullOrEmpty(message)) GameEvents.RaiseToast(message);
            // Reihenfolge wichtig: erst "interact", dann "collect_item" (siehe Die goldene Bohne).
            if (!string.IsNullOrEmpty(eventId)) GameEvents.RaiseInteracted(eventId);
            if (!string.IsNullOrEmpty(grantItemId))
            {
                var gm = GameManager.Instance;
                gm.Inventory.Add(grantItemId);
                GameEvents.RaiseToast($"Erhalten: {gm.Database.ItemName(grantItemId)}");
            }

            if (oneShot && _used < useLimit) return;
            ShowUseState(true);
        }
    }
}
