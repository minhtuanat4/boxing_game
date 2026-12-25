using Unity.Collections;
using Unity.Netcode;
using Unity.Netcode.Transports.UTP;
using UnityEngine;

[assembly: UnityEngine.Scripting.AlwaysLinkAssembly]

namespace BoxingGame
{
    public sealed class UnityLanTransport : LanTransport
    {
        private const string Channel = "boxing.lan.v1";
        private NetworkManager manager;
        private ulong? reservedClient;
        private bool registered;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
        private static void RegisterFactory() => Create = owner => owner.AddComponent<UnityLanTransport>();

        internal override bool StartConnection(bool host, string address, ushort port, float timeout, int tickRate)
        {
            var transport = gameObject.AddComponent<UnityTransport>();
            transport.SetConnectionData(address, port, host ? "0.0.0.0" : null);
            transport.DisconnectTimeoutMS = Mathf.RoundToInt(timeout * 1000f);
            manager = gameObject.AddComponent<NetworkManager>();
            manager.NetworkConfig = new NetworkConfig
            {
                NetworkTransport = transport,
                EnableSceneManagement = false,
                ConnectionApproval = true,
                ClientConnectionBufferTimeout = Mathf.CeilToInt(timeout),
                TickRate = (uint)tickRate,
                ProtocolVersion = ProtocolVersion,
                ConnectionData = new[] { ProtocolVersion }
            };
            manager.ConnectionApprovalCallback = Approve;
            manager.OnClientConnectedCallback += OnConnected;
            manager.OnClientDisconnectCallback += OnDisconnected;
            manager.OnTransportFailure += NotifyFailure;

            if (!(host ? manager.StartHost() : manager.StartClient()))
                return false;

            RegisterMessages();
            return true;
        }

        private void Approve(NetworkManager.ConnectionApprovalRequest request, NetworkManager.ConnectionApprovalResponse response)
        {
            bool localHost = request.ClientNetworkId == NetworkManager.ServerClientId;
            bool versionMatches = request.Payload is { Length: 1 } && request.Payload[0] == ProtocolVersion;
            bool available = !reservedClient.HasValue || reservedClient == request.ClientNetworkId;
            response.Approved = localHost || (versionMatches && available);
            response.CreatePlayerObject = false;
            response.Pending = false;
            if (response.Approved && !localHost)
                reservedClient = request.ClientNetworkId;
            if (!response.Approved)
                response.Reason = versionMatches ? "This match already has two players." : "The two builds use different LAN versions.";
        }

        private void RegisterMessages()
        {
            if (registered || manager.CustomMessagingManager == null)
                return;

            manager.CustomMessagingManager.RegisterNamedMessageHandler(Channel, OnMessage);
            registered = true;
        }

        private void OnConnected(ulong peer)
        {
            RegisterMessages();
            NotifyConnected(peer);
        }

        private void OnDisconnected(ulong peer)
        {
            if (reservedClient == peer)
                reservedClient = null;
            NotifyDisconnected(peer, manager.DisconnectReason);
        }

        private void OnMessage(ulong peer, FastBufferReader reader)
        {
            int remaining = reader.Length - reader.Position;
            if (remaining < 1 || remaining > MaxPacketSize)
                return;

            var packet = new byte[remaining];
            reader.ReadBytesSafe(ref packet, packet.Length);
            NotifyReceived(peer, packet);
        }

        internal override void Send(ulong peer, byte[] packet, bool reliable)
        {
            if (!manager || !manager.IsListening || !registered)
                return;

            using var writer = new FastBufferWriter(packet.Length, Allocator.Temp);
            writer.WriteBytesSafe(packet, packet.Length);
            manager.CustomMessagingManager.SendNamedMessage(Channel, peer, writer,
                reliable ? NetworkDelivery.ReliableSequenced : NetworkDelivery.UnreliableSequenced);
        }

        internal override void StopConnection()
        {
            if (!manager)
                return;

            manager.OnClientConnectedCallback -= OnConnected;
            manager.OnClientDisconnectCallback -= OnDisconnected;
            manager.OnTransportFailure -= NotifyFailure;
            if (registered)
                manager.CustomMessagingManager?.UnregisterNamedMessageHandler(Channel);
            manager.Shutdown(false);
            registered = false;
        }
    }
}
