using Deutschland.Core;
using Deutschland.Factions;
using Deutschland.Player;
using UnityEngine;

namespace Deutschland.World
{
    /// <summary>
    /// Glücksrad im Casino (Phase 5). Kostet Einsatz, dreht sich, zahlt vielleicht aus.
    /// Meldet "gluecksrad" an die Quests. Ruf beim Casino (Vorteil casino_glueck) verbessert die Chancen.
    /// Nur Spielgeld. Echtes Glücksspiel gibt es in diesem Spiel nicht.
    /// </summary>
    public class CasinoWheel : Interactable
    {
        public int einsatz = 20;
        public Transform wheel;

        float _spinUntil;
        string _pending;
        int _payout;

        public override string Prompt => _spinUntil > Time.time ? "Das Rad dreht sich ..." : $"Glücksrad drehen ({einsatz} €)";

        public override bool CanInteract => base.CanInteract && Time.time >= _spinUntil;

        public override void Interact(PlayerInteractor player)
        {
            var gm = GameManager.Instance;
            if (gm == null || gm.Stats == null || !CanInteract) return;
            if (gm.Stats.kontostand < einsatz)
            {
                GameEvents.RaiseToast("Kein Geld, kein Rad. Der Croupier guckt dich mitleidig an.");
                return;
            }
            gm.Stats.AddMoney(-einsatz);

            float glueck = Mathf.Clamp01(FactionSystem.Perk("casino_glueck"));
            float roll = Random.value;
            // Grundchancen: 2 % Jackpot, 18 % doppelt, 25 % Einsatz zurück, 8 % Trostpreis, Rest nichts.
            // Casino-Ruf verschiebt Chancen von "nichts" zu "doppelt".
            if (roll < 0.02f) { _payout = einsatz * 25; _pending = $"JACKPOT! {_payout} €! Der Knaller hätte jetzt geschrien."; }
            else if (roll < 0.20f + glueck) { _payout = einsatz * 2; _pending = $"Doppelt! {_payout} €."; }
            else if (roll < 0.45f + glueck) { _payout = einsatz; _pending = "Einsatz zurück. Gewonnen hat trotzdem die Bank."; }
            else if (roll < 0.53f + glueck) { _payout = 0; _pending = "Trostpreis: ein Pausenbrot. Mit Leberwurst."; }
            else { _payout = 0; _pending = "Nichts. Das Rad zeigt auf \"Nächstes Mal\"."; }

            _spinUntil = Time.time + 1.5f;
            Audio.Sfx.Play("casino_rad", 0.9f, 1f, 1.8f);
            GameEvents.RaiseInteracted("gluecksrad");
        }

        void Update()
        {
            if (wheel != null && Time.time < _spinUntil)
                wheel.Rotate(0f, 720f * Time.deltaTime * Mathf.Clamp01(_spinUntil - Time.time), 0f, Space.World);

            if (_pending != null && Time.time >= _spinUntil)
            {
                var gm = GameManager.Instance;
                if (_payout > 0 && gm != null && gm.Stats != null) gm.Stats.AddMoney(_payout);
                GameEvents.RaiseToast(_pending + " Glücksspiel kann süchtig machen. Sagt die Spielbank, während sie kassiert.");
                _pending = null;
            }
        }
    }
}
