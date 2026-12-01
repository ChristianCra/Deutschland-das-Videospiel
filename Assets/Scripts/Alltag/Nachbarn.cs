using System.Collections.Generic;
using Deutschland.Core;
using Deutschland.Dialogue;
using UnityEngine;

namespace Deutschland.Alltag
{
    /// <summary>
    /// Nachbarschaftsstreit: Mittagsruhe, Nachtruhe und Sonntagsruhe. Wer dann hupt, Rasen mäht,
    /// Altglas einwirft, grillt oder den Dackel bellen lässt, bekommt einen Zettel ins Treppenhaus.
    /// Beschwerden sammeln sich: Ermahnung, Ordnungsamt, Anwaltsschreiben. Kuchen hilft.
    /// Zettel liest man am Schwarzen Brett (und später im Handy).
    /// </summary>
    public class Nachbarn
    {
        readonly AlltagSystem _sys;
        float _laermSperre;

        NachbarnData D => _sys.Daten.nachbarn;

        public Nachbarn(AlltagSystem sys)
        {
            _sys = sys;
            AlltagSystem.Laerm += OnLaerm;
        }

        /// <summary>Aktuelle Ruhezeit oder null.</summary>
        public Ruhezeit AktuelleRuhezeit
        {
            get
            {
                float h = _sys.Stunde;
                int tag = _sys.WochentagIndex;
                foreach (var r in D.ruhezeiten)
                {
                    if (r.tage.Length > 0 && System.Array.IndexOf(r.tage, tag) < 0) continue;
                    bool drin = r.von <= r.bis ? h >= r.von && h < r.bis : h >= r.von || h < r.bis;
                    if (drin) return r;
                }
                return null;
            }
        }

        public int UngeleseneZettel
        {
            get
            {
                int n = 0;
                foreach (var z in _sys.State.zettel) if (!z.gelesen) n++;
                return n;
            }
        }

        public void Tick(float dt)
        {
            _laermSperre = Mathf.Max(0f, _laermSperre - dt);
            if (InputReader.HornPressed && AlltagSystem.SpielerFaehrt)
                AlltagSystem.MeldeLaerm("hupe", AlltagSystem.SpielerPosition);
        }

        void OnLaerm(string grund, Vector3 wo)
        {
            var gm = GameManager.Instance;
            if (gm == null || gm.Stats == null || gm.InCharacterSelect) return;
            var ruhe = AktuelleRuhezeit;
            if (ruhe == null) return;
            var district = gm.Database.Map.DistrictAt(wo.x, wo.z);
            if (district != null && System.Array.IndexOf(D.ohneNachbarn, district.id) >= 0) return;
            // Hupen im Dauerfeuer zählt nur einmal.
            if (_laermSperre > 0f) return;
            _laermSperre = 20f;
            if (Random.value > D.beschwerdeChance) return;
            GameEvents.RaiseToast($"{ruhe.name}! Irgendwo geht ein Fenster auf.");
            Beschwerde(grund, melden: true);
        }

        /// <summary>Neue Beschwerde mit Zettel. melden = Hinweis-Meldung zeigen.</summary>
        public void Beschwerde(string grund, bool melden)
        {
            var s = _sys.State;
            s.beschwerden++;
            _sys.Zaehle("beschwerden");
            var von = D.nachbarn.Length > 0 ? D.nachbarn[Random.Range(0, D.nachbarn.Length)] : new NachbarFigur { name = "Ein Nachbar", unterschrift = "Ein Nachbar" };
            var vorlagen = new List<string>();
            foreach (var z in D.zettel) if (z.grund == grund) vorlagen.Add(z.text);
            if (vorlagen.Count == 0) foreach (var z in D.zettel) if (z.grund == "allgemein") vorlagen.Add(z.text);
            string text = vorlagen.Count > 0 ? vorlagen[Random.Range(0, vorlagen.Count)] : "Es reicht!";
            s.zettel.Insert(0, new Zettel { datum = $"{_sys.Wochentag}, {_sys.Datum}", text = text, von = von.unterschrift });
            if (s.zettel.Count > 30) s.zettel.RemoveAt(s.zettel.Count - 1);
            if (melden) GameEvents.RaiseToast($"Neuer Zettel im Treppenhaus von {von.name}. ({s.beschwerden} Beschwerden)");
            Eskaliere();
        }

        void Eskaliere()
        {
            var s = _sys.State;
            var gm = GameManager.Instance;
            foreach (var e in D.eskalation)
            {
                if (s.beschwerden < e.abBeschwerden || s.hoechsteEskalation >= e.abBeschwerden) continue;
                s.hoechsteEskalation = e.abBeschwerden;
                if (e.bussgeld > 0) gm.Stats.AddBussgeld(e.bussgeld);
                if (e.alman != 0) gm.Stats.AddAlman(e.alman);
                s.zettel.Insert(0, new Zettel { datum = $"{_sys.Wochentag}, {_sys.Datum}", text = e.text, von = e.titel });
                GameEvents.RaiseToast($"{e.titel}: {e.text}" + (e.bussgeld > 0 ? $" ({e.bussgeld} €)" : ""));
                _sys.Zaehle("eskalation_" + e.abBeschwerden);
            }
        }

