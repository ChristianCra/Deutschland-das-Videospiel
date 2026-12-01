"""Traegt die echten Steam-IDs ueberall ein.

Aufruf:  python Tools/steam_ids.py <AppID> [DepotID]
DepotID ist bei Steam meist AppID + 1 und wird dann automatisch genommen.

Geaendert werden:
  - Assets/Scripts/Steam/SteamKonfig.cs   (AppId)
  - steam_appid.txt                       (fuer Steam im Editor)
  - Steam/scripts/app_build.vdf           (AppID, Depot-Eintrag)
  - Steam/scripts/depot_build_windows.vdf (DepotID)
"""
import pathlib
import re
import sys

ROOT = pathlib.Path(__file__).resolve().parent.parent


def ersetze(pfad, muster, neu, anzahl=1):
    datei = ROOT / pfad
    text = datei.read_text(encoding="utf-8")
    text2, n = re.subn(muster, neu, text, count=anzahl)
    if n == 0:
        sys.exit(f"Muster nicht gefunden in {pfad}: {muster}")
    datei.write_text(text2, encoding="utf-8")
    print(f"  {pfad}")


def main():
    if len(sys.argv) < 2 or not sys.argv[1].isdigit():
        sys.exit(__doc__)
    app = sys.argv[1]
    depot = sys.argv[2] if len(sys.argv) > 2 else str(int(app) + 1)
    if not depot.isdigit():
        sys.exit("DepotID muss eine Zahl sein.")

    print(f"AppID {app}, DepotID {depot}:")
    ersetze("Assets/Scripts/Steam/SteamKonfig.cs", r"public const uint AppId = \d+;", f"public const uint AppId = {app};")
    (ROOT / "steam_appid.txt").write_text(app + "\n", encoding="utf-8")
    print("  steam_appid.txt")
    ersetze("Steam/scripts/app_build.vdf", r'"AppID" "\d+"', f'"AppID" "{app}"')
    ersetze("Steam/scripts/app_build.vdf", r'"\d+" "depot_build_windows.vdf"', f'"{depot}" "depot_build_windows.vdf"')
    ersetze("Steam/scripts/depot_build_windows.vdf", r'"DepotID" "\d+"', f'"DepotID" "{depot}"')
    print("Fertig. Unity kompiliert SteamKonfig.cs beim naechsten Fokus neu.")


if __name__ == "__main__":
    main()
