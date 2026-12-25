using System.Collections.Generic;
using System.Linq;
using FluentAssertions;
using Moq;
using NUnit.Framework;
using NzbDrone.Core.Configuration;
using NzbDrone.Core.IndexerSearch;
using NzbDrone.Core.MediaFiles;
using NzbDrone.Core.MediaFiles.Events;
using NzbDrone.Core.Messaging.Commands;
using NzbDrone.Core.MetadataSource.NflMeta.Monitoring;
using NzbDrone.Core.Test.Framework;
using NzbDrone.Core.Tv;
using NzbDrone.Core.Tv.Events;

namespace NzbDrone.Core.Test.MetadataSource.NflMeta
{
    [TestFixture]
    public class NflMonitoringServiceFixture : CoreTest<NflMonitoringService>
    {
        private List<NflMonitoringRule> _rules;
        private List<Series> _seasons;
        private List<Episode> _games;

        [SetUp]
        public void Setup()
        {
            _rules = new List<NflMonitoringRule>();
            _seasons = new List<Series> { Season(1, 2024), Season(2, 2025) };
            _games = new List<Episode>
            {
                Game(1, 1, 2024, 1, "LV", "KC", "Las Vegas Raiders", "Kansas City Chiefs"),
                Game(2, 1, 2024, 1, "NE", "MIA", "New England Patriots", "Miami Dolphins"),
                Game(3, 1, 2024, 2, "KC", "NE", "Kansas City Chiefs", "New England Patriots"),
                Game(4, 2, 2025, 1, "DEN", "LV", "Denver Broncos", "Las Vegas Raiders"),
                Game(5, 2, 2025, 2, "BUF", "NYJ", "Buffalo Bills", "New York Jets")
            };

            var repo = Mocker.GetMock<INflMonitoringRuleRepository>();
            repo.Setup(r => r.All()).Returns(() => _rules.ToList());
            repo.Setup(r => r.Insert(It.IsAny<NflMonitoringRule>())).Returns<NflMonitoringRule>(rule =>
            {
                rule.Id = _rules.Count == 0 ? 1 : _rules.Max(x => x.Id) + 1;
                _rules.Add(rule);
                return rule;
            });
            repo.Setup(r => r.Delete(It.IsAny<int>())).Callback<int>(id => _rules.RemoveAll(x => x.Id == id));

            var series = Mocker.GetMock<ISeriesService>();
            series.Setup(s => s.GetAllSeries()).Returns(() => _seasons);
            series.Setup(s => s.GetSeries(It.IsAny<int>())).Returns<int>(id => _seasons.Single(s => s.Id == id));

            var episodes = Mocker.GetMock<IEpisodeService>();
            episodes.Setup(e => e.GetEpisodeBySeries(It.IsAny<int>())).Returns<int>(id => _games.Where(g => g.SeriesId == id).ToList());
            episodes.Setup(e => e.GetEpisodes(It.IsAny<IEnumerable<int>>())).Returns<IEnumerable<int>>(ids => _games.Where(g => ids.Contains(g.Id)).ToList());
        }

        private static Series Season(int id, int year) => new Series
        {
            Id = id,
            TvdbId = -year,
            Seasons = new List<Season> { new Season { SeasonNumber = 1 }, new Season { SeasonNumber = 2 }, new Season { SeasonNumber = 90 } }
        };

        private static Episode Game(int id, int seriesId, int year, int week, string away, string home, string awayName, string homeName) => new Episode
        {
            Id = id,
            SeriesId = seriesId,
            SeasonNumber = week,
            EpisodeNumber = id,
            Title = $"{awayName} at {homeName}",
            NflMetaGameKey = $"game-reg-{id}",
            NflMetaFilename = $"NFL {year}/Season {week:00}/NFL {year} - S{week:00}E{id:00} - {year}-09-0{week} - {away} at {home}.mkv"
        };

        private List<int> Monitored() => _games.Where(g => g.Monitored).Select(g => g.Id).OrderBy(i => i).ToList();

        [Test]
        public void season_rule_monitors_every_game_in_that_year_only()
        {
            Subject.Add(new NflMonitoringRule { Kind = NflMonitoringRuleKind.Games, FromYear = 2024, ToYear = 2024 });

            Monitored().Should().Equal(1, 2, 3);
            _seasons[0].Monitored.Should().BeTrue();
            _seasons[1].Monitored.Should().BeFalse();
        }

        [Test]
        public void team_rule_matches_home_and_away_games_across_open_ended_years()
        {
            Subject.Add(new NflMonitoringRule { Kind = NflMonitoringRuleKind.Games, FromYear = 2024, Team = "lv" });

            Monitored().Should().Equal(1, 4);
        }

        [Test]
        public void games_added_by_a_later_sync_follow_saved_rules()
        {
            Subject.Add(new NflMonitoringRule { Kind = NflMonitoringRuleKind.Games, FromYear = 2024, ToYear = 2024, Team = "KC" });
            var playoff = Game(6, 1, 2024, 90, "KC", "BUF", "Kansas City Chiefs", "Buffalo Bills");
            _games.Add(playoff);

            Subject.Handle(new EpisodeInfoRefreshedEvent(_seasons[0], new List<Episode> { playoff }, new List<Episode>(), new List<Episode>()));

            playoff.Monitored.Should().BeTrue();
            _seasons[0].Seasons.Single(w => w.SeasonNumber == 90).Monitored.Should().BeTrue();
        }

