using System.Collections;
using Deutschland.Core;
using Deutschland.Data;
using Deutschland.Dialogue;
using Deutschland.Player;
using UnityEngine;

namespace Deutschland.Stadt
{
    /// <summary>
    /// Eine Busfahrt: warten (mit Verspätung oder Ausfall), einsteigen, an der Zielhaltestelle aussteigen.
    /// Wer beim Warten wegläuft oder ins Auto steigt, verpasst den Bus. Schwarzfahrer werden manchmal kontrolliert.
    /// </summary>
    public class BusReise : MonoBehaviour
    {
        public enum Fahrschein { Einzel, Ticket, Schwarz }

        static BusReise _instance;

        /// <summary>True, solange jemand an einer Haltestelle auf den Bus wartet.</summary>
        public static bool Wartet => _instance != null && _instance._laeuft;

        bool _laeuft;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void ResetStatics() => _instance = null;

        public static void Starten(Bushaltestelle von, HaltestelleData ziel, Fahrschein fahrschein)
        {
            if (von == null || ziel == null) return;
            if (_instance == null) _instance = new GameObject("Busreise").AddComponent<BusReise>();
            if (_instance._laeuft) return;
            _instance.StartCoroutine(_instance.Fahrt(von, ziel, fahrschein));
        }

        IEnumerator Fahrt(Bushaltestelle von, HaltestelleData ziel, Fahrschein fahrschein)
        {
            _laeuft = true;
            var gm = GameManager.Instance;
            var bus = gm.Database.Stadt.bus;
            Vector3 start = von.transform.position;

            GameEvents.RaiseToast(StadtUtil.Pick(bus.ansagen, "Der Bus kommt gleich."));
            float warten = Random.Range(bus.warteMin, Mathf.Max(bus.warteMin, bus.warteMax));
            if (Random.value < bus.ausfallChance)
            {
                warten += bus.ausfallSekunden;
                yield return Warte(1.5f, start, bus);
                if (!_laeuft) yield break;
                GameEvents.RaiseToast(StadtUtil.Pick(bus.ausfaelle, "Fahrt fällt aus."));
            }
            else if (Random.value < bus.verspaetungChance)
            {
                warten += bus.verspaetungSekunden;
                yield return Warte(1.5f, start, bus);
                if (!_laeuft) yield break;
                GameEvents.RaiseToast(StadtUtil.Pick(bus.verspaetungen, "Verspätung."));
            }
            yield return Warte(warten, start, bus);
            if (!_laeuft) yield break;

            GameEvents.RaiseToast(StadtUtil.Pick(bus.einfahrt, "Der Bus ist da."));
            yield return Warte(1f, start, bus);
            if (!_laeuft) yield break;

            // Aussteigen. Der Boden liegt fest in der Szene, die Kacheln am Ziel lädt der WorldStreamer nach.
            var zielStop = Bushaltestelle.Find(ziel.id);
            Vector3 ankunft = zielStop != null ? zielStop.Ausstieg : new Vector3(ziel.x, 0f, ziel.z);
            if (gm.player != null)
            {
                ankunft.y = gm.player.transform.position.y;
                gm.player.Teleport(ankunft);
                if (zielStop != null) gm.player.transform.rotation = zielStop.transform.rotation;
            }
            _laeuft = false;

            GameEvents.RaiseInteracted(StadtEvents.BusAnkunft + ziel.id);
            Kontrolle(fahrschein, ziel, bus, gm);
        }

        /// <summary>Wartet und bricht ab, wenn der Spieler wegläuft oder ins Auto steigt.</summary>
        IEnumerator Warte(float sekunden, Vector3 haltestelle, BusEinstellungen bus)
        {
            float ende = Time.time + sekunden;
            while (Time.time < ende)
            {
                var gm = GameManager.Instance;
                var driver = PlayerDriver.Instance;
                bool weg = gm == null || gm.player == null || gm.InCharacterSelect
                           || (driver != null && driver.IsDriving)
                           || Vector3.Distance(Flach(gm.player.transform.position), Flach(haltestelle)) > bus.abbruchRadius;
                if (weg)
                {
                    _laeuft = false;
                    GameEvents.RaiseToast(StadtUtil.Pick(bus.verpasst, "Der Bus ist ohne dich gefahren."));
                    yield break;
                }
                yield return null;
            }
        }

        static Vector3 Flach(Vector3 v) => new Vector3(v.x, 0f, v.z);

        static void Kontrolle(Fahrschein fahrschein, HaltestelleData ziel, BusEinstellungen bus, GameManager gm)
        {
            string text = StadtUtil.Pick(bus.ankunft, "Angekommen.");
            var dm = DialogueManager.Instance;
            bool kontrolle = Random.value < bus.kontrolleChance;
            if (!kontrolle || dm == null)
            {
                if (fahrschein == Fahrschein.Schwarz) text += " " + StadtUtil.Pick(bus.schwarzDurch, "Keine Kontrolle.");
                GameEvents.RaiseToast($"{ziel.name}: {text}");
                return;
            }

            var lines = new System.Collections.Generic.List<DialogueLine>
            {
                new DialogueLine(bus.kontrolleur, StadtUtil.Pick(bus.kontrolle, "Fahrscheinkontrolle!"))
            };
            if (fahrschein == Fahrschein.Schwarz)
            {
                lines.Add(new DialogueLine(bus.kontrolleur, StadtUtil.Pick(bus.schwarzErwischt, "Kein Fahrschein? Das wird teuer.")));
                gm.Stats.AddBussgeld(bus.schwarzfahrStrafe);
                gm.Stats.AddAlman(-1);
                GameEvents.RaiseToast($"Erhöhtes Beförderungsentgelt: {bus.schwarzfahrStrafe} € bei den offenen Bußgeldern.");
            }
            else
            {
                lines.Add(new DialogueLine(bus.kontrolleur, StadtUtil.Pick(bus.kontrolleOk, "Gültig.")));
            }
            dm.Show(lines, null, () => GameEvents.RaiseToast($"{ziel.name}: {text}"));
        }
    }
}
