"""Erzeugt Store-/Bibliotheksgrafiken für Steam und den Menü-Hintergrund aus dem Cover.

Aufruf:  python Tools/steam_grafiken.py [pfad/zum/cover.png]
Standard: Steam/grafiken/Glänzende Deutschland-Meme-Collage mit Glatzkopf.png. Ausgabe: Steam/grafiken/*.png|jpg
und Assets/Resources/Grafik/Cover.png + MenuHintergrund.jpg.

Das Cover selbst wird nicht verändert, nur zugeschnitten und skaliert.
Querformate: Ausschnitt um das Titel-Feld in der Mitte, fehlende Ränder mit
einer weichgezeichneten, abgedunkelten Version des Covers aufgefüllt.
Liegt das Cover in höherer Auflösung vor, einfach neu laufen lassen.
Braucht Pillow (pip install pillow).
"""
import os
import sys
from PIL import Image, ImageFilter, ImageEnhance

ROOT = os.path.dirname(os.path.dirname(os.path.abspath(__file__)))
OUT = os.path.join(ROOT, "Steam", "grafiken")
RES = os.path.join(ROOT, "Assets", "Resources", "Grafik")

# Titel-Feld "DEUTSCHLAND meme world" im Cover, relativ (0..1) zu Breite/Höhe.
TITEL_MITTE = (0.514, 0.435)    # Mitte des Schriftzugs
TITEL_BREITE = 0.33             # Breite des Schriftzugs relativ zur Coverbreite


def blur_fill(src, w, h, dunkel=0.55):
    """Cover auf w×h füllend skalieren, stark weichzeichnen, abdunkeln."""
    s = max(w / src.width, h / src.height)
    big = src.resize((round(src.width * s), round(src.height * s)), Image.LANCZOS)
    l, t = (big.width - w) // 2, (big.height - h) // 2
    bg = big.crop((l, t, l + w, t + h)).filter(ImageFilter.GaussianBlur(max(w, h) / 60))
    return ImageEnhance.Brightness(bg).enhance(dunkel)


def crop_aspect(src, aspect, cx, cy, breite=None):
    """Rechteck mit Seitenverhältnis aspect um (cx, cy) (relativ); so groß wie möglich oder mit relativer Breite."""
    W, H = src.size
    if breite is None:
        w = W
        h = w / aspect
        if h > H:
            h = H
            w = h * aspect
    else:
        w = W * breite
        h = w / aspect
    x = min(max(cx * W - w / 2, 0), W - w)
    y = min(max(cy * H - h / 2, 0), H - h)
    return src.crop((round(x), round(y), round(x + w), round(y + h)))


def fit_on_blur(src, w, h, dunkel=0.55):
    """Ganzen Ausschnitt einpassen (nichts abschneiden), Rest mit Blur füllen."""
    bg = blur_fill(src, w, h, dunkel)
    s = min(w / src.width, h / src.height)
    fg = src.resize((round(src.width * s), round(src.height * s)), Image.LANCZOS)
    bg.paste(fg, ((w - fg.width) // 2, (h - fg.height) // 2))
    return bg


def band(src, w, h, hoehe_rel):
    """Waagerechter Streifen um das Titel-Feld (volle Breite), auf w×h über Blur eingepasst."""
    W, H = src.size
    bh = H * hoehe_rel
    y = min(max(TITEL_MITTE[1] * H - bh / 2, 0), H - bh)
    strip = src.crop((0, round(y), W, round(y + bh)))
    return fit_on_blur(strip, w, h)


def save(img, name, folder=OUT, quality=92):
    path = os.path.join(folder, name)
    img = img.convert("RGB")
    if name.endswith(".jpg"):
        img.save(path, quality=quality, optimize=True)
    else:
        img.save(path, optimize=True)
    print(f"{path}  {img.width}×{img.height}")


def main():
    src_path = sys.argv[1] if len(sys.argv) > 1 else os.path.join(OUT, "Glänzende Deutschland-Meme-Collage mit Glatzkopf.png")
    src = Image.open(src_path).convert("RGB")
    os.makedirs(OUT, exist_ok=True)
    os.makedirs(RES, exist_ok=True)
    cx, cy = TITEL_MITTE
    L = Image.LANCZOS

    # Store
    # Header: etwas tiefer ansetzen, damit oben kaum etwas von der ersten Bildreihe hineinragt.
    header = crop_aspect(src, 920 / 430, cx, 0.49).resize((920, 430), L)
    save(header, "header_capsule_920x430.png")
    save(crop_aspect(src, 462 / 174, cx, 0.425, breite=TITEL_BREITE * 1.45).resize((462, 174), L), "small_capsule_462x174.png")
    save(band(src, 1232, 706, 0.50), "main_capsule_1232x706.png")
    save(crop_aspect(src, 748 / 896, cx, 0.5).resize((748, 896), L), "vertical_capsule_748x896.png")
    save(blur_fill(src, 1438, 810, dunkel=0.35), "page_background_1438x810.jpg")

    # Bibliothek
    save(crop_aspect(src, 600 / 900, cx, 0.5).resize((600, 900), L), "library_capsule_600x900.png")
    save(header, "library_header_920x430.png")
    # Hero ohne Logo: obere Bildreihe (ohne Titel-Feld), auf 3840×1240 über Blur.
    top = src.crop((0, 0, src.width, round(src.height * 0.32)))
    save(fit_on_blur(top, 3840, 1240, dunkel=0.5), "library_hero_3840x1240_vorlaeufig.jpg")

    # Spiel: Cover für das Hauptmenü + Hintergrund (16:9)
    save(src, "Cover.png", folder=RES)
    save(blur_fill(src, 1920, 1080, dunkel=0.45), "MenuHintergrund.jpg", folder=RES, quality=88)


if __name__ == "__main__":
    main()
