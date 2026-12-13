using System;
using System.Collections.Generic;
using System.Linq;
using NUnit.Framework;
using NzbDrone.Core.Indexers.Newznab;
using NzbDrone.Core.IndexerSearch;
using NzbDrone.Core.IndexerSearch.Definitions;
using NzbDrone.Core.MediaFiles;
using NzbDrone.Core.Profiles.Qualities;
using NzbDrone.Core.Qualities;
using NzbDrone.Core.Tv;

namespace NzbDrone.Core.Test.IndexerSearchTests
{
    [TestFixture]
    public class NflBacklogFixture
    {
        private static readonly DateTime Now = new DateTime(2026, 12, 12, 0, 0, 0, DateTimeKind.Utc);

        private static Episode Game(int id) => new Episode
        {
            Id = id,
            SeriesId = 1,
            Series = new Series { Id = 1, TvdbId = -2025, Monitored = true },
            NflMetaGameKey = $"game-reg-{id}",
            NflGameStatus = "result",
            AirDate = "2025-12-07",
            AirDateUtc = Now.AddDays(-370),
            Monitored = true
        };

        [Test]
        public void limits_batch_and_skips_unfinished_queued_unmonitored_and_recent_games()
        {
            var games = Enumerable.Range(1, 25).Select(Game).ToList();
            games[0].NflGameStatus = "inProgress";
            games[1].Monitored = false;
            games[2].Series.Monitored = false;
            games[3].LastSearchTime = Now.AddDays(-6);
            games[4].AirDateUtc = Now.AddDays(1);
            games[5].NflMetaGameKey = null;
            games[6].EpisodeFileId = 7;
            games[8].Series.TvdbId = 1234;
            games[9].AirDate = "2025-12-08";
            games[9].LastSearchTime = Now.AddDays(-20);
            var batch = SearchNflBacklogService.SelectGames(games, new HashSet<int> { 8 }, Now);
            Assert.That(batch.Select(g => g.Id), Is.EqualTo(Enumerable.Range(11, 10)));
        }

        [Test]
        public void prioritizes_missing_then_rotates_to_eligible_upgrades()
        {
            var existing = Game(1);
            existing.EpisodeFileId = 1;
            existing.EpisodeFile = new EpisodeFile { Quality = new QualityModel(Quality.HDTV720p) };
            existing.Series.QualityProfile = new QualityProfile
            {
                UpgradeAllowed = true,
                Items = new List<QualityProfileQualityItem> { new QualityProfileQualityItem { Allowed = true, Quality = Quality.HDTV1080p } }
            };
            var missing = Game(2);
            missing.AirDate = "2025-12-08";
            var games = new[] { existing, missing };
            Assert.That(SearchNflBacklogService.SelectGames(games, new HashSet<int>(), Now), Is.EqualTo(new[] { missing }));
            missing.LastSearchTime = Now;
            Assert.That(SearchNflBacklogService.SelectGames(games, new HashSet<int>(), Now), Is.EqualTo(new[] { existing }));
            existing.EpisodeFile.Value.Quality = new QualityModel(Quality.HDTV1080p);
            Assert.That(SearchNflBacklogService.SelectGames(games, new HashSet<int>(), Now), Is.Empty);
        }

        [Test]
        public void generates_one_page_without_caps_or_redirects()
        {
            var generator = new NewznabRequestGenerator(null)
            {
                Settings = new NewznabSettings { BaseUrl = "https://example.invalid" }
            };
            var criteria = new SpecialEpisodeSearchCriteria { NflBacklog = true, EpisodeQueryTitles = new[] { "NFL 2025.12.07" } };
            var request = generator.GetSearchRequests(criteria).GetAllTiers().Single().Single();
            Assert.That(request.HttpRequest.AllowAutoRedirect, Is.False);
            Assert.That(request.Url.FullUri, Does.Contain("2025.12.07"));
        }
    }
}
