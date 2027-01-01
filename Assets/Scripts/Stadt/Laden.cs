using System.Collections.Generic;
using Deutschland.Core;
using Deutschland.Data;
using Deutschland.Player;
using Deutschland.Dialogue;
using Deutschland.Vehicles;
using Deutschland.World;
using UnityEngine;

namespace Deutschland.Stadt
{
    /// <summary>
    /// Theke eines Ladens oder Amts (stadt.json): Bäckerei, Supermarkt, Apotheke, Polizeiwache, Post ...
    /// [E] zeigt die Angebote als Antworten. Ein Angebot kann Geld kosten, einen Gegenstand oder Buff geben,
    /// Alman-Level und Ruf ändern oder eine Aktion auslösen (Pfand abgeben, Bußgelder zahlen).
    /// </summary>
    public class Laden : Interactable
    {
        public LadenData Data { get; private set; }

        public override string Prompt => $"{Data.name}: {Data.verkaeufer} ansprechen";

        public void Init(LadenData data)
        {
            Data = data;
        }

        public override void Interact(PlayerInteractor player)
        {
            var gm = GameManager.Instance;
            if (gm == null || !CanInteract) return;
            var antworten = new List<DialogueChoice>();
            foreach (var a in Data.angebote)
            {
                var angebot = a;
                if (!AngebotVerfuegbar(angebot, gm)) continue;
                antworten.Add(new DialogueChoice(Beschriftung(angebot, gm), () => Kaufen(angebot)));
            }
            StadtUtil.Auswahl(Data.verkaeufer, StadtUtil.Pick(Data.begruessung, "Was darf's sein?"), antworten, new DialogueChoice("Nur gucken", null));
        }

        internal bool OffersQuestItem(string itemId)
        {
            var gm = GameManager.Instance;
            if (gm == null || Data == null) return false;
            foreach (var angebot in Data.angebote)
                if (angebot.itemId == itemId && AngebotVerfuegbar(angebot, gm)) return true;
            return false;
        }

        static bool AngebotVerfuegbar(LadenAngebot a, GameManager gm)
        {
            if (a.nurEinmal && !string.IsNullOrEmpty(a.itemId) && gm.Inventory.Has(a.itemId)) return false;
            if (string.IsNullOrEmpty(a.questId)) return true;
            var quest = gm.Database.GetQuest(a.questId);
            return quest != null && gm.Quests.CurrentObjective(quest) is { type: "collect_item" } objective
                && objective.targetId == a.itemId;
        }

        static string Beschriftung(LadenAngebot a, GameManager gm)
        {
            if (a.aktion == "pfand_abgeben")
            {
                var pfand = gm.Database.Stadt.pfand;
                return $"{a.name} ({StadtUtil.Anzahl(pfand.itemId)} Flaschen dabei)";
            }
            if (a.aktion == "bussgelder_zahlen") return $"{a.name} ({gm.Stats.bussgelder:N0} € offen)";
            if (a.aktion == "auto_verkaufen") return a.name;
            return a.preis > 0 ? $"{a.name} ({a.preis} €)" : a.name;
        }

        void Kaufen(LadenAngebot a)
        {
            var gm = GameManager.Instance;
            if (gm == null || !AngebotVerfuegbar(a, gm)) return;
            switch (a.aktion)
            {
                case "pfand_abgeben": PfandAbgeben(gm); return;
                case "bussgelder_zahlen": BussgelderZahlen(gm); return;
                case "auto_verkaufen": AutoVerkaufen(gm, a); return;
            }

            if (!StadtUtil.Bezahlen(a.preis))
            {
                StadtUtil.Sagen(Data.verkaeufer, "Das reicht leider nicht. Kartenzahlung geht erst ab zehn Euro. Und Ihre Karte ist eh leer.");
                return;
            }
            if (!string.IsNullOrEmpty(a.itemId))
            {
                gm.Inventory.Add(a.itemId);
                GameEvents.RaiseToast($"Erhalten: {gm.Database.ItemName(a.itemId)}");
            }
            if (a.alman != 0) gm.Stats.AddAlman(a.alman);
            if (a.ruf != 0) gm.Stats.AddRuf(a.ruf);
            StadtUtil.Sagen(Data.verkaeufer, a.text);
            if (!string.IsNullOrEmpty(a.buffId)) GameEvents.RaiseBuffGranted(a.buffId);
            GameEvents.RaiseInteracted(StadtEvents.Laden + Data.id);
        }

        void PfandAbgeben(GameManager gm)
        {
            var pfand = gm.Database.Stadt.pfand;
            int flaschen = StadtUtil.Anzahl(pfand.itemId);
            if (flaschen == 0)
            {
                StadtUtil.Sagen(Data.verkaeufer, "Ohne Flaschen kein Pfand. Die liegen draußen rum. Überall. Man muss sich nur bücken.");
                return;
            }
            int abgelehnt = 0;
            for (int i = 0; i < flaschen; i++)
                if (Random.value < pfand.ablehnChance) abgelehnt++;
            int angenommen = flaschen - abgelehnt;
            // Cent sammeln wir nicht: Was unter einem Euro bleibt, bleibt als Flasche im Beutel.
            int euro = angenommen * pfand.centProFlasche / 100;
            int verbraucht = pfand.centProFlasche > 0 ? Mathf.Min(angenommen, Mathf.CeilToInt(euro * 100f / pfand.centProFlasche)) : angenommen;
            for (int i = 0; i < verbraucht; i++) gm.Inventory.Remove(pfand.itemId);
            if (euro > 0) gm.Stats.AddMoney(euro);

            var text = new System.Text.StringBuilder();
            text.Append(euro > 0 ? $"Der Automat rattert. {verbraucht} Flaschen, {euro} € auf dem Bon." : "Für einen Euro reicht es noch nicht. Sammel weiter.");
            if (abgelehnt > 0) text.Append(' ').Append(StadtUtil.Pick(pfand.ablehnSprueche, "Eine Flasche wurde abgelehnt."));
            int rest = StadtUtil.Anzahl(pfand.itemId);
            if (rest > 0 && euro > 0) text.Append($" {rest} Flaschen behältst du für das nächste Mal.");
            GameEvents.RaiseToast(text.ToString());
            if (euro > 0)
            {
                GameEvents.RaiseInteracted(StadtEvents.Pfand);
                GameEvents.RaiseInteracted(StadtEvents.Laden + Data.id);
            }
        }

