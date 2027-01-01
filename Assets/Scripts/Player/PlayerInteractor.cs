using Deutschland.Core;
using Deutschland.Dialogue;
using Deutschland.Npcs;
using Deutschland.UI;
using Deutschland.World;
using UnityEngine;

namespace Deutschland.Player
{
    /// <summary>Sucht das nächste Interactable in Reichweite und löst es mit E aus.</summary>
    public class PlayerInteractor : MonoBehaviour
    {
        public float radius = 2.2f;

        Collider[] _hits = new Collider[16];
        Interactable _current;

        void Update()
        {
            // Im Auto setzt PlayerDriver den Hinweis selbst.
            var driver = PlayerDriver.Instance;
            if ((driver != null && driver.IsDriving) || Koop.KoopManager.FaehrtMit)
            {
                _current = null;
                return;
            }

            var gm = GameManager.Instance;
            bool busy = gm == null || gm.InCharacterSelect || gm.Paused || (DialogueManager.Instance != null && DialogueManager.Instance.BlocksInput)
                        || gm.player?.IsClimbing == true || (driver != null && driver.ChangedThisFrame);
            _current = busy ? null : FindNearest();

            var hud = HUD.Instance;
            if (_current is WorldInteractable { eventId: "falschparker" })
            {
                hud?.SetPrompt($"[{KeyBindings.Label(GameKey.Photo)}] Falschparker fotografieren · Alt für Mauszeiger", TakeQuestPhoto);
                if (InputReader.QuestPhotoPressed || InputReader.InteractPressed) TakeQuestPhoto();
            }
            else
            {
                hud?.SetPrompt(_current != null ? $"[{KeyBindings.Label(GameKey.Interact)}] {_current.Prompt}" : null);
                if (_current != null && InputReader.InteractPressed) _current.Interact(this);
            }
        }

        void TakeQuestPhoto()
        {
            if (_current is not WorldInteractable { eventId: "falschparker", CanInteract: true } target) return;
            target.Interact(this);
            HUD.Instance?.FlashQuestPhoto();
        }

        Interactable FindNearest()
        {
            int count;
            while ((count = Physics.OverlapSphereNonAlloc(transform.position, radius, _hits, ~0, QueryTriggerInteraction.Collide)) == _hits.Length)
                System.Array.Resize(ref _hits, _hits.Length * 2);

            Interactable best = null;
            bool bestIsTurnIn = false;
            float bestDist = float.MaxValue;
            for (int i = 0; i < count; i++)
            {
                var it = _hits[i].GetComponentInParent<Interactable>();
                if (it == null || !it.CanInteract) continue;
                if (it is NPC npc && npc.IsIndoors && !npc.HasLineOfSight(transform.position)) continue;
                bool isTurnIn = it is NPC turnIn && turnIn.WaitingQuest != null;
                float d = (it.transform.position - transform.position).sqrMagnitude;
                if (bestIsTurnIn && !isTurnIn) continue;
                if ((isTurnIn && !bestIsTurnIn) || d < bestDist)
                {
                    bestDist = d;
                    best = it;
                    bestIsTurnIn = isTurnIn;
                }
            }
            return best;
        }

        void OnDrawGizmosSelected()
        {
            Gizmos.color = Color.yellow;
            Gizmos.DrawWireSphere(transform.position, radius);
        }
    }
}
