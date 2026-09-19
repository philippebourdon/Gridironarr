using System.Linq;
using Dapper;
using FluentAssertions;
using NUnit.Framework;
using NzbDrone.Core.Datastore.Migration;
using NzbDrone.Core.Test.Framework;

namespace NzbDrone.Core.Test.Datastore.Migration
{
    [TestFixture]
    public class repair_invalid_series_quality_profilesFixture : MigrationTest<repair_invalid_series_quality_profiles>
    {
        [Test]
        public void should_repair_only_series_with_missing_quality_profiles()
        {
            var db = WithDapperMigrationTestDb(c =>
            {
                c.Insert.IntoTable("QualityProfiles").Row(new
                {
                    Id = 7,
                    Name = "Fallback",
                    Cutoff = 0,
                    Items = "[]"
                });

                c.Insert.IntoTable("QualityProfiles").Row(new
                {
                    Id = 8,
                    Name = "Existing",
                    Cutoff = 0,
                    Items = "[]"
                });

                c.Insert.IntoTable("Series").Row(SeriesRow(1, 0));
                c.Insert.IntoTable("Series").Row(SeriesRow(2, 8));
            });

            var series = db.Query<Series219>("SELECT \"TvdbId\", \"QualityProfileId\" FROM \"Series\" ORDER BY \"TvdbId\"").ToList();

            series.Should().HaveCount(2);
            series[0].QualityProfileId.Should().Be(7);
            series[1].QualityProfileId.Should().Be(8);
        }

        private static object SeriesRow(int tvdbId, int qualityProfileId)
        {
            return new
            {
                TvdbId = tvdbId,
                TvRageId = tvdbId,
                ImdbId = $"tt{tvdbId}",
                Title = $"Series {tvdbId}",
                TitleSlug = $"series-{tvdbId}",
                CleanTitle = $"series{tvdbId}",
                Status = 1,
                Images = "[]",
                Path = $"/series/{tvdbId}",
                Monitored = false,
                QualityProfileId = qualityProfileId,
                SeasonFolder = true,
                Runtime = 0,
                SeriesType = 0,
                UseSceneNumbering = false,
                TvMazeId = 0,
                OriginalLanguage = 1
            };
        }
    }

    public class Series219
    {
        public int TvdbId { get; set; }
        public int QualityProfileId { get; set; }
    }
}
