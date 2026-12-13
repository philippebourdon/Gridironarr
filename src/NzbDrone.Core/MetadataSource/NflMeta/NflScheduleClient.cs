using System;
using System.IO;
using System.Linq;
using System.Net.Http;
using Newtonsoft.Json;
using Newtonsoft.Json.Linq;

namespace NzbDrone.Core.MetadataSource.NflMeta
{
    internal static class NflScheduleClient
    {
        private static readonly HttpClient Client = new HttpClient(new HttpClientHandler { AllowAutoRedirect = false, CheckCertificateRevocationList = true })
        {
            BaseAddress = new Uri("https://nflmeta.org/api/v1/"),
            Timeout = TimeSpan.FromSeconds(15),
            MaxResponseContentBufferSize = 8 * 1024 * 1024
        };

        public static string ReadKey()
        {
            var file = Environment.GetEnvironmentVariable("GRIDIRONARR_API_KEY_FILE");
            if (!File.Exists(file) || !string.IsNullOrWhiteSpace(Environment.GetEnvironmentVariable("GRIDIRONARR_CATALOG_FILE")) ||
                !string.IsNullOrWhiteSpace(Environment.GetEnvironmentVariable("GRIDIRONARR_TEST_CATALOG_ENDPOINT")))
            {
                return null;
            }

            var key = File.ReadAllText(file).Trim();
            if (key.Length == 0 || key.Length > 512 || key.Any(char.IsControl))
            {
                return null;
            }

            return key;
        }

        public static JObject Read(string key, string path)
        {
            using var request = new HttpRequestMessage(HttpMethod.Get, path);
            request.Headers.Add("X-NFLMeta-Key", key);
            using var response = Client.Send(request);
            response.EnsureSuccessStatusCode();
            using var body = new StreamReader(response.Content.ReadAsStream());
            using var reader = new JsonTextReader(body) { DateParseHandling = DateParseHandling.None };
            return JObject.Load(reader);
        }
    }
}
