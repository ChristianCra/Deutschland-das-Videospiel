using System.Collections.Generic;
using Deutschland.Core;
using Deutschland.UI;
using UnityEngine;
using UnityEngine.UI;

namespace Deutschland.Alltag
{
    /// <summary>
    /// Skat am Stammtisch, drei Spieler, Turnierbild-Farben (Kreuz schwarz, Pik grün, Herz rot, Karo orange).
    /// Vereinfacht: Gereizt wird nicht, du sagst ein Spiel an oder passt. Wer spielt, nimmt den Skat,
    /// die zwei schwächsten Karten werden automatisch gedrückt. Danach echte Regeln: Bedienpflicht,
    /// Buben als Trumpf, 61 Augen gewinnen, Spitzen und Schneider zählen.
    /// </summary>
    public class Skat : MinispielFenster
    {
        struct Karte
        {
            public int farbe; // 0 Kreuz, 1 Pik, 2 Herz, 3 Karo
            public int rang;  // 0=7, 1=8, 2=9, 3=Dame, 4=König, 5=10, 6=Ass, 7=Bube
            public Karte(int f, int r) { farbe = f; rang = r; }
        }

        static readonly string[] Farben = { "Kreuz", "Pik", "Herz", "Karo" };
        static readonly string[] Kurz = { "Kr", "Pi", "He", "Ka" };
        static readonly string[] Raenge = { "7", "8", "9", "D", "K", "10", "A", "B" };
        static readonly int[] Augen = { 0, 0, 0, 3, 4, 10, 11, 2 };
        static readonly string[] FarbHex = { "#1E1E24", "#2E7D32", "#C62828", "#E07B00" };
        static readonly int[] Grundwert = { 12, 11, 10, 9, 24 };
        const int Grand = 4;

        MinispieleData.SkatData _d;
        AlltagSystem _sys;
        readonly List<Karte>[] _hand = { new List<Karte>(), new List<Karte>(), new List<Karte>() };
        readonly List<Karte> _skat = new List<Karte>();
        readonly List<Karte>[] _stiche = { new List<Karte>(), new List<Karte>(), new List<Karte>() };
        readonly List<Karte> _stich = new List<Karte>();
        readonly List<int> _stichVon = new List<int>();
        string[] _namen;
        int _geber, _spieler = -1, _spiel = -1, _amZug, _stichNr;
        float _warte;
        bool _laeuft, _stichFertig;
        int _sessionPunkte;

        RectTransform _handZeile;
        Text _tisch, _gegner;

        public void Starte(AlltagSystem sys, MinispieleData.SkatData d)
        {
            _sys = sys;
            _d = d;
            _namen = new[] { "Du", d.gegner.Length > 0 ? d.gegner[0] : "Heinz", d.gegner.Length > 1 ? d.gegner[1] : "Günther" };
            _gegner = Schrift(Feld, new Vector2(0, 220), new Vector2(1100, 80), 24, "", UiStyle.Text);
            _tisch = Schrift(Feld, new Vector2(0, 60), new Vector2(1100, 200), 34, "", UiStyle.Text);
            _handZeile = new GameObject("Hand", typeof(RectTransform), typeof(HorizontalLayoutGroup)).GetComponent<RectTransform>();
            _handZeile.SetParent(Feld, false);
            _handZeile.anchorMin = new Vector2(0, 0);
            _handZeile.anchorMax = new Vector2(1, 0);
            _handZeile.pivot = new Vector2(0.5f, 0);
            _handZeile.anchoredPosition = new Vector2(0, 10);
            _handZeile.sizeDelta = new Vector2(0, 90);
            var h = _handZeile.GetComponent<HorizontalLayoutGroup>();
            h.spacing = 6f;
            h.childControlWidth = h.childControlHeight = true;
            h.childForceExpandWidth = true;
            h.childForceExpandHeight = false;
            _geber = Random.Range(0, 3);
            Geben();
        }

        // ---------- Karten ----------

