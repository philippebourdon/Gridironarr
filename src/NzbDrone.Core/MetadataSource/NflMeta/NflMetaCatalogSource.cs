using System;
using System.IO;
using System.Linq;
using System.Net.Http;
using Newtonsoft.Json;

namespace NzbDrone.Core.MetadataSource.NflMeta
{
    public static class NflMetaCatalogSource
    {
        private static readonly object Gate = new object();
        private static readonly HttpClient Client = new HttpClient(new HttpClientHandler { AllowAutoRedirect = false, CheckCertificateRevocationList = true })
        {
            Timeout = TimeSpan.FromSeconds(30),
            MaxResponseContentBufferSize = 32 * 1024 * 1024
        };

        private static NflMetaCatalog _catalog;
        private static string _source;
        private static DateTime _expires;

        public static bool TestSkyHookEnabled()
        {
            return string.Equals(Environment.GetEnvironmentVariable("GRIDIRONARR_TEST_ALLOW_SKYHOOK"), "true", StringComparison.OrdinalIgnoreCase);
        }

        public static Uri CatalogEndpoint()
        {
            // Override is for isolated HTTPS integration tests, never supplied by the UI.
            var endpoint = Environment.GetEnvironmentVariable("GRIDIRONARR_TEST_CATALOG_ENDPOINT") ?? "https://plex.nflmeta.org/api/catalog";
            if (!Uri.TryCreate(endpoint, UriKind.Absolute, out var uri) ||
                uri.Scheme != "https" || !string.IsNullOrEmpty(uri.UserInfo) ||
                !string.IsNullOrEmpty(uri.Query) || !string.IsNullOrEmpty(uri.Fragment))
            {
                throw new InvalidOperationException("Invalid NFLMeta catalogue API endpoint configuration.");
            }

            return uri;
        }

        public static NflMetaCatalog Load()
        {
            lock (Gate)
            {
                var providerFile = Environment.GetEnvironmentVariable("GRIDIRONARR_API_KEY_FILE");
                var snapshot = Environment.GetEnvironmentVariable("GRIDIRONARR_CATALOG_FILE");
                if (!string.IsNullOrWhiteSpace(providerFile))
                {
                    if (!File.Exists(providerFile))
                    {
                        throw new InvalidOperationException("NFLMeta is not connected. Enter your API key in Settings → NFLMeta.");
                    }

                    string provider;
                    try
                    {
                        provider = File.ReadAllText(providerFile).Trim();
                    }
                    catch (IOException)
                    {
                        throw new InvalidOperationException("Cannot read the saved NFLMeta API key.");
                    }

                    if (_source == provider && _catalog != null && DateTime.UtcNow < _expires)
                    {
                        return _catalog;
                    }

                    var catalog = FetchApiKey(provider);
                    _catalog = catalog;
                    _source = provider;
                    _expires = DateTime.UtcNow.AddMinutes(5);
                    return catalog;
                }

                if (!string.IsNullOrWhiteSpace(snapshot))
                {
                    return Parse(File.ReadAllText(snapshot));
                }

                throw new InvalidOperationException("NFLMeta is not connected. Enter your API key in Settings → NFLMeta. Catalogue files are only for explicit offline tests.");
            }
        }

        public static NflMetaCatalog FetchApiKey(string apiKey)
        {
            if (string.IsNullOrWhiteSpace(apiKey) || apiKey.Length > 512 || apiKey.Any(char.IsControl))
            {
                throw new InvalidOperationException("Enter a valid NFLMeta API key.");
            }

            var uri = CatalogEndpoint();
            string json;
            try
            {
                using var request = new HttpRequestMessage(HttpMethod.Get, uri);
                request.Headers.Add("X-NFLMeta-Key", apiKey.Trim());
                request.Headers.Accept.ParseAdd("application/json");
                request.Headers.UserAgent.ParseAdd("Gridironarr/0.1");
                using var response = Client.SendAsync(request).GetAwaiter().GetResult();
                if (!response.IsSuccessStatusCode)
                {
                    throw new InvalidOperationException($"NFLMeta catalogue request failed (HTTP {(int)response.StatusCode}). Check your API key and NFLMeta account access.");
                }

                json = response.Content.ReadAsStringAsync().GetAwaiter().GetResult();
            }
            catch (HttpRequestException)
            {
                throw new InvalidOperationException("NFLMeta is unreachable. Check the NFLMeta connection and retry.");
            }
            catch (OperationCanceledException)
            {
                throw new InvalidOperationException("NFLMeta catalogue request timed out. Retry shortly.");
            }

            return Parse(json);
        }

        public static NflMetaCatalog Parse(string json)
        {
            NflMetaCatalog catalog;
            try
            {
                catalog = JsonConvert.DeserializeObject<NflMetaCatalog>(json);
            }
            catch (JsonException)
            {
                throw new InvalidDataException("NFLMeta returned an invalid catalogue response.");
            }

            if (catalog == null)
            {
                throw new InvalidDataException("NFLMeta returned an empty catalogue response.");
            }

            catalog.Validate();
            return catalog;
        }
    }
}
