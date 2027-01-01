using System.Collections.Generic;
using Deutschland.Characters;
using Deutschland.Npcs;
using Deutschland.Traffic;
using Deutschland.UI;
using Deutschland.Vehicles;
using Deutschland.Vehicles.Modell;
using Deutschland.World;
using UnityEngine;

namespace Deutschland.Law
{
    /// <summary>
    /// Oberwachtmeister Zollstock auf dem Damenfahrrad. Schneller als Gehen, langsamer als Rennen.
    /// Fährt direkt auf sein Ziel zu, um Häuser herum über die Fußwege der Navigation.
    /// </summary>
    public class ZollstockRad : Verfolger
    {
        const float Tempo = 7.5f;
        const float RadRadius = 0.34f;
        /// <summary>Bis hierhin fährt er heran, näher würde er den Spieler schieben.</summary>
        const float Abstand = 1.6f;

        protected override float Sichtweite => 38f;

        CharacterController _cc;
        Zurufe _stimme;
        Transform _modell;
        readonly List<Transform> _raeder = new List<Transform>();
        List<Vector3> _weg;
        int _schritt;
        float _tempo, _fall, _steckt, _naechsterWeg;

        internal static ZollstockRad Losfahren(Vector3 spieler, NPC npc)
        {
            Vector3 ort;
            // Steht er in der Nähe herum, schwingt er sich von dort aufs Rad. Sonst kommt er um die Ecke.
            if (npc != null && npc.isActiveAndEnabled && !npc.AtHome && npc.WaitingQuest == null && Flach(npc.transform.position, spieler) is > 8f and < 70f)
                ort = npc.transform.position;
            else
            {
                var tm = TrafficManager.Instance;
                if (!tm.FindFreeSpot(2f, out var kante, out float t, 35f, 90f)) return null;
                ort = kante.LanePoint(t, kante.data.width * 0.5f + 1f);
                if (ImBlick(ort, spieler)) return null; // gleich noch einmal woanders
                ort.y = (WorldStreamer.Instance?.Landscape?.Height(ort.x, ort.z) ?? 0f) + 1.1f;
            }
            var go = new GameObject("Zollstock auf dem Damenfahrrad");
            go.transform.position = ort;
            return go.AddComponent<ZollstockRad>();
        }

        void Awake()
        {
            _cc = gameObject.AddComponent<CharacterController>();
            _cc.height = 2f;
            _cc.radius = 0.4f;
            Aufsitzen(Fahndung.Zollstock);
            _stimme = gameObject.AddComponent<Zurufe>();
            _stimme.reichweite = 40f;
            _modell = Damenfahrrad();
        }

        bool _vertretung;

        /// <summary>Zollstock wird für ein Questgespräch gebraucht: Ein Kollege übernimmt das Rad.</summary>
        internal void Vertretung(bool an)
        {
            if (_vertretung == an) return;
            _vertretung = an;
            Aufsitzen(an ? "security" : Fahndung.Zollstock);
        }

        void Aufsitzen(string figur)
        {
            var rig = FigurRig.Attach(gameObject, figur, false);
            rig.Radelt = true;
            // Etwas höher, damit die Füße auf die Pedale kommen und nicht über den Asphalt schleifen.
            if (rig.Visual != null) rig.Visual.localPosition += Vector3.up * 0.14f;
        }

        internal void Rufe(string text, int nummer) => _stimme.Sage(text, _vertretung ? null : $"{Fahndung.Zollstock}/fahndung_zuruf_{nummer}");

        internal override bool Greift(Vector3 spieler)
        {
            float d = Flach(transform.position, spieler);
            if (Mathf.Abs(transform.position.y - spieler.y) > 2.5f) return false;
            return Zurufe.SpielerZuFuss ? d < 2.3f : d < 4.5f && TrafficManager.Instance.PlayerVehicle.SpeedKmh < 10f;
        }

