using System.Collections.Generic;
using Deutschland.Core;
using Deutschland.UI;
using UnityEngine;
using UnityEngine.UI;

namespace Deutschland.Alltag
{
    /// <summary>
    /// Kegeln "in die Vollen": 5 Würfe auf 9 Kegel (Raute). Erst zielen (Markierung pendelt),
    /// dann Kraft (Balken pendelt), jeweils mit Leertaste oder Knopf stoppen. Alle Neune gibt Applaus.
    /// </summary>
    public class Kegeln : MinispielFenster
    {
        enum Phase { Zielen, Kraft, Rollen, Ergebnis, Ende }

        MinispieleData.KegelnData _d;
        AlltagSystem _sys;
        Phase _phase;
        float _t, _ziel, _kraft;
        int _wurf, _summe;
        readonly List<Image> _kegel = new List<Image>();
        readonly List<Vector2> _kegelPos = new List<Vector2>();
        readonly bool[] _gefallen = new bool[9];
        Image _kugel, _marker, _kraftBalken;
        Button _stopp;

        // Raute: vorne 1, dann 2, 3, 2, 1. x in Kegelbreiten, y in Reihen.
        static readonly Vector2[] Raute =
        {
            new Vector2(0, 0), new Vector2(-1, 1), new Vector2(1, 1), new Vector2(-2, 2), new Vector2(0, 2),
            new Vector2(2, 2), new Vector2(-1, 3), new Vector2(1, 3), new Vector2(0, 4)
        };

        public void Starte(AlltagSystem sys, MinispieleData.KegelnData d)
        {
            _sys = sys;
            _d = d;
            var bahn = Form(Feld, new Vector2(0, 0), new Vector2(320, 520), new Color(0.82f, 0.66f, 0.42f), name: "Bahn");
            for (int i = 0; i < 9; i++)
            {
                var p = new Vector2(Raute[i].x * 46f, 90f + Raute[i].y * 42f);
                _kegelPos.Add(p);
                _kegel.Add(Form(Feld, p, new Vector2(30, 30), Color.white, kreis: true, name: "Kegel"));
            }
            _kugel = Form(Feld, new Vector2(0, -220), new Vector2(40, 40), new Color(0.15f, 0.15f, 0.2f), kreis: true, name: "Kugel");
            _marker = Form(Feld, new Vector2(0, -260), new Vector2(14, 34), UiStyle.Coral, name: "Ziel");
            Form(Feld, new Vector2(420, -40), new Vector2(46, 400), UiStyle.BarBack, name: "Kraftrahmen");
            _kraftBalken = Form(Feld, new Vector2(420, -240), new Vector2(38, 10), UiStyle.Green, name: "Kraft");
            ((RectTransform)_kraftBalken.transform).pivot = new Vector2(0.5f, 0f);
            Form(Feld, new Vector2(420, -240 + 400 * 0.85f), new Vector2(60, 4), UiStyle.Ink, name: "Ideal");
            Schrift(Feld, new Vector2(420, 190), new Vector2(160, 40), 22, "Kraft", UiStyle.Text);

            _stopp = Knopf("Stopp! (Leertaste)", Stopp);
            Knopf("Aufhören", Schliessen);
            NeuerWurf();
        }

        void NeuerWurf()
        {
            for (int i = 0; i < 9; i++)
            {
                _gefallen[i] = false;
                _kegel[i].color = Color.white;
                _kegel[i].rectTransform.anchoredPosition = _kegelPos[i];
            }
            _kugel.rectTransform.anchoredPosition = new Vector2(0, -220);
            _phase = Phase.Zielen;
            _t = Random.value * 10f;
            Info.text = $"Wurf {_wurf + 1} von {_d.wuerfe}  ·  Holz: {_summe}\nZielen: Stopp, wenn die rote Markierung mittig steht.";
        }

        void Stopp()
        {
            if (_phase == Phase.Zielen)
            {
                _phase = Phase.Kraft;
                _t = 0f;
                Info.text = $"Wurf {_wurf + 1} von {_d.wuerfe}  ·  Holz: {_summe}\nKraft: Stopp an der schwarzen Linie.";
            }
            else if (_phase == Phase.Kraft)
            {
                _phase = Phase.Rollen;
                _t = 0f;
            }
            else if (_phase == Phase.Ende) Schliessen();
        }