        [Test]
        public void turning_off_a_covered_game_excludes_it_and_turning_on_restores_it()
        {
            Subject.Add(new NflMonitoringRule { Kind = NflMonitoringRuleKind.Games, FromYear = 2024, ToYear = 2024 });

            Subject.SetGames(new[] { 2 }, false);
            Monitored().Should().Equal(1, 3);
            _rules.Should().Contain(r => r.Kind == NflMonitoringRuleKind.Exclude && r.GameKey == "game-reg-2");

            Subject.SetGames(new[] { 2 }, true);
            Monitored().Should().Equal(1, 2, 3);
            _rules.Should().NotContain(r => r.Kind == NflMonitoringRuleKind.Exclude);
            _rules.Should().NotContain(r => r.Kind == NflMonitoringRuleKind.Game);
        }

        [Test]
        public void removing_a_broad_rule_keeps_games_selected_individually()
        {
            Subject.SetGames(new[] { 5 }, true);
            var season = Subject.Add(new NflMonitoringRule { Kind = NflMonitoringRuleKind.Games, FromYear = 2025, ToYear = 2025 });
            Monitored().Should().Equal(4, 5);

            Subject.Remove(season.Id);

            Monitored().Should().Equal(5);
        }

        [Test]
        public void turning_off_a_week_leaves_other_weeks_and_seasons_alone()
        {
            Subject.Add(new NflMonitoringRule { Kind = NflMonitoringRuleKind.Games, FromYear = 2024, Team = "NE" });
            Subject.Add(new NflMonitoringRule { Kind = NflMonitoringRuleKind.Games, FromYear = 2024, ToYear = 2024 });

            Subject.SetScope(2024, 1, null, false);

            Monitored().Should().Equal(3);
            _seasons[0].Seasons.Single(w => w.SeasonNumber == 1).Monitored.Should().BeFalse();
            _seasons[0].Seasons.Single(w => w.SeasonNumber == 2).Monitored.Should().BeTrue();
        }

        [Test]
        public void turning_on_a_week_monitors_only_that_week()
        {
            Subject.SetScope(2025, 2, null, true);

            Monitored().Should().Equal(5);
        }

        [Test]
        public void newly_monitored_missing_games_queue_only_the_bounded_backlog()
        {
            // Regression: saving "All games 2026" pushed MissingEpisodeSearchCommand,
            // which grabbed 29 releases in one minute.
            Subject.Add(new NflMonitoringRule { Kind = NflMonitoringRuleKind.Games, FromYear = 2025, ToYear = 2025 });

            Mocker.GetMock<IManageCommandQueue>()
                  .Verify(q => q.Push(It.IsAny<SearchNflBacklogCommand>(), It.IsAny<CommandPriority>(), It.IsAny<CommandTrigger>()), Times.Once());
            Mocker.GetMock<IManageCommandQueue>()
                  .Verify(q => q.Push(It.IsAny<MissingEpisodeSearchCommand>(), It.IsAny<CommandPriority>(), It.IsAny<CommandTrigger>()), Times.Never());
            Mocker.GetMock<IManageCommandQueue>()
                  .Verify(q => q.Push(It.IsAny<EpisodeSearchCommand>(), It.IsAny<CommandPriority>(), It.IsAny<CommandTrigger>()), Times.Never());
        }

        private void DeleteFileOf(int gameId, DeleteMediaFileReason reason)
        {
            var file = new EpisodeFile { Id = 50, Episodes = new List<Episode> { _games.Single(g => g.Id == gameId) } };
            Subject.Handle(new EpisodeFileDeletedEvent(file, reason));
        }

        [Test]
        public void deleting_a_game_with_unmonitor_deleted_on_keeps_it_off_after_refresh()
        {
            Mocker.GetMock<IConfigService>().SetupGet(c => c.AutoUnmonitorPreviouslyDownloadedEpisodes).Returns(true);
            Subject.Add(new NflMonitoringRule { Kind = NflMonitoringRuleKind.Games, FromYear = 2024, ToYear = 2024 });

            DeleteFileOf(2, DeleteMediaFileReason.Manual);
            Subject.ApplyAll();

            Monitored().Should().Equal(1, 3);
            _rules.Should().Contain(r => r.Kind == NflMonitoringRuleKind.Exclude && r.GameKey == "game-reg-2");
        }

        [TestCase(DeleteMediaFileReason.Upgrade)]
        [TestCase(DeleteMediaFileReason.MissingFromDisk)]
        public void upgrades_and_missing_files_do_not_turn_games_off(DeleteMediaFileReason reason)
        {
            Mocker.GetMock<IConfigService>().SetupGet(c => c.AutoUnmonitorPreviouslyDownloadedEpisodes).Returns(true);
            Subject.Add(new NflMonitoringRule { Kind = NflMonitoringRuleKind.Games, FromYear = 2024, ToYear = 2024 });

            DeleteFileOf(2, reason);

            Monitored().Should().Equal(1, 2, 3);
        }

        [Test]
        public void deleting_a_game_with_unmonitor_deleted_off_changes_nothing()
        {
            Subject.Add(new NflMonitoringRule { Kind = NflMonitoringRuleKind.Games, FromYear = 2024, ToYear = 2024 });

            DeleteFileOf(2, DeleteMediaFileReason.Manual);

            Monitored().Should().Equal(1, 2, 3);
        }

        [Test]
        public void duplicate_rules_are_not_saved_twice()
        {
            Subject.Add(new NflMonitoringRule { Kind = NflMonitoringRuleKind.Games, FromYear = 2024, ToYear = 2024, Team = "KC" });
            Subject.Add(new NflMonitoringRule { Kind = NflMonitoringRuleKind.Games, FromYear = 2024, ToYear = 2024, Team = "kc" });

            _rules.Should().HaveCount(1);
        }

        [Test]
        public void week_rules_must_name_a_single_season()
        {
            Assert.Throws<System.ArgumentException>(() => Subject.Add(new NflMonitoringRule { Kind = NflMonitoringRuleKind.Games, FromYear = 2024, Week = 1 }));
        }
    }
}
