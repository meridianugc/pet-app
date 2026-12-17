using System;
using System.Collections.Generic;
using System.Threading.Tasks;
using Unity.Collections;
using Unity.Networking.Transport;
using Unity.Networking.Transport.Relay;
using Unity.Services.Authentication;
using Unity.Services.Core;
using Unity.Services.Lobbies;
using Unity.Services.Lobbies.Models;
using Unity.Services.Relay;
using Unity.Services.Relay.Models;
using UnityEngine;

namespace PocketPet
{
    /// The wire between two phones: Unity Relay (free tier) carries a Unity Transport
    /// connection, so it works across Wi-Fi and cell data with no server of our own.
    /// One side hosts and gets a six-letter code; the other types it in. Messages are
    /// short text lines, sent reliably (events) or unreliably (positions, 10 a second).
    public class CoopLink : IDisposable
    {
        public enum State { Off, Starting, Waiting, Connected, Failed }
        public State Now { get; private set; } = State.Off;
        public string Code { get; private set; } = "";
        public string Error { get; private set; } = "";
        public bool IsHost { get; private set; }
        /// The private lobby that pairs the two phones. It holds the current relay code, so
        /// when either phone comes back from the background they find each other again.
        public string LobbyId { get; private set; } = "";
        public bool Reconnecting { get; private set; }
        string relayCode = "";
        float heartbeatAt, pollAt, waitingSince;
        public readonly Queue<string> Inbox = new Queue<string>();
        public event Action Joined, Left;

        NetworkDriver driver;
        NetworkPipeline reliable, unreliable;
        NetworkConnection conn;

        static async Task SignIn()
        {
            if (UnityServices.State != ServicesInitializationState.Initialized) await UnityServices.InitializeAsync();
            if (!AuthenticationService.Instance.IsSignedIn) await AuthenticationService.Instance.SignInAnonymouslyAsync();
        }

        public async void Host(string worldName = "Pocket Life together")
        {
            Dispose();
            IsHost = true; Now = State.Starting; Error = ""; Code = "";
            try
            {
                await SignIn();
                await OpenRelayAsHost();
                // A private lobby carries the relay code; its code is what your partner types.
                try
                {
                    var opts = new CreateLobbyOptions { IsPrivate = false, Data = new Dictionary<string, DataObject> { { "relay", new DataObject(DataObject.VisibilityOptions.Member, relayCode) } } };
                    var lobby = await LobbyService.Instance.CreateLobbyAsync(string.IsNullOrEmpty(worldName) ? "Pocket Life together" : worldName, 2, opts);
                    LobbyId = lobby.Id;
                    Code = lobby.LobbyCode;
                    heartbeatAt = Time.realtimeSinceStartup + 12;
                }
                catch (Exception le) { Debug.LogWarning("[PocketPet] Lobby off, using the relay code: " + le.Message); LobbyId = ""; Code = relayCode; }
                Now = State.Waiting;
            }
            catch (Exception e) { Fail(e); }
        }

        async Task OpenRelayAsHost()
        {
            CloseDriver();
            Allocation a = await RelayService.Instance.CreateAllocationAsync(1);
            relayCode = await RelayService.Instance.GetJoinCodeAsync(a.AllocationId);
            var data = a.ToRelayServerData("dtls");
            Make(ref data);
            if (driver.Bind(NetworkEndpoint.AnyIpv4) != 0) throw new Exception("Couldn't open a connection.");
            driver.Listen();
        }

        async Task JoinRelay(string code)
        {
            CloseDriver();
            JoinAllocation j = await RelayService.Instance.JoinAllocationAsync(code);
            relayCode = code;
            var data = j.ToRelayServerData("dtls");
            Make(ref data);
            if (driver.Bind(NetworkEndpoint.AnyIpv4) != 0) throw new Exception("Couldn't open a connection.");
            conn = driver.Connect(data.Endpoint);
        }

