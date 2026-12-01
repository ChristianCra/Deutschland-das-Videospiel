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

def add(c, texts, key, zweck):
    for i, t in enumerate(texts or []):
        rows.append((c, f"{key}_{i + 1}", zweck, t))

for c in chars:
    add(c, c.get("greeting"), "greeting", "Begrüßung")
    add(c, c.get("idleLines"), "idle", "Smalltalk")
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
        talk = bool(objs) and objs[-1]["type"] == "talk_to"
        if talk and objs[-1]["targetId"] == c["id"]:
            add(c, d.get("complete"), q["id"] + "_complete", q["title"] + ": Abschluss")
        elif not talk and q["giverId"] == c["id"]:
            add(c, d.get("complete"), q["id"] + "_complete", q["title"] + ": Abschluss (Anruf)")

md = ["# Sprachzeilen", "",
      "Erzeugt mit **Deutschland → Sprachzeilen-Liste erzeugen** (oder `python Tools/sprachzeilen.py`). "
      "MP3s nach `Assets/StreamingAssets/Stimmen/<Datei>` legen. Fehlt eine Datei, bleibt die Zeile stumm. "
      "Die Spielfigur spricht nicht. ✓ = Datei liegt schon da.", "",
      f"{len(rows)} Zeilen von {len(chars)} Figuren.", ""]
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
