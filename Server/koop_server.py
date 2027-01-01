#!/usr/bin/env python3
"""Koop-Vermittler: reicht UDP-Pakete zwischen Spielern weiter, die denselben Code eingegeben haben.

Speichert nichts auf der Platte und schreibt keine Adressen ins Protokoll. Der Inhalt der Pakete wird nicht gelesen.

Spiel -> Server   DVK + Art
  O / B  Zauber(8) Spieler(16) Version(1) Code(5)   Spiel öffnen / beitreten, alle 2 s wiederholt
  D      Paket                                      an alle anderen im Raum
  X                                                 gehen
Server -> Spiel   DVK + Art
  K  Zauber(8)   Adresse bestätigen: dieselbe Anfrage noch einmal mit diesem Zauber
  C  Code(5)     ist drin
  N / F / V      kein Spiel mit dem Code / voll / andere Version
  D  Paket

shortcut: ein Prozess in Python, reicht für etwa 50 volle Räume. Danach in Go oder Rust neu schreiben.
"""
import asyncio, hashlib, hmac, os, secrets, sys, time

PORT = 27028
KOPF = b"DVK"
ZEICHEN = "ABCDEFGHJKMNPQRSTUVWXYZ23456789"  # ohne 0/O, 1/I/L
PLAETZE = 4
STUMM = 15.0           # Sekunden ohne Lebenszeichen, dann ist der Platz frei
MAX_RAEUME = 300
MAX_RAEUME_PRO_IP = 8
MAX_BYTES = 1000
PRO_SEKUNDE = 60       # Pakete je Spieler, das Spiel schickt 20
VERSUCHE = 60          # Anfragen je IP in 10 s, gegen das Durchprobieren von Codes


class Raum:
    def __init__(self, code, wirt, version, ip):
        self.code, self.wirt, self.version, self.ip = code, wirt, version, ip
        self.leute = {}  # Spieler -> Platz


class Platz:
    def __init__(self, ort):
        self.ort, self.zuletzt, self.fenster, self.anzahl = ort, 0.0, 0.0, 0


class Server(asyncio.DatagramProtocol):
    def __init__(self, uhr=time.monotonic):
        self.uhr = uhr
        self.geheim = os.urandom(32)
        self.raeume, self.wirte, self.orte = {}, {}, {}  # Code -> Raum, Wirt -> Raum, Adresse -> (Raum, Spieler)
        self.anfragen = {}

    def connection_made(self, transport):
        self.netz = transport

    def zauber(self, ort):
        return hmac.new(self.geheim, f"{ort[0]}|{ort[1]}".encode(), hashlib.sha256).digest()[:8]

    def an(self, ort, art, daten=b""):
        self.netz.sendto(KOPF + art + daten, ort)

    def datagram_received(self, d, ort):
        ort = ort[:2]
        if len(d) < 4 or d[:3] != KOPF or len(d) > MAX_BYTES + 4:
            return
        art = d[3:4]
        if art == b"D":
            self.weiter(d, ort)
        elif art == b"X":
            self.raus(ort)
        elif art in (b"O", b"B") and len(d) == 34:
            self.rein(art, d, ort)

    def weiter(self, d, ort):
        if ort not in self.orte:
            return
        raum, wer = self.orte[ort]
        platz, jetzt = raum.leute[wer], self.uhr()
        if jetzt - platz.fenster >= 1:
            platz.fenster, platz.anzahl = jetzt, 0
        platz.anzahl += 1
        if platz.anzahl > PRO_SEKUNDE:
            return
        platz.zuletzt = jetzt
        for p in raum.leute.values():
            if p is not platz:
                self.netz.sendto(d, p.ort)

    def rein(self, art, d, ort):
        # Erst bestätigen, dass die Adresse echt ist. Die Antwort ist kleiner als die Anfrage,
        # mit gefälschten Absendern lässt sich so niemand mit Paketen zuschütten.
        if not hmac.compare_digest(d[4:12], self.zauber(ort)):
            return self.an(ort, b"K", self.zauber(ort))
        self.anfragen[ort[0]] = self.anfragen.get(ort[0], 0) + 1
        if self.anfragen[ort[0]] > VERSUCHE:
            return
        wer, version, code = d[12:28], d[28], d[29:34].decode("ascii", "replace").upper()
        raum = self.wirte.get(wer) or self.oeffnen(wer, version, code, ort[0]) if art == b"O" else self.raeume.get(code)
        if raum is None:
            return self.an(ort, b"F" if art == b"O" else b"N")
        if raum.version != version:
            return self.an(ort, b"V")
        if wer not in raum.leute:
            if len(raum.leute) >= PLAETZE:
                return self.an(ort, b"F")
        elif raum.leute[wer].ort != ort:
            self.orte.pop(raum.leute[wer].ort, None)  # Router hat die Adresse gewechselt
        if ort in self.orte and self.orte[ort] != (raum, wer):
            self.raus(ort)
        platz = raum.leute.setdefault(wer, Platz(ort))
        platz.ort, platz.zuletzt = ort, self.uhr()
        self.raeume[raum.code], self.orte[ort] = raum, (raum, wer)
        if wer == raum.wirt:
            self.wirte[wer] = raum
        self.an(ort, b"C", raum.code.encode())

    def oeffnen(self, wer, version, code, ip):
        if len(self.raeume) >= MAX_RAEUME or sum(r.ip == ip for r in self.raeume.values()) >= MAX_RAEUME_PRO_IP:
            return None
        # Nach einem Neustart des Servers bekommt der Gastgeber seinen alten Code zurück.
        while len(code) != 5 or any(c not in ZEICHEN for c in code) or code in self.raeume:
            code = "".join(secrets.choice(ZEICHEN) for _ in range(5))
        return Raum(code, wer, version, ip)

    def raus(self, ort):
        if ort not in self.orte:
            return
        raum, wer = self.orte.pop(ort)
        del raum.leute[wer]
        if not raum.leute:
            self.raeume.pop(raum.code, None)
            self.wirte.pop(raum.wirt, None)

    def aufraeumen(self):
        jetzt = self.uhr()
        for ort, (raum, wer) in list(self.orte.items()):
            if jetzt - raum.leute[wer].zuletzt > STUMM:
                self.raus(ort)
        self.anfragen.clear()


