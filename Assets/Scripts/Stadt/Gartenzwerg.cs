using System.Collections;
using System.Collections.Generic;
using System.Text;
using Deutschland.Alltag;
using Deutschland.Core;
using Deutschland.Data;
using Deutschland.Player;
using Deutschland.World;
using UnityEngine;

namespace Deutschland.Stadt
{
    /// <summary>
    /// Versteckter Gartenzwerg (stadt.json → zwerge). [E] sammelt ihn ein, er bleibt danach weg.
    /// Gefundene Zwerge stehen als Zähler "zwerg_{id}" im Alltags-Spielstand, die Summe unter <see cref="Summe"/>.
    /// </summary>
    public class Gartenzwerg : Interactable
    {
        /// <summary>Alltags-Zähler aller gefundenen Zwerge, auch für Erfolge und Handy-Posts.</summary>
        public const string Summe = "gartenzwerge";

        ZwergeEinstellungen _regeln;
        string _id;
        bool _weg;

        public override string Prompt => "Gartenzwerg befreien";
        public override bool CanInteract => base.CanInteract && !_weg;

        static AlltagState Stand => AlltagSystem.Instance != null ? AlltagSystem.Instance.State : null;
        static string Schluessel(string id) => "zwerg_" + id;
        static bool Gefunden(string id) => Stand != null && Stand.Get(Schluessel(id)) > 0;

        public void Init(ZwergeEinstellungen regeln, ZwergOrt ort, int nr)
        {
            _regeln = regeln;
            _id = ort.id;
            transform.SetPositionAndRotation(new Vector3(ort.x, ort.y, ort.z), Quaternion.Euler(0f, ort.rotY, 0f));
            StreetDetails.Gartenzwerg(transform, nr);
            // Trigger: man stolpert nicht drüber, findet ihn aber mit [E].
            var box = gameObject.AddComponent<BoxCollider>();
            box.isTrigger = true;
            box.center = Vector3.up * 0.4f;
            box.size = new Vector3(0.6f, 0.8f, 0.6f);
            GameManager.Instance.GameStarted += Zeige;
            Zeige();
        }

        void OnDestroy()
        {
            if (GameManager.Instance != null) GameManager.Instance.GameStarted -= Zeige;
        }

        /// <summary>Neues Spiel oder geladener Spielstand: nur noch nicht gefundene Zwerge stehen da.</summary>
        void Zeige()
        {
            StopAllCoroutines();
            _weg = Gefunden(_id);
            transform.localScale = Vector3.one;
            gameObject.SetActive(!_weg);
        }

        public override void Interact(PlayerInteractor player)
        {
            var gm = GameManager.Instance;
            if (gm == null || gm.Stats == null || Stand == null || !CanInteract) return;
            _weg = true;
            Stand.Add(Schluessel(_id), 1);
            gm.Stats.AddMoney(_regeln.belohnung);
            int n = AlltagSystem.Instance.Zaehle(Summe);
            GameEvents.RaiseToast($"{StadtUtil.Pick(_regeln.sprueche, "Gartenzwerg gefunden.")} +{_regeln.belohnung} € ({n}/{_regeln.orte.Length})");
            foreach (var m in _regeln.meilensteine)
            {
                if (m.anzahl != n) continue;
                gm.Stats.AddMoney(m.geld);
                gm.Stats.AddTitle(m.titel);
                GameEvents.RaiseToast($"{m.text} +{m.geld:N0} €" + (string.IsNullOrEmpty(m.titel) ? "" : $", neuer Titel: {m.titel}"));
            }
            StartCoroutine(Verschwinde());
        }

        IEnumerator Verschwinde()
        {
            for (float t = 0f; t < 0.5f; t += Time.deltaTime)
            {
                transform.Rotate(0f, 900f * Time.deltaTime, 0f);
                transform.localScale = Vector3.one * Mathf.Sin(Mathf.Lerp(0.35f, 1f, t / 0.5f) * Mathf.PI) * 1.1f;
                yield return null;
            }
            gameObject.SetActive(false);
        }

        // ---------- Handy ----------

        /// <summary>Stand pro Viertel und ein "heiß oder kalt" zum nächsten Zwerg, verrät aber keine Richtung.</summary>
        public static string HandyText(GameManager gm)
        {
            var orte = gm.Database.Stadt.zwerge.orte;
            var proViertel = new SortedDictionary<string, (int da, int alle)>();
            var hier = AlltagSystem.SpielerPosition;
            float naechster = float.MaxValue;
            int summe = 0;
            foreach (var o in orte)
            {
                string viertel = gm.Database.Map.DistrictAt(o.x, o.z)?.name ?? "Umland";
                bool hat = Gefunden(o.id);
                proViertel.TryGetValue(viertel, out var v);
                proViertel[viertel] = (v.da + (hat ? 1 : 0), v.alle + 1);
                if (hat) summe++;
                else naechster = Mathf.Min(naechster, new Vector2(o.x - hier.x, o.z - hier.z).magnitude);
            }
            var sb = new StringBuilder($"<b>Zwergen-Radar</b>  {summe}/{orte.Length}\n\n");
            sb.Append(summe == orte.Length ? "Alle befreit. Der Vorgarten deines Vertrauens ist sprachlos.\n\n"
                : naechster < 30f ? "Signal: <color=#C0504D><b>HEISS!</b></color> Hier kichert einer.\n\n"
                : naechster < 100f ? "Signal: <b>warm</b>. Es riecht nach frischem Lack.\n\n"
                : naechster < 250f ? "Signal: <b>lauwarm</b>. Irgendwo im Viertel.\n\n"
                : "Signal: <b>kalt</b>. Weitergehen.\n\n");
            foreach (var v in proViertel)
                sb.Append(v.Value.da == v.Value.alle ? $"<color=#2E7D32>✓ {v.Key}  {v.Value.da}/{v.Value.alle}</color>\n" : $"○ {v.Key}  {v.Value.da}/{v.Value.alle}\n");
            return sb.ToString();
        }
    }
}
