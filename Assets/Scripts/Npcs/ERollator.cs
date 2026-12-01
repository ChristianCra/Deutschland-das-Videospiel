using System.Collections.Generic;
using Deutschland.Audio;
using Deutschland.Data;
using Deutschland.Dialogue;
using Deutschland.Traffic;
using Deutschland.Vehicles;
using Deutschland.Vehicles.Modell;
using Deutschland.World;
using UnityEngine;

namespace Deutschland.Npcs
{
    /// <summary>
    /// Schradinus' E-Rollator: Die Figur fährt auf dem Gehweg über das Straßennetz (traffic.json) und streamt dabei live.
    /// Über dem Kopf steht LIVE mit Zuschauerzahl, daneben läuft der Chat. Der Lautsprecher vorne spielt ab und zu
    /// den Sound aus StreamingAssets/Sounds/&lt;sound&gt;.mp3 (Standard: krater.mp3).
    /// Kommt der Spieler zu Fuß nah ran oder redet mit ihm, hält er an. Einstellungen: content.json → rollatorFahrten.
    /// </summary>
    public class ERollator : MonoBehaviour
    {
        public RollatorFahrt daten;

        Vector3 _heim;
        RoadGraph.Edge _kante;
        float _t;
        float _tempo;
        Transform _lautsprecher, _membran;
        Transform[] _raeder;
        Sprechblase _live, _chat;
        readonly List<string> _chatZeilen = new List<string>();
        float _naechsterChat, _naechsterSound;
        float _zuschauer, _zielZuschauer;
        float _pulsBis;
        float _fahrtY;

        const float ChatSichtweite = 38f;
        const float SoundReichweite = 90f;
        const int ChatZeilenMax = 4;

        float Zieltempo => Mathf.Max(0.5f, daten.tempoKmh / 3.6f);

        void Start()
        {
            if (daten == null) daten = new RollatorFahrt();
            _heim = transform.position;
            _fahrtY = transform.position.y;
            _zuschauer = _zielZuschauer = Mathf.Max(1, daten.zuschauer);
            _naechsterChat = Time.time + 2f;
            _naechsterSound = Time.time + Random.Range(6f, Mathf.Max(8f, daten.soundPauseMin));
            BaueRollator();
        }

        void Update()
        {
            float dt = Time.deltaTime;
            if (dt <= 0f) return;

            bool spieler = Zurufe.SpielerPosition(out var sp);
            sp.y = transform.position.y;
            float abstand = spieler ? Vector3.Distance(transform.position, sp) : float.MaxValue;
            var dm = DialogueManager.Instance;
            bool redet = dm != null && dm.IsOpen && abstand < 8f;
            bool anhalten = redet || (Zurufe.SpielerZuFuss && abstand < daten.anhalteAbstand);

            if (anhalten)
            {
                _tempo = Mathf.MoveTowards(_tempo, 0f, 5f * dt);
                Vector3 blick = sp - transform.position;
                if (blick.sqrMagnitude > 0.01f)
                    transform.rotation = Quaternion.Slerp(transform.rotation, Quaternion.LookRotation(blick), 6f * dt);
            }
            else
            {
                _tempo = Mathf.MoveTowards(_tempo, Zieltempo, 1.5f * dt);
                Fahren(dt);
            }

            foreach (var r in _raeder) if (r != null) r.Rotate(Vector3.up, _tempo / 0.12f * Mathf.Rad2Deg * dt, Space.Self);
            Stream(abstand);
            Lautsprecher(abstand);
        }

        // ---------- Fahren ----------

        void Fahren(float dt)
        {
            var graph = TrafficManager.Instance != null ? TrafficManager.Instance.Graph : null;
            if (graph == null) return;
            if (_kante == null)
            {
                _kante = StartKante(graph);
                if (_kante == null) return;
                _t = _kante.Project(transform.position);
            }

            _t += _tempo * dt / Mathf.Max(0.5f, _kante.length);
            if (_t >= 1f)
            {
                float rest = (_t - 1f) * _kante.length;
                _kante = NaechsteKante(graph, _kante);
                _t = Mathf.Clamp01(rest / Mathf.Max(0.5f, _kante.length));
            }

            // Ziel auf dem rechten Gehweg. Die Figur fährt hinterher, so werden Ecken und der Start weich.
            Vector3 ziel = _kante.LanePoint(_t, _kante.data.width * 0.5f + 1.6f);
            ziel.y = _fahrtY;
            Vector3 pos = Vector3.MoveTowards(transform.position, ziel, _tempo * 1.4f * dt);
            Vector3 richtung = pos - transform.position;
            transform.position = pos;
            if (richtung.sqrMagnitude > 0.000001f)
                transform.rotation = Quaternion.Slerp(transform.rotation, Quaternion.LookRotation(richtung.normalized), 5f * dt);
        }

