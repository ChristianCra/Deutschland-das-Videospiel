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
        (GameObject standing, GameObject walking) _front, _back;

        /// <summary>Sekunden bis zum nächsten Wechsel. Die Autoampel (Phase 2) schaltet danach.</summary>
        public float SecondsUntilSwitch => Mathf.Max(0f, (IsRed ? redSeconds : greenSeconds) - _timer);

        void Reset()
        {
            // Braucht einen Collider mit "Is Trigger", z. B. einen BoxCollider.
            var col = GetComponent<Collider>();
            if (col != null) col.isTrigger = true;
        }

        void Start()
        {
            if (lightRenderer != null)
            {
                var point = lightRenderer.transform.position;
                var direction = Vector3.ProjectOnPlane(transform.position - point, Vector3.up).normalized;
                if (direction.sqrMagnitude < 0.01f) direction = Vector3.forward;
                var world = lightRenderer.transform.parent;
                var pole = world != null ? world.Find("Ampelmast") : null;
                if (pole != null)
                {
                    var renderer = pole.GetComponent<Renderer>();
                    if (renderer != null) renderer.enabled = false;
                }
                lightRenderer.enabled = false;
                SignalHousing.Pole(transform, new Vector3(point.x, 0f, point.z), point.y);
                _front = SignalHousing.Pedestrian(transform, point + direction * 0.17f, direction);
                _back = SignalHousing.Pedestrian(transform, point - direction * 0.17f, -direction);
            }
            UpdateLight();
        }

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
            if (_front.standing == null) return;
            _front.standing.SetActive(IsRed);
            _back.standing.SetActive(IsRed);
            _front.walking.SetActive(!IsRed);
            _back.walking.SetActive(!IsRed);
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
            GameEvents.RaiseToast($"Bei Rot gegangen! {fineEuro} € Bußgeld, Alman level -{almanPenalty}. Ein Rentner schüttelt den Kopf.");
        }
    }
}
