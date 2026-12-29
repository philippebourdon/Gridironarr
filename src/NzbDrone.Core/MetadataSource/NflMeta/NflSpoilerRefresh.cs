using System;
using System.Collections.Generic;
using System.Linq;
using System.Net.Http;
using System.Text.RegularExpressions;
using Newtonsoft.Json;
using NLog;
using NzbDrone.Core.Configuration;
using NzbDrone.Core.Notifications;
using NzbDrone.Core.Notifications.Plex.Server;

namespace NzbDrone.Core.MetadataSource.NflMeta
{
    public class SpoilerGame
    {
        public string Key { get; set; }
        public DateTimeOffset UnlockAt { get; set; }
    }

    public class SpoilerSchedule
    {
        public bool Automatic { get; set; }
        public List<SpoilerGame> Games { get; set; }
    }

    public class SpoilerRefreshState
    {
        public DateTimeOffset NextCheck { get; set; }
        public Dictionary<string, int> Attempts { get; set; } = new Dictionary<string, int>();

        public void Apply(int server, SpoilerSchedule schedule, DateTimeOffset now, Func<string, bool> refresh, Action save)
        {
            var prefix = server + ":";
            var pending = (schedule.Automatic ? schedule.Games : new List<SpoilerGame>())
                .Where(g => g?.Key != null && Regex.IsMatch(g.Key, @"^game-(reg|post)-[1-9][0-9]*\z") &&
                    g.UnlockAt >= now.AddDays(-30) && g.UnlockAt <= now).GroupBy(g => g.Key)
                .Where(g => g.Count() == 1).Select(g => g.Single())
                .ToDictionary(g => prefix + g.Key + ":" + g.UnlockAt.ToUnixTimeMilliseconds(), g => g.Key);
            foreach (var old in Attempts.Keys.Where(k => k.StartsWith(prefix, StringComparison.Ordinal) && !pending.ContainsKey(k)).ToList())
            {
                Attempts.Remove(old);
            }

            foreach (var pair in pending.Where(p => Attempts.GetValueOrDefault(p.Key) < 3).Take(20))
            {
                // Persist a bounded attempt before contacting Plex. No per-request retry loop.
                Attempts[pair.Key] = Attempts.GetValueOrDefault(pair.Key) + 1;
                save();
                if (refresh(pair.Value))
                {
                    Attempts[pair.Key] = 3;
                    save();
                }
            }
        }
    }

    public interface INflSpoilerRefresh
    {
        void Run(string key);
    }

    public class NflSpoilerRefresh : INflSpoilerRefresh
    {
        private static readonly HttpClient Client = new HttpClient(new HttpClientHandler { AllowAutoRedirect = false, CheckCertificateRevocationList = true })
        {
            Timeout = TimeSpan.FromSeconds(12),
            MaxResponseContentBufferSize = 256 * 1024
        };

        private readonly INotificationFactory _notifications;
        private readonly IConfigService _config;
        private readonly IPlexServerService _plex;
        private readonly Logger _logger;

        public NflSpoilerRefresh(INotificationFactory notifications, IConfigService config, IPlexServerService plex, Logger logger)
        {
            _notifications = notifications;
            _config = config;
            _plex = plex;
            _logger = logger;
        }

        public void Run(string key)
        {
            try
            {
                var state = JsonConvert.DeserializeObject<SpoilerRefreshState>(_config.NflSpoilerRefreshState ?? "{}") ?? new SpoilerRefreshState();
                var now = DateTimeOffset.UtcNow;
                if (state.NextCheck > now || NflLibrary.Load(_config) == null)
                {
                    return;
                }

                var servers = _notifications.All().Where(n => n.OnDownload && n.Settings is PlexServerSettings s && s.UpdateLibrary && !string.IsNullOrWhiteSpace(s.AuthToken)).ToList();
                if (servers.Count == 0)
                {
                    return;
                }

                void Save() => _config.NflSpoilerRefreshState = JsonConvert.SerializeObject(state);
                state.NextCheck = now.AddMinutes(55);
                Save();
                var uri = new UriBuilder(NflMetaCatalogSource.CatalogEndpoint()) { Query = "view=spoilers" };
                using var request = new HttpRequestMessage(HttpMethod.Get, uri.Uri);
                request.Headers.Add("X-NFLMeta-Key", key);
                request.Headers.UserAgent.ParseAdd(NflScheduleClient.UserAgent);
                using var response = Client.SendAsync(request).GetAwaiter().GetResult();
                response.EnsureSuccessStatusCode();
                var schedule = JsonConvert.DeserializeObject<SpoilerSchedule>(response.Content.ReadAsStringAsync().GetAwaiter().GetResult());
                if (schedule?.Games == null)
                {
                    return;
                }

                var next = schedule.Games.Where(g => g.UnlockAt > now).Select(g => g.UnlockAt).DefaultIfEmpty(state.NextCheck).Min();
                if (next < state.NextCheck)
                {
                    state.NextCheck = next;
                }

                foreach (var server in servers)
                {
                    var settings = (PlexServerSettings)server.Settings;
                    int? section = null;
                    Func<string, bool> refresh = game =>
                    {
                        section ??= _plex.NflSection(settings);
                        return section > 0 && _plex.RefreshNflGame(settings, section.Value, game);
                    };
                    state.Apply(server.Id, schedule, now, refresh, Save);
                }

                Save();
            }
            catch (Exception)
            {
                _logger.Warn("Could not check automatic Plex recaps. Check the NFLMeta and Plex connections.");
            }
        }
    }
}
