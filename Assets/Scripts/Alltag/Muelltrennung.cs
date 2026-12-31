using System.Collections.Generic;
using Deutschland.Core;
using Deutschland.Dialogue;
using Deutschland.Vehicles;
using Deutschland.World;
using UnityEngine;

namespace Deutschland.Alltag
{
    /// <summary>
    /// Mülltrennung: Müll liegt in der Stadt herum, man hebt ihn auf ([E]) und wirft ihn an einer
    /// Wertstoffinsel in eine Tonne. Richtig = Alman-Level, falsch = ein Nachbar sieht es vielleicht:
    /// Verwarngeld und ein Zettel im Treppenhaus. Altglas ist laut, also nicht in der Ruhezeit.
    /// </summary>
    public class Muelltrennung
    {
        readonly AlltagSystem _sys;
        readonly List<GameObject> _liegend = new List<GameObject>();
        float _naechsterSpawn;

        MuellData D => _sys.Daten.muell;

        public Muelltrennung(AlltagSystem sys) => _sys = sys;

        public void Zuruecksetzen()
        {
            foreach (var go in _liegend) if (go != null) Object.Destroy(go);
            _liegend.Clear();
            _naechsterSpawn = 3f;
        }

        // ---------- Müll in der Welt ----------

        public void Tick(float dt)
        {
            if (D.teile.Length == 0) return;
            Vector3 p = AlltagSystem.SpielerPosition;
            // Weit weg liegender Müll verschwindet (die Stadtreinigung war da. Ausnahmsweise).
            for (int i = _liegend.Count - 1; i >= 0; i--)
            {
                var go = _liegend[i];
                if (go == null) { _liegend.RemoveAt(i); continue; }
                if ((go.transform.position - p).sqrMagnitude > D.spawnRadius * D.spawnRadius * 4f)
                {
                    Object.Destroy(go);
                    _liegend.RemoveAt(i);
                }
            }
            _naechsterSpawn -= dt;
            if (_naechsterSpawn > 0f || AlltagSystem.SpielerFaehrt || _liegend.Count >= D.maxImUmkreis) return;
            _naechsterSpawn = D.spawnAlle * Random.Range(0.6f, 1.4f);
            TrySpawn(p);
        }

        void TrySpawn(Vector3 spieler)
        {
            for (int versuch = 0; versuch < 8; versuch++)
            {
                Vector2 r = Random.insideUnitCircle.normalized * Random.Range(12f, D.spawnRadius);
                var pos = new Vector3(spieler.x + r.x, 0f, spieler.z + r.y);
                var map = GameManager.Instance?.Database.Map;
                if (map != null && (!map.Contains(pos.x, pos.z) || map.InRiver(pos.x, pos.z, 1f))) continue;
                var landscape = Deutschland.World.WorldStreamer.Instance?.Landscape;
                if (landscape != null) pos.y = landscape.Height(pos.x, pos.z);
                if (Physics.CheckSphere(pos + Vector3.up * 0.9f, 0.6f, ~0, QueryTriggerInteraction.Ignore)) continue;
                var teil = ZufallsTeil();
                if (teil == null) return;
                _liegend.Add(BaueTeil(teil, pos));
                return;
            }
        }

        MuellTeil ZufallsTeil()
        {
            float sum = 0f;
            foreach (var t in D.teile) sum += Mathf.Max(0f, t.chance);
            float x = Random.value * sum;
            foreach (var t in D.teile)
            {
                x -= Mathf.Max(0f, t.chance);
                if (x <= 0f) return t;
            }
            return D.teile.Length > 0 ? D.teile[0] : null;
        }

        GameObject BaueTeil(MuellTeil teil, Vector3 pos)
        {
            var go = GameObject.CreatePrimitive(PrimitiveType.Cube);
            go.name = "Müll " + teil.id;
            go.transform.position = pos + Vector3.up * 0.15f;
            go.transform.rotation = Quaternion.Euler(0f, Random.Range(0f, 360f), Random.Range(-10f, 10f));
            go.transform.localScale = new Vector3(0.45f, 0.3f, 0.35f);
            go.GetComponent<Renderer>().sharedMaterial = WorldMaterials.Get(VehicleFactory.ParseColor(teil.farbe, Color.gray));
            go.GetComponent<Collider>().isTrigger = true;
            var obj = go.AddComponent<AlltagObjekt>();
            obj.PromptFn = () => $"Aufheben: {teil.name}";
            obj.Benutzen = () => Aufheben(teil, go);
            return go;
        }

