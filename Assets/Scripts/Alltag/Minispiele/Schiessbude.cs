using Deutschland.Core;
using Deutschland.UI;
using UnityEngine;
using UnityEngine.UI;

namespace Deutschland.Alltag
{
    /// <summary>
    /// Schützenfest-Schießen: Scheiben tauchen auf und schrumpfen. Mit der Maus treffen,
    /// je näher an der Mitte, desto mehr Ringe. 10 Schuss, ab genug Ringen wird man Schützenkönig.
    /// </summary>
    public class Schiessbude : MinispielFenster
    {
        MinispieleData.SchiessenData _d;
        AlltagSystem _sys;
        int _schuss, _ringe;
        float _lebt;
        bool _ende;
        Vector2 _pos;
        const float Radius = 70f;
        RectTransform _scheibe;

        public void Starte(AlltagSystem sys, MinispieleData.SchiessenData d)
        {
            _sys = sys;
            _d = d;
            var bg = Form(Feld, Vector2.zero, Feld.rect.size == Vector2.zero ? new Vector2(1180, 540) : Feld.rect.size, new Color(0.2f, 0.35f, 0.22f), name: "Hintergrund");
            bg.raycastTarget = true;
            bg.gameObject.AddComponent<FeldKlick>().Klick = Schuss;

            _scheibe = new GameObject("Scheibe", typeof(RectTransform)).GetComponent<RectTransform>();
            _scheibe.SetParent(Feld, false);
            _scheibe.anchorMin = _scheibe.anchorMax = _scheibe.pivot = new Vector2(0.5f, 0.5f);
            Color[] ringe = { Color.white, UiStyle.Ink, Color.white, UiStyle.Ink, UiStyle.Coral };
            for (int i = 0; i < ringe.Length; i++)
            {
                float s = Radius * 2f * (1f - i * 0.2f);
                Form(_scheibe, Vector2.zero, new Vector2(s, s), ringe[i], kreis: true, name: "Ring");
            }
            Knopf("Aufhören", Schliessen);
            NeueScheibe();
        }

        void NeueScheibe()
        {
            _pos = new Vector2(Random.Range(-480f, 480f), Random.Range(-190f, 190f));
            _scheibe.anchoredPosition = _pos;
            _lebt = 0f;
            _scheibe.gameObject.SetActive(true);
            Info.text = $"Schuss {_schuss + 1} von {_d.schuss}  ·  Ringe: {_ringe}\nKlick auf die Scheibe. Sie schrumpft!";
        }

        float Groesse => Mathf.Lerp(1f, 0.35f, Mathf.Clamp01(_lebt / _d.scheibeSekunden));

        void Schuss(Vector2 wo)
        {
            if (_ende) return;
            float r = Radius * Groesse;
            float d = (wo - _pos).magnitude / r;
            int ringe = d <= 1f ? Mathf.Clamp(10 - Mathf.FloorToInt(d * 10f), 1, 10) : 0;
            _ringe += ringe;
            GameEvents.RaiseToast(ringe == 10 ? "Zehn! Mitten ins Schwarze. Äh, Rote." : ringe > 0 ? $"{ringe} Ringe." : "Daneben. Ein Plüschtier wackelt erschrocken.");
            Weiter();
        }

        void Weiter()
        {
            _schuss++;
            if (_schuss >= _d.schuss) Ende();
            else NeueScheibe();
        }

        protected override void Update()
        {
            base.Update();
            if (this == null || _ende || GameManager.Instance == null || GameManager.Instance.Paused) return;
            _lebt += Time.unscaledDeltaTime;
            _scheibe.localScale = Vector3.one * Groesse;
            if (_lebt > _d.scheibeSekunden)
            {
                GameEvents.RaiseToast("Zu langsam. Die Scheibe ist weg.");
                Weiter();
            }
        }

        void Ende()
        {
            _ende = true;
            _scheibe.gameObject.SetActive(false);
            var gm = GameManager.Instance;
            _sys.Zaehle("schiessen_spiele");
            string text = $"{_ringe} Ringe von {_d.schuss * 10}.";
            if (_ringe >= _d.koenigAb)
            {
                gm.Stats.AddTitle(_d.koenigTitel);
                gm.Stats.AddMoney(_d.koenigPreis);
                gm.Stats.AddRuf(2);
                _sys.Zaehle("schuetzenkoenig");
                text += $" {_d.koenigTitel}! Kette, Schärpe und {_d.koenigPreis} €. Die Freibierrunde zahlst aber du.";
            }
            else if (_ringe >= _d.preisAb)
            {
                gm.Stats.AddAlman(1);
                text += $" Gewonnen: {AlltagSystem.Zufall(_d.preise, "eine Plastikrose")}.";
            }
            else text += " Trostpreis: ein Lebkuchenherz mit \"Schatzi\". Für wen auch immer.";
            Info.text = text;
            GameEvents.RaiseToast(text);
            LeereKnoepfe();
            Knopf("Schließen", Schliessen);
        }
    }
}
