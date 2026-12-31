using Deutschland.Player;
using UnityEngine;

namespace Deutschland.Characters
{
    /// <summary>
    /// Figur hat immer eine Vape in der Hand und nimmt alle paar Sekunden einen Zug: Hand zum Mund,
    /// LED glüht, dann pustet sie eine Comic-Dampfwolke aus. Eingeschaltet über "dauerVape": true in
    /// characters.json (Monti).
    ///
    /// Andocken, damit es auch mit Christians eigenen Modellen klappt (Reihenfolge):
    ///   1. Leeres Objekt "VapeHalter" irgendwo im Modell (z. B. als Kind der rechten Hand) → Vape sitzt genau dort.
    ///   2. Humanoid-Rig → rechte Hand.
    ///   3. Knochen mit üblichem Namen (RightHand, Right_Hand, Hand_R, hand.R, mixamorig:RightHand).
    ///   4. Sonst (Kapsel oder Modell ohne Knochen) → vor dem Körper, auf Hüfthöhe rechts.
    /// Bei 1–3 bewegt die Animation die Hand (Animator-Trigger "Vape", siehe Docs/Figuren.md),
    /// bei 4 schwebt die Vape selbst zum Mund und zurück.
    /// </summary>
    public class DauerVape : MonoBehaviour
    {
        public const string AnkerName = "VapeHalter";
        const string VapeName = "Dauer-Vape";
        static readonly string[] HandNamen = { "RightHand", "Right_Hand", "Hand_R", "hand.R", "Hand.R", "hand_r", "mixamorig:RightHand", "R_Hand", "Bip01 R Hand" };
        static readonly string[] KopfNamen = { "Head", "head", "mixamorig:Head", "Bip01 Head" };

        public Color farbe = new Color(0.56f, 0.27f, 0.68f);
        public Color ledFarbe = new Color(0.2f, 0.85f, 1f);
        public float pauseMin = 5f, pauseMax = 11f;
        /// <summary>Weiter weg werden keine Wolken gebaut, der Zug läuft trotzdem.</summary>
        public float sichtweite = 60f;
        /// <summary>Bis zu diesem Abstand hört man das Ziehen.</summary>
        public float hoerweite = 14f;

        internal const float ZugDauer = 1.8f;
        const float Ausatmen = 0.72f;
        static readonly Vector3 GroesseVape = new Vector3(0.06f, 0.14f, 0.03f);

        FigurRig _rig;
        int _version = -1;
        Transform _vape;
        Transform _anker;
        Transform _kopf;
        bool _schwebt;
        Vector3 _hand, _mund;
        Quaternion _handDreh, _mundDreh;
        float _hoeheMund;
        Material _led;
        float _naechsterZug;
        float _zug = -1f;
        bool _ausgeatmet;

        void Start()
        {
            _naechsterZug = Time.time + Random.Range(1.5f, pauseMin);
        }

        void Update()
        {
            if (_rig == null) _rig = GetComponent<FigurRig>();
            if (_vape == null || (_rig != null && _rig.ModellVersion != _version)) Andocken();
            if (_vape == null) return;

            float dt = Time.deltaTime;
            if (dt <= 0f) return;

            if (_zug < 0f && Time.time >= _naechsterZug)
            {
                _zug = 0f;
                _ausgeatmet = false;
                if (_rig != null) _rig.SpieleVape();
            }

            float ziehen = 0f;
            if (_zug >= 0f)
            {
                _zug += dt / ZugDauer;
                float amMund = AmMund(_zug);
                ziehen = _zug >= 0.25f && _zug < 0.62f ? 1f : 0f;
                if (_schwebt)
                {
                    _vape.localPosition = Vector3.Lerp(_hand, _mund, amMund);
                    _vape.localRotation = Quaternion.Slerp(_handDreh, _mundDreh, amMund);
                }
                if (!_ausgeatmet && _zug >= Ausatmen)
                {
                    _ausgeatmet = true;
                    Auspusten();
                }
                if (_zug >= 1f)
                {
                    _zug = -1f;
                    _naechsterZug = Time.time + Random.Range(pauseMin, pauseMax);
                    if (_schwebt)
                    {
                        _vape.localPosition = _hand;
                        _vape.localRotation = _handDreh;
                    }
                }
            }

            if (_led != null && _led.HasProperty("_EmissionColor"))
            {
                float flackern = ziehen > 0f ? 2.2f + Mathf.Sin(Time.time * 40f) * 0.4f : 0.35f;
                _led.SetColor("_EmissionColor", ledFarbe * flackern);
            }
        }

