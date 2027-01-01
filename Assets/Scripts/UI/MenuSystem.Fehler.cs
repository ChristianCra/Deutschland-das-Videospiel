using System.Collections;
using Deutschland.Core;
using UnityEngine;
using UnityEngine.UI;

namespace Deutschland.UI
{
    /// <summary>
    /// Fehler melden: Optionen → „Fehler melden“ oder F8, auch mitten im Spiel.
    /// Erst wird ein Bildschirmfoto ohne Menü gemacht, dann kommt das Formular.
    /// </summary>
    public partial class MenuSystem
    {
        int _bugCategory;
        string _bugText = "";
        bool _bugWithShot = true;
        bool _bugWithSave = true;
        string _bugStatus;
        string _bugLastDir;
        int _editEndedFrame = -10;
        bool _capturing;
        InputField _bugField;

        /// <summary>Öffnet das Formular. Aus dem laufenden Spiel heraus pausiert es vorher.</summary>
        public void OpenBugReport()
        {
            if (_capturing) return;
            StartCoroutine(CaptureAndOpen());
        }

        IEnumerator CaptureAndOpen()
        {
            _capturing = true;
            var gm = GameManager.Instance;
            bool inGame = gm != null && !gm.InCharacterSelect;

            // Menü kurz ausblenden, damit das Foto die Spielwelt zeigt.
            bool menuWasOpen = _screen != Screen.None;
            _canvas.gameObject.SetActive(false);
            yield return new WaitForEndOfFrame();
            BugReporter.CaptureNow();
            _canvas.gameObject.SetActive(true);
            _capturing = false;

            _bugStatus = null;
            if (!menuWasOpen)
            {
                // F8 im Spiel: Pause darunter, damit „Zurück“ dort landet.
                if (inGame) OpenPause(); else ShowMain();
            }
            Open(Screen.BugReport);
        }

        void BuildBugReport()
        {
            var col = SubFrame("Fehler melden", 900f, 1000f, 6f);
            var gold = UIFactory.Hex(UIFactory.Gold);

            MenuKit.Heading(col, "Etwas kaputt? Kurz aufschreiben, was passiert ist und was du davor gemacht hast.", 22, MenuKit.Muted, 56f);

            var first = MenuKit.Option(col, "Art", () => BugReporter.Categories[_bugCategory], d =>
            {
                int n = BugReporter.Categories.Length;
                _bugCategory = (_bugCategory + d + n) % n;
            });

            _bugField = MenuKit.TextBox(col, "Was ist passiert? Zum Beispiel: Beim Aussteigen am Hauptbahnhof bin ich durch den Boden gefallen.",
                _bugText, 260f, 1500, v => _bugText = v, canceled =>
                {
                    _editEndedFrame = Time.frameCount;
                    // Esc setzt in Unity den Text zurück. Das Getippte soll aber bleiben.
                    if (canceled && _bugField != null) _bugField.SetTextWithoutNotify(_bugText);
                });

            MenuKit.Option(col, "Bildschirmfoto anhängen",
                () => BugReporter.Shot == null ? "keins da" : MenuKit.OnOff(_bugWithShot),
                d => _bugWithShot = !_bugWithShot);
            MenuKit.Option(col, "Spielstand beilegen", () => MenuKit.OnOff(_bugWithSave), d => _bugWithSave = !_bugWithSave);

            int errors = BugReporter.ErrorCount;
            MenuKit.Heading(col,
                $"Kommt automatisch mit: System, Ort, aktive Quests und die letzten Konsolenzeilen ({(errors == 0 ? "keine Fehler" : errors == 1 ? "1 Fehler" : errors + " Fehler")}).",
                20, MenuKit.Muted, 50f);

            var reihe = MenuKit.Row(col, "Senden", 52f, 12f);
            MenuKit.AddButton(reihe, "Bericht speichern", () => SubmitBug(false), 52f, 26);
#if ITCH_BUILD
            if (BugReporter.ItchSeite.Length > 0)
                MenuKit.AddButton(reihe, "Auf itch.io melden", () => SubmitBug(true), 52f, 26);
#else
            MenuKit.AddButton(reihe, "Auf GitHub melden", () => SubmitBug(true), 52f, 26);
#endif
            MenuKit.AddButton(col, "Ordner mit Berichten öffnen", () => BugReporter.OpenFolder(_bugLastDir), 40f, 24);

            var status = MenuKit.Heading(col, _bugStatus ?? "", 22, UIFactory.Gold, 50f);
            status.horizontalOverflow = HorizontalWrapMode.Wrap;

            MenuKit.AddButton(col, $"<color=#{gold}>Zurück</color>", Back, 40f, 24);
            MenuKit.Select(first.GetComponent<Selectable>());
        }

        void SubmitBug(bool online)
        {
            if (_bugText.Trim().Length < 5)
            {
                _bugStatus = "Bitte erst kurz beschreiben, was passiert ist.";
                Open(Screen.BugReport, remember: false);
                return;
            }
            string category = BugReporter.Categories[_bugCategory];
            string dir = BugReporter.Save(category, _bugText, _bugWithShot, _bugWithSave);
            if (dir == null)
            {
                _bugStatus = "Speichern hat nicht geklappt. Details stehen in der Konsole.";
            }
            else
            {
                _bugLastDir = dir;
                if (online)
                {
#if ITCH_BUILD
                    BugReporter.OpenItch(category, _bugText);
                    _bugStatus = "Der Bericht liegt in der Zwischenablage. Auf der Spielseite mit Strg+V in die Kommentare einfügen.";
#else
                    BugReporter.OpenGitHub(category, _bugText, dir);
                    BugReporter.OpenFolder(dir);
                    _bugStatus = "Im Browser ist die Meldung vorausgefüllt. Bildschirmfoto aus dem Ordner einfach hineinziehen.";
#endif
                }
                else
                {
                    _bugStatus = "Gespeichert. Danke! Der Ordner enthält Bericht, Konsole, Bild und Spielstand.";
                }
                _bugText = "";
                Audio.Sfx.Play("quest_fertig", 0.6f);
            }
            Open(Screen.BugReport, remember: false);
        }
    }
}
