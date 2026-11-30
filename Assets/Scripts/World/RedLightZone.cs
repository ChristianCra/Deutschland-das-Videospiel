using Deutschland.Core;
using UnityEngine;

namespace Deutschland.World
{
    /// <summary>
    /// Rote-Ampel-Gesetz: Wer bei Rot über die Fußgängerampel geht, zahlt Bußgeld
    /// und verliert Alman-Level. Auch nachts um drei ohne Autos.
    /// </summary>
    public class RedLightZone : MonoBehaviour
    {
        public float redSeconds = 6f;
        public float greenSeconds = 4f;
        public int fineEuro = 5;
        public int almanPenalty = 1;
        public Renderer lightRenderer;

        public bool IsRed { get; private set; } = true;
        float _timer;

        /// <summary>Sekunden bis zum nächsten Wechsel. Die Autoampel (Phase 2) schaltet danach.</summary>
        public float SecondsUntilSwitch => Mathf.Max(0f, (IsRed ? redSeconds : greenSeconds) - _timer);

        void Reset()
        {
            // Braucht einen Collider mit "Is Trigger", z. B. einen BoxCollider.
            var col = GetComponent<Collider>();
            if (col != null) col.isTrigger = true;
        }

        void Start() => UpdateLight();

        void Update()
        {
            _timer += Time.deltaTime;
            float limit = IsRed ? redSeconds : greenSeconds;
            if (_timer >= limit)
            {
                _timer = 0;
                IsRed = !IsRed;
                UpdateLight();
            }
        }

        void UpdateLight()
        {
            if (lightRenderer != null) lightRenderer.material.color = IsRed ? new Color(0.9f, 0.1f, 0.1f) : new Color(0.1f, 0.85f, 0.2f);
        }

        void OnTriggerEnter(Collider other)
        {
            if (!IsRed || !other.CompareTag("Player")) return;
            var gm = GameManager.Instance;
            if (gm == null || gm.Stats == null) return;
            // Phase 3: Betrag kommt aus dem Bußgeldkatalog (ordnung.json → rot_gegangen).
            if (gm.Ordnung != null)
            {
                gm.Ordnung.Ahnden("rot_gegangen", "Bei Rot gegangen! Ein Rentner schüttelt den Kopf.");
                return;
            }
            gm.Stats.AddBussgeld(fineEuro);
            gm.Stats.AddAlman(-almanPenalty);
            GameEvents.RaiseToast($"Bei Rot gegangen! {fineEuro} € Bußgeld, Alman-Level -{almanPenalty}. Ein Rentner schüttelt den Kopf.");
        }
    }
}
