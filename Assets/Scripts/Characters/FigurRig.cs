using Deutschland.Core;
using Deutschland.Dialogue;
using Deutschland.Player;
using UnityEngine;

namespace Deutschland.Characters
{
    /// <summary>
    /// Anschluss für Figurenmodelle und Animationen.
    ///
    /// Liegt unter Resources/Figuren/&lt;id&gt; ein Modell (FBX oder Prefab, id aus characters.json bzw.
    /// world.json playableCharacters, Ersatz: Resources/Figuren/standard), ersetzt es die Platzhalter-Kapsel.
    /// Hat das Modell einen Animator, bekommt er jedes Frame diese Parameter (fehlende werden übersprungen):
    ///   Tempo (float, m/s) · Sprint (bool) · Redet (bool) · Vape (trigger)
    /// Ohne Animator (also auch bei der Kapsel) wackelt die Figur im Comic-Stil: Hüpfen beim Gehen,
    /// Atmen im Stand, Nicken beim Reden. So sieht man schon heute Bewegung.
    /// Anleitung: Docs/Figuren.md, Animator-Vorlage über Menü Deutschland → Animator-Vorlage für Figuren.
    /// </summary>
    public class FigurRig : MonoBehaviour
    {
        public const string Folder = "Figuren";

        public string figurId;
        public bool isPlayer;

        Transform _visual;
        Vector3 _visualBasePos, _visualBaseScale;
        Animator _animator;
        FigurenPose _pose;
        PlayerController _pc;
        float _phase;
        float _speedSmoothed;
        float _vapeZug = 1f;
        Vector3 _lastPos;

        static readonly int PTempo = Animator.StringToHash("Tempo");
        static readonly int PSprint = Animator.StringToHash("Sprint");
        static readonly int PRedet = Animator.StringToHash("Redet");
        static readonly int PVape = Animator.StringToHash("Vape");
        bool _hasTempo, _hasSprint, _hasRedet, _hasVape;

        /// <summary>Sitzt auf dem Fahrrad und tritt in die Pedale.</summary>
        public bool Radelt { get; set; }

        /// <summary>Was gerade sichtbar ist: das Modell aus Resources/Figuren oder der Platzhalter-Körper.</summary>
        public Transform Visual => _visual;
        /// <summary>Animator des Modells, null bei der Kapsel.</summary>
        public Animator Animator => _animator;
        /// <summary>Zählt bei jedem Modellwechsel hoch, damit Anbauten (z. B. die Dauer-Vape) neu andocken.</summary>
        public int ModellVersion { get; private set; }

        /// <summary>Rig an eine Figur hängen (Spieler oder NPC). Mehrfach aufrufen ist ok, z. B. nach Figurenwechsel.</summary>
        public static FigurRig Attach(GameObject go, string id, bool player, PlayerLook look = default)
        {
            var rig = go.GetComponent<FigurRig>();
            if (rig == null) rig = go.AddComponent<FigurRig>();
            rig.figurId = id;
            rig.isPlayer = player;
            rig.Setup(look);
            return rig;
        }

        void Setup(PlayerLook look)
        {
            _pc = isPlayer ? GetComponent<PlayerController>() : null;
            _lastPos = transform.position;

            // Altes Modell (nach Figurenwechsel) entfernen.
            var old = transform.Find("Modell");
            if (old != null)
            {
                old.name = "Modell (alt)";
                old.gameObject.SetActive(false);
                Destroy(old.gameObject);
            }

            var custom = isPlayer ? look.LoadModel() : null;
            var prefab = custom != null ? custom : LoadModel(figurId);
            if (prefab != null)
            {
                var model = Instantiate(prefab, transform);
                if (custom != null) look.Apply(model);
                model.name = "Modell";
                model.transform.localPosition = new Vector3(0f, -FootOffset(), 0f);
                model.transform.localRotation = Quaternion.identity;
                foreach (var c in model.GetComponentsInChildren<Collider>()) Destroy(c);
                SetPlaceholderVisible(false);
                _visual = model.transform;
                _animator = model.GetComponentInChildren<Animator>();
                if (_animator != null) _animator.applyRootMotion = false;
            }
            else
            {
                SetPlaceholderVisible(true);
                _visual = PlaceholderVisual();
                _animator = null;
            }
            if (_visual != null)
            {
                _visualBasePos = _visual.localPosition;
                _visualBaseScale = _visual.localScale;
            }
            _pose = prefab != null && (_animator == null || _animator.runtimeAnimatorController == null)
                ? FigurenPose.For(_visual, handsInPockets: figurId == "tassenbaron") : null;
            _pose?.Animate(0f, 0f, false, false);
            ReadParameters();
            _phase = Random.value * 10f;
            ModellVersion++;
        }

