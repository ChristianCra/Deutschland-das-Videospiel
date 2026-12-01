"""
Schneidet die Sammeldatei "Soundeffekte_alle.wav" (aus dem ElevenLabs-Flow) in einzelne
OGG-Dateien für Assets/StreamingAssets/Sounds/.

    python Tools/sounds_schneiden.py Pfad/zu/Soundeffekte_alle.wav

Braucht ffmpeg im PATH. Jeder Effekt wird auf -1 dB Spitze gebracht. Start und Länge (Sekunden) stehen unten, zwischen den Effekten liegen
in der Sammeldatei je 2 Sekunden Stille.
"""
import os
import re
import subprocess
import sys

TEILE = """
alman_aufstieg 0.0000 2.0000
blitzer 4.0000 2.0000
bussgeld 8.0000 4.0000
casino_rad 14.0000 4.0000
crash 20.0000 3.0000
geld 25.0000 2.0000
hupe 29.0000 1.0000
karte 32.0000 3.0000
meldung 37.0000 2.0000
motor 41.0000 4.0000
quest_fertig 47.0000 2.0000
reparatur 51.0000 2.0000
schritte 55.0000 2.0000
sirene 59.0000 4.0000
tanken 65.0000 3.0000
telefon 70.0000 3.0000
tuer 75.0000 2.0000
ui_hover 79.0000 0.4800
ui_klick 81.4800 0.4800
vape 83.9600 3.0000
"""


def main():
    if len(sys.argv) < 2:
        print(__doc__)
        sys.exit(1)
    quelle = sys.argv[1]
    ziel = os.path.join(os.path.dirname(__file__), "..", "Assets", "StreamingAssets", "Sounds")
    os.makedirs(ziel, exist_ok=True)
    for zeile in TEILE.strip().splitlines():
        name, start, dauer = zeile.split()
        out = os.path.join(ziel, name + ".ogg")
        # Erst die lauteste Stelle messen, dann auf -1 dB Spitze anheben (manche Effekte kommen sehr leise).
        mess = subprocess.run(["ffmpeg", "-ss", start, "-t", dauer, "-i", quelle, "-af", "volumedetect", "-f", "null", "-"],
                              capture_output=True, text=True).stderr
        m = re.search(r"max_volume: (-?[0-9.]+) dB", mess)
        gain = -1.0 - float(m.group(1)) if m else 0.0
        subprocess.run(["ffmpeg", "-loglevel", "error", "-y", "-ss", start, "-t", dauer, "-i", quelle,
                        "-af", f"volume={gain:.1f}dB", "-ac", "1", "-ar", "44100", "-c:a", "libvorbis", "-q:a", "4", out],
                       check=True)
        print("geschrieben:", os.path.normpath(out))


if __name__ == "__main__":
    main()
