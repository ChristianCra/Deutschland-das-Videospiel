using Deutschland.Core;
using Deutschland.Player;
using Deutschland.Quests;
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

        [Tooltip("Nur benutzbar, solange diese Quest aktiv ist. Leer = immer.")]
        public string requiredActiveQuestId;

        public bool oneShot = true;
        public bool hideAfterUse;

        [Tooltip("Optional: Renderer, der nach Benutzung grau wird.")]
        public Renderer markRenderer;

        bool _used;

        public override string Prompt => promptText;

        public override bool CanInteract
        {
            get
            {
                if (!base.CanInteract || (oneShot && _used)) return false;
                if (string.IsNullOrEmpty(requiredActiveQuestId)) return true;
                var gm = GameManager.Instance;
                var state = gm != null && gm.Quests != null ? gm.Quests.GetState(requiredActiveQuestId) : null;
                return state != null && state.status == QuestStatus.Active;
            }
        }

        public override void Interact(PlayerInteractor player)
        {
            if (!CanInteract) return;
            _used = true;

            if (!string.IsNullOrEmpty(message)) GameEvents.RaiseToast(message);
            // Reihenfolge wichtig: erst "interact", dann "collect_item" (siehe Die goldene Bohne).
            if (!string.IsNullOrEmpty(eventId)) GameEvents.RaiseInteracted(eventId);
            if (!string.IsNullOrEmpty(grantItemId))
            {
                var gm = GameManager.Instance;
                gm.Inventory.Add(grantItemId);
                GameEvents.RaiseToast($"Erhalten: {gm.Database.ItemName(grantItemId)}");
            }

            if (markRenderer != null) markRenderer.material.color = Color.gray;
            if (hideAfterUse) gameObject.SetActive(false);
        }
    }
}