        protected override void Update()
        {
            base.Update();
            if (this == null || GameManager.Instance == null || GameManager.Instance.Paused) return;
            float dt = Time.unscaledDeltaTime;
            if ((_phase == Phase.Zielen || _phase == Phase.Kraft) && AlltagInput.Down("Space")) Stopp();
            switch (_phase)
            {
                case Phase.Zielen:
                    _t += dt;
                    _ziel = Mathf.Sin(_t * 2.6f);
                    _marker.rectTransform.anchoredPosition = new Vector2(_ziel * 140f, -260);
                    _kugel.rectTransform.anchoredPosition = new Vector2(_ziel * 140f, -220);
                    break;
                case Phase.Kraft:
                    _t += dt;
                    _kraft = Mathf.PingPong(_t * 1.4f, 1f);
                    _kraftBalken.rectTransform.sizeDelta = new Vector2(38, 400f * _kraft);
                    break;
                case Phase.Rollen:
                    _t += dt;
                    float k = Mathf.Clamp01(_t / 0.8f);
                    float drift = _ziel * 140f + (_ziel * 60f) * k;
                    _kugel.rectTransform.anchoredPosition = new Vector2(drift, Mathf.Lerp(-220, 260, k));
                    if (k >= 1f) Werte();
                    break;
                case Phase.Ergebnis:
                    _t += dt;
                    if (_t > 1.4f)
                    {
                        _wurf++;
                        if (_wurf >= _d.wuerfe) Ende();
                        else NeuerWurf();
                    }
                    break;
            }
        }

        void Werte()
        {
            // Zielgenauigkeit: Mitte ist gut. Kraft: nahe 0,85 ist gut, zu wenig rollt schwach.
            float bx = _ziel * 2.2f;
            float kraftGuete = 1f - Mathf.Clamp01(Mathf.Abs(_kraft - 0.85f) / 0.85f);
            for (int i = 0; i < 9; i++)
            {
                float d = Mathf.Abs(Raute[i].x - bx * (1f + Raute[i].y * 0.1f));
                float chance = Mathf.Clamp01((1.5f - d) / 1.5f) * (0.45f + 0.55f * kraftGuete);
                if (Random.value < chance) _gefallen[i] = true;
            }
            // Kettenreaktion: umfallende Kegel reißen Nachbarn mit.
            for (int runde = 0; runde < 2; runde++)
                for (int i = 0; i < 9; i++)
                {
                    if (_gefallen[i]) continue;
                    for (int j = 0; j < 9; j++)
                        if (_gefallen[j] && (Raute[i] - Raute[j]).sqrMagnitude <= 2.1f && Random.value < 0.3f * kraftGuete)
                        {
                            _gefallen[i] = true;
                            break;
                        }
                }
            int n = 0;
            for (int i = 0; i < 9; i++)
            {
                if (!_gefallen[i]) continue;
                n++;
                _kegel[i].color = new Color(1f, 1f, 1f, 0.25f);
                _kegel[i].rectTransform.anchoredPosition = _kegelPos[i] + new Vector2(Random.Range(-14f, 14f), Random.Range(4f, 18f));
            }
            _summe += n;
            _phase = Phase.Ergebnis;
            _t = 0f;
            string spruch = n == 9 ? "ALLE NEUNE! Der ganze Keller jubelt." : n == 0 ? "Pudel! Die Kugel war in der Rinne." : n >= 7 ? "Starker Wurf!" : n >= 4 ? "Geht so." : "Na ja.";
            if (n == 9) _sys.Zaehle("kegeln_alle_neune");
            Info.text = $"{n} Holz. {spruch}\nGesamt: {_summe}";
            AlltagSystem.MeldeLaerm("kegeln", AlltagSystem.SpielerPosition);
        }

        void Ende()
        {
            _phase = Phase.Ende;
            var gm = GameManager.Instance;
            _sys.Zaehle("kegeln_spiele");
            string text = $"Fertig: {_summe} Holz in {_d.wuerfe} Würfen.";
            if (_summe >= _d.koenigAb)
            {
                gm.Stats.AddMoney(_d.koenigPreis);
                gm.Stats.AddTitle(_d.koenigTitel);
                gm.Stats.AddAlman(2);
                _sys.Zaehle("kegeln_koenig");
                text += $"\n{_d.koenigTitel}! Pokal und {_d.koenigPreis} € aus der Vereinskasse.";
            }
            else if (_summe >= _d.gutAb)
            {
                gm.Stats.AddMoney(_d.gutPreis);
                gm.Stats.AddAlman(1);
                text += $"\nGut Holz! {_d.gutPreis} € aus der Kegelkasse.";
            }
            else text += "\nDie Kegelbrüder klopfen dir tröstend auf die Schulter.";
            Info.text = text;
            GameEvents.RaiseToast(text.Replace("\n", " "));
            LeereKnoepfe();
            Knopf("Schließen", Schliessen);
        }
    }
}
