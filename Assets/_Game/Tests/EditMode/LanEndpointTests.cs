using NUnit.Framework;

namespace BoxingGame.Tests
{
    public sealed class LanEndpointTests
    {
        [TestCase("192.168.1.20", "7777", true)]
        [TestCase("127.0.0.1", "7777", true)]
        [TestCase("192.168.1", "7777", false)]
        [TestCase("255.255.255.255", "7777", false)]
        [TestCase("239.0.0.1", "7777", false)]
        [TestCase("0.0.0.0", "7777", false)]
        [TestCase("missing-host", "7777", false)]
        [TestCase("192.168.1.20", "65536", false)]
        [TestCase("192.168.1.20", "0", false)]
        public void DirectConnectionUsesAnIpv4LiteralAndValidPort(string ip, string port, bool valid)
        {
            Assert.That(LanEndpoint.TryParse(ip, port, out _, out _), Is.EqualTo(valid));
        }

        [Test]
        public void SequenceOrdersRejectReplayAndHandleWraparound()
        {
            var order = new LanInputOrder();
            Assert.That(order.Accept(uint.MaxValue - 1), Is.True);
            Assert.That(order.Accept(uint.MaxValue - 1), Is.False);
            Assert.That(order.Accept(uint.MaxValue), Is.True);
            Assert.That(order.Accept(0), Is.True);
            Assert.That(order.Accept(uint.MaxValue), Is.False);
            Assert.That(order.Accept(4), Is.True);
            Assert.That(order.Accept(3), Is.False);
        }

    }
}