        public async void Join(string code)
        {
            Dispose();
            IsHost = false; Now = State.Starting; Error = ""; Code = code.Replace(" ", "").Replace("-", "").Trim().ToUpperInvariant();
            try
            {
                await SignIn();
                string relay = Code;
                try
                {
                    var lobby = await LobbyService.Instance.JoinLobbyByCodeAsync(Code);
                    LobbyId = lobby.Id;
                    if (lobby.Data != null && lobby.Data.TryGetValue("relay", out var d)) relay = d.Value;
                }
                catch (Exception le) { Debug.LogWarning("[PocketPet] Not a lobby code, trying it as a relay code: " + le.Message); LobbyId = ""; }
                await JoinRelay(relay);
                Now = State.Waiting;
            }
            catch (Exception e) { Fail(e); }
        }

        /// Open worlds you can join right now (someone hosting, a spot free).
        public static async Task<List<(string id, string name)>> FindWorlds()
        {
            await SignIn();
            var opts = new QueryLobbiesOptions { Count = 25, Filters = new List<QueryFilter> { new QueryFilter(QueryFilter.FieldOptions.AvailableSlots, "0", QueryFilter.OpOptions.GT) } };
            var res = await LobbyService.Instance.QueryLobbiesAsync(opts);
            var list = new List<(string, string)>();
            if (res?.Results != null) foreach (var l in res.Results) list.Add((l.Id, l.Name));
            return list;
        }

        /// Join a world picked from the list.
        public async void JoinWorld(string lobbyId, string name)
        {
            Dispose();
            IsHost = false; Now = State.Starting; Error = ""; Code = name;
            try
            {
                await SignIn();
                var lobby = await LobbyService.Instance.JoinLobbyByIdAsync(lobbyId);
                LobbyId = lobby.Id;
                if (lobby.Data == null || !lobby.Data.TryGetValue("relay", out var d)) throw new Exception("not found");
                await JoinRelay(d.Value);
                Now = State.Waiting;
            }
            catch (Exception e) { Fail(e); }
        }

        /// Back from the background (or the line dropped): the host opens a fresh relay and
        /// posts its code in the lobby; the guest watches the lobby and rejoins.
        public async void Reconnect()
        {
            if (Reconnecting) return;
            Reconnecting = true;
            try
            {
                await SignIn();
                if (IsHost)
                {
                    await OpenRelayAsHost();
                    if (LobbyId != "")
                    {
                        try
                        {
                            await LobbyService.Instance.UpdateLobbyAsync(LobbyId, new UpdateLobbyOptions { Data = new Dictionary<string, DataObject> { { "relay", new DataObject(DataObject.VisibilityOptions.Member, relayCode) } } });
                            heartbeatAt = Time.realtimeSinceStartup + 12;
                        }
                        catch (Exception le) { Debug.LogWarning("[PocketPet] Lobby update failed: " + le.Message); LobbyId = ""; Code = relayCode; }
                    }
                    else Code = relayCode;
                    conn = default;
                    Now = State.Waiting;
                }
                else
                {
                    Now = State.Waiting;
                    pollAt = 0;   // Tick polls the lobby for the host's new relay code
                    if (LobbyId == "") await JoinRelay(relayCode);
                }
            }
            catch (Exception e) { Debug.LogWarning("[PocketPet] Reconnect: " + e.Message); if (IsHost) Fail(e); }
            finally { Reconnecting = false; }
        }

        async void PollLobby()
        {
            try
            {
                var lobby = await LobbyService.Instance.GetLobbyAsync(LobbyId);
                if (lobby.Data != null && lobby.Data.TryGetValue("relay", out var d) && !string.IsNullOrEmpty(d.Value))
                {
                    if (d.Value != relayCode || !conn.IsCreated) { Reconnecting = true; await JoinRelay(d.Value); }
                }
            }
            catch (Exception e) { Debug.LogWarning("[PocketPet] Lobby poll: " + e.Message); }
            finally { Reconnecting = false; }
        }

        async void Heartbeat()
        {
            try { await LobbyService.Instance.SendHeartbeatPingAsync(LobbyId); }
            catch (Exception e) { Debug.LogWarning("[PocketPet] Heartbeat: " + e.Message); }
        }

