using System.Collections.Generic;
using System.Linq;
using Moq;
using NUnit.Framework;
using NzbDrone.Core.Test.Framework;
using NzbDrone.Core.Tv;

namespace NzbDrone.Core.Test.TvTests
{
    [TestFixture]
    public class NflMetaSingleGameRefreshFixture : CoreTest<RefreshEpisodeService>
    {
        [Test]
        public void initial_refresh_and_later_discovered_games_must_not_expand_selection()
        {
            var series = new Series
            {
                Id = 1, TvdbId = -1968,
                Seasons = new List<Season> { new Season { SeasonNumber = 1, Monitored = false } },
                AddOptions = new AddSeriesOptions { NflMetaGameKey = "game-reg-selected" }
            };
            var remote = new List<Episode>
            {
                new Episode { SeasonNumber = 1, EpisodeNumber = 1, NflMetaGameKey = "game-reg-selected" },
                new Episode { SeasonNumber = 1, EpisodeNumber = 2, NflMetaGameKey = "game-reg-other" }
            };
            var saved = new List<Episode>();
            Mocker.GetMock<IEpisodeService>().Setup(s => s.GetEpisodeBySeries(1)).Returns(() => saved.ToList());
            Mocker.GetMock<IEpisodeService>().Setup(s => s.InsertMany(It.IsAny<List<Episode>>()))
                .Callback<List<Episode>>(games => saved.AddRange(games));
            Subject.RefreshEpisodeInfo(series, remote);
            Assert.That(saved.Where(e => e.Monitored).Select(e => e.NflMetaGameKey), Is.EqualTo(new[] { "game-reg-selected" }));

            series.AddOptions = null;
            remote.Add(new Episode { SeasonNumber = 1, EpisodeNumber = 3, NflMetaGameKey = "game-reg-new" });
            Subject.RefreshEpisodeInfo(series, remote);
            Assert.That(saved.Count, Is.EqualTo(3));
            Assert.That(saved.Where(e => e.Monitored).Select(e => e.NflMetaGameKey), Is.EqualTo(new[] { "game-reg-selected" }));
        }
    }
}
