using System.Collections.Generic;
using Deutschland.Core;
using Deutschland.Dialogue;
using UnityEngine;

namespace Deutschland.Alltag
{
    /// <summary>
    /// Feste nach Kalender: Weihnachtsmarkt im Dezember, Sommerfest im Sommer.
    /// Buden stehen nur in der Saison, verkaufen nur zu den Öffnungszeiten und nicht bei Unwetter.
    /// Am Grill wendet man die Wurst selbst: zu früh roh, zu spät verkohlt.
    /// </summary>
    public class Feste
    {
        readonly AlltagSystem _sys;
        readonly Dictionary<string, List<AlltagObjekt>> _buden = new Dictionary<string, List<AlltagObjekt>>();
        readonly Dictionary<string, bool> _offen = new Dictionary<string, bool>();
        readonly Dictionary<string, bool> _saison = new Dictionary<string, bool>();

        // Grill
        AlltagObjekt _grillOrt;
        float _grillZeit = -1f;
        bool _gewendet;

        public Feste(AlltagSystem sys) => _sys = sys;

        public FestData Fest(string id)
        {
            foreach (var f in _sys.Daten.feste.feste) if (f.id == id) return f;
            return null;
        }

        bool InSaison(FestData f)
        {
            foreach (var m in f.monate) if (m == _sys.Monat) return true;
            return false;
        }

        public bool IstOffen(FestData f)
        {
            if (f == null || !InSaison(f) || _sys.Wetter.FesteFallenAus) return false;
            float h = _sys.Stunde;
            return f.vonUhr <= f.bisUhr ? h >= f.vonUhr && h < f.bisUhr : h >= f.vonUhr || h < f.bisUhr;
        }

        public bool IstOffen(string festId) => IstOffen(Fest(festId));

        public void Binde(AlltagObjekt obj)
        {
            string festId = obj.Ort.param;
            if (!string.IsNullOrEmpty(festId))
            {
                if (!_buden.TryGetValue(festId, out var list)) _buden[festId] = list = new List<AlltagObjekt>();
                list.Add(obj);
            }
            if (obj.Ort.kind == "grill") BindeGrill(obj);
            else if (obj.Ort.kind == "bude") BindeBude(obj);
            // festdeko: steht nur in der Saison, sonst nichts.
        }

        void BindeBude(AlltagObjekt obj)
        {
            var fest = Fest(obj.Ort.param);
            var angebote = new List<BudenAngebot>();
            if (fest != null)
                foreach (var a in fest.angebote)
                    if (a.ort == obj.Ort.id) angebote.Add(a);
            obj.PromptFn = () => IstOffen(fest) ? obj.Ort.label ?? "Bude" : $"{obj.Ort.label}: geschlossen ({fest?.vonUhr:0}–{fest?.bisUhr:0} Uhr)";
            obj.Benutzen = () =>
            {
                if (!IstOffen(fest))
                {
                    GameEvents.RaiseToast(_sys.Wetter.FesteFallenAus ? "Wegen Wetter geschlossen. Der Budenbesitzer sitzt im Auto und isst selbst." : "Geschlossen. Öffnungszeiten sind in Deutschland heilig.");
                    return;
                }
                Kaufen(obj.Ort.label, angebote);
            };
        }

        void Kaufen(string bude, List<BudenAngebot> angebote)
        {
            var dm = DialogueManager.Instance;
            if (dm == null || angebote.Count == 0) return;
            var choices = new List<DialogueChoice>();
            foreach (var a in angebote)
            {
                var angebot = a;
                choices.Add(new DialogueChoice($"{a.name} ({a.preis} €)", () => Kaufe(angebot)));
            }
            choices.Add(new DialogueChoice("Nur gucken", null));
            dm.Show(new[] { new DialogueLine(bude, "Was darf's sein? Mit Karte erst ab zehn Euro.") }, choices);
        }

