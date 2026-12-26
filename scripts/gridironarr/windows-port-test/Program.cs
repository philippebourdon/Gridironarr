using System;
using System.IO;
using System.Net;
using System.Net.Sockets;
using NzbDrone;

foreach (var text in new[] { "0", "65536", "-1", "", "abc", "9191/abc" })
{
    if (PreviewPort.TryParse(text, out _)) throw new Exception(text);
}

var path = Path.GetTempFileName();
try
{
    if (PreviewPort.Load(path) != 9191) throw new Exception("Empty profile");
    using var occupied = new TcpListener(IPAddress.Loopback, 0);
    occupied.Start();
    var busy = ((IPEndPoint)occupied.LocalEndpoint).Port;
    var free = PreviewPort.Suggest(busy);
    if (free == 0 || free == busy || !PreviewPort.Available(free)) throw new Exception("Busy port");
    File.WriteAllText(path, free.ToString());
    if (PreviewPort.Suggest(PreviewPort.Load(path)) != free) throw new Exception("Saved port");
    File.WriteAllText(path, "bad");
    if (PreviewPort.Load(path) != 9191) throw new Exception("Invalid profile");
    Console.WriteLine($"Blocked {busy}, suggested {free}, remembered selection and rejected invalid entries.");
}
finally
{
    File.Delete(path);
}
