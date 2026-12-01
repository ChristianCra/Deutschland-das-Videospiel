using Deutschland.Core;
using UnityEngine;

namespace Deutschland.Alltag
{
    /// <summary>Bindet Kegelbahn, Stammtisch (Skat) und Schießbude aus alltag.json an ihre Minispiele.</summary>
    public class Minispiele
    {
        readonly AlltagSystem _sys;

        MinispieleData D => _sys.Daten.minispiele;

        public Minispiele(AlltagSystem sys) => _sys = sys;

        public void Binde(AlltagObjekt obj)
        {
            switch (obj.Ort.kind)
            {
                case "kegelbahn":
                    obj.PromptFn = () => $"Kegeln ({D.kegeln.preis} €, {D.kegeln.wuerfe} Würfe in die Vollen)";
                    obj.Benutzen = () =>
                    {
                        if (!Bezahle(D.kegeln.preis)) return;
                        var w = MinispielFenster.Oeffnen<Kegeln>("Kegelkeller „Alle Neune“");
                        if (w != null) w.Starte(_sys, D.kegeln);
                    };
                    break;
                case "skat":
                    obj.PromptFn = () => $"Skat am Stammtisch ({D.skat.einsatz} € Einsatz pro Spiel)";
                    obj.Benutzen = () =>
                    {
                        var w = MinispielFenster.Oeffnen<Skat>("Skat am Stammtisch");
                        if (w != null) w.Starte(_sys, D.skat);
                    };
                    break;
                case "schiessbude":
                    obj.PromptFn = () => $"Schießbude ({D.schiessen.preis} €, {D.schiessen.schuss} Schuss)";
                    obj.Benutzen = () =>
                    {
                        if (!Bezahle(D.schiessen.preis)) return;
                        var w = MinispielFenster.Oeffnen<Schiessbude>("Schützenfest-Schießen");
                        if (w != null) w.Starte(_sys, D.schiessen);
                    };
                    break;
            }
            obj.KannFn = () => MinispielFenster.Offen == null;
        }

        static bool Bezahle(int preis)
        {
            var gm = GameManager.Instance;
            if (gm == null || MinispielFenster.Offen != null) return false;
            if (gm.Stats.kontostand < preis)
            {
                GameEvents.RaiseToast($"Das kostet {preis} €. So viel hast du nicht.");
                return false;
            }
            gm.Stats.AddMoney(-preis);
            return true;
        }
    }
}
