using System.Collections;
using System.Collections.Generic;
using Deutschland.Core;
using Deutschland.Data;
using Deutschland.Dialogue;
using Deutschland.Player;
using Deutschland.UI;
using Deutschland.Vehicles;
using Deutschland.World;
using UnityEngine;
using UnityEngine.UI;

namespace Deutschland.Traffic
{
    /// <summary>
    /// Fahrkartenautomat an einem Bahnhof. E: Ziel wählen, bezahlen, mitfahren.
    /// Jede Fahrt würfelt: pünktlich, verspätet (mit Grund), Ausfall (Teil-Erstattung) oder Schienenersatzverkehr.
    /// Daten: traffic.json → bahn. Meldet "bahnfahrt" und "bahnfahrt:&lt;ziel&gt;" an das Quest-System.
    /// </summary>
    public class BahnAutomat : Interactable
    {
        BahnData _bahn;
        BahnStationData _station;
        static bool _unterwegs;
        public static bool Unterwegs => _unterwegs;

        public override string Prompt => _station != null ? $"Fahrkarte kaufen ({_station.name})" : "Fahrkarte kaufen";
        public override bool CanInteract => base.CanInteract && !_unterwegs;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void ResetStatics() => _unterwegs = false;

        public void Init(BahnData bahn, BahnStationData station)
        {
            _bahn = bahn;
            _station = station;
            Vector3 pos = new Vector3(station.x, 0f, station.z);
            transform.SetPositionAndRotation(pos, Quaternion.Euler(0f, station.rotY, 0f));

            // Automat: roter Kasten mit Bildschirm, daneben ein Haltestellenschild.
            var kasten = VehicleFactory.Prop(transform, "Automat", PrimitiveType.Cube, pos + Vector3.up * 0.9f, new Vector3(0.9f, 1.8f, 0.6f), new Color(0.85f, 0.15f, 0.15f), keepCollider: true);
            kasten.transform.rotation = transform.rotation;
            var schirm = VehicleFactory.Prop(transform, "Bildschirm", PrimitiveType.Cube, pos + Vector3.up * 1.3f - transform.forward * 0.31f, new Vector3(0.6f, 0.4f, 0.02f), new Color(0.2f, 0.45f, 0.8f));
            schirm.transform.rotation = transform.rotation;
            var mast = VehicleFactory.Prop(transform, "Schildmast", PrimitiveType.Cylinder, pos + transform.right * 1.4f + Vector3.up * 1.4f, new Vector3(0.12f, 1.4f, 0.12f), new Color(0.6f, 0.6f, 0.6f));
            var schild = VehicleFactory.Prop(transform, "Haltestellenschild", PrimitiveType.Cube, pos + transform.right * 1.4f + Vector3.up * 2.9f, new Vector3(1.4f, 0.5f, 0.08f), new Color(0.98f, 0.85f, 0.2f));
            schild.transform.rotation = transform.rotation;

            var zone = new GameObject("Automat Zone");
            zone.transform.SetParent(transform, false);
            zone.transform.position = pos + Vector3.up - transform.forward * 0.8f;
            var col = zone.AddComponent<BoxCollider>();
            col.isTrigger = true;
            col.size = new Vector3(2f, 2f, 1.6f);
            VehicleFactory.Label(zone, $"{station.name}\n{bahn.name}", 3.4f, new Color(1f, 0.85f, 0.3f));
        }

        int Preis(BahnStationData ziel)
        {
            float km = Vector2.Distance(new Vector2(_station.x, _station.z), new Vector2(ziel.x, ziel.z)) / 1000f;
            return Mathf.Max(1, Mathf.RoundToInt(_bahn.preisGrund + km * _bahn.preisProKm));
        }

        public override void Interact(PlayerInteractor player)
        {
            var gm = GameManager.Instance;
            var dm = DialogueManager.Instance;
            if (gm == null || dm == null || _unterwegs) return;
            if (PlayerDriver.Instance != null && PlayerDriver.Instance.IsDriving)
            {
                GameEvents.RaiseToast(_bahn.texte.imAuto);
                return;
            }

            var choices = new List<DialogueChoice>();
            foreach (var ziel in _bahn.stationen)
            {
                if (ziel == null || ziel.id == _station.id) continue;
                var z = ziel;
                int preis = Preis(z);
                choices.Add(new DialogueChoice($"{z.name} ({preis} €)", () => Kaufen(z, preis)));
            }
            choices.Add(new DialogueChoice("Doch lieber laufen", null));
            dm.Show(new[] { new DialogueLine(_bahn.name, _bahn.texte.automat) }, choices);
        }

