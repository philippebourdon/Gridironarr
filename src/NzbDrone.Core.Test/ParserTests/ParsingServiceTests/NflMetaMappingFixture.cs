using System.Collections.Generic;
using NUnit.Framework;
using NzbDrone.Core.IndexerSearch.Definitions;
using NzbDrone.Core.Parser;
using NzbDrone.Core.Parser.Model;
using NzbDrone.Core.Test.Framework;
using NzbDrone.Core.Tv;

namespace NzbDrone.Core.Test.ParserTests.ParsingServiceTests
{
    [TestFixture]
    public class NflMetaMappingFixture : CoreTest<ParsingService>
    {
        [TestCase(1, 3, true)]
        [TestCase(1, 8, true)]
        [TestCase(1, 9, false)]
        [TestCase(2, 3, false)]
        public void requested_flag_follows_games_in_the_search(int week, int slot, bool requested)
        {
            var search = new SpecialEpisodeSearchCriteria
            {
                Series = new Series { Id = 10, TvdbId = -2026 },
                Episodes = new List<Episode>
                {
                    new Episode { Id = 101, SeasonNumber = 1, EpisodeNumber = 3, NflMetaGameKey = "game-reg-22775" },
                    new Episode { Id = 102, SeasonNumber = 1, EpisodeNumber = 8, NflMetaGameKey = "game-reg-22776" }
                }
            };
            var parsed = new ParsedEpisodeInfo { SeasonNumber = week, EpisodeNumbers = new[] { slot } };
            var result = Subject.Map(parsed, 0, 0, null, search);

            Assert.That(result.EpisodeRequested, Is.EqualTo(requested));
            Assert.That(result.Episodes.Count, Is.EqualTo(requested ? 1 : 0));
            if (requested)
            {
                Assert.That(result.Episodes[0].NflMetaGameKey, Is.EqualTo(slot == 3 ? "game-reg-22775" : "game-reg-22776"));
            }
        }

        [Test]
        public void requested_flag_is_set_for_a_single_game_search()
        {
            var game = new Episode { Id = 101, SeasonNumber = 90, EpisodeNumber = 1, NflMetaGameKey = "game-post-123" };
            var search = new SpecialEpisodeSearchCriteria
            {
                Series = new Series { Id = 10, TvdbId = -2025 },
                Episodes = new List<Episode> { game }
            };
            var parsed = new ParsedEpisodeInfo { SeasonNumber = 90, EpisodeNumbers = new[] { 1 } };
            var result = Subject.Map(parsed, 0, 0, null, search);

            Assert.That(result.EpisodeRequested, Is.True);
            Assert.That(result.Episodes, Is.EquivalentTo(new[] { game }));
        }
    }
}