        bool Erlaubt(RoadGraph.Edge e)
        {
            if (e == null || e.Closed) return false;
            if (daten.strassenarten != null && daten.strassenarten.Length > 0
                && System.Array.IndexOf(daten.strassenarten, e.data.roadType) < 0) return false;
            if (daten.radius > 0f)
            {
                Vector3 h = _heim;
                h.y = 0f;
                if (Vector3.Distance(e.to.position, h) > daten.radius && Vector3.Distance(e.from.position, h) > daten.radius) return false;
            }
            return true;
        }

        RoadGraph.Edge StartKante(RoadGraph graph)
        {
            RoadGraph.Edge beste = null;
            float besterAbstand = float.MaxValue;
            foreach (var e in graph.edges)
            {
                if (!Erlaubt(e)) continue;
                float d = e.DistanceTo(transform.position);
                if (d < besterAbstand)
                {
                    besterAbstand = d;
                    beste = e;
                }
            }
            if (beste == null) return null;
            // Gleich auf den Gehweg setzen, damit er nicht quer durch Häuser zur Straße fährt.
            float t = beste.Project(transform.position);
            Vector3 p = beste.LanePoint(t, beste.data.width * 0.5f + 1.6f);
            p.y = _fahrtY;
            transform.position = p;
            transform.rotation = Quaternion.LookRotation(beste.direction);
            return beste;
        }

        RoadGraph.Edge NaechsteKante(RoadGraph graph, RoadGraph.Edge jetzt)
        {
            RoadGraph.Edge gewaehlt = null;
            int anzahl = 0;
            foreach (var e in jetzt.to.outgoing)
            {
                if (e == jetzt.reverse || !Erlaubt(e)) continue;
                anzahl++;
                if (Random.Range(0, anzahl) == 0) gewaehlt = e;
            }
            if (gewaehlt != null) return gewaehlt;
            // Sackgasse oder Grenze erreicht: umdrehen. Gehweg wechselt dabei die Straßenseite.
            if (jetzt.reverse != null) return jetzt.reverse;
            return graph.PickNext(jetzt) ?? jetzt;
        }

        // ---------- Stream ----------

        void Stream(float abstand)
        {
            bool sichtbar = abstand < ChatSichtweite;
            if (!sichtbar)
            {
                if (_live != null) Destroy(_live.gameObject);
                if (_chat != null) Destroy(_chat.gameObject);
                _live = _chat = null;
                return;
            }

            // Zuschauer schwanken ein bisschen.
            if (Random.value < Time.deltaTime * 0.6f) _zielZuschauer = Mathf.Max(3f, _zielZuschauer + Random.Range(-25f, 32f));
            _zuschauer = Mathf.MoveTowards(_zuschauer, _zielZuschauer, 40f * Time.deltaTime);

            string liveText = $"LIVE  ·  {Mathf.RoundToInt(_zuschauer):N0} Zuschauer";
            if (_live == null)
                _live = Sprechblase.Zeige(transform, liveText, 3.45f, 0f, new Color(0.86f, 0.16f, 0.16f), Color.white, 0.75f, 0f, 60);
            else
                _live.SetzeText(liveText, 60);

            if (Time.time >= _naechsterChat)
            {
                _naechsterChat = Time.time + Random.Range(2.2f, 4.8f);
                if (daten.chat != null && daten.chat.Length > 0) Chat(daten.chat[Random.Range(0, daten.chat.Length)]);
            }
            if (_chat == null && _chatZeilen.Count > 0)
                _chat = Sprechblase.Zeige(transform, ChatText(), 2.1f, 0f, new Color(0.13f, 0.12f, 0.2f), new Color(0.92f, 0.92f, 1f), 0.6f, 2.4f, 200, TextAnchor.MiddleLeft);
        }

