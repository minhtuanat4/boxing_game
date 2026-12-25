using System;
using System.IO;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace BoxingGame
{
    [DefaultExecutionOrder(-80)]
    public sealed class LanSession : MonoBehaviour
    {
        private const string ArenaPath = "Assets/_Game/Scenes/BoxingArena.unity";
        private LanTransport transport;
        private LanArenaBridge arena;
        private AsyncOperation sceneLoad;
        private ulong? opponent;
        private bool opponentReady;
        private bool started;
        private bool closing;
        private bool previousRunInBackground;
        private float timeout;
        private double deadline;
        private int tickRate;

        public static LanSession Current { get; private set; }
        public static string Status { get; private set; }
        public bool IsHost { get; private set; }
        internal bool BothReady => IsHost && arena && opponent.HasValue && opponentReady;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStatics()
        {
            Current = null;
            Status = string.Empty;
        }

        public static bool StartHost(string port, NetworkingConfig settings) =>
            Begin(true, "127.0.0.1", port, settings);

        public static bool Join(string address, string port, NetworkingConfig settings) =>
            Begin(false, address, port, settings);

        private static bool Begin(bool host, string address, string portText, NetworkingConfig settings)
        {
            if (Current)
                return false;
            if (!LanEndpoint.TryParse(address, portText, out string ip, out ushort port))
            {
                Status = host ? "Enter a port from 1 to 65535." : "Enter the host's IPv4 address and a valid port.";
                return false;
            }

            if (LanTransport.Create == null)
            {
                Status = "Unity Netcode and Transport are unavailable. Refresh the project's packages.";
                return false;
            }

            var root = new GameObject("Boxing LAN Session");
            DontDestroyOnLoad(root);
            var session = root.AddComponent<LanSession>();
            Current = session;
            session.previousRunInBackground = Application.runInBackground;
            Application.runInBackground = true;
            session.IsHost = host;
            session.transport = LanTransport.Create(root);
            session.timeout = settings ? Mathf.Max(1f, settings.ConnectionTimeoutSeconds) : 10f;
            session.tickRate = settings ? Mathf.Clamp(settings.TickRate, 10, 60) : 60;
            session.deadline = host ? double.PositiveInfinity : Time.realtimeSinceStartupAsDouble + session.timeout;
            session.transport.Connected += session.OnConnected;
            session.transport.Disconnected += session.OnDisconnected;
            session.transport.Received += session.OnPacket;
            session.transport.Failed += session.OnTransportFailure;
            Status = host ? $"Hosting on UDP port {port}. Waiting for Player 2…" : $"Connecting to {ip}:{port}…";

            try
            {
                if (session.transport.StartConnection(host, ip, port, session.timeout, session.tickRate))
                    return !session.closing;
            }
            catch (Exception error)
            {
                Debug.LogWarning("LAN connection startup failed: " + error.Message);
            }

            session.End(host ? "Unable to host on that port." : "Unable to start the connection.");
            return false;
        }

        internal void Attach(LanArenaBridge bridge)
        {
            arena = bridge;
            if (IsHost)
                TryStartArenaMatch();
            else
                SendToHost(LanProtocol.Encode(LanMessage.Ready), true);
        }

        internal void SendToHost(byte[] packet, bool reliable)
        {
            if (!closing && !IsHost)
                transport.Send(LanTransport.Server, packet, reliable);
        }

        internal void SendToOpponent(byte[] packet, bool reliable)
        {
            if (!closing && IsHost && opponent is ulong peer && opponentReady)
                transport.Send(peer, packet, reliable);
        }

        internal int SnapshotRate => Mathf.Min(30, tickRate);

        public void Leave() => End(IsHost ? "Host ended the LAN session." : "Left the LAN session.");

        private void OnConnected(ulong peer)
        {
            if (closing)
                return;

            if (IsHost && peer != LanTransport.Server && !opponent.HasValue)
            {
                opponent = peer;
                deadline = Time.realtimeSinceStartupAsDouble + timeout;
            }
            else if (!IsHost)
            {
                Status = "Connected. Waiting for the host to load the arena…";
                SendToHost(LanProtocol.Encode(LanMessage.Hello), true);
            }
        }

        private void EnterArena()
        {
            if (sceneLoad != null)
                return;

            Status = "Loading arena…";
            deadline = Time.realtimeSinceStartupAsDouble + timeout;
            sceneLoad = SceneManager.LoadSceneAsync(ArenaPath, LoadSceneMode.Single);
            if (sceneLoad == null)
                End("The arena scene could not be loaded.");
        }

        private void OnPacket(ulong peer, byte[] packet)
        {
            if (closing || packet == null || packet.Length < 1 || packet.Length > LanTransport.MaxPacketSize ||
                (IsHost ? opponent != peer : peer != LanTransport.Server))
                return;

            var kind = (LanMessage)packet[0];
            if (!IsHost && kind == LanMessage.EnterArena && packet.Length == 1 && !started)
            {
                EnterArena();
                return;
            }
            if (IsHost && kind == LanMessage.Hello && packet.Length == 1 && sceneLoad == null)
            {
                transport.Send(peer, LanProtocol.Encode(LanMessage.EnterArena), true);
                EnterArena();
                return;
            }
            if (IsHost && kind == LanMessage.Ready && packet.Length == 1 && sceneLoad != null)
            {
                opponentReady = true;
                TryStartArenaMatch();
                return;
            }
            if (!arena)
                return;

            try
            {
                using var stream = new MemoryStream(packet, false);
                using var reader = new BinaryReader(stream);
                reader.ReadByte();
                if (IsHost && started)
                    arena.ReceiveClient(kind, reader);
                else if (!IsHost && arena.ReceiveHost(kind, reader))
                {
                    started = true;
                    Status = "Connected";
                }
            }
            catch (EndOfStreamException)
            {
                // Ignore incomplete messages.
            }
        }

        private void TryStartArenaMatch()
        {
            if (!started && BothReady)
            {
                started = arena.TryStartHostMatch();
                if (started)
                    Status = "Connected";
            }
        }

        private void Update()
        {
            if (!closing && !started && Time.realtimeSinceStartupAsDouble >= deadline)
                End("LAN connection timed out.");
        }

        private void OnDisconnected(ulong peer, string reason)
        {
            if (closing || (IsHost && opponent != peer))
                return;

            End(!string.IsNullOrEmpty(reason) ? reason :
                IsHost ? "Player 2 disconnected." : sceneLoad != null ? "The host disconnected." : "Could not connect to the host.");
        }

        private void OnTransportFailure() => End("The LAN transport stopped.");

        private void End(string reason)
        {
            if (closing)
                return;

            closing = true;
            Status = reason;
            if (arena)
                arena.EndConnection();

            // NGO may be invoking a callback during its update. Shut down on the next frame.
            StartCoroutine(ShutdownNextFrame());
        }

        private System.Collections.IEnumerator ShutdownNextFrame()
        {
            yield return null;
            transport.StopConnection();
            yield return null;
            if (sceneLoad != null)
                yield return sceneLoad;

            Application.runInBackground = previousRunInBackground;
            Current = null;
            if (sceneLoad != null)
                SinglePlayerSession.ReturnToMenu();
            Destroy(gameObject);
        }

        private void OnDestroy()
        {
            if (Current == this)
            {
                Application.runInBackground = previousRunInBackground;
                Current = null;
            }
        }
    }
}