        void Aufheben(MuellTeil teil, GameObject go)
        {
            var s = _sys.State;
            if (s.muell.Count >= Mathf.Max(1, D.tragenMax))
            {
                GameEvents.RaiseToast($"Deine Hände sind voll ({s.muell.Count} Teile). Erst zur Wertstoffinsel.");
                return;
            }
            s.muell.Add(teil.id);
            _liegend.Remove(go);
            Object.Destroy(go);
            _sys.Zaehle("muell_aufgehoben");
            GameEvents.RaiseToast($"{teil.name} aufgehoben. Du trägst {s.muell.Count}/{D.tragenMax}. Ab in die richtige Tonne.");
        }

        /// <summary>Der Dackel bringt ein Müllteil (wenn noch Platz in den Händen ist).</summary>
        public void Bringe(string hund)
        {
            var s = _sys.State;
            var teil = ZufallsTeil();
            if (teil == null || s.muell.Count >= Mathf.Max(1, D.tragenMax)) return;
            s.muell.Add(teil.id);
            _sys.Zaehle("dackel_fund");
            GameEvents.RaiseToast($"{hund} bringt dir stolz: {teil.name}. Ab in die richtige Tonne damit.");
        }

        // ---------- Tonnen ----------

        public void Binde(AlltagObjekt obj)
        {
            var tonne = _sys.Daten.Tonne(obj.Ort.param);
            if (tonne == null)
            {
                Debug.LogWarning($"[Alltag] Ort '{obj.Ort.id}': Tonne '{obj.Ort.param}' fehlt in muell.tonnen.");
                return;
            }
            obj.PromptFn = () => _sys.State.muell.Count > 0 ? $"{tonne.name}: Müll einwerfen" : tonne.name;
            obj.Benutzen = () => Einwerfen(tonne, obj.transform.position);
        }

        void Einwerfen(MuellTonne tonne, Vector3 wo)
        {
            var dm = DialogueManager.Instance;
            var s = _sys.State;
            if (s.muell.Count == 0)
            {
                GameEvents.RaiseToast($"{tonne.name}. Du hast nichts zum Einwerfen. Heb unterwegs Müll auf.");
                return;
            }
            if (dm == null) return;
            var choices = new List<DialogueChoice>();
            // Gleiche Teile nur einmal anbieten.
            var gezeigt = new HashSet<string>();
            foreach (var id in s.muell)
            {
                if (!gezeigt.Add(id)) continue;
                var teil = _sys.Daten.Teil(id);
                if (teil == null) continue;
                string tid = id;
                choices.Add(new DialogueChoice(teil.name, () => Werfe(tid, tonne, wo)));
                if (choices.Count >= 7) break;
            }
            choices.Add(new DialogueChoice("Doch nicht", null));
            dm.Show(new[] { new DialogueLine(tonne.name, "Was soll rein? Überleg gut. Die Gardine gegenüber bewegt sich.") }, choices);
        }

        void Werfe(string teilId, MuellTonne tonne, Vector3 wo)
        {
            var gm = GameManager.Instance;
            var teil = _sys.Daten.Teil(teilId);
            if (gm == null || teil == null || !_sys.State.muell.Remove(teilId)) return;

            if (tonne.laut) AlltagSystem.MeldeLaerm("altglas", wo);

            if (teil.tonne == tonne.id)
            {
                gm.Stats.AddAlman(D.richtigAlman);
                int n = _sys.Zaehle("muell_richtig");
                GameEvents.RaiseToast($"{AlltagSystem.Zufall(D.richtigSprueche, "Richtig getrennt.")} {teil.erklaerung} (Alman +{D.richtigAlman}, {n} richtig getrennt)");
                return;
            }

            _sys.Zaehle("muell_falsch");
            var richtig = _sys.Daten.Tonne(teil.tonne);
            string hinweis = richtig != null ? $"Gehört in: {richtig.name}." : "";
            if (Random.value < D.gesehenChance)
            {
                gm.Stats.AddBussgeld(D.falschBussgeld);
                gm.Stats.AddAlman(D.falschAlman);
                GameEvents.RaiseToast($"{AlltagSystem.Zufall(D.falschSprueche, "Falsch getrennt!")} {hinweis} Verwarngeld {D.falschBussgeld} €, Alman {D.falschAlman}.");
                _sys.Nachbarn.Beschwerde("muell", melden: false);
            }
            else
            {
                GameEvents.RaiseToast($"Falsche Tonne. Zum Glück hat es keiner gesehen. {hinweis} {teil.erklaerung}");
            }
        }
    }
}
