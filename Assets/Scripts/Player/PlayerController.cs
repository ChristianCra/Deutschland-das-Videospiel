using Deutschland.Core;
using Deutschland.Data;
using UnityEngine;

namespace Deutschland.Player
{
    /// <summary>
    /// Top-down Steuerung mit CharacterController. Bewegung relativ zur Kamera.
    /// Buffs wie der Espresso-Buff erhöhen die Geschwindigkeit für eine Zeit.
    /// </summary>
    [RequireComponent(typeof(CharacterController))]
    public class PlayerController : MonoBehaviour
    {
        public float walkSpeed = 5f;
        public float sprintSpeed = 8.5f;
        public float turnSpeed = 720f;
        public float gravity = -20f;

        [Tooltip("Optional: Renderer, der die Farbe der gewählten Spielfigur bekommt.")]
        public Renderer bodyRenderer;

        public bool InputLocked { get; set; }

        CharacterController _cc;
        Transform _cam;
        float _verticalVelocity;
        float _buffMultiplier = 1f;
        float _buffUntil;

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
            GameEvents.RaiseToast($"{buff.name}: {buff.description} ({buff.duration:0} s)");
        }

        public void Teleport(Vector3 position)
        {
            _cc.enabled = false;
            transform.position = position;
            _cc.enabled = true;
        }

        public void ApplyAppearance(PlayableCharacterData character)
        {
            if (character == null || bodyRenderer == null) return;
            if (ColorUtility.TryParseHtmlString(character.color, out var color))
            {
                // .material erzeugt eine Instanz, damit das geteilte Material unverändert bleibt.
                bodyRenderer.material.color = color;
            }
        }
    }
}