        internal void AlignModelToFeet()
        {
            if (_visual == null) return;
            float lowest = float.PositiveInfinity;
            foreach (var renderer in _visual.GetComponentsInChildren<Renderer>())
            {
                if (renderer is SkinnedMeshRenderer skin)
                {
                    var mesh = new Mesh();
                    skin.BakeMesh(mesh);
                    foreach (var vertex in mesh.vertices)
                        lowest = Mathf.Min(lowest, skin.transform.TransformPoint(vertex).y);
                    Destroy(mesh);
                }
                else
                    lowest = Mathf.Min(lowest, renderer.bounds.min.y);
            }
            if (float.IsInfinity(lowest)) return;
            var position = _visual.position;
            position.y += transform.position.y - FootOffset() - lowest;
            _visual.position = position;
            _visualBasePos = _visual.localPosition;
        }

        public static GameObject LoadModel(string id)
        {
            GameObject p = null;
            if (!string.IsNullOrEmpty(id)) p = Resources.Load<GameObject>(Folder + "/" + id);
            if (p == null) p = Resources.Load<GameObject>(Folder + "/standard");
            return p;
        }

        /// <summary>Unterkante der Kapsel relativ zum Mittelpunkt (Modelle stehen mit den Füßen auf 0).</summary>
        float FootOffset()
        {
            var cc = GetComponent<CharacterController>();
            if (cc != null) return cc.height * 0.5f - cc.center.y;
            var col = GetComponent<CapsuleCollider>();
            if (col != null) return col.height * 0.5f - col.center.y;
            return 1f;
        }

        /// <summary>Kapsel und Nase ein- oder ausblenden, ohne den Collider anzufassen.</summary>
        void SetPlaceholderVisible(bool visible)
        {
            var model = transform.Find("Modell");
            foreach (var r in GetComponentsInChildren<Renderer>(true))
            {
                if (model != null && r.transform.IsChildOf(model)) continue;
                r.enabled = visible;
            }
        }

        /// <summary>
        /// Bei der Kapsel sitzt das Mesh oft direkt auf dem Objekt mit Collider. Damit das Wackeln den Collider
        /// nicht verbiegt, wandern Mesh und Kinder in ein eigenes Kind "Körper".
        /// </summary>
        Transform PlaceholderVisual()
        {
            var existing = transform.Find("Körper");
            if (existing != null) return existing;
            var mf = GetComponent<MeshFilter>();
            var mr = GetComponent<MeshRenderer>();
            if (mf == null || mr == null)
            {
                // Mesh liegt schon in einem Kind (Spieler-Prefab): das erste sichtbare Kind nehmen.
                var r = GetComponentInChildren<Renderer>();
                return r != null && r.transform != transform ? r.transform : null;
            }
            var body = new GameObject("Körper");
            body.transform.SetParent(transform, false);
            body.AddComponent<MeshFilter>().sharedMesh = mf.sharedMesh;
            var bodyRenderer = body.AddComponent<MeshRenderer>();
            bodyRenderer.sharedMaterials = mr.sharedMaterials;
            // Nase und andere Anbauten wandern mit.
            for (int i = transform.childCount - 1; i >= 0; i--)
            {
                var c = transform.GetChild(i);
                if (c != body.transform && c.GetComponent<Renderer>() != null) c.SetParent(body.transform, true);
            }
            mr.enabled = false;
            if (_pc != null && _pc.bodyRenderer == mr) _pc.bodyRenderer = bodyRenderer;
            return body.transform;
        }