        void Chat(string nachricht)
        {
            string name = daten.chatNamen != null && daten.chatNamen.Length > 0 ? daten.chatNamen[Random.Range(0, daten.chatNamen.Length)] : "Zuschauer";
            _chatZeilen.Add(name + ": " + Sprechblase.Umbrechen(nachricht, 34).Replace("\n", "\n   "));
            while (_chatZeilen.Count > ChatZeilenMax) _chatZeilen.RemoveAt(0);
            if (_chat != null) _chat.SetzeText(ChatText(), 0);
        }

        string ChatText() => "CHAT\n" + string.Join("\n", _chatZeilen);

        // ---------- Lautsprecher ----------

        void Lautsprecher(float abstand)
        {
            // Membran pumpt kurz, solange der Sound läuft.
            if (_membran != null)
            {
                float s = Time.time < _pulsBis ? 1f + 0.25f * Mathf.Abs(Mathf.Sin(Time.time * 28f)) : 1f;
                _membran.localScale = new Vector3(0.2f * s, 0.02f, 0.2f * s);
            }
            if (Time.time < _naechsterSound) return;
            _naechsterSound = Time.time + Random.Range(daten.soundPauseMin, Mathf.Max(daten.soundPauseMin, daten.soundPauseMax));
            if (abstand > SoundReichweite || Time.timeScale == 0f) return;

            string sound = SoundVariante();
            Sfx.PlayAt(sound, _lautsprecher != null ? _lautsprecher.position : transform.position, 1f, 1f);
            _pulsBis = Time.time + 1.6f;
            if (!string.IsNullOrEmpty(daten.soundBlase) && _lautsprecher != null)
                Sprechblase.Zeige(_lautsprecher, "» " + daten.soundBlase + " «", 0.9f, 2.2f, new Color(1f, 0.85f, 0.2f), new Color(0.1f, 0.08f, 0.05f), 0.9f);

            if (abstand < ChatSichtweite && daten.soundChat != null && daten.soundChat.Length > 0)
            {
                for (int i = 0; i < 3; i++) Chat(daten.soundChat[Random.Range(0, daten.soundChat.Length)]);
                _zielZuschauer += Random.Range(40f, 120f);
                _naechsterChat = Time.time + 2.5f;
            }
        }

        string SoundVariante()
        {
            string basis = string.IsNullOrEmpty(daten.sound) ? "krater" : daten.sound;
            var da = new List<string>();
            foreach (var n in new[] { basis, basis + "_2", basis + "_3" }) if (Sfx.Has(n)) da.Add(n);
            return da.Count > 0 ? da[Random.Range(0, da.Count)] : basis;
        }

        // ---------- Modell ----------

