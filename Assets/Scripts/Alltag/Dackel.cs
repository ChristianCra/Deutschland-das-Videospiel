using System.Collections.Generic;
using Deutschland.Core;
using Deutschland.Dialogue;
using Deutschland.Vehicles;
using Deutschland.World;
using UnityEngine;

namespace Deutschland.Alltag
{
    /// <summary>
    /// Ein Dackel als Begleiter. Im Tierheim adoptieren und benennen, danach läuft er hinterher,
    /// sitzt beim Autofahren mit drin und apportiert ab und zu Müll. Er braucht Gassi und Futter,
    /// sonst bellt er, auch in der Ruhezeit. Jeden Monat wird Hundesteuer fällig. G = rufen und streicheln.
    /// Platzhalter aus Grundformen; ein eigenes Modell unter Resources/Figuren/dackel ersetzt ihn.
    /// </summary>
    public class Dackel
    {
        readonly AlltagSystem _sys;
        GameObject _hund;
        Animator _anim;
        Vector3 _letztePos;
        float _bisFund = 60f, _bisBellen = 30f;
        int _letzterMonat = -1;

        DackelData D => _sys.Daten.dackel;
        DackelState S => _sys.State.dackel;

        public bool Hat => S != null && S.adoptiert;
        public string Name => Hat ? S.name : "Dackel";

        public Dackel(AlltagSystem sys) => _sys = sys;

        public void Binde(AlltagObjekt obj)
        {
            obj.PromptFn = () => Hat ? $"{obj.Ort.label}: Futter kaufen" : $"{obj.Ort.label}: Dackel adoptieren ({D.schutzgebuehr} €)";
            obj.Benutzen = () => Tierheim(obj.Ort.label ?? "Tierheim");
        }

        void Tierheim(string titel)
        {
            var dm = DialogueManager.Instance;
            var gm = GameManager.Instance;
            if (dm == null || gm == null) return;
            var choices = new List<DialogueChoice>();
            if (!Hat)
            {
                if (gm.Stats.kontostand < D.schutzgebuehr)
                {
                    dm.Show(new[] { new DialogueLine(titel, $"Die Schutzgebühr beträgt {D.schutzgebuehr} €. Und wir machen eine Vorkontrolle. Komm wieder, wenn du flüssig bist.") });
                    return;
                }
                foreach (var n in D.namen)
                {
                    string name = n;
                    choices.Add(new DialogueChoice(name, () => Adoptiere(name)));
                    if (choices.Count >= 6) break;
                }
                choices.Add(new DialogueChoice("Doch nicht", null));
                dm.Show(new[]
                {
                    new DialogueLine(titel, "Ein Rauhaardackel, drei Jahre, stur wie ein Finanzbeamter. Er mag Wurst, Schuhe und niemanden."),
                    new DialogueLine(titel, $"Schutzgebühr {D.schutzgebuehr} €, Hundesteuer {D.hundesteuer} € im Monat. Wie soll er heißen?")
                }, choices);
                return;
            }
            choices.Add(new DialogueChoice($"Futter kaufen ({D.futterPreis} €)", Fuettern));
            choices.Add(new DialogueChoice("Nichts", null));
            dm.Show(new[] { new DialogueLine(titel, $"Wie geht's {S.name}? Laune: {Laune()}.") }, choices);
        }

        void Adoptiere(string name)
        {
            var gm = GameManager.Instance;
            gm.Stats.AddMoney(-D.schutzgebuehr);
            gm.Stats.AddAlman(2);
            S.adoptiert = true;
            S.name = name;
            S.zufriedenheit = 80f;
            _letzterMonat = _sys.Monat;
            _sys.Zaehle("dackel_adoptiert");
            GameEvents.RaiseToast($"{name} gehört jetzt zu dir! [G] ruft und streichelt. Alman +2.");
            Spawne();
        }