        void Kaufen(BahnStationData ziel, int preis)
        {
            var gm = GameManager.Instance;
            if (gm == null || gm.Stats == null) return;
            if (gm.Stats.kontostand < preis)
            {
                GameEvents.RaiseToast(_bahn.texte.keinGeld);
                return;
            }
            gm.Stats.AddMoney(-preis);

            float roll = Random.value;
            if (roll >= _bahn.puenktlich + _bahn.verspaetung && roll < _bahn.puenktlich + _bahn.verspaetung + _bahn.ausfall)
            {
                int zurueck = Mathf.RoundToInt(preis * _bahn.erstattungProzent / 100f);
                gm.Stats.AddMoney(zurueck);
                GameEvents.RaiseToast(_bahn.texte.ausfall.Replace("{erstattung}", zurueck.ToString()));
                GameEvents.RaiseInteracted("bahnausfall");
                return;
            }

            int minuten = 0;
            string grund = null;
            bool sev = roll >= _bahn.puenktlich + _bahn.verspaetung + _bahn.ausfall;
            if (roll >= _bahn.puenktlich && !sev)
            {
                minuten = Random.Range(_bahn.verspaetungMin, _bahn.verspaetungMax + 1);
                grund = _bahn.gruende != null && _bahn.gruende.Length > 0 ? _bahn.gruende[Random.Range(0, _bahn.gruende.Length)] : null;
            }
            StartCoroutine(Fahrt(ziel, minuten, grund, sev));
        }

        IEnumerator Fahrt(BahnStationData ziel, int minuten, string grund, bool sev)
        {
            var gm = GameManager.Instance;
            var pc = gm != null ? gm.player : null;
            if (pc == null) yield break;
            _unterwegs = true;
            pc.InputLocked = true;

            var overlay = Overlay.Create();
            string kopf = sev ? "SCHIENENERSATZVERKEHR" : minuten > 0 ? $"+{minuten} MIN" : "PÜNKTLICH";
            string text = sev
                ? $"Statt Zug: ein Bus. Er hält überall, auch da, wo keiner wohnt.\nNächster Halt: {ziel.name}"
                : minuten > 0 ? $"{grund}\nNächster Halt: {ziel.name}" : $"{_bahn.texte.puenktlich}\nNächster Halt: {ziel.name}";
            yield return overlay.FadeIn(kopf, text);
            Audio.Sfx.Play("meldung", 0.6f);

            // Wartezeit in echten Sekunden: kurz, aber man soll die Verspätung spüren.
            float warten = 2f + (sev ? 4f : minuten / 10f);
            yield return new WaitForSecondsRealtime(warten);

            pc.Teleport(new Vector3(ziel.ankunftX, 1.2f, ziel.ankunftZ));
            yield return null;
            yield return overlay.FadeOut();

            pc.InputLocked = false;
            _unterwegs = false;
            GameEvents.RaiseToast(minuten > 0 ? $"Angekommen in {ziel.name}. Nur {minuten} Minuten zu spät. Fast ein Rekord." : $"Angekommen in {ziel.name}.");
            if (!string.IsNullOrEmpty(_bahn.fraktion) && gm.Stats != null)
                Factions.FactionSystem.GiveRep(gm.Database, gm.Stats, _bahn.fraktion, 1);
            GameEvents.RaiseInteracted("bahnfahrt");
            GameEvents.RaiseInteracted("bahnfahrt:" + ziel.id);
            if (minuten == 0 && !sev) GameEvents.RaiseInteracted("bahn_puenktlich");
            if (sev) GameEvents.RaiseInteracted("bahn_sev");
        }

        /// <summary>Vollbild-Tafel im Comic-Stil während der Fahrt.</summary>
        class Overlay
        {
            Canvas _canvas;
            CanvasGroup _group;
            Text _head, _body;

            public static Overlay Create()
            {
                var o = new Overlay();
                o._canvas = UIFactory.CreateCanvas("Bahnfahrt", 40);
                o._group = o._canvas.gameObject.AddComponent<CanvasGroup>();
                o._group.alpha = 0f;
                var bg = UIFactory.Panel(o._canvas.transform, "Hintergrund", Vector2.zero, Vector2.one, new Vector2(0.5f, 0.5f), Vector2.zero, Vector2.zero, UiStyle.Backdrop, false);
                bg.GetComponent<Image>().color = new Color(UiStyle.Backdrop.r, UiStyle.Backdrop.g, UiStyle.Backdrop.b, 1f);
                UiStyle.Dots(bg, new Color(1f, 1f, 1f, 0.06f));
                // Abfahrtstafel.
                var tafel = UIFactory.Panel(bg, "Tafel", new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(900f, 340f), UiStyle.CardStrong);
                tafel.localRotation = Quaternion.Euler(0f, 0f, -1.5f);
                var kopf = UIFactory.Panel(tafel, "Kopf", new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(560f, 70f), UiStyle.Sun);
                UiStyle.Shape(kopf.GetComponent<Image>(), UiStyle.Pill, UiStyle.Sun);
                o._head = UIFactory.Label(kopf, "Kopf", 46, TextAnchor.MiddleCenter, UiStyle.Ink, 0f);
                UiStyle.Title(o._head, 0f);
                o._body = UIFactory.Label(tafel, "Text", 32, TextAnchor.MiddleCenter, UiStyle.Text, 50f);
                ((RectTransform)o._body.transform).offsetMax = new Vector2(-50f, -60f);
                return o;
            }

            public IEnumerator FadeIn(string head, string body)
            {
                _head.text = head;
                _body.text = body;
                for (float t = 0f; t < 1f; t += Time.unscaledDeltaTime * 3f)
                {
                    _group.alpha = t;
                    yield return null;
                }
                _group.alpha = 1f;
            }

            public IEnumerator FadeOut()
            {
                for (float t = 1f; t > 0f; t -= Time.unscaledDeltaTime * 3f)
                {
                    _group.alpha = t;
                    yield return null;
                }
                Object.Destroy(_canvas.gameObject);
            }
        }
    }
}
