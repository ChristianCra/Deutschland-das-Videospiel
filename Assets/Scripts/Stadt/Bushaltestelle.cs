using System.Collections.Generic;
using System.Text;
using Deutschland.Core;
using Deutschland.Data;
using Deutschland.Dialogue;
using Deutschland.Player;
using Deutschland.Vehicles;
using Deutschland.World;
using UnityEngine;

namespace Deutschland.Stadt
{
    /// <summary>
    /// Bushaltestelle (stadt.json). Zu Fuß mit [E] an den Fahrkartenautomaten:
    /// Ziel wählen, Fahrschein lösen (Einzelfahrt, Deutschlandticket oder schwarz), warten, einsteigen.
    /// Der Bus selbst ist (noch) unsichtbar: nach der Wartezeit steigt man an der Zielhaltestelle aus.
    /// </summary>
    public class Bushaltestelle : Interactable
    {
        public static readonly List<Bushaltestelle> All = new List<Bushaltestelle>();

        public HaltestelleData Data { get; private set; }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void ResetStatics() => All.Clear();

        void OnEnable() => All.Add(this);
        void OnDisable() => All.Remove(this);

        public override string Prompt => BusReise.Wartet ? "Bus kommt gleich ..." : $"Fahrkartenautomat: {Data.name}";

        public override bool CanInteract => base.CanInteract && !BusReise.Wartet;

        /// <summary>Hier steigt man aus: auf dem Gehweg vor dem Wartehäuschen.</summary>
        public Vector3 Ausstieg => transform.position + transform.right * 2f + transform.forward * 0.6f;

        public static Bushaltestelle Find(string id)
        {
            foreach (var h in All)
                if (h != null && h.Data != null && h.Data.id == id) return h;
            return null;
        }

        public void Init(HaltestelleData data, StadtDatabase stadt)
        {
            Data = data;
            transform.SetPositionAndRotation(new Vector3(data.x, 0f, data.z), Quaternion.Euler(0f, data.rotY, 0f));
            Vector3 p = transform.position, r = transform.right, f = transform.forward;
            if (data.id is "h_schanzendorf" or "h_bayerndorf")
                StreetDetails.BusPlatform(transform);

            // Mast mit dem grün-gelben H, daneben das Wartehäuschen mit Bank. Der Automat ist das, womit man redet.
            VehicleFactory.Prop(transform, "Haltestellenmast", PrimitiveType.Cylinder, p + Vector3.up * 1.4f, new Vector3(0.12f, 1.4f, 0.12f), new Color(0.6f, 0.6f, 0.62f));
            var schild = VehicleFactory.Prop(transform, "H-Schild", PrimitiveType.Cylinder, p + Vector3.up * 3f, new Vector3(0.75f, 0.03f, 0.75f), new Color(0.98f, 0.82f, 0.12f));
            schild.transform.rotation = transform.rotation * Quaternion.Euler(90f, 0f, 0f);
            var h = VehicleFactory.Prop(transform, "H", PrimitiveType.Cylinder, p + Vector3.up * 3f - f * 0.04f, new Vector3(0.55f, 0.03f, 0.55f), new Color(0.1f, 0.55f, 0.3f));
            h.transform.rotation = schild.transform.rotation;

            Color glas = new Color(0.7f, 0.82f, 0.88f);
            Color rahmen = new Color(0.3f, 0.32f, 0.36f);
            Vector3 haus = p + f * 2.2f + r * 2f;
            var dach = VehicleFactory.Prop(transform, "Wartehäuschen Dach", PrimitiveType.Cube, haus + Vector3.up * 2.6f, new Vector3(4.2f, 0.15f, 1.8f), rahmen);
            dach.transform.rotation = transform.rotation;
            var rueck = VehicleFactory.Prop(transform, "Wartehäuschen Rückwand", PrimitiveType.Cube, haus + f * 0.8f + Vector3.up * 1.3f, new Vector3(4f, 2.4f, 0.08f), glas, keepCollider: true);
            rueck.transform.rotation = transform.rotation;
            foreach (float s in new[] { -2f, 2f })
            {
                var seite = VehicleFactory.Prop(transform, "Wartehäuschen Seite", PrimitiveType.Cube, haus + r * s + Vector3.up * 1.3f, new Vector3(0.08f, 2.4f, 1.6f), glas, keepCollider: true);
                seite.transform.rotation = transform.rotation;
            }
            var bank = VehicleFactory.Prop(transform, "Bank", PrimitiveType.Cube, haus + f * 0.4f + Vector3.up * 0.45f, new Vector3(3f, 0.12f, 0.5f), new Color(0.55f, 0.35f, 0.2f));
            bank.transform.rotation = transform.rotation;

            // Automat: der Collider, den der Spieler mit [E] findet.
            var automat = GameObject.CreatePrimitive(PrimitiveType.Cube);
            automat.name = "Fahrkartenautomat";
            automat.transform.SetParent(transform, false);
            automat.transform.position = p - r * 1.2f + f * 0.4f + Vector3.up * 0.8f;
            automat.transform.rotation = transform.rotation;
            automat.transform.localScale = new Vector3(0.7f, 1.6f, 0.5f);
            automat.GetComponent<Renderer>().sharedMaterial = WorldMaterials.Get(new Color(0.85f, 0.2f, 0.18f));

            var text = new StringBuilder("H ").Append(data.name);
            var linien = stadt.LinienAn(data.id);
            if (linien.Count > 0)
            {
                text.Append('\n');
                for (int i = 0; i < linien.Count; i++)
                {
                    if (i > 0) text.Append(", ");
                    text.Append(KurzName(linien[i]));
                }
            }
            StadtUtil.Schild(transform, "Haltestellenschild", p, text.ToString(), 3.9f, new Color(1f, 0.86f, 0.3f));
        }