        void Update()
        {
            float dt = Time.deltaTime;
            if (dt <= 0f || Fahndung.Instance == null) return;
            var ziel = Ziel();
            bool verfolgt = Fahndung.Instance.Gesehen;
            float halt = verfolgt ? (Zurufe.SpielerZuFuss ? Abstand : 3f) : 1f;
            float rest = Flach(transform.position, ziel);
            var richtung = Wegpunkt(ziel, verfolgt) - transform.position;
            richtung.y = 0f;

            bool faehrt = !Fahndung.Ruht && rest > halt && richtung.sqrMagnitude > 0.01f;
            _tempo = Mathf.MoveTowards(_tempo, faehrt ? Tempo : 0f, (faehrt ? 5f : 14f) * dt);
            if (richtung.sqrMagnitude > 0.01f)
                transform.rotation = Quaternion.RotateTowards(transform.rotation, Quaternion.LookRotation(richtung), 260f * dt);

            _fall = _cc.isGrounded ? -2f : _fall - 20f * dt;
            var vorher = transform.position;
            _cc.Move((transform.forward * _tempo + Vector3.up * _fall) * dt);
            float gefahren = Flach(vorher, transform.position);
            foreach (var rad in _raeder) rad.Rotate(Vector3.up, -gefahren / RadRadius * Mathf.Rad2Deg, Space.Self);

            // Hängt er an einer Ecke, sucht er sofort einen neuen Weg. Hilft das nicht, kommt er von woanders.
            _steckt = faehrt && gefahren < Tempo * 0.15f * dt ? _steckt + dt : Mathf.Max(0f, _steckt - dt);
            if (transform.position.y < -20f || _steckt > 5f && !ImBlick(transform.position, Fahndung.Instance.LetzterOrt)) Destroy(gameObject);
        }

        /// <summary>Bei freier Fahrt direkt das Ziel, sonst der nächste Punkt auf einem Weg um die Hindernisse.</summary>
        Vector3 Wegpunkt(Vector3 ziel, bool gesehen)
        {
            if (gesehen && _steckt < 0.4f && Flach(transform.position, ziel) < 12f)
            {
                _weg = null;
                return ziel;
            }
            if (Time.time >= _naechsterWeg)
            {
                _naechsterWeg = Time.time + (_steckt > 0.4f ? 1f : 2f);
                var welt = WorldStreamer.Instance;
                _weg = welt == null || Flach(transform.position, ziel) > 130f ? null
                    : QuestRoute.Connect(welt.Map, welt, Boden(transform.position), Boden(ziel));
                _schritt = 1;
            }
            if (_weg == null) return ziel;
            while (_schritt < _weg.Count - 1 && Flach(transform.position, _weg[_schritt]) < 1.5f) _schritt++;
            return _weg[_schritt];
        }

        static Vector3 Boden(Vector3 v) => new Vector3(v.x, 0f, v.z);

        // ---------- Modell ----------