async def main():
    loop = asyncio.get_running_loop()
    _, server = await loop.create_datagram_endpoint(Server, local_addr=("0.0.0.0", PORT))
    print(f"Koop-Server läuft auf UDP {PORT}", flush=True)
    while True:
        await asyncio.sleep(10)
        server.aufraeumen()


def test():
    zeit = [100.0]
    s = Server(lambda: zeit[0])
    post = []
    s.netz = type("Netz", (), {"sendto": lambda _, d, ort: post.append((ort[1], d))})()

    def rufe(port, art, wer, code=b"-----", version=1, zauber=None):
        ort = ("1.1.1.1", port)
        post.clear()
        s.datagram_received(KOPF + art + (zauber or s.zauber(ort)) + wer * 16 + bytes([version]) + code, ort)
        return post[0][1][3:] if post else None

    def schicke(port, inhalt=b"hallo"):
        post.clear()
        s.datagram_received(KOPF + b"D" + inhalt, ("1.1.1.1", port))
        return sorted(p for p, _ in post)

    antwort = rufe(1, b"O", b"a", zauber=b"12345678")
    assert antwort[:1] == b"K" and not s.raeume, "ohne bestätigte Adresse kein Raum"
    code = rufe(1, b"O", b"a")[1:]
    assert len(code) == 5 and rufe(1, b"O", b"a")[1:] == code, "Wiederholung öffnet keinen zweiten Raum"
    assert rufe(2, b"B", b"b", b"AAAA2") == b"N"
    assert rufe(2, b"B", b"b", code, version=2) == b"V"
    assert rufe(2, b"B", b"b", code.lower()) == b"C" + code
    assert rufe(3, b"B", b"c", code) == rufe(4, b"B", b"d", code) == b"C" + code
    assert rufe(5, b"B", b"e", code) == b"F"
    assert schicke(1) == [2, 3, 4] and schicke(3) == [1, 2, 4] and schicke(5) == []
    assert post == [] and schicke(1, b"x" * 1001) == []
    s.anfragen.clear()
    assert rufe(9, b"B", b"b", code) == b"C" + code and schicke(1) == [3, 4, 9] and schicke(2) == [], "neue Adresse, gleicher Platz"
    for _ in range(200):
        schicke(1)
    assert schicke(1) == [], "zu viele Pakete"
    zeit[0] += 1
    assert schicke(1) == [3, 4, 9]
    s.datagram_received(KOPF + b"X", ("1.1.1.1", 4))
    assert schicke(1) == [3, 9]
    zeit[0] += STUMM + 1
    schicke(3)
    s.aufraeumen()
    assert schicke(3) == [] and len(s.orte) == 1, "Stumme fliegen raus"
    assert rufe(1, b"O", b"a", code) == b"C" + code and schicke(3) == [1], "Gastgeber kommt zurück"
    s.__init__(s.uhr)
    assert rufe(1, b"O", b"a", code) == b"C" + code, "Code übersteht einen Neustart"
    zeit[0] += STUMM + 1
    s.aufraeumen()
    assert not (s.raeume or s.orte or s.wirte)
    for i in range(20):
        rufe(100 + i, b"O", bytes([i]))
    assert len(s.raeume) == MAX_RAEUME_PRO_IP
    for _ in range(VERSUCHE):
        letzte = rufe(2, b"B", b"b", b"AAAA2")
    assert letzte is None, "Codes durchprobieren wird gebremst"
    for laenge in range(40):
        for _ in range(50):
            s.datagram_received(os.urandom(laenge), ("2.2.2.2", 7))
            s.datagram_received(KOPF + b"OBDX"[laenge % 4:][:1] + os.urandom(laenge), ("2.2.2.2", 7))
    print("ok")


if __name__ == "__main__":
    test() if "--test" in sys.argv else asyncio.run(main())