        void ReadParameters()
        {
            _hasTempo = _hasSprint = _hasRedet = _hasVape = false;
            if (_animator == null || _animator.runtimeAnimatorController == null) return;
            foreach (var p in _animator.parameters)
            {
                if (p.nameHash == PTempo && p.type == AnimatorControllerParameterType.Float) _hasTempo = true;
                if (p.nameHash == PSprint && p.type == AnimatorControllerParameterType.Bool) _hasSprint = true;
                if (p.nameHash == PRedet && p.type == AnimatorControllerParameterType.Bool) _hasRedet = true;
                if (p.nameHash == PVape && p.type == AnimatorControllerParameterType.Trigger) _hasVape = true;
            }
        }

        void OnEnable() => GameEvents.BuffGranted += OnBuff;
        void OnDisable() => GameEvents.BuffGranted -= OnBuff;

        void OnBuff(string buffId)
        {
            if (!isPlayer || buffId == null || !buffId.StartsWith("vape")) return;
            if (_hasVape) _animator.SetTrigger(PVape);
        }

        /// <summary>Vape-Zug abspielen: über den Animator-Trigger "Vape" oder über das Skelett ohne Animator (z. B. Monti).</summary>
        public bool SpieleVape()
        {
            if (_hasVape && _animator != null)
            {
                _animator.SetTrigger(PVape);
                return true;
            }
            if (_pose == null) return false;
            _vapeZug = 0f;
            return true;
        }

        bool Talking()
        {
            var dm = DialogueManager.Instance;
            if (dm == null || !dm.IsOpen) return false;
            if (isPlayer) return true;
            var gm = GameManager.Instance;
            var player = gm != null ? gm.player : null;
            return player != null && Vector3.Distance(player.transform.position, transform.position) < 4f;
        }

        void Update()
        {
            if (_visual == null || (!isPlayer && figurId == "schradinus")) return;
            float dt = Time.deltaTime;
            if (dt <= 0f) return;

            float speed;
            if (_pc != null) speed = _pc.HorizontalSpeed;
            else
            {
                Vector3 d = transform.position - _lastPos;
                d.y = 0f;
                speed = d.magnitude / dt;
            }
            _lastPos = transform.position;
            _speedSmoothed = Mathf.Lerp(_speedSmoothed, speed, 1f - Mathf.Exp(-dt * 10f));
            bool sprint = _pc != null && _speedSmoothed > _pc.walkSpeed + 0.5f;
            bool talking = Talking();

            if (_animator != null && _animator.runtimeAnimatorController != null)
            {
                if (_hasTempo) _animator.SetFloat(PTempo, _speedSmoothed);
                if (_hasSprint) _animator.SetBool(PSprint, sprint);
                if (_hasRedet) _animator.SetBool(PRedet, talking);
                return;
            }
            _vapeZug = Mathf.Min(1f, _vapeZug + dt / DauerVape.ZugDauer);
            if (_pose != null && Radelt) _pose.Radeln(dt, _speedSmoothed);
            else if (_pose != null) _pose.Animate(dt, _speedSmoothed, sprint, talking, _pc != null && _pc.InAir, DauerVape.AmMund(_vapeZug));
            else Wobble(dt, talking);
        }

        /// <summary>Comic-Bewegung ohne Animationen: hüpfen, quetschen, atmen, nicken.</summary>
        void Wobble(float dt, bool talking)
        {
            float move = Mathf.Clamp01(_speedSmoothed / 5f);
            _phase += dt * Mathf.Lerp(1.6f, 11f, move);
            float hop = Mathf.Abs(Mathf.Sin(_phase)) * 0.18f * move;
            float breathe = Mathf.Sin(_phase * 1.3f) * 0.025f * (1f - move);
            // Beim Aufkommen breiter und flacher, in der Luft schmaler und länger.
            float squash = (Mathf.Abs(Mathf.Cos(_phase)) - 0.5f) * 0.12f * move + breathe;
            float nod = talking ? Mathf.Sin(Time.time * 9f) * 4f : 0f;
            float lean = move * 6f;

            _visual.localPosition = _visualBasePos + new Vector3(0f, hop, 0f);
            _visual.localScale = Vector3.Scale(_visualBaseScale, new Vector3(1f + squash * 0.6f, 1f - squash, 1f + squash * 0.6f));
            _visual.localRotation = Quaternion.Euler(lean + nod, 0f, 0f);
        }
    }
}
