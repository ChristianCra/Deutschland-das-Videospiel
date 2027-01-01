using System;
using System.Collections.Generic;
using System.Net;
using System.Net.Sockets;
using UnityEngine;

namespace Deutschland.Koop
{
    /// <summary>Transportweg zwischen den Spielern. Pakete dürfen verloren gehen.</summary>
    public abstract class KoopNetz
    {
        public abstract bool Host { get; }
        /// <summary>Was im Menü über die Verbindung steht.</summary>
        public abstract string Info { get; }
        /// <summary>Gesetzt, wenn es nicht weitergeht.</summary>
        public string Fehler { get; protected set; }
        public abstract void Senden(byte[] daten);
        public abstract void Empfangen(Action<byte[]> paket);
        public abstract void Schliessen();
        /// <summary>So viele Sekunden sucht ein Gast den Gastgeber.</summary>
        public virtual float Geduld => 8f;

        protected static UdpClient UdpOeffnen(int port)
        {
            var udp = new UdpClient(new IPEndPoint(IPAddress.Any, port));
            udp.Client.Blocking = false;
#if UNITY_STANDALONE_WIN || UNITY_EDITOR_WIN
            // SIO_UDP_CONNRESET aus: Sonst wirft Windows beim Empfang Fehler, wenn die Gegenseite einfach verschwindet.
            udp.Client.IOControl(unchecked((int)0x9800000C), new byte[] { 0 }, null);
#endif
            return udp;
        }
    }

    /// <summary>
    /// Heimnetz: Der Gastgeber lauscht auf einem UDP-Port und reicht die Pakete der Gäste an die anderen weiter.
    /// Übers Internet geht das nur mit Portfreigabe, dafür ist CodeNetz da.
    /// </summary>
    public sealed class LanNetz : KoopNetz
    {
        public const int Port = 27027;
        const float GastTimeout = 8f;

        class Gast { public IPEndPoint ort; public float zuletzt; }

        readonly UdpClient _udp;
        readonly IPEndPoint _ziel;
        readonly List<Gast> _gaeste = new List<Gast>();

        public override bool Host => _ziel == null;
        public override string Info => Host ? $"Heimnetz offen. Deine Adresse: {EigeneAdresse()}" : $"Verbunden mit {_ziel.Address}";

        /// <param name="ziel">Adresse des Gastgebers, null = selbst Gastgeber sein.</param>
        public LanNetz(IPAddress ziel)
        {
            _ziel = ziel != null ? new IPEndPoint(ziel, Port) : null;
            _udp = UdpOeffnen(Host ? Port : 0);
        }

        public override void Senden(byte[] daten)
        {
            if (!Host) { An(_ziel, daten); return; }
            foreach (var g in _gaeste) An(g.ort, daten);
        }

        void An(IPEndPoint ort, byte[] daten)
        {
            try { _udp.Send(daten, daten.Length, ort); }
            catch (SocketException) { } // Kurz kein Netz: Das nächste Paket kommt gleich.
        }

        public override void Empfangen(Action<byte[]> paket)
        {
            _gaeste.RemoveAll(g => Time.unscaledTime - g.zuletzt > GastTimeout);
            // Höchstens so viele pro Frame, damit eine Paketflut das Spiel nicht anhält.
            for (int i = 0; i < 200; i++)
            {
                byte[] daten;
                IPEndPoint von = null;
                try
                {
                    if (_udp.Available <= 0) return;
                    daten = _udp.Receive(ref von);
                }
                catch (SocketException) { return; }
                if (KoopPaket.Lesen(daten) == null) continue;
                if (!Host)
                {
                    if (von.Equals(_ziel)) paket(daten);
                    continue;
                }
                var gast = _gaeste.Find(g => g.ort.Equals(von));
                if (gast == null)
                {
                    if (_gaeste.Count >= KoopManager.MaxSpieler - 1) continue;
                    _gaeste.Add(gast = new Gast { ort = von });
                }
                gast.zuletzt = Time.unscaledTime;
                foreach (var g in _gaeste)
                    if (g != gast) An(g.ort, daten);
                paket(daten);
            }
        }

        public override void Schliessen() => _udp.Close();

        static string EigeneAdresse()
        {
            try
            {
                // Verbinden schickt bei UDP nichts, verrät aber, über welche Adresse der Rechner ins Netz geht.
                using var s = new Socket(AddressFamily.InterNetwork, SocketType.Dgram, ProtocolType.Udp);
                s.Connect("192.0.2.1", 9);
                return ((IPEndPoint)s.LocalEndPoint).Address.ToString();
            }
            catch (SocketException) { return "unbekannt (kein Netzwerk)"; }
        }
    }
}
