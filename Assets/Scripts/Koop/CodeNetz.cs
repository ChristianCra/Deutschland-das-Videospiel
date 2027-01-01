using System;
using System.Net;
using System.Net.Sockets;
using System.Text;
using System.Threading.Tasks;
using UnityEngine;

namespace Deutschland.Koop
{
    /// <summary>
    /// Übers Internet ohne Steam: Alle schicken ihre Pakete an den Koop-Server (Server/koop_server.py), der sie an die
    /// Mitspieler mit demselben Code weiterreicht. Am Router muss dafür niemand etwas einstellen.
    /// </summary>
    public sealed class CodeNetz : KoopNetz
    {
        /// <summary>Hier läuft der Koop-Server. Im Editor und in Tests umstellbar.</summary>
        public static string Server = "games.vennovations.de";
        const int Port = 27028;
        const int CodeLaenge = 5;
        /// <summary>So oft meldet sich das Spiel beim Server, das hält auch den Weg durch den Router offen.</summary>
        const float MeldeAbstand = 2f, ErsterAbstand = 0.5f;
        const float ServerTimeout = 12f;

        static readonly byte[] Kopf = Encoding.ASCII.GetBytes("DVK");

        readonly bool _wirt;
        readonly byte[] _spieler = Guid.NewGuid().ToByteArray();
        readonly Task<IPAddress[]> _suche;
        byte[] _zauber = new byte[8];
        UdpClient _udp;
        IPEndPoint _ziel;
        bool _drin;
        float _naechsteMeldung, _letzteAntwort = Time.unscaledTime;

        /// <summary>Damit treten die anderen bei. Leer, solange der Server noch keinen vergeben hat.</summary>
        public string Code { get; private set; }
        public override bool Host => _wirt;
        public override string Info => !_drin ? "Verbinde …" : _wirt ? $"Dein Code: {Code}" : $"Dabei mit Code {Code}";

        /// <param name="code">Code des Gastgebers, null = selbst ein Spiel öffnen.</param>
        public CodeNetz(string code)
        {
            _wirt = code == null;
            Code = code ?? "";
            _udp = UdpOeffnen(0);
            _suche = Dns.GetHostAddressesAsync(Server);
        }

        /// <summary>Der Code, wie ihn der Server kennt, oder null, wenn es keiner sein kann.</summary>
        public static string CodeLesen(string eingabe)
        {
            string code = (eingabe ?? "").Trim().ToUpperInvariant();
            if (code.Length != CodeLaenge) return null;
            foreach (char c in code)
                if (!(c >= 'A' && c <= 'Z') && !(c >= '2' && c <= '9')) return null;
            return code;
        }

        public override void Senden(byte[] daten)
        {
            if (_drin) Schicken('D', daten);
        }

        void Schicken(char art, byte[] daten)
        {
            var d = new byte[4 + daten.Length];
            Kopf.CopyTo(d, 0);
            d[3] = (byte)art;
            daten.CopyTo(d, 4);
            try { _udp.Send(d, d.Length, _ziel); }
            catch (SocketException) { } // Kurz kein Netz: Das nächste Paket kommt gleich.
        }

        void Melden()
        {
            _naechsteMeldung = Time.unscaledTime + (_drin ? MeldeAbstand : ErsterAbstand);
            var d = new byte[30];
            _zauber.CopyTo(d, 0);
            _spieler.CopyTo(d, 8);
            d[24] = KoopPaket.Version;
            Encoding.ASCII.GetBytes(Code.PadRight(CodeLaenge, '-')).CopyTo(d, 25);
            Schicken(_wirt ? 'O' : 'B', d);
        }

        public override void Empfangen(Action<byte[]> paket)
        {
            if (Time.unscaledTime - _letzteAntwort > ServerTimeout)
            {
                Fehler = _drin ? "Die Verbindung zum Koop-Server ist weg." : "Der Koop-Server antwortet nicht. Bist du online?";
                return;
            }
            if (_ziel == null)
            {
                if (!_suche.IsCompleted) return;
                var ip = _suche.Status == TaskStatus.RanToCompletion ? Array.Find(_suche.Result, a => a.AddressFamily == AddressFamily.InterNetwork) : null;
                if (ip == null) { Fehler = "Der Koop-Server ist nicht zu finden. Bist du online?"; return; }
                _ziel = new IPEndPoint(ip, Port);
            }
            if (Time.unscaledTime >= _naechsteMeldung) Melden();

            for (int i = 0; i < 200; i++)
            {
                byte[] d;
                IPEndPoint von = null;
                try
                {
                    if (_udp.Available <= 0) return;
                    d = _udp.Receive(ref von);
                }
                catch (SocketException) { return; }
                if (!von.Equals(_ziel) || d.Length < 4 || d[0] != Kopf[0] || d[1] != Kopf[1] || d[2] != Kopf[2]) continue;
                switch ((char)d[3])
                {
                    case 'D':
                        var inhalt = new byte[d.Length - 4];
                        Array.Copy(d, 4, inhalt, 0, inhalt.Length);
                        paket(inhalt);
                        break;
                    case 'K' when d.Length == 12:
                        bool neu = false;
                        for (int k = 0; k < 8; k++) neu |= _zauber[k] != d[4 + k];
                        Array.Copy(d, 4, _zauber, 0, 8);
                        if (neu) Melden();
                        break;
                    case 'C' when d.Length == 4 + CodeLaenge:
                        Code = Encoding.ASCII.GetString(d, 4, CodeLaenge);
                        _drin = true;
                        _letzteAntwort = Time.unscaledTime;
                        break;
                    // Nach einem Neustart des Servers fehlt der Raum kurz, bis der Gastgeber sich wieder meldet.
                    case 'N' when !_drin: Fehler = $"Es gibt gerade kein Spiel mit dem Code {Code}."; return;
                    case 'F' when !_drin: Fehler = _wirt ? "Der Koop-Server ist gerade voll. Versuch es später noch einmal." : "Das Spiel ist schon voll."; return;
                    case 'V': Fehler = "Ihr habt verschiedene Versionen des Spiels. Ladet beide die neueste."; return;
                }
            }
        }

        public override void Schliessen()
        {
            if (_ziel != null) Schicken('X', Array.Empty<byte>());
            _udp.Close();
        }
    }
}
