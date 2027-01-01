#if STEAMWORKS_NET && (UNITY_STANDALONE_WIN || UNITY_STANDALONE_LINUX || UNITY_STANDALONE_OSX)
#define STEAM_AKTIV
#endif

using Deutschland.Core;
using Deutschland.Koop;
using UnityEngine;
using UnityEngine.UI;

namespace Deutschland.UI
{
    public partial class MenuSystem
    {
        const string CodePref = "koop.code";
        string _koopCode, _koopStand;

        void BuildKoop()
        {
            var koop = KoopManager.Instance;
            _koopStand = koop.MenueStand;
            var col = SubFrame("Koop", 900f, 900f);
            var erklaerung = MenuKit.Heading(col, $"Zusammen durch die Stadt, bis zu {KoopManager.MaxSpieler} Leute. Jeder behält seinen Spielstand mit Geld, Quests und Firmen. Uhr und Wetter bestimmt der Gastgeber.", 22, MenuKit.Muted, 88f);
            erklaerung.horizontalOverflow = HorizontalWrapMode.Wrap;
            if (koop.Meldung != "") MenuKit.Heading(col, koop.Meldung, 22, UIFactory.Red, 40f);

            Button first = koop.Netz == null ? KoopVerbinden(col, koop) : KoopVerbunden(col, koop);
            var zurueck = MenuKit.AddButton(col, "Zurück", Back);
            MenuKit.Select(first != null ? first : zurueck);
        }

        Button KoopVerbinden(RectTransform col, KoopManager koop)
        {
            MenuKit.Heading(col, "Dein Name", 20, MenuKit.Muted, 26f);
            KoopFeld(col, "So heißt du bei den anderen", KoopManager.EigenerName, 24, v => KoopManager.EigenerName = v);

            var first = MenuKit.AddButton(col, "Spiel öffnen und Code bekommen", koop.CodeOeffnen);
            if (_koopCode == null) _koopCode = PlayerPrefs.GetString(CodePref, "");
            KoopFeld(col, "Code von deinem Freund", _koopCode, 15, v => _koopCode = v);
            MenuKit.AddButton(col, "Beitreten", () =>
            {
                PlayerPrefs.SetString(CodePref, _koopCode);
                koop.Beitreten(_koopCode);
            });
#if STEAM_AKTIV
            if (Steam.SteamManager.Bereit)
            {
                MenuKit.Heading(col, "Über Steam", 24, UIFactory.Gold, 34f);
                MenuKit.AddButton(col, "Spiel für Freunde öffnen", koop.SteamOeffnen);
                var offen = SteamNetz.OffeneSpiele();
                for (int i = 0; i < offen.Count && i < 2; i++)
                {
                    var (name, lobby) = offen[i];
                    MenuKit.AddButton(col, $"Bei {name} mitspielen", () => koop.SteamBeitreten(lobby));
                }
            }
#endif
            MenuKit.Heading(col, "Ohne Internet, im selben WLAN", 24, UIFactory.Gold, 34f);
            MenuKit.AddButton(col, "Spiel im Heimnetz öffnen", koop.LanOeffnen);
            return first;
        }

        void KoopFeld(RectTransform col, string hinweis, string wert, int laenge, System.Action<string> geaendert)
        {
            InputField feld = null;
            feld = MenuKit.TextBox(col, hinweis, wert, 58f, laenge, v => { wert = v; geaendert(v); }, abgebrochen =>
            {
                _editEndedFrame = Time.frameCount;
                // Esc setzt in Unity den Text zurück. Das Getippte soll aber bleiben.
                if (abgebrochen && feld != null) feld.SetTextWithoutNotify(wert);
            });
            feld.lineType = InputField.LineType.SingleLine;
            // Einzeilig: Text in die Mitte, sonst schneidet der hohe Rand ihn ab.
            foreach (var text in new[] { feld.textComponent, (Text)feld.placeholder })
            {
                text.alignment = TextAnchor.MiddleLeft;
                MenuKit.Stretch(text.rectTransform, 18f, 4f, 18f, 4f);
            }
        }

        Button KoopVerbunden(RectTransform col, KoopManager koop)
        {
            Button first = null;
            MenuKit.Heading(col, koop.Netz.Info, 32, UIFactory.Gold, 52f);
            if (koop.Spieler.Count == 0)
                MenuKit.Heading(col, koop.Netz.Host ? "Noch ist niemand da. Du kannst einfach schon losspielen." : "Suche den Gastgeber …", 22, MenuKit.Muted, 40f);
            foreach (var m in koop.Spieler)
            {
                string text = !m.Stand.imSpiel ? $"{m.Stand.name} ist noch im Menü"
                    : !FromPause ? $"{m.Stand.name} ist in der Stadt"
                    : m.Auto != null ? $"Bei {m.Stand.name} einsteigen" : $"Zu {m.Stand.name} reisen";
                var wer = m;
                var b = MenuKit.AddButton(col, text, () => { if (koop.Hinreisen(wer)) Resume(); });
                b.interactable = FromPause && m.Stand.imSpiel;
                if (first == null && b.interactable) first = b;
            }
            if (koop.Netz is LanNetz && koop.Netz.Host)
                MenuKit.Heading(col, "Deine Freunde tippen diese Adresse bei „Code“ ein.", 20, MenuKit.Muted, 32f);
            if (koop.Netz is CodeNetz netz && netz.Code != "")
                MenuKit.AddButton(col, "Code kopieren", () =>
                {
                    GUIUtility.systemCopyBuffer = netz.Code;
                    GameEvents.RaiseToast("Kopiert. Schick ihn deinen Freunden.");
                });
#if STEAM_AKTIV
            if (koop.Netz is SteamNetz steam)
            {
                MenuKit.AddButton(col, "Freunde einladen", () =>
                {
                    if (!steam.Einladen()) GameEvents.RaiseToast("Deine Freunde finden dich in ihrem Spiel unter Koop.");
                });
                MenuKit.Heading(col, "Freunde sehen dein Spiel auch direkt in ihrem Koop-Menü.", 20, MenuKit.Muted, 32f);
            }
#endif
            MenuKit.ConfirmButton(col, "Koop beenden", "Wirklich trennen? Nochmal drücken", () => koop.Beenden());
            return first;
        }

        /// <summary>Koop-Menü neu aufbauen, wenn jemand dazukommt, geht oder einsteigt.</summary>
        void KoopAuffrischen()
        {
            if (_screen == Screen.Koop && !InputReader.Typing && KoopManager.Instance.MenueStand != _koopStand)
                Open(Screen.Koop, remember: false);
        }
    }
}
