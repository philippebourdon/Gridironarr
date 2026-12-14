using System;
using System.Collections.Generic;
using System.Linq;
using NUnit.Framework;
using NzbDrone.Core.Indexers.Newznab;
using NzbDrone.Core.IndexerSearch;
using NzbDrone.Core.IndexerSearch.Definitions;
using NzbDrone.Core.MediaFiles;
using NzbDrone.Core.MetadataSource.NflMeta;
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
        public void retries_sunday_games_before_untouched_history_and_skips_tonights_game()
        {
            var sunday = Game(2);
            sunday.AirDateUtc = Now.AddHours(-22);
            sunday.AirDate = "2026-12-11";
            sunday.LastSearchTime = Now.AddHours(-3);
            var tonight = Game(3);
            tonight.AirDateUtc = Now.AddHours(8);
            var games = new[] { Game(1), sunday, tonight };
            Assert.That(SearchNflBacklogService.SelectGames(games, new HashSet<int>(), Now), Is.EqualTo(new[] { sunday }));
            Assert.That(SearchNflBacklogService.SelectGames(games, new HashSet<int>(), Now.AddTicks(-1)), Is.EqualTo(new[] { games[0] }));
        }

        [TestCase(49, 23, false)]
        [TestCase(49, 24, true)]
        [TestCase(168, 24, false)]
        [TestCase(336, 168, true)]
        public void spaces_retries_by_age(int kickoffHoursAgo, int searchHoursAgo, bool due)
        {
            var game = Game(1);
            game.AirDateUtc = Now.AddHours(-kickoffHoursAgo);
            game.LastSearchTime = Now.AddHours(-searchHoursAgo);
            Assert.That(SearchNflBacklogService.SelectGames(new[] { game }, new HashSet<int>(), Now).Any(), Is.EqualTo(due));
        }

        [Test]
        public void walks_all_dates_once_across_the_calendar_year_boundary()
        {
            var counts = new[] { 2, 1, 11, 2, 1, 7, 2, 1, 1, 11, 2, 1, 13, 1, 1, 2, 11, 1, 2, 12, 1, 1, 13, 1, 2, 11, 1, 11, 1, 1 };
            var games = new List<Episode>();
            var day = new DateTime(2026, 1, 17, 0, 0, 0, DateTimeKind.Utc);
            foreach (var count in counts)
            {
                for (var i = 0; i < count; i++)
                {
                    var game = Game(games.Count + 1);
                    game.AirDateUtc = day;
                    game.AirDate = day.ToString("yyyy-MM-dd", System.Globalization.CultureInfo.InvariantCulture);
                    games.Add(game);
                }

                day = day.AddDays(-4);
            }

            var now = Now;
            var dates = new HashSet<string>();
            foreach (var count in counts)
            {
                var batch = SearchNflBacklogService.SelectGames(games, new HashSet<int>(), now);
                Assert.That(batch, Has.Count.EqualTo(count));
                Assert.That(dates.Add(batch.Select(g => g.AirDate).Distinct().Single()), Is.True);
                batch.ForEach(game => game.LastSearchTime = now);
                now = now.AddMinutes(SearchNflBacklogCommand.IntervalMinutes);
            }

            Assert.That(games.Count(g => g.LastSearchTime.HasValue), Is.EqualTo(128));
            Assert.That(SearchNflBacklogService.SelectGames(games, new HashSet<int>(), now), Is.Empty);
        }

        [Test]
        public void covers_full_date_and_skips_unfinished_queued_unmonitored_and_recent_games()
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
            Assert.That(batch.Select(g => g.Id), Is.EqualTo(Enumerable.Range(11, 15)));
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
        public void interactive_requests_are_one_page_per_unique_date_without_caps()
        {
            var generator = new NewznabRequestGenerator(null)
            {
                Settings = new NewznabSettings { BaseUrl = "https://api.nzb.life" },
                InteractiveNflSearch = true
            };
            var games = new List<Episode> { Game(1), Game(2), Game(3) };
            games[2].AirDate = "2025-12-08";
            var criteria = new SpecialEpisodeSearchCriteria { InteractiveSearch = true, Episodes = games, EpisodeQueryTitles = NflMetaSearchQueries.Week(games) };
            var requests = generator.GetSearchRequests(criteria).GetAllTiers().SelectMany(t => t).ToList();
            Assert.That(requests.Count, Is.EqualTo(2));
            Assert.That(requests.All(r => r.HttpRequest.IsInteractiveIndexerRequest && !r.HttpRequest.AllowAutoRedirect), Is.True);
            Assert.That(requests[0].Url.FullUri, Does.Contain("2025.12.07"));
            Assert.That(requests[1].Url.FullUri, Does.Contain("2025.12.08"));
        }

        [Test]
        public void playoff_interactive_search_uses_both_teams_and_broadcast_year_in_one_request()
        {
            var generator = new NewznabRequestGenerator(null)
            {
                Settings = new NewznabSettings { BaseUrl = "https://api.nzb.life" },
                InteractiveNflSearch = true
            };
            var game = Game(1);
            game.AirDate = "2026-01-10";
            game.Title = "Green Bay Packers at Chicago Bears";
            game.NflMetaFilename = "NFL 2025 - S90E02 - 2026-01-10 - GB at CHI.mkv";
            var criteria = new SpecialEpisodeSearchCriteria
            {
                InteractiveSearch = true,
                NflSingleGame = true,
                EpisodeQueryTitles = NflMetaSearchQueries.Game(game)
            };
            var request = generator.GetSearchRequests(criteria).GetAllTiers().Single().Single();
            Assert.That(System.Web.HttpUtility.UrlDecode(request.Url.FullUri), Does.Contain("q=NFL 2026 Packers Bears"));
            Assert.That(request.HttpRequest.IsInteractiveIndexerRequest, Is.True);
        }

        [Test]
        public void generates_one_page_without_caps_or_redirects()
        {
            var generator = new NewznabRequestGenerator(null)
            {
                Settings = new NewznabSettings { BaseUrl = "https://example.invalid" }
            };
            var criteria = new SpecialEpisodeSearchCriteria { NflBacklog = true, RecentNflGame = true, EpisodeQueryTitles = new[] { "NFL 2025.12.07" } };
            var request = generator.GetSearchRequests(criteria).GetAllTiers().Single().Single();
            Assert.That(request.HttpRequest.IsInteractiveIndexerRequest, Is.False);
            Assert.That(request.HttpRequest.IsRecentNflRequest, Is.True);
            Assert.That(request.HttpRequest.AllowAutoRedirect, Is.False);
            Assert.That(request.Url.FullUri, Does.Contain("2025.12.07"));
        }
    }
}