        void Kaufe(BudenAngebot a)
        {
            var gm = GameManager.Instance;
            if (gm == null) return;
            if (gm.Stats.kontostand < a.preis)
            {
                GameEvents.RaiseToast("Zu wenig Geld. Der Verkäufer schaut dich mitleidig an.");
                return;
            }
            gm.Stats.AddMoney(-a.preis);
            if (a.alman != 0) gm.Stats.AddAlman(a.alman);
            if (a.ruf != 0) gm.Stats.AddRuf(a.ruf);
            if (!string.IsNullOrEmpty(a.text)) GameEvents.RaiseToast(a.text);
            if (!string.IsNullOrEmpty(a.buff)) GameEvents.RaiseBuffGranted(a.buff);
            _sys.Zaehle("fest_gekauft");
            _sys.Zaehle("fest_" + a.ort);
        }

        // ---------- Grill ----------

        void BindeGrill(AlltagObjekt obj)
        {
            var g = _sys.Daten.feste.grill;
            string festId = obj.Ort.param;
            obj.PromptFn = () =>
            {
                if (_grillOrt == obj && _grillZeit >= 0f) return _grillZeit >= g.garzeit ? "Wurst wenden!" : "Wurst brutzelt …";
                return $"Bratwurst grillen ({g.preis} €)";
            };
            obj.KannFn = () => string.IsNullOrEmpty(festId) || IstOffen(festId) || (_grillOrt == obj && _grillZeit >= 0f);
            obj.Benutzen = () =>
            {
                var gm = GameManager.Instance;
                if (_grillOrt == obj && _grillZeit >= 0f)
                {
                    Wenden(g);
                    return;
                }
                if (gm.Stats.kontostand < g.preis)
                {
                    GameEvents.RaiseToast("Für eine Wurst reicht's nicht. Senf gäbe es umsonst.");
                    return;
                }
                gm.Stats.AddMoney(-g.preis);
                _grillOrt = obj;
                _grillZeit = 0f;
                _gewendet = false;
                AlltagSystem.MeldeLaerm("grill", obj.transform.position);
                GameEvents.RaiseToast($"Wurst liegt auf dem Rost. In etwa {g.garzeit:0} Sekunden wenden. [E]");
            };
        }

        void Wenden(GrillData g)
        {
            float t = _grillZeit;
            _grillZeit = -1f;
            if (t < g.garzeit)
            {
                GameEvents.RaiseToast("Zu früh gewendet. Innen roh, außen blass. Wie ein Montagmorgen.");
                return;
            }
            var gm = GameManager.Instance;
            gm.Stats.AddAlman(1);
            int n = _sys.Zaehle("grill_perfekt");
            GameEvents.RaiseToast($"{AlltagSystem.Zufall(g.gut, "Perfekt gegrillt.")} ({n}. perfekte Wurst)");
            if (!string.IsNullOrEmpty(g.buff)) GameEvents.RaiseBuffGranted(g.buff);
        }

        public void Tick(float dt)
        {
            foreach (var kv in _buden)
            {
                var fest = Fest(kv.Key);
                if (fest == null) continue;
                bool saison = InSaison(fest);
                if (!_saison.TryGetValue(kv.Key, out var war) || war != saison)
                {
                    _saison[kv.Key] = saison;
                    foreach (var o in kv.Value) if (o != null) o.gameObject.SetActive(saison);
                }
                bool offen = IstOffen(fest);
                _offen.TryGetValue(kv.Key, out var warOffen);
                if (offen && !warOffen && !string.IsNullOrEmpty(fest.eroeffnung)) GameEvents.RaiseToast(fest.eroeffnung);
                _offen[kv.Key] = offen;
            }

            if (_grillZeit >= 0f)
            {
                var g = _sys.Daten.feste.grill;
                _grillZeit += dt;
                if (_grillZeit >= g.garzeit && !_gewendet)
                {
                    _gewendet = true;
                    GameEvents.RaiseToast("Jetzt wenden! [E]");
                }
                bool weg = _grillOrt == null || (AlltagSystem.SpielerPosition - _grillOrt.transform.position).sqrMagnitude > 100f;
                if (_grillZeit > g.garzeit + g.fenster || weg)
                {
                    _grillZeit = -1f;
                    _sys.Zaehle("grill_verkohlt");
                    GameEvents.RaiseToast(AlltagSystem.Zufall(g.verkohlt, "Verkohlt."));
                }
            }
        }
    }
}
