#if STEAMWORKS_NET && (UNITY_STANDALONE_WIN || UNITY_STANDALONE_LINUX || UNITY_STANDALONE_OSX)
using System;
using System.Collections.Generic;
using System.Runtime.InteropServices;
using Steamworks;

namespace Deutschland.Koop
{
    /// <summary>Steam-Lobby nur für Freunde. Die Pakete laufen über Valves Server, ohne Portfreigabe.</summary>
    public sealed class SteamNetz : KoopNetz
    {
        const string SpielFeld = "spiel";
        static string SpielWert => "deutschland-meme-world-" + KoopPaket.Version;

        CSteamID _lobby;
        bool _zu;
        readonly CallResult<LobbyCreated_t> _erstellt;
        readonly CallResult<LobbyEnter_t> _betreten;
        readonly Callback<SteamNetworkingMessagesSessionRequest_t> _anfrage;
        readonly IntPtr[] _eingang = new IntPtr[32];

        /// <summary>Geht der Gastgeber, macht Steam den nächsten zum Besitzer der Lobby.</summary>
        public override bool Host => _lobby.IsValid() && SteamMatchmaking.GetLobbyOwner(_lobby) == SteamUser.GetSteamID();
        /// <summary>Steam braucht beim ersten Mal länger.</summary>
        public override float Geduld => 25f;
        public override string Info => !_lobby.IsValid() ? "Steam verbindet …" : "Über Steam offen für deine Freunde";

        /// <param name="lobby">Lobby eines Freundes, 0 = eigene aufmachen.</param>
        public SteamNetz(ulong lobby)
        {
            _anfrage = Callback<SteamNetworkingMessagesSessionRequest_t>.Create(a =>
            {
                var wer = a.m_identityRemote;
                if (InLobby(wer.GetSteamID())) SteamNetworkingMessages.AcceptSessionWithUser(ref wer);
            });
            _erstellt = CallResult<LobbyCreated_t>.Create((e, kaputt) =>
            {
                if (kaputt || e.m_eResult != EResult.k_EResultOK) { Fehler = "Steam konnte das Spiel nicht öffnen."; return; }
                var neu = new CSteamID(e.m_ulSteamIDLobby);
                if (_zu) { SteamMatchmaking.LeaveLobby(neu); return; }
                _lobby = neu;
                SteamMatchmaking.SetLobbyData(_lobby, SpielFeld, SpielWert);
            });
            _betreten = CallResult<LobbyEnter_t>.Create((e, kaputt) =>
            {
                if (kaputt || e.m_EChatRoomEnterResponse != (uint)EChatRoomEnterResponse.k_EChatRoomEnterResponseSuccess)
                {
                    Fehler = "Das Spiel ist voll oder nicht mehr offen.";
                    return;
                }
                var neu = new CSteamID(e.m_ulSteamIDLobby);
                // Mit der Platzhalter-ID 480 teilen sich viele Testspiele dieselbe App.
                bool unseres = SteamMatchmaking.GetLobbyData(neu, SpielFeld) == SpielWert;
                if (_zu || !unseres)
                {
                    SteamMatchmaking.LeaveLobby(neu);
                    if (!unseres) Fehler = "Dein Freund hat eine andere Version des Spiels.";
                    return;
                }
                _lobby = neu;
            });
            if (lobby == 0) _erstellt.Set(SteamMatchmaking.CreateLobby(ELobbyType.k_ELobbyTypeFriendsOnly, KoopManager.MaxSpieler));
            else _betreten.Set(SteamMatchmaking.JoinLobby(new CSteamID(lobby)));
        }

        bool InLobby(CSteamID wer)
        {
            if (!_lobby.IsValid()) return false;
            int n = SteamMatchmaking.GetNumLobbyMembers(_lobby);
            for (int i = 0; i < n; i++)
                if (SteamMatchmaking.GetLobbyMemberByIndex(_lobby, i) == wer) return true;
            return false;
        }

        public override void Senden(byte[] daten)
        {
            if (!_lobby.IsValid()) return;
            var ich = SteamUser.GetSteamID();
            var puffer = GCHandle.Alloc(daten, GCHandleType.Pinned);
            try
            {
                int n = SteamMatchmaking.GetNumLobbyMembers(_lobby);
                for (int i = 0; i < n; i++)
                {
                    var wer = SteamMatchmaking.GetLobbyMemberByIndex(_lobby, i);
                    if (wer == ich) continue;
                    var ziel = new SteamNetworkingIdentity();
                    ziel.SetSteamID(wer);
                    SteamNetworkingMessages.SendMessageToUser(ref ziel, puffer.AddrOfPinnedObject(), (uint)daten.Length,
                        Constants.k_nSteamNetworkingSend_UnreliableNoNagle | Constants.k_nSteamNetworkingSend_AutoRestartBrokenSession, 0);
                }
            }
            finally { puffer.Free(); }
        }

        public override void Empfangen(Action<byte[]> paket)
        {
            int n = SteamNetworkingMessages.ReceiveMessagesOnChannel(0, _eingang, _eingang.Length);
            for (int i = 0; i < n; i++)
            {
                var m = SteamNetworkingMessage_t.FromIntPtr(_eingang[i]);
                byte[] daten = null;
                if (m.m_cbSize > 0 && m.m_cbSize <= KoopPaket.MaxBytes && InLobby(m.m_identityPeer.GetSteamID()))
                {
                    daten = new byte[m.m_cbSize];
                    Marshal.Copy(m.m_pData, daten, 0, daten.Length);
                }
                SteamNetworkingMessage_t.Release(_eingang[i]);
                if (daten != null) paket(daten);
            }
        }

        public override void Schliessen()
        {
            _zu = true;
            if (_lobby.IsValid()) SteamMatchmaking.LeaveLobby(_lobby);
            _lobby = CSteamID.Nil;
            _anfrage.Dispose();
            // _erstellt und _betreten laufen weiter: Kommt die Antwort erst jetzt, wird die Lobby sofort verlassen.
        }

        /// <summary>Steam-Overlay mit der Freundesliste. False, wenn es nicht läuft (Spiel nicht über Steam gestartet).</summary>
        public bool Einladen()
        {
            if (!_lobby.IsValid() || !SteamUtils.IsOverlayEnabled()) return false;
            SteamFriends.ActivateGameOverlayInviteDialog(_lobby);
            return true;
        }

        /// <summary>Freunde, die dieses Spiel gerade offen haben.</summary>
        public static List<(string name, ulong lobby)> OffeneSpiele()
        {
            var liste = new List<(string, ulong)>();
            int n = SteamFriends.GetFriendCount(EFriendFlags.k_EFriendFlagImmediate);
            for (int i = 0; i < n; i++)
            {
                var freund = SteamFriends.GetFriendByIndex(i, EFriendFlags.k_EFriendFlagImmediate);
                if (SteamFriends.GetFriendGamePlayed(freund, out var spiel) && spiel.m_gameID.AppID() == SteamUtils.GetAppID() && spiel.m_steamIDLobby.IsValid())
                    liste.Add((KoopPaket.NameSauber(SteamFriends.GetFriendPersonaName(freund)), spiel.m_steamIDLobby.m_SteamID));
            }
            return liste;
        }
    }
}
#endif
