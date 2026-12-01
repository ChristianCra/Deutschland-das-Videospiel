using Deutschland.Core;
using Deutschland.Data;
using UnityEngine;

namespace Deutschland.Player
{
    /// <summary>
    /// Top-down Steuerung mit CharacterController. Bewegung relativ zur Kamera.
    /// Buffs wie der Espresso-Buff erhöhen die Geschwindigkeit für eine Zeit.
    /// Mit der Vape im Inventar gibt V einen Zug: kurzer Tempo-Buff plus Dampfwolke.
    /// </summary>
    [RequireComponent(typeof(CharacterController))]
    public class PlayerController : MonoBehaviour
    {
        public float walkSpeed = 5f;
        public float sprintSpeed = 8.5f;
        public float turnSpeed = 720f;
        public float gravity = -20f;

        [Header("Vape")]
        public string vapeItemId = "vape";
        public string vapeBuffId = "vape_zug";
        [Tooltip("Sekunden bis zum nächsten Zug.")]
        public float vapeCooldown = 30f;

        [Tooltip("Optional: Renderer, der die Farbe der gewählten Spielfigur bekommt.")]
        public Renderer bodyRenderer;

        public bool InputLocked { get; set; }

        CharacterController _cc;
        Transform _cam;
        float _verticalVelocity;
        float _buffMultiplier = 1f;
        float _buffUntil;
        float _nextVape;
        float _buffDuration;
        string _buffName;

        /// <summary>Für das HUD: Name des aktiven Tempo-Buffs, sonst null.</summary>
        public string ActiveBuffName => Time.time < _buffUntil && _buffMultiplier != 1f ? _buffName : null;
        /// <summary>Für das HUD: Restzeit des Buffs von 1 (frisch) bis 0.</summary>
        public float BuffRemaining01 => _buffDuration > 0f ? Mathf.Clamp01((_buffUntil - Time.time) / _buffDuration) : 0f;
        int _vapeCount;

        static readonly string[] VapeSprueche =
        {
            "Blaue Razz Eisbonbon. Du riechst jetzt wie ein Jahrmarkt.",
            "Eine Wolke, so groß wie dein Selbstbewusstsein.",
            "Der Rauchmelder im Nachbarhaus wird nervös.",
            "Ein Rentner schüttelt den Kopf. Du läufst einfach schneller weg.",
            "Geschmack: Wassermelone. Nachgeschmack: Reue."
        };

        void Awake()
        {
            _cc = GetComponent<CharacterController>();
            if (bodyRenderer == null) bodyRenderer = GetComponentInChildren<Renderer>();
        }

        void OnEnable() => GameEvents.BuffGranted += OnBuff;
        void OnDisable() => GameEvents.BuffGranted -= OnBuff;

        void Start()
        {
            if (Camera.main != null) _cam = Camera.main.transform;
        }

        void Update()
        {
            if (Time.time > _buffUntil) _buffMultiplier = 1f;
            if (!InputLocked && InputReader.VapePressed) TryVape();

            Vector2 input = InputLocked ? Vector2.zero : InputReader.Move;
            Vector3 forward = Vector3.forward, right = Vector3.right;
            if (_cam != null)
            {
                forward = Vector3.ProjectOnPlane(_cam.forward, Vector3.up).normalized;
                right = Vector3.ProjectOnPlane(_cam.right, Vector3.up).normalized;
            }
            Vector3 move = forward * input.y + right * input.x;
            float speed = (InputReader.SprintHeld ? sprintSpeed : walkSpeed) * _buffMultiplier;

            if (_cc.isGrounded && _verticalVelocity < 0) _verticalVelocity = -2f;
            _verticalVelocity += gravity * Time.deltaTime;

            Vector3 velocity = move * speed + Vector3.up * _verticalVelocity;
            _cc.Move(velocity * Time.deltaTime);
            HorizontalSpeed = (move * speed).magnitude;

            if (move.sqrMagnitude > 0.01f)
            {
                Quaternion target = Quaternion.LookRotation(move, Vector3.up);
                transform.rotation = Quaternion.RotateTowards(transform.rotation, target, turnSpeed * Time.deltaTime);
            }
        }

        void OnBuff(string buffId)
        {
            var gm = GameManager.Instance;
            var buff = gm != null ? gm.Database.GetBuff(buffId) : null;
            if (buff == null) return;
            _buffMultiplier = buff.speedMultiplier;
            _buffUntil = Time.time + buff.duration;
            _buffDuration = buff.duration;
            _buffName = buff.name;
            GameEvents.RaiseToast($"{buff.name}: {buff.description} ({buff.duration:0} s)");
        }

        void TryVape()
        {
            var gm = GameManager.Instance;
            if (gm == null || gm.Paused || gm.Inventory == null) return;
            if (!gm.Inventory.Has(vapeItemId))
            {
                GameEvents.RaiseToast("Du hast keine Vape. Am Tankstellen-Shop gibt es eine Gratisprobe.");
                return;
            }
            if (Time.time < _nextVape)
            {
                GameEvents.RaiseToast($"Noch {Mathf.CeilToInt(_nextVape - Time.time)} s. Die Vape muss erst wieder warm werden.");
                return;
            }
            _nextVape = Time.time + vapeCooldown;
            VapeCloud.Spawn(transform.position + Vector3.up * 1.6f + transform.forward * 0.4f);
            Audio.Sfx.Play("vape");
            GameEvents.RaiseToast(VapeSprueche[_vapeCount++ % VapeSprueche.Length]);
            GameEvents.RaiseBuffGranted(vapeBuffId);
        }

        /// <summary>Tempo am Boden in m/s (für Schritt-Geräusche und später Animationen).</summary>
        public float HorizontalSpeed { get; private set; }

        public void Teleport(Vector3 position)
        {
            _cc.enabled = false;
            transform.position = position;
            _cc.enabled = true;
        }

        public void ApplyAppearance(PlayableCharacterData character)
        {
            if (character == null) return;
            // Eigenes Modell aus Resources/Figuren, sonst Kapsel mit Comic-Wackeln.
            Characters.FigurRig.Attach(gameObject, character.id, true);
            if (bodyRenderer == null) return;
            if (ColorUtility.TryParseHtmlString(character.color, out var color))
            {
                // .material erzeugt eine Instanz, damit das geteilte Material unverändert bleibt.
                bodyRenderer.material.color = color;
            }
        }
    }
}