        /// <summary>Hand am Mund (0..1) während eines Zugs: 0–0.3 hin, 0.3–0.6 ziehen, 0.6–1 zurück.</summary>
        internal static float AmMund(float zug) =>
            zug < 0.3f ? Glatt(zug / 0.3f) : zug < 0.6f ? 1f : 1f - Glatt((zug - 0.6f) / 0.4f);

        static float Glatt(float t) => Mathf.SmoothStep(0f, 1f, Mathf.Clamp01(t));

        void Auspusten()
        {
            Vector3 vorne = transform.forward;
            Vector3 mund = MundWelt();
            float abstand = Npcs.Zurufe.AbstandZumSpieler(mund);
            if (abstand <= sichtweite)
                VapeCloud.Spawn(mund + vorne * 0.2f, Random.Range(1.1f, 1.6f), vorne * 0.7f);
            if (abstand <= hoerweite)
                Audio.Sfx.PlayAt("vape", mund, 0.55f, 0.5f);
        }

        Vector3 MundWelt()
        {
            if (_kopf != null) return _kopf.position + transform.forward * 0.12f - Vector3.up * 0.06f;
            var bezug = _rig != null && _rig.Visual != null ? _rig.Visual : transform;
            return bezug.TransformPoint(new Vector3(0f, _hoeheMund, 0f)) + transform.forward * 0.4f;
        }

        // ---------- Andocken ----------

        void Andocken()
        {
            if (_vape != null) Destroy(_vape.gameObject);
            _vape = null;
            _kopf = null;
            _anker = null;
            _version = _rig != null ? _rig.ModellVersion : 0;

            var visual = _rig != null ? _rig.Visual : null;
            var modell = transform.Find("Modell");
            if (modell != null && visual == modell)
            {
                var animator = _rig.Animator;
                _anker = Suche(modell, AnkerName);
                if (_anker == null && animator != null && animator.isHuman) _anker = animator.GetBoneTransform(HumanBodyBones.RightHand);
                if (_anker == null) foreach (var n in HandNamen) if ((_anker = Suche(modell, n)) != null) break;
                if (animator != null && animator.isHuman) _kopf = animator.GetBoneTransform(HumanBodyBones.Head);
                if (_kopf == null) foreach (var n in KopfNamen) if ((_kopf = Suche(modell, n)) != null) break;
            }

            if (_anker != null)
            {
                // Am Knochen: die Animation macht die Bewegung, die Vape sitzt fest in der Hand.
                _schwebt = false;
                _vape = Baue(_anker).transform;
                _vape.localPosition = Vector3.zero;
                _vape.localRotation = Quaternion.identity;
                Weltgroesse(_vape, _anker);
                if (_anker.name != AnkerName)
                {
                    // Handknochen sitzen am Handgelenk: Vape in die Finger, Mundstück nach vorn (am Mund zeigt es zum Gesicht).
                    _vape.position = _anker.position + modell.TransformVector(new Vector3(0f, -0.1f, 0.06f));
                    _vape.rotation = Quaternion.LookRotation(-modell.up, modell.forward);
                }
                return;
            }

            // Kapsel oder Modell ohne Knochen: Vape schwebt vor dem Körper und fliegt zum Mund.
            var parent = visual != null ? visual : transform;
            float hoehe = Hoehe(parent, out float boden);
            _hoeheMund = boden + hoehe * 0.8f;
            _schwebt = true;
            _hand = new Vector3(0.42f, boden + hoehe * 0.5f, 0.38f);
            _mund = new Vector3(0.1f, _hoeheMund - 0.05f, 0.5f);
            _handDreh = Quaternion.Euler(0f, 0f, -12f);
            _mundDreh = Quaternion.Euler(-70f, 0f, 20f);
            _vape = Baue(parent).transform;
            _vape.localPosition = _hand;
            _vape.localRotation = _handDreh;
            Weltgroesse(_vape, parent);
        }