        static string Name(Karte k) => $"<color={FarbHex[k.farbe]}>{Kurz[k.farbe]} {Raenge[k.rang]}</color>";

        bool Trumpf(Karte k) => k.rang == 7 || (_spiel >= 0 && _spiel < Grand && k.farbe == _spiel);

        /// <summary>Welche "Farbe" eine Karte beim Bedienen hat: -1 = Trumpf.</summary>
        int Bedienfarbe(Karte k) => Trumpf(k) ? -1 : k.farbe;

        int TrumpfStaerke(Karte k) => k.rang == 7 ? 100 + (3 - k.farbe) : k.rang;

        /// <summary>Schlägt a die Karte b, wenn mit Farbe lead ausgespielt wurde?</summary>
        bool Schlaegt(Karte a, Karte b, int lead)
        {
            bool ta = Trumpf(a), tb = Trumpf(b);
            if (ta != tb) return ta;
            if (ta) return TrumpfStaerke(a) > TrumpfStaerke(b);
            if (a.farbe != b.farbe) return a.farbe == lead;
            return a.rang > b.rang;
        }

        List<Karte> Erlaubt(int p)
        {
            var hand = _hand[p];
            if (_stich.Count == 0) return new List<Karte>(hand);
            int lead = Bedienfarbe(_stich[0]);
            var passend = hand.FindAll(k => Bedienfarbe(k) == lead);
            return passend.Count > 0 ? passend : new List<Karte>(hand);
        }

        void Sortiere(List<Karte> hand)
        {
            hand.Sort((a, b) =>
            {
                bool ta = Trumpf(a), tb = Trumpf(b);
                if (ta != tb) return ta ? -1 : 1;
                if (ta) return TrumpfStaerke(b).CompareTo(TrumpfStaerke(a));
                if (a.farbe != b.farbe) return a.farbe.CompareTo(b.farbe);
                return b.rang.CompareTo(a.rang);
            });
        }

        // ---------- Ablauf ----------

        void Geben()
        {
            var deck = new List<Karte>();
            for (int f = 0; f < 4; f++)
                for (int r = 0; r < 8; r++) deck.Add(new Karte(f, r));
            for (int i = deck.Count - 1; i > 0; i--)
            {
                int j = Random.Range(0, i + 1);
                (deck[i], deck[j]) = (deck[j], deck[i]);
            }
            for (int p = 0; p < 3; p++)
            {
                _hand[p].Clear();
                _stiche[p].Clear();
                _hand[p].AddRange(deck.GetRange(p * 10, 10));
            }
            _skat.Clear();
            _skat.AddRange(deck.GetRange(30, 2));
            _stich.Clear();
            _stichVon.Clear();
            _spiel = -1;
            _spieler = -1;
            _stichNr = 0;
            _laeuft = false;
            _geber = (_geber + 1) % 3;
            Sortiere(_hand[0]);
            ZeigeHand(false);
            _gegner.text = $"Es gibt {_namen[_geber]}.  ·  Stammtisch-Liste: {_sessionPunkte:+0;-0;0} Punkte";
            _tisch.text = "Dein Blatt. Was spielst du?";
            Info.text = $"Grundwerte: Kreuz 12, Pik 11, Herz 10, Karo 9, Grand 24. Mal (Spitzen + 1).  Eine Partie kostet {_d.einsatz} € Einsatz.";
            LeereKnoepfe();
            for (int s = 0; s <= Grand; s++)
            {
                int spiel = s;
                Knopf(s == Grand ? "Grand" : Farben[s], () => Ansagen(0, spiel));
            }
            Knopf("Passen", Passen);
            Knopf("Aufhören", Schliessen);
        }

