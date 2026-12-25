using System;
using System.Runtime.CompilerServices;
using UnityEngine;

[assembly: InternalsVisibleTo("BoxingGame.Netcode")]
[assembly: InternalsVisibleTo("BoxingGame.Combat.EditMode")]

namespace BoxingGame
{
    public abstract class LanTransport : MonoBehaviour
    {
        internal static Func<GameObject, LanTransport> Create;
        internal const ulong Server = 0;
        internal const int MaxPacketSize = 256;
        internal const byte ProtocolVersion = 1;

        internal event Action<ulong> Connected;
        internal event Action<ulong, string> Disconnected;
        internal event Action<ulong, byte[]> Received;
        internal event Action Failed;

        protected void NotifyConnected(ulong peer) => Connected?.Invoke(peer);
        protected void NotifyDisconnected(ulong peer, string reason) => Disconnected?.Invoke(peer, reason);
        protected void NotifyReceived(ulong peer, byte[] packet) => Received?.Invoke(peer, packet);
        protected void NotifyFailure() => Failed?.Invoke();

        internal abstract bool StartConnection(bool host, string address, ushort port, float timeout, int tickRate);
        internal abstract void Send(ulong peer, byte[] packet, bool reliable);
        internal abstract void StopConnection();
    }
}
