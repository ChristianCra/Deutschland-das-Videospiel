"""Erzeugt Docs/Sprachzeilen.md und .csv ohne Unity (gleiche Regeln wie Editor/Sprachzeilen.cs).
Aufruf aus dem Repo-Ordner: python Tools/sprachzeilen.py"""
import csv, io, json, os

ROOT = os.path.dirname(os.path.dirname(os.path.abspath(__file__)))
DATA = os.path.join(ROOT, "Assets", "StreamingAssets", "Data")
STIMMEN = os.path.join(ROOT, "Assets", "StreamingAssets", "Stimmen")

def load(name):
    with open(os.path.join(DATA, name), encoding="utf-8") as f:
        return json.load(f)

chars = load("characters.json")["characters"]
quests = load("quests.json")["quests"]
rows = []

RUELPS = "*rülps*"   # eigene Zeile = Rülpser mit eigener Datei ruelpser_1..3 (siehe NPC.RuelpsMarker)
mit_ruelpser = set()

def add(c, texts, key, zweck):
    for i, t in enumerate(texts or []):
        if t.strip() == RUELPS:
            mit_ruelpser.add(c["id"])
            continue
        rows.append((c, f"{key}_{i + 1}", zweck, t))

for c in chars:
    add(c, c.get("greeting"), "greeting", "Begrüßung")
    add(c, c.get("idleLines"), "idle", "Smalltalk")
    add(c, c.get("ambientLines"), "ambient", "Zuruf (Sprechblase in der Welt)")
    rows.append((c, "allgemein_gut_dass_du_da_bist", "Questziel bei der Figur", "Ah, gut, dass du da bist."))
    rows.append((c, "allgemein_noch_nicht", "Quest noch gesperrt", "Ich hätte da was für dich. Aber noch nicht."))
    for q in quests:
        d = q.get("dialogue", {})
        if q["giverId"] == c["id"]:
            add(c, d.get("offer"), q["id"] + "_offer", q["title"] + ": Angebot")
            add(c, d.get("accept"), q["id"] + "_accept", q["title"] + ": angenommen")
            add(c, d.get("decline"), q["id"] + "_decline", q["title"] + ": abgelehnt")
            add(c, d.get("inProgress"), q["id"] + "_inProgress", q["title"] + ": läuft noch")
        objs = q.get("objectives") or []
        for o in objs:
            if o["type"] == "talk_to" and o["targetId"] == c["id"]:
                add(c, o.get("dialogue"), f"{q['id']}_{o['id']}", q["title"] + ": Zwischenziel")
        talk = bool(objs) and objs[-1]["type"] == "talk_to"
        if talk and objs[-1]["targetId"] == c["id"]:
            add(c, d.get("complete"), q["id"] + "_complete", q["title"] + ": Abschluss")
        elif not talk and q["giverId"] == c["id"]:
            add(c, d.get("complete"), q["id"] + "_complete", q["title"] + ": Abschluss (Anruf)")
    if c["id"] == "oberwachtmeister_zollstock":
        fahndung = load("ordnung.json")["fahndung"]
        add(c, fahndung["zurufe"], "fahndung_zuruf", "Verfolgung: ruft vom Fahrrad")
        add(c, fahndung["gefasstZollstock"], "fahndung_gefasst", "Verfolgung: gefasst")
    for sendung in load("radio.json")["sendungen"]:
        for z in sendung["zeilen"]:
            if z["figur"] == c["id"] and "datei" not in z:
                rows.append((c, f"radio_{z['nr']}", "Autoradio", z["text"]))
    if c["id"] in mit_ruelpser:
        for r in range(1, 4):
            rows.append((c, f"ruelpser_{r}", "Rülpser (nur Geräusch, kein Text)", RUELPS))

# Erzähler im Intro (intro.json): eigener Ordner, eine Zeile pro Panel.
intro = load("intro.json")
erz = {"id": intro.get("sprecher", "erzaehler"), "name": "Erzähler (Intro)"}
for p in intro.get("panels", []):
    rows.append((erz, p["id"], "Intro: " + p.get("kapitel", ""), p["text"]))
figuren = len(chars) + (1 if intro.get("panels") else 0)

md = ["# Sprachzeilen", "",
      "Erzeugt mit **Deutschland → Sprachzeilen-Liste erzeugen** (oder `python Tools/sprachzeilen.py`). "
      "MP3s nach `Assets/StreamingAssets/Stimmen/<Datei>` legen. Fehlt eine Datei, bleibt die Zeile stumm. "
      "Die Spielfigur spricht nicht. ✓ = Datei liegt schon da.", "",
      f"{len(rows)} Zeilen von {figuren} Sprechern.", ""]
last = None
for c, key, zweck, text in rows:
    if c["id"] != last:
        last = c["id"]
        md += ["", f"## {c['name']} (`{c['id']}`)", "", "| Datei | Wofür | Text |", "| --- | --- | --- |"]
    datei = f"{c['id']}/{key}.mp3"
    da = " ✓" if os.path.exists(os.path.join(STIMMEN, datei)) else ""
    md.append(f"| `{datei}`{da} | {zweck} | {text.replace('|', '/')} |")

md += ["", "## Andere Sprecher", "",
       "Zeilen von Prüfern, Ämtern, Maklern und Co. ohne festen Schlüssel suchen automatisch "
       "`sonstige/<sprecher>/<textanfang>.mp3`: alles klein, ä → ae, ö → oe, ü → ue, ß → ss, "
       "andere Zeichen → `_`, Sprecher höchstens 40 und Text höchstens 60 Zeichen. "
       "Beispiel: „Dann wollen wir mal.“ → `dann_wollen_wir_mal`. "
       "Zeilen mit Zahlen (Preise, Punkte) ändern sich und bleiben deshalb meist stumm.", ""]

os.makedirs(os.path.join(ROOT, "Docs"), exist_ok=True)
with open(os.path.join(ROOT, "Docs", "Sprachzeilen.md"), "w", encoding="utf-8") as f:
    f.write("\n".join(md) + "\n")
buf = io.StringIO()
w = csv.writer(buf, delimiter=";")
w.writerow(["figur", "datei", "zweck", "text"])
for c, key, zweck, text in rows:
    w.writerow([c["id"], f"{c['id']}/{key}.mp3", zweck, text])
with open(os.path.join(ROOT, "Docs", "Sprachzeilen.csv"), "w", encoding="utf-8-sig", newline="") as f:
    f.write(buf.getvalue())
print(len(rows), "Zeilen")

# ElevenLabs: eine Textdatei pro Figur, Texte unverändert. Jede Zeile: Dateiname, darunter der Text zum Einfügen.
EL = os.path.join(ROOT, "Docs", "ElevenLabs")
os.makedirs(EL, exist_ok=True)
for f in os.listdir(EL):
    if f.endswith(".txt"):
        os.remove(os.path.join(EL, f))
nr = 0
for c in chars + [erz]:
    eigene = [r for r in rows if r[0]["id"] == c["id"]]
    if not eigene:
        continue
    nr += 1
    out = [f"{c['name']} ({c['id']})", f"{len(eigene)} Zeilen, Ordner Assets/StreamingAssets/Stimmen/{c['id']}/", ""]
    for _, key, zweck, text in eigene:
        out += [f"--- {key}.mp3 ({zweck})", text, ""]
    with open(os.path.join(EL, f"{nr:02d}_{c['id']}.txt"), "w", encoding="utf-8") as f:
        f.write("\n".join(out))
print(nr, "ElevenLabs-Dateien")
