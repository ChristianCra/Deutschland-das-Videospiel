using System;
using Deutschland.Player;
using Deutschland.World;

namespace Deutschland.Alltag
{
    /// <summary>Interaktion per [E], deren Text und Wirkung das jeweilige Alltags-System setzt.</summary>
    public class AlltagObjekt : Interactable
    {
        public AlltagOrt Ort;
        public Func<string> PromptFn;
        public Func<bool> KannFn;
        public Action Benutzen;

        public override string Prompt => PromptFn != null ? PromptFn() : "Benutzen";

        public override bool CanInteract => base.CanInteract && Benutzen != null && (KannFn == null || KannFn());

        public override void Interact(PlayerInteractor player) => Benutzen?.Invoke();
    }
}
