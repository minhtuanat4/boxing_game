using System.Net;
using System.Net.Sockets;

namespace BoxingGame
{
    // Each connection uses separate sequence streams for movement and reliable punch transitions.
    public sealed class LanInputOrder
    {
        private uint last;
        private bool received;

        public bool Accept(uint sequence)
        {
            if (received && unchecked((int)(sequence - last)) <= 0)
                return false;

            received = true;
            last = sequence;
            return true;
        }
    }

    public static class LanEndpoint
    {
        public static bool TryParse(string address, string portText, out string ip, out ushort port)
        {
            ip = null;
            port = 0;
            string literal = address?.Trim();
            if (literal == null || literal.Split('.').Length != 4 || !IPAddress.TryParse(literal, out IPAddress parsed) ||
                parsed.AddressFamily != AddressFamily.InterNetwork || parsed.Equals(IPAddress.Any) ||
                parsed.Equals(IPAddress.Broadcast) || parsed.ToString() != literal ||
                !ushort.TryParse(portText?.Trim(), out port) || port == 0)
                return false;

            byte firstOctet = parsed.GetAddressBytes()[0];
            if (firstOctet == 0 || firstOctet >= 224)
                return false;

            ip = parsed.ToString();
            return true;
        }
    }
}
