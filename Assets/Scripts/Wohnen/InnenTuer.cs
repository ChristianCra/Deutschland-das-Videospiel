using Deutschland.Player;
using Deutschland.World;

namespace Deutschland.Wohnen
{
    /// <summary>Wohnungstür oder Gartentor von innen: zurück in die Stadt.</summary>
    public class InnenTuer : Interactable
    {
        public string promptText = "Rausgehen";

        public override string Prompt => promptText;

        public override bool CanInteract => base.CanInteract && ZuhauseWelt.Instance != null && !ZuhauseWelt.Instance.Schlaeft;

        public override void Interact(PlayerInteractor player)
        {
            if (ZuhauseWelt.Instance != null) ZuhauseWelt.Instance.Verlassen();
        }
    }
}