        /// <summary>Rollator aus Grundformen vor der Figur. Die Figur steht mit dem Mittelpunkt 1 m über dem Boden.</summary>
        void BaueRollator()
        {
            var wurzel = new GameObject("E-Rollator").transform;
            wurzel.SetParent(transform, false);
            wurzel.localPosition = new Vector3(0f, -1f, 0f);

            var rahmen = new Color(0.55f, 0.58f, 0.62f);
            var schwarz = new Color(0.12f, 0.12f, 0.13f);

            foreach (float x in new[] { -0.32f, 0.32f })
            {
                Teil(wurzel, "Holm hinten", PrimitiveType.Cube, new Vector3(x, 0.52f, 0.55f), new Vector3(0.05f, 0.95f, 0.05f), rahmen);
                Teil(wurzel, "Holm vorn", PrimitiveType.Cube, new Vector3(x, 0.45f, 1.15f), new Vector3(0.05f, 0.8f, 0.05f), rahmen);
                Teil(wurzel, "Unterholm", PrimitiveType.Cube, new Vector3(x, 0.16f, 0.85f), new Vector3(0.05f, 0.05f, 0.65f), rahmen);
                Teil(wurzel, "Griff", PrimitiveType.Cube, new Vector3(x, 0.98f, 0.5f), new Vector3(0.07f, 0.07f, 0.16f), schwarz);
            }
            Teil(wurzel, "Lenker", PrimitiveType.Cube, new Vector3(0f, 0.98f, 0.55f), new Vector3(0.7f, 0.04f, 0.04f), rahmen);
            Teil(wurzel, "Korb", PrimitiveType.Cube, new Vector3(0f, 0.55f, 0.88f), new Vector3(0.58f, 0.24f, 0.42f), new Color(0.18f, 0.45f, 0.75f));
            Teil(wurzel, "Akku", PrimitiveType.Cube, new Vector3(0f, 0.22f, 0.85f), new Vector3(0.38f, 0.14f, 0.26f), new Color(0.98f, 0.8f, 0.2f));

            var raeder = new List<Transform>();
            foreach (float x in new[] { -0.32f, 0.32f })
                foreach (float z in new[] { 0.55f, 1.15f })
                {
                    var rad = Teil(wurzel, "Rad", PrimitiveType.Cylinder, new Vector3(x, 0.12f, z), new Vector3(0.24f, 0.03f, 0.24f), schwarz);
                    rad.localRotation = Quaternion.Euler(0f, 0f, 90f);
                    raeder.Add(rad);
                }
            _raeder = raeder.ToArray();

            // Lautsprecher vorne mit Membran.
            _lautsprecher = Teil(wurzel, "Lautsprecher", PrimitiveType.Cube, new Vector3(0f, 0.86f, 1.18f), new Vector3(0.36f, 0.3f, 0.22f), schwarz);
            _membran = Teil(wurzel, "Membran", PrimitiveType.Cylinder, new Vector3(0f, 0.86f, 1.3f), new Vector3(0.2f, 0.02f, 0.2f), new Color(0.35f, 0.35f, 0.38f));
            _membran.localRotation = Quaternion.Euler(90f, 0f, 0f);

            // Selfie-Stange mit Handy, das ihn filmt, und rotes Aufnahmelicht.
            Teil(wurzel, "Selfie-Stange", PrimitiveType.Cube, new Vector3(0.3f, 1.45f, 0.6f), new Vector3(0.03f, 0.95f, 0.03f), schwarz);
            Teil(wurzel, "Handy", PrimitiveType.Cube, new Vector3(0.3f, 1.95f, 0.6f), new Vector3(0.09f, 0.17f, 0.015f), new Color(0.15f, 0.15f, 0.18f));
            var licht = Teil(wurzel, "Aufnahmelicht", PrimitiveType.Sphere, new Vector3(0.3f, 2.06f, 0.6f), Vector3.one * 0.045f, Color.red);
            licht.GetComponent<Renderer>().sharedMaterial = WorldMaterials.Glow(new Color(0.8f, 0.1f, 0.1f), new Color(1f, 0.15f, 0.1f), true);

            // Sicherheitsfähnchen hinten, ganz Papa-Style.
            Teil(wurzel, "Fahnenstange", PrimitiveType.Cube, new Vector3(-0.32f, 1.6f, 0.52f), new Vector3(0.02f, 1.3f, 0.02f), Color.white);
            Teil(wurzel, "Fähnchen", PrimitiveType.Cube, new Vector3(-0.32f, 2.12f, 0.38f), new Vector3(0.01f, 0.2f, 0.28f), new Color(1f, 0.45f, 0.1f));

            if (!string.IsNullOrEmpty(daten.schild)) Schild(wurzel, daten.schild);
        }

        static Transform Teil(Transform eltern, string name, PrimitiveType form, Vector3 lokal, Vector3 groesse, Color farbe)
        {
            var go = VehicleFactory.Prop(eltern, name, form, eltern.TransformPoint(lokal), groesse, farbe);
            go.transform.localPosition = lokal;
            go.transform.localRotation = Quaternion.identity;
            go.transform.localScale = groesse;
            return go.transform;
        }

        static void Schild(Transform wurzel, string text)
        {
            var go = new GameObject("Schild");
            go.transform.SetParent(wurzel, false);
            go.transform.localPosition = new Vector3(0f, 0.55f, 1.095f);
            // TextMesh liest man von -Z aus, das Schild soll nach vorne (+Z) zeigen.
            go.transform.localRotation = Quaternion.Euler(0f, 180f, 0f);
            var tm = go.AddComponent<TextMesh>();
            tm.font = Fahrzeugmodelle.ComicFont;
            var mr = go.GetComponent<MeshRenderer>();
            mr.sharedMaterial = Fahrzeugmodelle.SchriftMaterial(tm.font);
            mr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            tm.text = Sprechblase.Umbrechen(text, 12);
            tm.color = Color.white;
            tm.anchor = TextAnchor.MiddleCenter;
            tm.alignment = TextAlignment.Center;
            tm.fontSize = 64;
            tm.characterSize = 0.008f;
        }
    }
}
