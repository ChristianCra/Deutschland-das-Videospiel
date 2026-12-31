using Deutschland.Core;
using UnityEngine;

namespace Deutschland.World
{
    /// <summary>
    /// Unsichtbare Zone (Trigger-Collider). Meldet das Betreten an Quests (Ziel-Typ "reach_area"
    /// und Trigger "enter_area") und zeigt den Namen des Gebiets an.
    /// </summary>
    public class AreaTrigger : MonoBehaviour
    {
        public string areaId;
        public string displayName;

        void Reset()
        {
            // Braucht einen Collider mit "Is Trigger", z. B. einen BoxCollider.
            var col = GetComponent<Collider>();
            if (col != null) col.isTrigger = true;
        }

        void OnTriggerEnter(Collider other)
        {
            if (!other.CompareTag("Player")) return;
            if (!string.IsNullOrEmpty(displayName)) GameEvents.RaiseToast(displayName);
            GameEvents.RaiseAreaEntered(areaId);
        }

        // Ziel wurde erst aktiv, als der Spieler schon in der Zone stand.
        void OnTriggerStay(Collider other)
        {
            if (other.CompareTag("Player") && GameManager.Instance?.Quests?.WaitsForArea(areaId) == true)
                GameEvents.RaiseAreaEntered(areaId);
        }
    }
}