        /// <summary>Damenfahrrad mit tiefem Durchstieg, Korb und Klingel. Der Boden liegt 1 m unter der Figur.</summary>
        Transform Damenfahrrad()
        {
            var w = new GameObject("Damenfahrrad").transform;
            w.SetParent(transform, false);
            w.localPosition = new Vector3(0f, -1f - _cc.skinWidth, 0f);
            var lack = new Color(0.62f, 0.82f, 0.95f);
            var chrom = new Color(0.75f, 0.77f, 0.8f);
            var schwarz = new Color(0.12f, 0.12f, 0.13f);
            var leder = new Color(0.45f, 0.27f, 0.15f);

            Vector3 hinten = new Vector3(0f, RadRadius, -0.5f), vorn = new Vector3(0f, RadRadius, 0.62f);
            Vector3 tret = new Vector3(0f, 0.3f, 0.02f), sattel = new Vector3(0f, 0.8f, -0.17f), kopf = new Vector3(0f, 0.82f, 0.42f);
            foreach (var nabe in new[] { hinten, vorn }) _raeder.Add(Rad(w, nabe, schwarz, chrom));
            Rohr(w, hinten, tret, 0.035f, lack);
            Rohr(w, hinten, sattel + Vector3.down * 0.12f, 0.03f, lack);
            Rohr(w, tret, sattel, 0.04f, lack);
            // Zwei geschwungene Rohre weit unten: daran erkennt man das Damenrad.
            Rohr(w, tret, new Vector3(0f, 0.38f, 0.28f), 0.045f, lack);
            Rohr(w, new Vector3(0f, 0.38f, 0.28f), kopf, 0.045f, lack);
            Rohr(w, new Vector3(0f, 0.48f, -0.02f), new Vector3(0f, 0.52f, 0.26f), 0.035f, lack);
            Rohr(w, new Vector3(0f, 0.52f, 0.26f), kopf + Vector3.up * 0.04f, 0.035f, lack);
            Rohr(w, vorn, kopf, 0.035f, lack);
            Rohr(w, kopf, new Vector3(0f, 1.08f, 0.36f), 0.03f, chrom);
            foreach (float s in new[] { -1f, 1f })
            {
                Rohr(w, new Vector3(0f, 1.08f, 0.36f), new Vector3(s * 0.28f, 1.1f, 0.3f), 0.028f, chrom);
                Rohr(w, new Vector3(s * 0.28f, 1.1f, 0.3f), new Vector3(s * 0.3f, 1.08f, 0.14f), 0.04f, leder);
                Form(w, PrimitiveType.Cube, new Vector3(s * 0.16f, 0.3f, 0.02f), new Vector3(0.12f, 0.03f, 0.09f), schwarz);
            }
            Form(w, PrimitiveType.Sphere, sattel + Vector3.up * 0.04f, new Vector3(0.24f, 0.09f, 0.3f), leder);
            Form(w, PrimitiveType.Cube, new Vector3(0f, 0.74f, -0.52f), new Vector3(0.16f, 0.03f, 0.36f), chrom);
            // Weidenkorb mit dem Strafzettelblock.
            var weide = new Color(0.72f, 0.5f, 0.27f);
            var dunkel = new Color(0.47f, 0.3f, 0.15f);
            Form(w, PrimitiveType.Cube, new Vector3(0f, 0.9f, 0.62f), new Vector3(0.36f, 0.24f, 0.26f), weide);
            for (int i = 0; i < 3; i++) Form(w, PrimitiveType.Cube, new Vector3(0f, 0.82f + i * 0.1f, 0.62f), new Vector3(0.38f, 0.03f, 0.28f), dunkel);
            Form(w, PrimitiveType.Cube, new Vector3(0.07f, 1.06f, 0.62f), new Vector3(0.14f, 0.12f, 0.02f), Color.white);
            Form(w, PrimitiveType.Sphere, new Vector3(0.18f, 1.13f, 0.32f), Vector3.one * 0.07f, chrom);
            Form(w, PrimitiveType.Sphere, new Vector3(0f, 0.72f, 0.56f), Vector3.one * 0.1f, new Color(1f, 0.95f, 0.7f));
            Form(w, PrimitiveType.Cube, new Vector3(0f, 0.7f, -0.71f), new Vector3(0.08f, 0.06f, 0.03f), new Color(0.85f, 0.1f, 0.1f));
            return w;
        }

        static Transform Rad(Transform eltern, Vector3 nabe, Color reifen, Color felge)
        {
            var rad = new GameObject("Rad").transform;
            rad.SetParent(eltern, false);
            rad.localPosition = nabe;
            // Achse des Drehteils (Y) quer zur Fahrt legen.
            rad.localRotation = Quaternion.Euler(0f, 0f, 90f);
            Ring(rad, RadRadius - 0.025f, 0.028f, reifen);
            Ring(rad, RadRadius - 0.06f, 0.014f, felge);
            for (int i = 0; i < 5; i++)
            {
                var q = Quaternion.Euler(0f, i * 36f, 0f);
                Rohr(rad, q * Vector3.right * -0.28f, q * Vector3.right * 0.28f, 0.01f, felge);
            }
            return rad;
        }

        static void Ring(Transform eltern, float radius, float dicke, Color farbe)
        {
            var profil = new Vector2[9];
            for (int i = 0; i < 9; i++)
            {
                float a = i * Mathf.PI / 4f;
                profil[i] = new Vector2(radius + Mathf.Cos(a) * dicke, Mathf.Sin(a) * dicke);
            }
            var go = new GameObject("Ring");
            go.transform.SetParent(eltern, false);
            go.AddComponent<MeshFilter>().sharedMesh = MeshKit.Drehteil(profil, 24);
            go.AddComponent<MeshRenderer>().sharedMaterial = WorldMaterials.Get(farbe);
        }

        static void Rohr(Transform eltern, Vector3 a, Vector3 b, float dicke, Color farbe)
        {
            var t = Form(eltern, PrimitiveType.Cylinder, (a + b) * 0.5f, new Vector3(dicke, Vector3.Distance(a, b) * 0.5f, dicke), farbe);
            t.localRotation = Quaternion.FromToRotation(Vector3.up, b - a);
        }

        static Transform Form(Transform eltern, PrimitiveType form, Vector3 ort, Vector3 groesse, Color farbe)
        {
            var t = VehicleFactory.Prop(eltern, form.ToString(), form, Vector3.zero, groesse, farbe).transform;
            t.localPosition = ort;
            t.localRotation = Quaternion.identity;
            return t;
        }
    }
}
