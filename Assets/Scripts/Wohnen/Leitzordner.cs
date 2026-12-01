using Deutschland.Player;
using Deutschland.World;

namespace Deutschland.Wohnen
{
    /// <summary>Leitz-Ordner "Wichtige Unterlagen": Speichern, Überblick und Ausziehen.</summary>
    public class Leitzordner : Interactable
    {
        public override string Prompt => "Leitz-Ordner: abheften (speichern)";

        public override bool CanInteract => base.CanInteract && ZuhauseWelt.Instance != null && !ZuhauseWelt.Instance.Schlaeft;

        public override void Interact(PlayerInteractor player)
        {
            if (ZuhauseWelt.Instance != null) ZuhauseWelt.Instance.OrdnerMenue();
        }
    }
}