        // ---------- Orte ----------

        public void Binde(AlltagObjekt obj)
        {
            if (obj.Ort.kind == "brett") BindeBrett(obj);
            else if (obj.Ort.kind == "rasen") BindeRasen(obj);
        }

        void BindeBrett(AlltagObjekt obj)
        {
            obj.PromptFn = () =>
            {
                int neu = UngeleseneZettel;
                return neu > 0 ? $"Schwarzes Brett ({neu} neue Zettel)" : "Schwarzes Brett";
            };
            obj.Benutzen = () => ZeigeBrett(obj.Ort.label ?? "Schwarzes Brett");
        }

        void ZeigeBrett(string titel)
        {
            var dm = DialogueManager.Instance;
            if (dm == null) return;
            var s = _sys.State;
            var lines = new List<DialogueLine>();
            if (s.zettel.Count == 0)
                lines.Add(new DialogueLine(titel, "Nur ein vergilbter Aushang: „Treppenhausreinigung nach Plan. Der Plan hängt seit 1998.“"));
            int shown = 0;
            foreach (var z in s.zettel)
            {
                if (shown >= 3 && z.gelesen) break;
                lines.Add(new DialogueLine($"Zettel vom {z.datum}", $"{z.text}\n\n<i>{z.von}</i>"));
                z.gelesen = true;
                shown++;
            }
            var choices = new List<DialogueChoice>();
            if (s.beschwerden > 0)
                choices.Add(new DialogueChoice($"Kuchen für die Nachbarn backen ({D.kuchenPreis} €)", Kuchen));
            choices.Add(new DialogueChoice("Weitergehen", null));
            lines.Add(new DialogueLine(titel, s.beschwerden > 0 ? $"Offene Beschwerden: {s.beschwerden}. Stimmung im Haus: {Stimmung(s.beschwerden)}." : "Keine Beschwerden. Verdächtig ruhig."));
            dm.Show(lines, choices);
        }

        static string Stimmung(int b) =>
            b <= 1 ? "frostig höflich" : b <= 3 ? "Gardinen werden bewegt" : b <= 5 ? "Hausversammlung geplant" : "Kalter Krieg im Treppenhaus";

        void Kuchen()
        {
            var gm = GameManager.Instance;
            var s = _sys.State;
            if (gm.Stats.kontostand < D.kuchenPreis)
            {
                GameEvents.RaiseToast("Nicht mal Geld für einen Kuchen. Die Nachbarn merken sich das.");
                return;
            }
            gm.Stats.AddMoney(-D.kuchenPreis);
            gm.Stats.AddAlman(1);
            s.beschwerden = Mathf.Max(0, s.beschwerden - D.kuchenAbbau);
            int stufe = 0;
            foreach (var e in D.eskalation) if (e.abBeschwerden <= s.beschwerden) stufe = Mathf.Max(stufe, e.abBeschwerden);
            s.hoechsteEskalation = Mathf.Min(s.hoechsteEskalation, stufe);
            _sys.Zaehle("kuchen");
            GameEvents.RaiseToast("Bienenstich vor jede Tür. Frau Pingel lächelt. Fast. (Beschwerden -" + D.kuchenAbbau + ")");
        }

        void BindeRasen(AlltagObjekt obj)
        {
            obj.PromptFn = () => RasenFrisch ? "Rasen (frisch gemäht, 4,0 cm)" : "Rasen mähen";
            obj.Benutzen = () =>
            {
                var gm = GameManager.Instance;
                if (RasenFrisch)
                {
                    GameEvents.RaiseToast("Der Rasen ist perfekt. Jeder weitere Schnitt wäre Angeberei.");
                    return;
                }
                _sys.State.rasenGemaehtUm = gm.PlayTime;
                AlltagSystem.MeldeLaerm("rasen", obj.transform.position);
                if (AktuelleRuhezeit != null)
                {
                    GameEvents.RaiseToast("Brumm. Mitten in der Ruhezeit. Mutig.");
                    return;
                }
                gm.Stats.AddAlman(D.rasenAlman);
                _sys.Zaehle("rasen_gemaeht");
                GameEvents.RaiseToast($"Rasen gemäht. Kanten mit der Nagelschere nachgeschnitten. Alman +{D.rasenAlman}.");
            };
        }

        bool RasenFrisch
        {
            get
            {
                var gm = GameManager.Instance;
                return gm != null && gm.PlayTime - _sys.State.rasenGemaehtUm < D.rasenWaechst;
            }
        }
    }
}