        void Passen()
        {
            // Die KI mit dem besten Blatt spielt, wenn es sich lohnt. Sonst: eingepasst.
            int best = -1, bestSpiel = -1;
            float bestWert = 0f;
            for (int p = 1; p < 3; p++)
                for (int s = 0; s <= Grand; s++)
                {
                    float w = Staerke(_hand[p], s);
                    if (w > bestWert) { bestWert = w; best = p; bestSpiel = s; }
                }
            if (bestWert < 6.5f)
            {
                _tisch.text = "Eingepasst. Alle passen, neu geben.";
                LeereKnoepfe();
                Knopf("Neu geben", Geben);
                Knopf("Aufhören", Schliessen);
                return;
            }
            Ansagen(best, bestSpiel);
        }

        /// <summary>Grobe Blattstärke für die KI: Buben, Trümpfe, Asse und Zehnen.</summary>
        float Staerke(List<Karte> hand, int spiel)
        {
            float w = 0f;
            int trumpf = 0;
            foreach (var k in hand)
            {
                bool t = k.rang == 7 || (spiel < Grand && k.farbe == spiel);
                if (k.rang == 7) w += 1.6f;
                else if (t) w += k.rang >= 5 ? 1.2f : 0.7f;
                else if (k.rang == 6) w += 1f;
                else if (k.rang == 5) w += 0.4f;
                if (t) trumpf++;
            }
            if (spiel == Grand) return trumpf >= 3 ? w * 0.9f : 0f;
            return trumpf >= 5 ? w : w * 0.6f;
        }

        void Ansagen(int spieler, int spiel)
        {
            var gm = GameManager.Instance;
            if (gm.Stats.kontostand < _d.einsatz)
            {
                GameEvents.RaiseToast("Kein Geld für den Einsatz. Der Wirt schreibt nicht mehr an.");
                return;
            }
            gm.Stats.AddMoney(-_d.einsatz);
            _spieler = spieler;
            _spiel = spiel;
            _hand[spieler].AddRange(_skat);
            _skat.Clear();
            _startBlatt.Clear();
            _startBlatt.AddRange(_hand[spieler]);
            Druecken(spieler);
            for (int p = 0; p < 3; p++) Sortiere(_hand[p]);
            _amZug = (_geber + 1) % 3;
            _laeuft = true;
            _warte = 0.8f;
            LeereKnoepfe();
            Knopf("Aufgeben", Schliessen);
            string ansage = spiel == Grand ? "Grand" : Farben[spiel];
            _tisch.text = spieler == 0 ? $"Du spielst {ansage}. Skat aufgenommen und gedrückt." : $"{_namen[spieler]} spielt {ansage}. Du spielst mit {_namen[3 - spieler]} dagegen.";
            ZeigeHand(true);
            Status();
        }

        /// <summary>Die zwei schwächsten Nicht-Trümpfe in den Skat (deren Augen zählen für den Spieler).</summary>
        void Druecken(int p)
        {
            var hand = _hand[p];
            for (int n = 0; n < 2; n++)
            {
                int idx = -1, wert = int.MaxValue;
                for (int i = 0; i < hand.Count; i++)
                {
                    var k = hand[i];
                    int w = (Trumpf(k) ? 100 : 0) + (k.rang == 6 ? 50 : 0) + Augen[k.rang] * 2 + k.rang;
                    if (w < wert) { wert = w; idx = i; }
                }
                _skat.Add(hand[idx]);
                hand.RemoveAt(idx);
            }
        }

        void Status()
        {
            string ansage = _spiel == Grand ? "Grand" : _spiel >= 0 ? Farben[_spiel] : "-";
            _gegner.text = $"{_namen[1]}: {_hand[1].Count} Karten   ·   {_namen[2]}: {_hand[2].Count} Karten   ·   Spiel: {ansage} ({_namen[_spieler]})   ·   Stich {Mathf.Min(_stichNr + 1, 10)}/10";
            var sb = new System.Text.StringBuilder();
            for (int i = 0; i < _stich.Count; i++) sb.Append($"{_namen[_stichVon[i]]}: {Name(_stich[i])}     ");
            _tisch.text = _stich.Count > 0 ? sb.ToString() : (_amZug == 0 ? "Du spielst aus." : $"{_namen[_amZug]} spielt aus …");
            Info.text = _amZug == 0 && !_stichFertig ? "Du bist dran. Karte anklicken (graue Karten darfst du nicht spielen)." : "";
        }