        /// <summary>Höhe der sichtbaren Figur in lokalen Koordinaten (Kapsel: 2 m, Unterkante -1).</summary>
        static float Hoehe(Transform t, out float boden)
        {
            boden = -1f;
            var rs = t.GetComponentsInChildren<Renderer>();
            bool gefunden = false;
            var b = new Bounds();
            foreach (var r in rs)
            {
                if (IstVape(r.transform)) continue;
                if (!gefunden) { b = r.bounds; gefunden = true; }
                else b.Encapsulate(r.bounds);
            }
            if (!gefunden) return 2f;
            float unten = t.InverseTransformPoint(new Vector3(b.center.x, b.min.y, b.center.z)).y;
            float oben = t.InverseTransformPoint(new Vector3(b.center.x, b.max.y, b.center.z)).y;
            boden = unten;
            return Mathf.Max(0.5f, oben - unten);
        }

        /// <summary>Vape immer gleich groß, egal wie der Knochen skaliert ist (FBX oft 0,01 oder 100).</summary>
        static void Weltgroesse(Transform vape, Transform parent)
        {
            var s = parent.lossyScale;
            vape.localScale = new Vector3(1f / NichtNull(s.x), 1f / NichtNull(s.y), 1f / NichtNull(s.z));
        }

        static float NichtNull(float v) => Mathf.Abs(v) < 0.0001f ? 1f : v;

        static Transform Suche(Transform root, string name)
        {
            if (root.name == name) return root;
            for (int i = 0; i < root.childCount; i++)
            {
                var f = Suche(root.GetChild(i), name);
                if (f != null) return f;
            }
            return null;
        }

        /// <summary>Pod-Vape aus drei Grundformen: Gehäuse, Mundstück, LED.</summary>
        GameObject Baue(Transform parent)
        {
            var root = new GameObject(VapeName);
            root.transform.SetParent(parent, false);

            Teil(root.transform, "Gehäuse", PrimitiveType.Cube, Vector3.zero, GroesseVape, World.WorldMaterials.Lack(farbe, 0.6f));
            Teil(root.transform, "Mundstück", PrimitiveType.Cylinder, new Vector3(0f, GroesseVape.y * 0.5f + 0.02f, 0f),
                new Vector3(0.035f, 0.02f, 0.02f), World.WorldMaterials.Lack(new Color(0.08f, 0.08f, 0.1f), 0.7f));

            if (_led != null) Destroy(_led);
            _led = new Material(World.WorldMaterials.Get(ledFarbe));
            _led.EnableKeyword("_EMISSION");
            Teil(root.transform, "LED", PrimitiveType.Sphere, new Vector3(0f, -GroesseVape.y * 0.25f, GroesseVape.z * 0.5f),
                Vector3.one * 0.018f, _led);
            return root;
        }

        static void Teil(Transform parent, string name, PrimitiveType form, Vector3 pos, Vector3 groesse, Material mat)
        {
            var go = GameObject.CreatePrimitive(form);
            go.name = name;
            Destroy(go.GetComponent<Collider>());
            go.transform.SetParent(parent, false);
            go.transform.localPosition = pos;
            go.transform.localScale = groesse;
            var r = go.GetComponent<Renderer>();
            r.sharedMaterial = mat;
            r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
        }

        void OnDestroy()
        {
            if (_led != null) Destroy(_led);
        }

        /// <summary>Die Vape selbst zählt nicht zur Höhe der Figur.</summary>
        static bool IstVape(Transform t)
        {
            for (; t != null; t = t.parent) if (t.name == VapeName) return true;
            return false;
        }
    }
}
