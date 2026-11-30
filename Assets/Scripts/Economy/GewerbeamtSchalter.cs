using System.Collections.Generic;
using Deutschland.Core;
using Deutschland.Dialogue;
using Deutschland.Player;
using Deutschland.World;

namespace Deutschland.Economy
{
    /// <summary>Schalter im Bürgeramt: Gewerbeschein gegen Gebühr. Ohne ihn keine Unternehmen.</summary>
    public class GewerbeamtSchalter : Interactable
    {
        public override string Prompt
        {
            get
            {
                var gm = GameManager.Instance;
                var g = gm != null ? gm.Database.Wirtschaft.gewerbeamt : null;
                return g != null ? $"Gewerbeschein beantragen ({g.kosten} €)" : "Schalter";
            }
        }

        public override void Interact(PlayerInteractor player)
        {
            var gm = GameManager.Instance;
            var dm = DialogueManager.Instance;
            if (gm == null || dm == null) return;
            var g = gm.Database.Wirtschaft.gewerbeamt;
            string name = gm.Database.ItemName(g.itemId);
            if (gm.Inventory.Has(g.itemId))
            {
                dm.Show(new[] { new DialogueLine(g.name, $"Sie haben schon einen {name}. Zwei gibt es nur mit Formular G-2. Das gibt es nicht.") });
                return;
            }
            if (gm.Stats.kontostand < g.kosten)
            {
                dm.Show(new[] { new DialogueLine(g.name, $"Bearbeitungsgebühr {g.kosten} €. Bar, passend, in Münzen von vor 2002 bitte nicht.") });
                return;
            }
            dm.Show(new[]
            {
                new DialogueLine(g.name, "Nummer 4711? Das sind Sie. Ausnahmsweise."),
                new DialogueLine(g.name, $"Gewerbeschein, Bearbeitungsgebühr {g.kosten} €. Möchten Sie?")
            }, new List<DialogueChoice>
            {
                new DialogueChoice($"Bezahlen ({g.kosten} €)", () =>
                {
                    gm.Stats.AddMoney(-g.kosten);
                    gm.Inventory.Add(g.itemId);
                    GameEvents.RaiseToast($"Erhalten: {name}. Gestempelt, gelocht, abgeheftet.");
                }),
                new DialogueChoice("Lieber nicht", () => { })
            });
        }
    }
}