        /// <summary>"Linie 1 Stadtring" → "Linie 1".</summary>
        public static string KurzName(BusLinie l)
        {
            if (string.IsNullOrEmpty(l.name)) return l.id;
            var parts = l.name.Split(' ');
            return parts.Length >= 2 && parts[0] == "Linie" ? parts[0] + " " + parts[1] : l.name;
        }

        public override void Interact(PlayerInteractor player)
        {
            var gm = GameManager.Instance;
            if (gm == null || gm.Database == null || !CanInteract) return;
            var stadt = gm.Database.Stadt;
            var bus = stadt.bus;
            var ziele = stadt.Ziele(Data.id);
            if (ziele.Count == 0)
            {
                StadtUtil.Sagen(bus.automat, "Von hier fährt nichts. Laut Fahrplan schon. Laut Wirklichkeit nicht.");
                return;
            }

            var antworten = new List<DialogueChoice>();
            foreach (var z in ziele)
            {
                var ziel = z;
                antworten.Add(new DialogueChoice($"{ziel.name} ({LinieNach(stadt, ziel.id)})", () => Fahrschein(ziel)));
            }
            StadtUtil.Auswahl(bus.automat, StadtUtil.Pick(bus.automatSprueche, "Bitte Ziel wählen."), antworten, new DialogueChoice("Doch laufen", null));
        }

        string LinieNach(StadtDatabase stadt, string zielId)
        {
            foreach (var l in stadt.LinienAn(Data.id))
                if (System.Array.IndexOf(l.haltestellen, zielId) >= 0) return KurzName(l);
            return "?";
        }

        void Fahrschein(HaltestelleData ziel)
        {
            var gm = GameManager.Instance;
            var bus = gm.Database.Stadt.bus;
            bool hatTicket = !string.IsNullOrEmpty(bus.ticketItemId) && gm.Inventory.Has(bus.ticketItemId);
            string ticketName = gm.Database.ItemName(bus.ticketItemId);
            var choices = new List<DialogueChoice>();
            if (hatTicket)
                choices.Add(new DialogueChoice($"Mit {ticketName} fahren", () => BusReise.Starten(this, ziel, BusReise.Fahrschein.Ticket)));
            else
            {
                choices.Add(new DialogueChoice($"Einzelfahrt ({bus.einzelfahrt} €)", () =>
                {
                    if (!StadtUtil.Bezahlen(bus.einzelfahrt)) { StadtUtil.Sagen(bus.automat, "Betrag nicht ausreichend. Bitte passend zahlen. Oder gar nicht."); return; }
                    BusReise.Starten(this, ziel, BusReise.Fahrschein.Einzel);
                }));
                if (gm.Database.GetItem(bus.ticketItemId) != null)
                    choices.Add(new DialogueChoice($"{ticketName} kaufen ({bus.deutschlandticketPreis} €)", () =>
                    {
                        if (!StadtUtil.Bezahlen(bus.deutschlandticketPreis)) { StadtUtil.Sagen(bus.automat, "Abo abgelehnt. Bonität: Tja."); return; }
                        gm.Inventory.Add(bus.ticketItemId);
                        GameEvents.RaiseToast($"Erhalten: {ticketName}. Gilt in allen Bussen. Wenn einer fährt.");
                        BusReise.Starten(this, ziel, BusReise.Fahrschein.Ticket);
                    }));
                choices.Add(new DialogueChoice("Schwarzfahren", () => BusReise.Starten(this, ziel, BusReise.Fahrschein.Schwarz)));
            }
            choices.Add(new DialogueChoice("Doch laufen", null));
            DialogueManager.Instance.Show(new[] { new DialogueLine(bus.automat, $"Ziel: {ziel.name}. Fahrschein bitte.") }, choices);
        }
    }
}
