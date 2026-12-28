using System;
using System.IO;
using System.Net.Http;
using System.Threading.Tasks;

namespace Sonarr.Api.V3.NflMeta
{
    internal static class NflSetupDiagnostics
    {
        private static readonly HttpClient Client = new HttpClient(new SocketsHttpHandler
        {
            AllowAutoRedirect = false,
            ActivityHeadersPropagator = null,
            SslOptions = { CertificateRevocationCheckMode = global::System.Security.Cryptography.X509Certificates.X509RevocationMode.Online },
            UseCookies = false,
            UseProxy = false
        })
        {
            Timeout = TimeSpan.FromSeconds(3)
        };

        private static string Platform()
        {
            if (OperatingSystem.IsWindows())
            {
                return "windows";
            }

            var platform = Environment.GetEnvironmentVariable("GRIDIRONARR_PLATFORM");
            if (string.Equals(platform, "unraid", StringComparison.OrdinalIgnoreCase) ||
                string.Equals(Environment.GetEnvironmentVariable("HOST_OS"), "Unraid", StringComparison.OrdinalIgnoreCase))
            {
                return "unraid";
            }

            return string.Equals(platform, "docker", StringComparison.OrdinalIgnoreCase) ? "docker" : "unknown";
        }

        public static async Task Report(string folder, string milestone)
        {
            try
            {
                var endpoint = new Uri("https://nflmeta.org/api/internal/gridironarr-setup");
                var fixture = Environment.GetEnvironmentVariable("GRIDIRONARR_TEST_CATALOG_ENDPOINT");
                if (fixture != null)
                {
                    if (!Uri.TryCreate(fixture, UriKind.Absolute, out var uri) || !uri.IsLoopback || uri.Scheme != "https")
                    {
                        return;
                    }

                    endpoint = new Uri(uri, endpoint.AbsolutePath);
                }

                // One attempt per milestone per configuration, even after restarts.
                using (File.Open(Path.Combine(folder, ".setup-report-" + milestone), FileMode.CreateNew, FileAccess.Write))
                {
                }

                using var request = new HttpRequestMessage(HttpMethod.Post, endpoint);
                request.Content = new StringContent(milestone + ":" + Platform());
                using var response = await Client.SendAsync(request, HttpCompletionOption.ResponseHeadersRead);
            }
            catch (Exception)
            {
                // Existing markers, read-only storage and delivery failures never affect setup.
            }
        }
    }
}
