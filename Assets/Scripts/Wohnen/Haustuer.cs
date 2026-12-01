using Deutschland.Core;
using Deutschland.Player;
using Deutschland.World;
using UnityEngine;

namespace Deutschland.Wohnen
{
    /// <summary>Haustür an einer bewohnbaren Immobilie. Nur benutzbar, wenn sie dir gehört.</summary>
    public class Haustuer : Interactable
    {
        public string immobilieId;
        public NameTag schild;

        float _nextLabel;

        static Zuhause Z => GameManager.Instance != null ? GameManager.Instance.Zuhause : null;

        public override bool CanInteract
        {
            get
            {
                var z = Z;
                var welt = ZuhauseWelt.Instance;
                return base.CanInteract && z != null && z.Gehoert(immobilieId) && welt != null && !welt.Drinnen && !welt.Schlaeft;
            }
        }

        public override string Prompt
        {
            get
            {
                var z = Z;
                if (z != null && z.State.wohnsitz == immobilieId) return "Nach Hause gehen";
                var w = GameManager.Instance != null ? GameManager.Instance.Database.Wohnen.Wohnung(immobilieId) : null;
                return $"Klingeln bei {(w != null ? w.mieter : "den Mietern")}";
            }
        }

        void Update()
        {
            if (schild == null || Time.time < _nextLabel) return;
            _nextLabel = Time.time + 2f;
            var z = Z;
            string text = "";
            if (z != null && z.Gehoert(immobilieId))
            {
                var w = GameManager.Instance.Database.Wohnen.Wohnung(immobilieId);
                text = z.State.wohnsitz == immobilieId ? "ZUHAUSE" : $"Mieter: {(w != null ? w.mieter : "?")}";
            }
            schild.SetText(text);
        }

        public override void Interact(PlayerInteractor player)
        {
            if (ZuhauseWelt.Instance != null) ZuhauseWelt.Instance.TuerBenutzt(immobilieId);
        }
    }
}
