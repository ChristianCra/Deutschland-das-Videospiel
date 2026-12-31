using System.Collections;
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
        public float sprintSpeed = 11.5f;
        public float turnSpeed = 720f;
        public float gravity = -20f;
        [Min(0.1f)] public float jumpHeight = 1.05f;

        [Header("Vape")]
        public string vapeItemId = "vape";
        public string vapeBuffId = "vape_zug";
        [Tooltip("Sekunden bis zum nächsten Zug.")]
        public float vapeCooldown = 30f;

        [Tooltip("Optional: Renderer, der die Farbe der gewählten Spielfigur bekommt.")]
        public Renderer bodyRenderer;

        public bool InputLocked { get; set; }
        public bool IsClimbing { get; private set; }
        public bool InAir => isActiveAndEnabled && _cc.enabled && !_cc.isGrounded;

        CharacterController _cc;
        Transform _cam;
        TopDownCamera _orbit;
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
        void OnDisable()
        {
            GameEvents.BuffGranted -= OnBuff;
            _verticalVelocity = 0f;
            HorizontalSpeed = 0f;
            if (IsClimbing)
            {
                StopAllCoroutines();
                _cc.enabled = true;
                IsClimbing = false;
            }
        }

        void Start()
        {
            if (Camera.main == null) return;
            _cam = Camera.main.transform;
            _orbit = Camera.main.GetComponent<TopDownCamera>();
        }

        void Update()
        {
            if (IsClimbing) return;
            if (Time.time > _buffUntil) _buffMultiplier = 1f;
            if (!InputLocked && InputReader.VapePressed) TryVape();

            Vector2 input = InputLocked ? Vector2.zero : InputReader.Move;
            Vector3 forward = Vector3.forward, right = Vector3.right;
            if (_orbit != null && _orbit.isActiveAndEnabled)
            {
                forward = _orbit.PlanarForward;
                right = _orbit.PlanarRight;
            }
            else if (_cam != null)
            {
                forward = Vector3.ProjectOnPlane(_cam.forward, Vector3.up).normalized;
                right = Vector3.ProjectOnPlane(_cam.right, Vector3.up).normalized;
            }
            Vector3 move = forward * input.y + right * input.x;
            float speed = (InputReader.SprintHeld ? sprintSpeed : walkSpeed) * _buffMultiplier;

            float dt = Time.deltaTime;
            if (dt <= 0f || !_cc.enabled) return;

            if (_cc.isGrounded)
            {
                if (!InputLocked && InputReader.JumpPressed)
                    _verticalVelocity = Mathf.Sqrt(-2f * gravity * jumpHeight);
                else if (_verticalVelocity <= 0f)
                    _verticalVelocity = -2f;
            }

            float verticalDisplacement = (_verticalVelocity + 0.5f * gravity * dt) * dt;
            _verticalVelocity += gravity * dt;
            var collisions = _cc.Move(move * speed * dt + Vector3.up * verticalDisplacement);
            if ((collisions & CollisionFlags.Above) != 0 && _verticalVelocity > 0f)
                _verticalVelocity = 0f;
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

        internal void ClimbLadder(Vector3 start, Vector3 landing, Vector3 finish, Vector3 facing)
        {
            if (IsClimbing || !_cc.enabled) return;
            float feetOffset = _cc.height * .5f - _cc.center.y + .05f;
            StartCoroutine(Climb(start + Vector3.up * feetOffset,
                landing + Vector3.up * feetOffset, finish + Vector3.up * feetOffset, facing));
        }

        IEnumerator Climb(Vector3 start, Vector3 landing, Vector3 finish, Vector3 facing)
        {
            IsClimbing = true;
            HorizontalSpeed = 0f;
            _cc.enabled = false;
            transform.rotation = Quaternion.LookRotation(facing);
            foreach (var point in new[] { start, landing, finish })
            {
                while ((transform.position - point).sqrMagnitude > .0001f)
                {
                    transform.position = Vector3.MoveTowards(transform.position, point, 3f * Time.deltaTime);
                    yield return null;
                }
            }
            Teleport(finish);
            IsClimbing = false;
        }

        public void Teleport(Vector3 position)
        {
            // Laufendes Klettern abbrechen, sonst zieht es die Figur zurück zur Leiter.
            if (IsClimbing)
            {
                StopAllCoroutines();
                IsClimbing = false;
            }
            _cc.enabled = false;
            transform.position = position;
            _verticalVelocity = 0f;
            _cc.enabled = true;
        }

        public void ApplyAppearance(PlayableCharacterData character, Characters.PlayerLook look = default)
        {
            if (character == null && !look.IsCustom) return;
            // Eigenes Modell aus Resources/Figuren, sonst Kapsel mit Comic-Wackeln.
            Characters.FigurRig.Attach(gameObject, character?.id, true, look);
            if (bodyRenderer == null || character == null) return;
            if (ColorUtility.TryParseHtmlString(character.color, out var color))
            {
                // .material erzeugt eine Instanz, damit das geteilte Material unverändert bleibt.
                bodyRenderer.material.color = color;
            }
        }
    }
}