        void Fuettern()
        {
            var gm = GameManager.Instance;
            if (gm.Stats.kontostand < D.futterPreis)
            {
                GameEvents.RaiseToast($"Kein Geld für Futter. {S.name} schaut dich vorwurfsvoll an.");
                return;
            }
            gm.Stats.AddMoney(-D.futterPreis);
            S.zufriedenheit = Mathf.Min(100f, S.zufriedenheit + 35f);
            GameEvents.RaiseToast($"{S.name} frisst in 4 Sekunden alles auf und will mehr.");
        }

        string Laune() => S.zufriedenheit > 70f ? "bestens" : S.zufriedenheit > 40f ? "geht so" : S.zufriedenheit > 15f ? "beleidigt" : "kurz vor dem Aufstand";

        /// <summary>Nach Laden oder neuem Spiel: Hund passend da oder weg.</summary>
        public void Zuruecksetzen()
        {
            if (_hund != null) Object.Destroy(_hund);
            _hund = null;
            _letzterMonat = _sys.Monat;
            if (Hat) Spawne();
        }

        void Spawne()
        {
            if (_hund != null) return;
            var p = AlltagSystem.SpielerPosition;
            var prefab = Resources.Load<GameObject>("Figuren/dackel");
            _hund = prefab != null ? Object.Instantiate(prefab) : BauePlatzhalter();
            _hund.name = "Dackel " + S.name;
            _hund.transform.position = new Vector3(p.x + 1.5f, 0f, p.z - 1.5f);
            _anim = _hund.GetComponentInChildren<Animator>();
            foreach (var c in _hund.GetComponentsInChildren<Collider>()) Object.Destroy(c);
            VehicleFactory.Label(_hund, S.name, 1.1f, new Color(1f, 0.9f, 0.55f));
            _letztePos = p;
        }

        static GameObject BauePlatzhalter()
        {
            var root = new GameObject("Dackel");
            var braun = new Color(0.45f, 0.26f, 0.12f);
            var dunkel = new Color(0.25f, 0.13f, 0.06f);
            VehicleFactory.Prop(root.transform, "Körper", PrimitiveType.Capsule, new Vector3(0f, 0.32f, 0f), new Vector3(0.3f, 0.45f, 0.3f), braun).transform.localRotation = Quaternion.Euler(90f, 0f, 0f);
            VehicleFactory.Prop(root.transform, "Kopf", PrimitiveType.Sphere, new Vector3(0f, 0.45f, 0.5f), new Vector3(0.26f, 0.24f, 0.3f), braun);
            VehicleFactory.Prop(root.transform, "Schnauze", PrimitiveType.Cube, new Vector3(0f, 0.41f, 0.68f), new Vector3(0.12f, 0.1f, 0.14f), dunkel);
            VehicleFactory.Prop(root.transform, "Ohr links", PrimitiveType.Cube, new Vector3(-0.14f, 0.4f, 0.47f), new Vector3(0.05f, 0.18f, 0.12f), dunkel);
            VehicleFactory.Prop(root.transform, "Ohr rechts", PrimitiveType.Cube, new Vector3(0.14f, 0.4f, 0.47f), new Vector3(0.05f, 0.18f, 0.12f), dunkel);
            VehicleFactory.Prop(root.transform, "Schwanz", PrimitiveType.Cube, new Vector3(0f, 0.42f, -0.48f), new Vector3(0.05f, 0.05f, 0.25f), braun).transform.localRotation = Quaternion.Euler(-30f, 0f, 0f);
            for (int i = 0; i < 4; i++)
            {
                float x = i % 2 == 0 ? -0.1f : 0.1f, z = i < 2 ? 0.25f : -0.25f;
                VehicleFactory.Prop(root.transform, "Bein", PrimitiveType.Cube, new Vector3(x, 0.08f, z), new Vector3(0.07f, 0.16f, 0.07f), dunkel);
            }
            return root;
        }

