using System;
using System.IO;
using System.Linq;
using System.Net;
using System.Net.Http;
using Newtonsoft.Json;

namespace NzbDrone.Core.MetadataSource.NflMeta
{
    // Only fixed local messages may cross the API boundary. Never forward a provider body or credentials.
    public sealed class NflMetaConnectionException : InvalidOperationException
    {
        internal NflMetaConnectionException(string message)
            : base(message)
        {
        }
    }

    public static class NflMetaCatalogSource
    {
        private static readonly HttpClient Client = new HttpClient(new HttpClientHandler { AllowAutoRedirect = false, CheckCertificateRevocationList = true })
        {
            Timeout = TimeSpan.FromSeconds(30),
            MaxResponseContentBufferSize = 32 * 1024 * 1024
        };

        private static readonly NflMetaCatalogCache Cache = new NflMetaCatalogCache(FetchApiKey, () => DateTime.UtcNow);

        public static DateTime? LastSuccess => Cache.LastSuccess;

        public static void Remember(string key, NflMetaCatalog catalog) => Cache.Remember(key, catalog);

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

        public static NflMetaCatalog Load(bool browseOnly = false)
        {
            var snapshot = Environment.GetEnvironmentVariable("GRIDIRONARR_CATALOG_FILE");
            if (!string.IsNullOrWhiteSpace(snapshot))
            {
                return Parse(File.ReadAllText(snapshot));
            }

            var path = Environment.GetEnvironmentVariable("GRIDIRONARR_API_KEY_FILE");
            if (!File.Exists(path))
            {
                throw new InvalidOperationException("NFLMeta is not connected. Enter your API key in Settings → NFLMeta.");
            }

            string key;
            try
            {
                key = File.ReadAllText(path).Trim();
            }
            catch (Exception ex) when (ex is IOException || ex is UnauthorizedAccessException)
            {
                throw new InvalidOperationException("Cannot read the saved NFLMeta API key.");
            }

            return Cache.Load(key, browseOnly);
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
                    throw new NflMetaConnectionException(response.StatusCode switch
                    {
                        HttpStatusCode.Unauthorized or HttpStatusCode.Forbidden => "NFLMeta denied access. Check your API key and account access.",
                        HttpStatusCode.TooManyRequests => "NFLMeta is limiting requests. Wait before trying again.",
                        _ => $"NFLMeta catalogue request failed (HTTP {(int)response.StatusCode}). Retry later."
                    });
                }

                json = response.Content.ReadAsStringAsync().GetAwaiter().GetResult();
            }
            catch (HttpRequestException)
            {
                throw new NflMetaConnectionException("NFLMeta is unreachable. Check the NFLMeta connection and retry.");
            }
            catch (OperationCanceledException)
            {
                throw new NflMetaConnectionException("NFLMeta catalogue request timed out. Retry shortly.");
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
