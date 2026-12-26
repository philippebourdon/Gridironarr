using System.Globalization;
using System.IO;
using System.Net;
using System.Net.Sockets;

namespace NzbDrone
{
    internal static class PreviewPort
    {
        public const int Default = 9191;

        public static int Load(string file)
        {
            return File.Exists(file) && TryParse(File.ReadAllText(file).Trim(), out var port) ? port : Default;
        }

        public static bool TryParse(string text, out int port)
        {
            return int.TryParse(text, NumberStyles.None, CultureInfo.InvariantCulture, out port) && port >= 1 && port <= 65535;
        }

        public static bool Available(int port)
        {
            try
            {
                using var v4 = new TcpListener(IPAddress.Loopback, port) { ExclusiveAddressUse = true };
                v4.Start();
                if (Socket.OSSupportsIPv6)
                {
                    using var v6 = new TcpListener(IPAddress.IPv6Loopback, port) { ExclusiveAddressUse = true };
                    v6.Start();
                }

                return true;
            }
            catch (SocketException)
            {
                return false;
            }
        }

        public static int Suggest(int preferred)
        {
            if (Available(preferred))
            {
                return preferred;
            }

            for (var port = 9292; port < 9392; port++)
            {
                if (Available(port))
                {
                    return port;
                }
            }

            return 0;
        }
    }
}
