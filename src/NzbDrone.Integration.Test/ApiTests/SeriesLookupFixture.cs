using FluentAssertions;
using NUnit.Framework;

namespace NzbDrone.Integration.Test.ApiTests
{
    [TestFixture]
    public class SeriesLookupFixture : IntegrationTest
    {
        [TestCase("NFL 2024", "NFL 2024")]
        [TestCase("2023", "NFL 2023")]
        public void lookup_new_series_by_title(string term, string title)
        {
            var series = Series.Lookup(term);

            series.Should().NotBeEmpty();
            series.Should().Contain(c => c.Title == title);
        }

        [Test]
        public void lookup_new_series_by_season()
        {
            var series = Series.Lookup("NFL 2024");

            series.Should().NotBeEmpty();
            series.Should().Contain(c => c.Title == PrimarySeriesTitle);
        }
    }
}
