using System;
using System.Collections.Generic;
using Moq;
using Newtonsoft.Json.Linq;
using NLog;
using NUnit.Framework;
using NzbDrone.Common.Cache;
using NzbDrone.Core.MetadataSource.NflMeta;
using NzbDrone.Core.Notifications.Plex;
using NzbDrone.Core.Notifications.Plex.Server;
using NzbDrone.Core.RootFolders;
using NzbDrone.Core.Tv;

namespace NzbDrone.Core.Test.MetadataSource.NflMeta
{
    [TestFixture]
    public class NflScheduleFixture
    {
        private static readonly DateTime Now = new DateTime(2026, 9, 10, 4, 0, 0, DateTimeKind.Utc);

        private static Episode Game() => new Episode { NflMetaGameKey = "game-reg-22773", AirDate = "2026-09-09" };

        private static JObject Row() => new JObject
        {
            ["gameDate"] = "2026-09-09",
            ["id"] = 22773,
            ["kickoffAt"] = "2026-09-09T20:20:00-04:00",
            ["awayScore"] = 0,
            ["homeScore"] = 13
        };

        [TestCase("pre", false, "Scheduled", false)]
        [TestCase("in", false, "4th", false)]
        [TestCase("post", false, "Final", false)]
        [TestCase("post", true, "Postponed", false)]
        [TestCase("post", true, "Canceled", false)]
        [TestCase("post", true, "Final/OT", true)]
        public void waits_for_completion(string phase, bool completed, string detail, bool allowed)
        {
            var game = Game();
            var live = new JObject
            {
                ["kickoff_at"] = "2026-09-10T00:20:00Z",
                ["phase"] = phase,
                ["completed"] = completed,
                ["status_detail"] = detail
            };
            NflSchedule.Apply(game, Row(), live, Now);
            Assert.That(game.AirDateUtc, Is.EqualTo(Now.AddMinutes(-220)));
            Assert.That(game.AirDate, Is.EqualTo("2026-09-09"));
            Assert.That(NflSchedule.CanGrab(game, Now), Is.EqualTo(allowed));
            Assert.That(NflSchedule.CanGrab(game, Now.AddHours(-5)), Is.False);
        }

        [Test]
        public void archived_scores_require_both_teams_and_a_matching_date()
        {
            var game = Game();
            var row = Row();
            NflSchedule.Apply(game, row, null, Now);
            Assert.That(NflSchedule.CanGrab(game, Now), Is.False);
            var later = Now.AddDays(5);
            NflSchedule.Apply(game, row, null, later);
            Assert.That(NflSchedule.CanGrab(game, later), Is.True);
            row["awayScore"] = null;
            row["kickoffAt"] = "2026-09-09T12:00:00";
            NflSchedule.Apply(game, row, null, later);
            Assert.That(game.NflKickoffUtc, Is.Null);
            Assert.That(NflSchedule.CanGrab(game, later), Is.False);
            row["awayScore"] = 3;
            row["gameDate"] = "2026-09-12";
            NflSchedule.Apply(game, row, null, later);
            Assert.That(NflSchedule.CanGrab(game, later), Is.False);
            Assert.That(NflSchedule.Key(new JObject { ["isPlayoff"] = true, ["playoffGameId"] = 1894, ["id"] = 22599 }), Is.EqualTo("game-post-1894"));
        }

        [Test]
        public void plex_targets_only_the_mapped_nfl_folder()
        {
            var proxy = new Mock<IPlexServerProxy>();
            var roots = new Mock<IRootFolderService>();
            var settings = new PlexServerSettings { Host = "localhost", MapFrom = "/nfl-library", MapTo = "/tv/NFL" };
            var series = new Series { TvdbId = -2026, Path = "/nfl-library/NFL 2026" };
            roots.Setup(x => x.GetBestRootFolderPath(series.Path)).Returns("/nfl-library");
            proxy.Setup(x => x.Version(settings)).Returns("1.41.0.1234-test");
            proxy.Setup(x => x.GetTvSections(settings)).Returns(new List<PlexSection>
            {
                new PlexSection { Id = 4, Locations = { new PlexSectionLocation { Path = "/tv/Main" } } },
                new PlexSection { Id = 56, Locations = { new PlexSectionLocation { Path = "/tv/NFL" } } }
            });
            var service = new PlexServerService(new CacheManager(), proxy.Object, roots.Object, null, null, LogManager.GetCurrentClassLogger());
            service.UpdateLibrary(series, settings);
            proxy.Verify(x => x.Update(56, "/tv/NFL/NFL 2026", settings), Times.Once());
            settings.MapTo = "/tv/Missing";
            Assert.Throws<PlexException>(() => service.UpdateLibrary(series, settings));
            proxy.Verify(x => x.Update(It.IsAny<int>(), It.IsAny<string>(), settings), Times.Once());
        }
    }
}
