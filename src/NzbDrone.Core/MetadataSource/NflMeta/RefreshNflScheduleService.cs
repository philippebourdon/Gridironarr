using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Net.Http;
using Newtonsoft.Json;
using Newtonsoft.Json.Linq;
using NzbDrone.Core.Messaging.Commands;
using NzbDrone.Core.Tv;

namespace NzbDrone.Core.MetadataSource.NflMeta
{
    public class RefreshNflScheduleCommand : Command
    {
        public override bool IsLongRunning => true;
    }

    public class RefreshNflScheduleService : IExecute<RefreshNflScheduleCommand>
    {
        private static readonly HttpClient Client = new HttpClient(new HttpClientHandler { AllowAutoRedirect = false, CheckCertificateRevocationList = true })
        {
            BaseAddress = new Uri("https://nflmeta.org/api/v1/"),
            Timeout = TimeSpan.FromSeconds(15),
            MaxResponseContentBufferSize = 8 * 1024 * 1024
        };

        private readonly ISeriesService _series;
        private readonly IEpisodeRepository _episodes;

        public RefreshNflScheduleService(ISeriesService series, IEpisodeRepository episodes)
        {
            _series = series;
            _episodes = episodes;
        }

        public void Execute(RefreshNflScheduleCommand message)
        {
            var file = Environment.GetEnvironmentVariable("GRIDIRONARR_API_KEY_FILE");
            if (!File.Exists(file) || !string.IsNullOrWhiteSpace(Environment.GetEnvironmentVariable("GRIDIRONARR_CATALOG_FILE")) ||
                !string.IsNullOrWhiteSpace(Environment.GetEnvironmentVariable("GRIDIRONARR_TEST_CATALOG_ENDPOINT")))
            {
                return;
            }

            var key = File.ReadAllText(file).Trim();
            if (key.Length == 0 || key.Length > 512 || key.Any(char.IsControl))
            {
                return;
            }

            var now = DateTime.UtcNow;
            var seasons = _series.GetAllSeries().Where(s => NflMetaCatalog.IsSeason(s.TvdbId))
                .OrderByDescending(s => s.Monitored).ThenByDescending(s => s.Year);
            JToken[] scores = null;
            foreach (var season in seasons)
            {
                var current = season.Year == now.Year || (now.Month <= 2 && season.Year == now.Year - 1);
                if (!current && !season.Monitored)
                {
                    continue;
                }

                var games = _episodes.GetEpisodes(season.Id).Where(e => e.NflMetaGameKey != null).ToList();
                var refresh = games.Any(e => !e.NflScheduleCheckedUtc.HasValue ||
                    (current && e.NflScheduleCheckedUtc < now.AddHours(-6)));
                var recent = games.Where(e => e.AirDateUtc >= now.AddDays(-2) && e.AirDateUtc <= now.AddHours(1)).ToList();
                if (recent.Any(e => e.NflGameStatus != "final") && scores == null)
                {
                    var response = Read(key, "live-scores");
                    scores = (bool?)response["meta"]?["available"] == true && (bool?)response["meta"]?["stale"] == false
                        ? response["data"].ToArray()
                        : Array.Empty<JToken>();
                }

                if (refresh)
                {
                    var rows = Schedule(key, season.Year);
                    foreach (var game in games)
                    {
                        rows.TryGetValue(game.NflMetaGameKey, out var row);
                        var live = row == null ? null : scores?.FirstOrDefault(x =>
                            (int?)x["season_year"] == season.Year && (int?)x["game_id"] == (int?)row["id"]);
                        NflSchedule.Apply(game, row, live, now);
                    }

                    _episodes.SetFields(games, e => e.AirDateUtc, e => e.NflKickoffUtc, e => e.NflGameStatus, e => e.NflScheduleCheckedUtc, e => e.Overview);
                }
                else if (scores != null)
                {
                    foreach (var game in recent)
                    {
                        var live = scores.FirstOrDefault(x => (int?)x["season_year"] == season.Year &&
                            (game.NflMetaGameKey == $"game-reg-{x["game_id"]}" ||
                             (game.NflMetaGameKey.StartsWith("game-post-") && game.NflKickoffUtc.HasValue &&
                              game.NflKickoffUtc == NflSchedule.Kickoff((string)x["kickoff_at"]) &&
                              game.Title == $"{x["away_team"]?["name"]} at {x["home_team"]?["name"]}")));
                        if (live != null)
                        {
                            var previous = game.NflGameStatus;
                            NflSchedule.ApplyLive(game, live, now);
                            if (previous != game.NflGameStatus)
                            {
                                _episodes.SetFields(game, e => e.NflGameStatus);
                            }
                        }
                    }
                }
            }
        }

        private static Dictionary<string, JToken> Schedule(string key, int year)
        {
            var games = new Dictionary<string, JToken>();
            for (var offset = 0; offset < 500; offset += 100)
            {
                var page = Read(key, $"games?season={year}&limit=100&offset={offset}");
                foreach (var row in page["data"])
                {
                    if ((int?)row["seasonYear"] != year || !games.TryAdd(NflSchedule.Key(row), row))
                    {
                        throw new InvalidDataException("NFLMeta returned inconsistent schedule identities.");
                    }
                }

                if ((bool?)page["meta"]?["has_more"] == false && games.Count > 0)
                {
                    return games;
                }
            }

            throw new InvalidDataException("NFLMeta returned an incomplete schedule.");
        }

        private static JObject Read(string key, string path)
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