        void ZeigeHand(bool spielbar)
        {
            for (int i = _handZeile.childCount - 1; i >= 0; i--) Destroy(_handZeile.GetChild(i).gameObject);
            var erlaubt = spielbar && _laeuft && _amZug == 0 && !_stichFertig ? Erlaubt(0) : null;
            foreach (var k in _hand[0])
            {
                var karte = k;
                var b = MenuKit.AddButton(_handZeile, Name(k), () => Spiele(0, karte), 80f, 26);
                var t = MenuKit.LabelOf(b);
                if (t != null)
                {
                    t.alignment = TextAnchor.MiddleCenter;
                    t.supportRichText = true;
                    t.text = Name(k);
                }
                b.interactable = erlaubt != null && erlaubt.Contains(k);
            }
        }

        void Spiele(int p, Karte k)
        {
            if (!_laeuft || _amZug != p || _stichFertig) return;
            if (p == 0 && !Erlaubt(0).Contains(k)) return;
            _hand[p].Remove(k);
            _stich.Add(k);
            _stichVon.Add(p);
            _amZug = (_amZug + 1) % 3;
            if (_stich.Count == 3)
            {
                _stichFertig = true;
                _warte = 1.4f;
            }
            else _warte = 0.8f;
            ZeigeHand(true);
            Status();
        }

        void StichAuswerten()
        {
            int lead = Bedienfarbe(_stich[0]);
            int best = 0;
            for (int i = 1; i < 3; i++)
                if (Schlaegt(_stich[i], _stich[best], lead)) best = i;
            int gewinner = _stichVon[best];
            _stiche[gewinner].AddRange(_stich);
            int augen = 0;
            foreach (var k in _stich) augen += Augen[k.rang];
            GameEvents.RaiseToast($"{_namen[gewinner]} {(gewinner == 0 ? "nimmst" : "nimmt")} den Stich ({augen} Augen).");
            _stich.Clear();
            _stichVon.Clear();
            _stichFertig = false;
            _amZug = gewinner;
            _stichNr++;
            if (_stichNr >= 10) Abrechnung();
            else
            {
                _warte = 0.8f;
                ZeigeHand(true);
                Status();
            }
        }

        // ---------- KI ----------

        Karte KiWahl(int p)
        {
            var erlaubt = Erlaubt(p);
            bool binSpieler = p == _spieler;
            if (_stich.Count == 0)
            {
                // Ausspielen: Spieler zieht Trumpf, sonst blanke Asse, sonst die kleinste Karte.
                if (binSpieler)
                {
                    var trumpf = erlaubt.FindAll(Trumpf);
                    if (trumpf.Count > 0) return Max(trumpf);
                }
                var asse = erlaubt.FindAll(k => !Trumpf(k) && k.rang == 6);
                if (asse.Count > 0) return asse[0];
                return Min(erlaubt);
            }
            int lead = Bedienfarbe(_stich[0]);
            int best = 0;
            for (int i = 1; i < _stich.Count; i++)
                if (Schlaegt(_stich[i], _stich[best], lead)) best = i;
            int vorne = _stichVon[best];
            bool partnerVorne = !binSpieler && vorne != _spieler;
            if (partnerVorne)
            {
                // Schmieren: Partner liegt vorne, also Augen reinwerfen (aber keine Buben verschenken).
                var schmier = erlaubt.FindAll(k => k.rang != 7);
                return schmier.Count > 0 ? MaxAugen(schmier) : Min(erlaubt);
            }
            var schlagen = erlaubt.FindAll(k => Schlaegt(k, _stich[best], lead));
            if (schlagen.Count > 0) return Min(schlagen);
            return Min(erlaubt);
        }