        /// <summary>Ankaufspreis: Listenpreis × faktor, bei schlechtem Zustand weniger (ab 30 % vom Wert bei Schrott).</summary>
        public static int Ankaufspreis(VehicleData data, OwnedVehicle record, float faktor) =>
            data == null || record == null ? 0 : Mathf.RoundToInt(data.kaufpreis * Mathf.Clamp01(faktor) * (0.3f + 0.7f * Mathf.Clamp01(record.zustand / 100f)) / 10f) * 10;

        void AutoVerkaufen(GameManager gm, LadenAngebot a)
        {
            var garage = gm.Garage;
            var driver = PlayerDriver.Instance;
            var antworten = new List<DialogueChoice>();
            if (garage != null)
                foreach (var v in garage.vehicles)
                {
                    var record = v;
                    if (record.leihgabe) continue;
                    if (driver != null && driver.Current != null && driver.Current.Record == record) continue;
                    var data = gm.Database.GetVehicle(record.vehicleId);
                    if (data == null) continue;
                    int preis = Ankaufspreis(data, record, a.faktor);
                    antworten.Add(new DialogueChoice($"{data.name}, Zustand {record.zustand:0} % ({preis:N0} €)", () =>
                    {
                        gm.Stats.AddMoney(preis);
                        if (Traffic.TrafficManager.Instance != null) Traffic.TrafficManager.Instance.RemoveOwned(record);
                        else garage.vehicles.Remove(record);
                        StadtUtil.Sagen(Data.verkaeufer, string.IsNullOrEmpty(a.text) ? $"Abgemacht. {preis:N0} €, bar. Den Schlüssel bitte, die Fußmatten bleiben hier." : a.text);
                        GameEvents.RaiseInteracted(StadtEvents.AutoVerkauft);
                        GameEvents.RaiseInteracted(StadtEvents.Laden + Data.id);
                    }));
                }
            if (antworten.Count == 0)
            {
                StadtUtil.Sagen(Data.verkaeufer, "Sie haben kein Auto, das ich Ihnen abkaufen könnte. Geliehene nehm ich nicht. Und das, in dem Sie sitzen, auch nicht.");
                return;
            }
            StadtUtil.Auswahl(Data.verkaeufer, "Zeigen Sie mal her. Hm. Hm-hm. Also, mehr als das kann ich Ihnen nicht geben. Wirklich nicht.", antworten, new DialogueChoice("Doch behalten", null));
        }

        void BussgelderZahlen(GameManager gm)
        {
            if (gm.Stats.bussgelder <= 0)
            {
                StadtUtil.Sagen(Data.verkaeufer, "Sie haben nichts offen. Erstaunlich. Ich schreib mir Ihr Kennzeichen trotzdem mal auf.");
                return;
            }
            int bezahlt = gm.Stats.PayFines();
            if (bezahlt <= 0)
            {
                StadtUtil.Sagen(Data.verkaeufer, "Ihr Konto ist leer. Die Bußgelder sind es nicht. Das ist ein Problem.");
                return;
            }
            StadtUtil.Sagen(Data.verkaeufer, gm.Stats.bussgelder > 0
                ? $"{bezahlt} € bezahlt, {gm.Stats.bussgelder} € bleiben offen. Ratenzahlung nur mit Formular."
                : $"{bezahlt} € bezahlt. Alles beglichen. Quittung? Natürlich. In dreifacher Ausfertigung.");
            GameEvents.RaiseInteracted(StadtEvents.Laden + Data.id);
        }

        /// <summary>Baut die Theke samt Schild. Die Theke ist der Collider, den der Spieler mit [E] findet.</summary>
        public static Laden Spawn(Transform parent, LadenData d)
        {
            var type = d.shape == "cylinder" ? PrimitiveType.Cylinder : d.shape == "sphere" ? PrimitiveType.Sphere : d.shape == "capsule" ? PrimitiveType.Capsule : PrimitiveType.Cube;
            var go = GameObject.CreatePrimitive(type);
            go.name = "Laden " + d.id;
            go.transform.SetParent(parent, false);
            bool tall = type == PrimitiveType.Cylinder || type == PrimitiveType.Capsule;
            go.transform.position = new Vector3(d.x, d.sy * 0.5f, d.z);
            go.transform.rotation = Quaternion.Euler(0f, d.rotY, 0f);
            go.transform.localScale = new Vector3(d.sx, tall ? d.sy * 0.5f : d.sy, d.sz);
            var tint = VehicleFactory.ParseColor(d.color, new Color(0.8f, 0.7f, 0.45f));
            go.GetComponent<Renderer>().sharedMaterial = WorldMaterials.Get(tint);
            if (type == PrimitiveType.Cube) StreetDetails.Theke(parent, go, tint);
            var laden = go.AddComponent<Laden>();
            laden.Init(d);
            if (!string.IsNullOrEmpty(d.label))
                StadtUtil.Schild(parent, "Schild " + d.id, new Vector3(d.x, 0f, d.z), d.label, d.sy + 1f, new Color(1f, 0.9f, 0.55f));
            return laden;
        }
    }
}