        public void Tick(float dt)
        {
            if (!Hat) return;
            if (_hund == null) Spawne();
            var gm = GameManager.Instance;
            Vector3 ziel = AlltagSystem.SpielerPosition;
            bool imAuto = AlltagSystem.SpielerFaehrt;
            if (_hund.activeSelf == imAuto) _hund.SetActive(!imAuto);

            // Monat vorbei: Hundesteuer.
            if (_letzterMonat != _sys.Monat)
            {
                _letzterMonat = _sys.Monat;
                gm.Stats.AddMoney(-D.hundesteuer);
                GameEvents.RaiseToast($"Hundesteuer für {S.name}: {D.hundesteuer} €. Die Stadt dankt.");
            }

            // Gassi: gelaufene Strecke zu Fuß macht glücklich, Zeit macht hungrig.
            float gelaufen = imAuto ? 0f : Vector3.Distance(new Vector3(ziel.x, 0f, ziel.z), new Vector3(_letztePos.x, 0f, _letztePos.z));
            _letztePos = ziel;
            if (gelaufen < 10f) S.gassiMeter += gelaufen;
            S.zufriedenheit = Mathf.Clamp(S.zufriedenheit - dt * D.hungerProSekunde + gelaufen * D.gassiProMeter, 0f, 100f);
            if (S.gassiMeter >= 1000f)
            {
                S.gassiMeter -= 1000f;
                int km = _sys.Zaehle("dackel_gassi_km");
                GameEvents.RaiseToast($"{km} km Gassi mit {S.name}. Er hat jeden Laternenmast persönlich begrüßt.");
            }
            if (imAuto) return;

            Folge(ziel, dt);

            // Unzufrieden: bellt, auch in der Ruhezeit.
            _bisBellen -= dt;
            if (_bisBellen <= 0f)
            {
                _bisBellen = Random.Range(25f, 60f);
                if (S.zufriedenheit < 35f)
                {
                    GameEvents.RaiseToast($"{S.name} bellt. Laut. Er hat Hunger oder will raus.");
                    AlltagSystem.MeldeLaerm("dackel", _hund.transform.position);
                }
            }

            // Apportieren: manchmal bringt er Müll (für die Mülltrennung).
            _bisFund -= dt;
            if (_bisFund <= 0f)
            {
                _bisFund = Random.Range(D.fundMin, D.fundMax);
                if (S.zufriedenheit > 40f) _sys.Muell.Bringe(S.name);
            }

            if (AlltagInput.Down(D.taste) && MinispielFenster.Offen == null && (DialogueManager.Instance == null || !DialogueManager.Instance.BlocksInput))
            {
                S.zufriedenheit = Mathf.Min(100f, S.zufriedenheit + 3f);
                _hund.transform.position = new Vector3(ziel.x + 1.2f, 0f, ziel.z - 1.2f);
                int n = _sys.Zaehle("dackel_gestreichelt");
                GameEvents.RaiseToast($"{AlltagSystem.Zufall(D.streichelSprueche, "Wuff.").Replace("{name}", S.name)} (Laune: {Laune()})");
                if (n == 1) GameEvents.RaiseToast($"Tipp: {S.name} braucht Gassi (zu Fuß gehen) und Futter (Tierheim).");
            }
        }

        void Folge(Vector3 ziel, float dt)
        {
            var t = _hund.transform;
            Vector3 pos = t.position;
            Vector3 flach = new Vector3(ziel.x - pos.x, 0f, ziel.z - pos.z);
            float d = flach.magnitude;
            if (d > 35f)
            {
                t.position = new Vector3(ziel.x - 1.5f, 0f, ziel.z - 1.5f);
                return;
            }
            float tempo = 0f;
            if (d > 2.2f)
            {
                tempo = Mathf.Lerp(3f, 11f, Mathf.InverseLerp(2.2f, 12f, d));
                Vector3 dir = flach / d;
                t.position = new Vector3(pos.x + dir.x * tempo * dt, 0f, pos.z + dir.z * tempo * dt);
                t.rotation = Quaternion.RotateTowards(t.rotation, Quaternion.LookRotation(dir), 540f * dt);
            }
            if (_anim != null) _anim.SetFloat("Tempo", tempo);
            else
            {
                // Comic-Watscheln für den Platzhalter.
                float w = tempo > 0f ? Mathf.Sin(Time.time * 18f) * 6f : 0f;
                t.rotation = Quaternion.Euler(0f, t.eulerAngles.y, w);
            }
        }
    }
}
