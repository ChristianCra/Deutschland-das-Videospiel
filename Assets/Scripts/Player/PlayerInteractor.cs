using Deutschland.Core;
using Deutschland.Dialogue;
using Deutschland.UI;
using Deutschland.World;
using UnityEngine;

namespace Deutschland.Player
{
    /// <summary>Sucht das nächste Interactable in Reichweite und löst es mit E aus.</summary>
    public class PlayerInteractor : MonoBehaviour
    {
        public float radius = 2.2f;

        readonly Collider[] _hits = new Collider[16];
        Interactable _current;

        void Update()
        {
            // Im Auto setzt PlayerDriver den Hinweis selbst.
            var driver = PlayerDriver.Instance;
            if (driver != null && driver.IsDriving)
            {
                _current = null;
                return;
            }

            var gm = GameManager.Instance;
            bool busy = gm == null || gm.InCharacterSelect || gm.Paused || (DialogueManager.Instance != null && DialogueManager.Instance.BlocksInput)
                        || (driver != null && driver.ChangedThisFrame);
            _current = busy ? null : FindNearest();

            if (HUD.Instance != null)
                HUD.Instance.SetPrompt(_current != null ? $"[E] {_current.Prompt}" : null);

            if (_current != null && InputReader.InteractPressed)
                _current.Interact(this);
        }

        Interactable FindNearest()
        {
            int count = Physics.OverlapSphereNonAlloc(transform.position, radius, _hits, ~0, QueryTriggerInteraction.Collide);
            Interactable best = null;
            float bestDist = float.MaxValue;
            for (int i = 0; i < count; i++)
            {
                var it = _hits[i].GetComponentInParent<Interactable>();
                if (it == null || !it.CanInteract) continue;
                float d = (it.transform.position - transform.position).sqrMagnitude;
                if (d < bestDist)
                {
                    bestDist = d;
                    best = it;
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
