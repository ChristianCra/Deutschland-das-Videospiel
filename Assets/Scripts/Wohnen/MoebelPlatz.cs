using Deutschland.Core;
using Deutschland.Player;
using Deutschland.World;

namespace Deutschland.Wohnen
{
    /// <summary>Stellplatz für ein Möbelstück im Zuhause. Am Bett kann man schlafen.</summary>
    public class MoebelPlatz : Interactable
    {
        public string platzId;
        public string art;

        public override bool CanInteract => base.CanInteract && ZuhauseWelt.Instance != null && !ZuhauseWelt.Instance.Schlaeft;

        public override string Prompt
        {
            get
            {
                var z = GameManager.Instance != null ? GameManager.Instance.Zuhause : null;
                var m = z != null ? z.Belegung(platzId) : null;
                if (m == null) return $"Hier fehlt was: {Zuhause.ArtName(art)}";
                return art == "bett" ? $"{m.name}: schlafen oder umstellen" : $"{m.name} umstellen";
            }
        }

        public override void Interact(PlayerInteractor player)
        {
            if (ZuhauseWelt.Instance != null) ZuhauseWelt.Instance.PlatzMenue(this);
        }
    }
}
