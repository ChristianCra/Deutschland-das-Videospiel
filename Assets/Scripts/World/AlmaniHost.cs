using System.Collections.Generic;
using Deutschland.Dialogue;
using Deutschland.Player;
using UnityEngine;

namespace Deutschland.World
{
    public sealed class AlmaniHost : Interactable
    {
        static readonly (string name, string key, string greeting, string questionA, string answerA,
            string questionB, string answerB)[] Cast =
        {
            ("Mats", "mats",
                "Chat, wir haben Besuch! Du bist live in der Almani Show. Willst du ins Bild?",
                "Klar, was soll ich machen?",
                "Perfekt. Halt mal das Kabel hoch. Ja, genau so. Du bist jetzt unsere Außenantenne.",
                "Lieber nicht. Wo bin ich aus dem Bild?",
                "Alles gut. Dann bleib hinter der Kamera. Da stehen auch unsere beiden Zuschauer."),
            ("Lenny", "lenny",
                "Ich warte hier auf die Bahn nach Hause. Seit gestern. Was steht bei dir auf der Anzeige?",
                "Gleis 9 3/4.",
                "Neun und drei Viertel? Dann fehlt ja nur noch ein Viertel. Ich hol schon mal den Taschenrechner.",
                "Da steht NaN.",
                "NaN? Das steht für: Nächste Abfahrt niemals. Ich ruf meine Mutter an."),
            ("Timo", "timo",
                "Psst, hörst du das Piepen? Der Chat denkt, mein Mikro ist kaputt.",
                "Ist das die Bahn?",
                "Nee, das sind die Mauersegler im Aufzugschacht. Einer hat gestern den Knopf fürs Erdgeschoss gefunden.",
                "Mach doch den Ton aus.",
                "Hab ich schon. Jetzt piept es nur noch bei euch. Ich hab meine Kopfhörer abgesetzt.")
        };

        int index;
        public override string Prompt => "Mit " + Cast[index].name + " sprechen";

        public static void Place(Transform parent, Vector3 seat, int index)
        {
            var host = new GameObject(Cast[index].name).AddComponent<AlmaniHost>();
            host.index = index;
            host.transform.SetParent(parent, false);
            host.transform.localPosition = seat + Vector3.up * 1.15f;

            // Reach across the desk without blocking movement or the orbit camera.
            var trigger = host.gameObject.AddComponent<SphereCollider>();
            trigger.isTrigger = true;
            trigger.radius = .72f;
            trigger.center = Vector3.back * .32f;

            var title = new GameObject("Namensschild").transform;
            title.SetParent(host.transform, false);
            title.localScale = Vector3.one * .58f;
            var tag = title.gameObject.AddComponent<NameTag>();
            tag.height = 1.97f;
            tag.color = new Color32(255, 227, 119, 255);
            tag.text = Cast[index].name;
        }

        public override void Interact(PlayerInteractor player)
        {
            var dialogue = DialogueManager.Instance;
            if (dialogue == null || dialogue.IsOpen) return;

            var role = Cast[index];
            DialogueLine Line(int id, string text) => new(role.name, text, $"almani/{role.key}{id}");
            dialogue.Show(new[] { Line(0, role.greeting) }, new List<DialogueChoice>
            {
                new(role.questionA, () => dialogue.Show(new[] { Line(1, role.answerA) })),
                new(role.questionB, () => dialogue.Show(new[] { Line(2, role.answerB) }))
            });
        }
    }
}