        void Make(ref RelayServerData data)
        {
            var settings = new NetworkSettings();
            settings.WithRelayParameters(ref data);
            driver = NetworkDriver.Create(settings);
            reliable = driver.CreatePipeline(typeof(ReliableSequencedPipelineStage));
            unreliable = NetworkPipeline.Null;
        }

        void Fail(Exception e)
        {
            Debug.LogWarning("[PocketPet] Co-op: " + e);
            string m = e.Message ?? "";
            if (m.IndexOf("join code not found", StringComparison.OrdinalIgnoreCase) >= 0 || m.IndexOf("not found", StringComparison.OrdinalIgnoreCase) >= 0)
                Error = "That code has expired or was mistyped. Codes stop working once the other phone leaves the game. Ask them to tap Start again and keep Pocket Life open on that screen while you type the new code.";
            else if (m.IndexOf("network", StringComparison.OrdinalIgnoreCase) >= 0 || m.IndexOf("connect", StringComparison.OrdinalIgnoreCase) >= 0)
                Error = "Couldn't reach the server. Check Wi-Fi or cell data and try again.";
            else Error = m.Split('\n')[0];
            Now = State.Failed;
        }

        /// Call every frame.
        public void Tick()
        {
            float now = Time.realtimeSinceStartup;
            if (IsHost && LobbyId != "" && now > heartbeatAt && (Now == State.Waiting || Now == State.Connected)) { heartbeatAt = now + 14; Heartbeat(); }
            // The guest, lost: keep checking the lobby for the host's fresh relay.
            if (!IsHost && LobbyId != "" && Now == State.Waiting && !Reconnecting && now > pollAt && !(conn.IsCreated && driver.IsCreated && waitingSince > now - 6))
            { pollAt = now + 3; PollLobby(); }
            if (!driver.IsCreated) return;
            driver.ScheduleUpdate().Complete();
            if (IsHost)
            {
                NetworkConnection c;
                while ((c = driver.Accept()) != default)
                {
                    if (conn.IsCreated) { driver.Disconnect(c); continue; }   // two players only
                    conn = c;
                    Now = State.Connected;
                    Joined?.Invoke();
                }
            }
            if (!conn.IsCreated) return;
            NetworkEvent.Type t;
            while ((t = driver.PopEventForConnection(conn, out DataStreamReader r)) != NetworkEvent.Type.Empty)
            {
                if (t == NetworkEvent.Type.Connect) { Now = State.Connected; Joined?.Invoke(); }
                else if (t == NetworkEvent.Type.Data) Inbox.Enqueue(r.ReadFixedString4096().ToString());
                else if (t == NetworkEvent.Type.Disconnect)
                {
                    conn = default;
                    Now = State.Waiting;
                    waitingSince = Time.realtimeSinceStartup;
                    if (!IsHost && LobbyId == "") { Now = State.Failed; Error = "Connection lost. Ask them for a new code."; }
                    Left?.Invoke();
                    return;
                }
            }
        }

        /// Screenshots only: look connected without a network.
        public void Pretend() { Now = State.Connected; IsHost = true; }

        public void Send(string line, bool sure)
        {
            if (!driver.IsCreated || !conn.IsCreated || Now != State.Connected) return;
            if (line.Length > 1800) line = line.Substring(0, 1800);
            if (driver.BeginSend(sure ? reliable : unreliable, conn, out var w) != 0) return;
            w.WriteFixedString4096(new FixedString4096Bytes(line));
            driver.EndSend(w);
        }

        void CloseDriver()
        {
            if (driver.IsCreated)
            {
                if (conn.IsCreated) { driver.Disconnect(conn); driver.ScheduleUpdate().Complete(); }
                driver.Dispose();
            }
            driver = default;
            conn = default;
        }

        public void Dispose()
        {
            CloseDriver();
            if (IsHost && LobbyId != "") { var id = LobbyId; try { _ = LobbyService.Instance.DeleteLobbyAsync(id); } catch { } }
            LobbyId = "";
            Now = State.Off;
            Inbox.Clear();
        }
    }
}
