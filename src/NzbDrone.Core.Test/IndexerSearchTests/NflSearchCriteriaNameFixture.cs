using System.Collections.Generic;
using FluentAssertions;
using NUnit.Framework;
using NzbDrone.Core.IndexerSearch.Definitions;
using NzbDrone.Core.Test.Framework;
using NzbDrone.Core.Tv;

namespace NzbDrone.Core.Test.IndexerSearchTests
{
    [TestFixture]
    public class NflSearchCriteriaNameFixture : CoreTest
    {
        private static SpecialEpisodeSearchCriteria Criteria(params Episode[] games)
        {
            return new SpecialEpisodeSearchCriteria
            {
                Series = new Series { Title = "NFL 2026" },
                Episodes = new List<Episode>(games),
                EpisodeQueryTitles = new[] { "NFL 2026 Packers Bears" }
            };
        }

        [Test]
        public void single_game_search_is_logged_by_matchup_not_as_specials()
        {
            Criteria(new Episode { SeasonNumber = 16, Title = "Green Bay Packers at Chicago Bears" })
                .ToString().Should().Be("[NFL 2026] Green Bay Packers at Chicago Bears");
        }

        [Test]
        public void week_search_is_logged_by_week()
        {
            Criteria(new Episode { SeasonNumber = 16, Title = "A" }, new Episode { SeasonNumber = 16, Title = "B" })
                .ToString().Should().Be("[NFL 2026] Week 16 (2 games)");
        }
    }
}
