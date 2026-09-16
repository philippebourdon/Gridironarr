using System;
using System.IO;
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

        public static Uri CatalogUri(string providerUrl)
        {
            if (!Uri.TryCreate(providerUrl?.Trim(), UriKind.Absolute, out var uri) ||
                uri.Scheme != "https" || !string.IsNullOrEmpty(uri.UserInfo) ||
                !string.IsNullOrEmpty(uri.Query) || !string.IsNullOrEmpty(uri.Fragment))
            {
                throw new InvalidOperationException("Configure a valid HTTPS NFLMeta provider URL in the private provider URL file.");
            }

            return new Uri(uri.AbsoluteUri.TrimEnd('/') + "/catalog");
        }

        public static NflMetaCatalog Load()
        {
            lock (Gate)
            {
                var providerFile = Environment.GetEnvironmentVariable("GRIDIRONARR_PROVIDER_URL_FILE");
                var snapshot = Environment.GetEnvironmentVariable("GRIDIRONARR_CATALOG_FILE");
                if (!string.IsNullOrWhiteSpace(providerFile))
                {
                    if (!File.Exists(providerFile))
                    {
                        throw new InvalidOperationException("NFLMeta is not connected. Configure your existing private provider URL in Gridironarr appdata. Do not regenerate a URL used by Plex.");
                    }

                    string provider;
                    try
                    {
                        provider = File.ReadAllText(providerFile).Trim();
                    }
                    catch (IOException)
                    {
                        throw new InvalidOperationException("Cannot read the private NFLMeta provider URL file.");
                    }

                    CatalogUri(provider);
                    if (_source == provider && _catalog != null && DateTime.UtcNow < _expires)
                    {
                        return _catalog;
                    }

                    var catalog = Fetch(provider);
                    _catalog = catalog;
                    _source = provider;
                    _expires = DateTime.UtcNow.AddMinutes(5);
                    return catalog;
                }

                if (!string.IsNullOrWhiteSpace(snapshot))
                {
                    return Parse(File.ReadAllText(snapshot));
                }

                throw new InvalidOperationException("NFLMeta is not connected. Configure GRIDIRONARR_PROVIDER_URL_FILE. Catalogue files are only for explicit offline tests.");
            }
        }

        public static NflMetaCatalog Fetch(string provider)
        {
            var uri = CatalogUri(provider);
            string json;
            try
            {
                using var request = new HttpRequestMessage(HttpMethod.Get, uri);
                request.Headers.Accept.ParseAdd("application/json");
                request.Headers.UserAgent.ParseAdd("Gridironarr/0.1");
                using var response = Client.SendAsync(request).GetAwaiter().GetResult();
                if (!response.IsSuccessStatusCode)
                {
                    throw new InvalidOperationException($"NFLMeta catalogue request failed (HTTP {(int)response.StatusCode}). Check provider access; TVDB fallback is disabled.");
                }

                json = response.Content.ReadAsStringAsync().GetAwaiter().GetResult();
            }
            catch (HttpRequestException)
            {
                throw new InvalidOperationException("NFLMeta is unreachable. Check the provider connection and retry.");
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
