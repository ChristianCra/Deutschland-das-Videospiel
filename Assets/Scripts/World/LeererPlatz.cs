using Deutschland.Data;
using Deutschland.Dialogue;
using Deutschland.Player;
using Deutschland.Vehicles;
using UnityEngine;

namespace Deutschland.World
{
    /// <summary>
    /// Ein Arbeitsplatz, an dem nie jemand sitzt: Agathas Schreibtisch im Casino (Montis angebliche Angestellte).
    /// Schreibtisch, weggerollter Stuhl, Tasse, ausgeschalteter Bildschirm mit Post-it.
    /// Ansehen zeigt nacheinander die Texte aus content.json (kind "leerer_platz", meldungen).
    /// </summary>
    public class LeererPlatz : Interactable
    {
        public string promptText = "Ansehen";
        public string titel = "Leerer Platz";
        public string[] meldungen = new string[0];
        int _index;

        public override string Prompt => promptText;

        public override void Interact(PlayerInteractor player)
        {
            var dm = DialogueManager.Instance;
            if (dm == null || meldungen == null || meldungen.Length == 0) return;
            string text = meldungen[_index % meldungen.Length];
            _index++;
            // "-" = stumm, das ist Erzähltext und keine Figur.
            dm.Show(new[] { new DialogueLine(titel, text) { voice = "-" } });
        }

        public static GameObject Baue(Transform parent, ObjectPlacement o, Vector2 p)
        {
            var go = new GameObject(o.id);
            go.transform.SetParent(parent, false);
            go.transform.position = new Vector3(p.x, 0f, p.y);
            go.transform.rotation = Quaternion.Euler(0f, o.rotY, 0f);

            // Ein fester Collider über Tisch und Stuhl, damit man nicht durchläuft und E greift.
            var col = go.AddComponent<BoxCollider>();
            col.center = new Vector3(0f, 0.5f, -0.2f);
            col.size = new Vector3(1.6f, 1f, 1.6f);

            var holz = VehicleFactory.ParseColor(o.color, new Color(0.62f, 0.44f, 0.28f));
            var dunkel = new Color(0.15f, 0.15f, 0.17f);
            var t = go.transform;
            Teil(t, "Tischplatte", PrimitiveType.Cube, new Vector3(0f, 0.74f, 0f), new Vector3(1.5f, 0.06f, 0.75f), holz);
            foreach (float x in new[] { -0.68f, 0.68f })
                Teil(t, "Tischbein", PrimitiveType.Cube, new Vector3(x, 0.36f, 0f), new Vector3(0.06f, 0.72f, 0.65f), new Color(holz.r * 0.8f, holz.g * 0.8f, holz.b * 0.8f));

            // Bildschirm aus, Stecker liegt daneben.
            Teil(t, "Bildschirm", PrimitiveType.Cube, new Vector3(0f, 1.05f, 0.18f), new Vector3(0.6f, 0.38f, 0.04f), dunkel);
            Teil(t, "Bildschirmfuß", PrimitiveType.Cube, new Vector3(0f, 0.82f, 0.2f), new Vector3(0.15f, 0.1f, 0.12f), dunkel);
            Teil(t, "Post-it", PrimitiveType.Cube, new Vector3(0.18f, 1.12f, 0.155f), new Vector3(0.1f, 0.1f, 0.01f), new Color(1f, 0.92f, 0.3f));
            Teil(t, "Tasse", PrimitiveType.Cylinder, new Vector3(-0.5f, 0.82f, -0.12f), new Vector3(0.09f, 0.05f, 0.09f), Color.white);
            Teil(t, "Namensschild", PrimitiveType.Cube, new Vector3(0f, 0.8f, -0.3f), new Vector3(0.4f, 0.08f, 0.03f), new Color(0.85f, 0.72f, 0.3f));

            // Stuhl, ein Stück weggerollt und schief, als wäre gerade eben jemand aufgestanden.
            var stuhl = new GameObject("Bürostuhl").transform;
            stuhl.SetParent(t, false);
            stuhl.localPosition = new Vector3(0.25f, 0f, -0.85f);
            stuhl.localRotation = Quaternion.Euler(0f, 24f, 0f);
            Teil(stuhl, "Sitz", PrimitiveType.Cube, new Vector3(0f, 0.48f, 0f), new Vector3(0.48f, 0.08f, 0.46f), dunkel);
            Teil(stuhl, "Lehne", PrimitiveType.Cube, new Vector3(0f, 0.85f, -0.22f), new Vector3(0.46f, 0.6f, 0.06f), dunkel);
            Teil(stuhl, "Säule", PrimitiveType.Cylinder, new Vector3(0f, 0.26f, 0f), new Vector3(0.06f, 0.2f, 0.06f), new Color(0.6f, 0.6f, 0.62f));
            Teil(stuhl, "Fuß", PrimitiveType.Cube, new Vector3(0f, 0.04f, 0f), new Vector3(0.55f, 0.04f, 0.08f), dunkel);
            Teil(stuhl, "Fuß", PrimitiveType.Cube, new Vector3(0f, 0.04f, 0f), new Vector3(0.08f, 0.04f, 0.55f), dunkel);

            var platz = go.AddComponent<LeererPlatz>();
            platz.promptText = string.IsNullOrEmpty(o.prompt) ? "Ansehen" : o.prompt;
            platz.titel = string.IsNullOrEmpty(o.label) ? "Leerer Platz" : o.label;
            platz.meldungen = o.meldungen;
            return go;
        }

        static void Teil(Transform eltern, string name, PrimitiveType form, Vector3 lokal, Vector3 groesse, Color farbe)
        {
            var go = VehicleFactory.Prop(eltern, name, form, eltern.TransformPoint(lokal), groesse, farbe);
            go.transform.localPosition = lokal;
            go.transform.localRotation = Quaternion.identity;
            go.transform.localScale = groesse;
        }
    }
}