        int Wert(Karte k) => (Trumpf(k) ? 200 + TrumpfStaerke(k) : 0) + Augen[k.rang] * 3 + k.rang;
        Karte Min(List<Karte> l) { var m = l[0]; foreach (var k in l) if (Wert(k) < Wert(m)) m = k; return m; }
        Karte Max(List<Karte> l) { var m = l[0]; foreach (var k in l) if (Wert(k) > Wert(m)) m = k; return m; }
        Karte MaxAugen(List<Karte> l) { var m = l[0]; foreach (var k in l) if (Augen[k.rang] > Augen[m.rang]) m = k; return m; }

        protected override void Update()
        {
            base.Update();
            if (this == null || !_laeuft || GameManager.Instance == null || GameManager.Instance.Paused) return;
            _warte -= Time.unscaledDeltaTime;
            if (_warte > 0f) return;
            if (_stichFertig) { StichAuswerten(); return; }
            if (_amZug != 0) Spiele(_amZug, KiWahl(_amZug));
        }

        // ---------- Abrechnung ----------

        /// <summary>Spitzen: wie viele der höchsten Trümpfe der Spieler am Anfang hatte ("mit") oder nicht hatte ("ohne").</summary>
        int Spitzen()
        {
            var reihe = new List<Karte>();
            for (int f = 0; f < 4; f++) reihe.Add(new Karte(f, 7));
            if (_spiel < Grand)
                for (int r = 6; r >= 0; r--) reihe.Add(new Karte(_spiel, r));
            bool mit = _startBlatt.Contains(reihe[0]);
            int n = 0;
            foreach (var k in reihe)
            {
                if (_startBlatt.Contains(k) != mit) break;
                n++;
            }
            return n;
        }

        readonly List<Karte> _startBlatt = new List<Karte>();

        void Abrechnung()
        {
            _laeuft = false;
            int augen = 0;
            foreach (var k in _stiche[_spieler]) augen += Augen[k.rang];
            foreach (var k in _skat) augen += Augen[k.rang];
            bool gewonnen = augen >= 61;
            bool schneider = augen >= 90 || augen <= 30;
            int spitzen = Spitzen();
            int wert = Grundwert[_spiel] * (spitzen + 1 + (schneider ? 1 : 0));
            int punkte = _spieler == 0 ? (gewonnen ? wert : -2 * wert) : (gewonnen ? -wert / 2 : wert / 2);
            _sessionPunkte += punkte;
            int euro = Mathf.RoundToInt(punkte * _d.euroProPunkt);
            var gm = GameManager.Instance;
            if (euro > 0) gm.Stats.AddMoney(euro + _d.einsatz);
            else if (euro < 0) gm.Stats.AddMoney(Mathf.Max(euro, -gm.Stats.kontostand));
            _sys.Zaehle("skat_spiele");
            if (_spieler == 0 && gewonnen) _sys.Zaehle("skat_gewonnen");
            if (_spieler == 0 && _spiel == Grand && gewonnen) _sys.Zaehle("skat_grand");

            string ansage = _spiel == Grand ? "Grand" : Farben[_spiel];
            string wer = _spieler == 0 ? "Du hast" : $"{_namen[_spieler]} hat";
            _tisch.text = $"{wer} {ansage} mit {augen} Augen {(gewonnen ? "gewonnen" : "verloren")}{(schneider ? ", Schneider" : "")}.\n{(spitzen > 0 ? $"{(_startBlatt.Contains(new Karte(0, 7)) ? "Mit" : "Ohne")} {spitzen}, " : "")}Spielwert {wert}.";
            Info.text = punkte >= 0 ? $"Für dich: +{punkte} Punkte, {euro} € vom Tisch." : $"Für dich: {punkte} Punkte, {-euro} € in die Kasse. {AlltagSystem.Zufall(_d.verlorenSprueche)}";
            _gegner.text = $"Stammtisch-Liste: {_sessionPunkte:+0;-0;0} Punkte";
            ZeigeHand(false);
            LeereKnoepfe();
            Knopf("Nächstes Spiel", Geben);
            Knopf("Aufhören", Schliessen);
        }
    }
}
