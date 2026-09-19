using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using Microsoft.AspNetCore.Mvc;
using Moq;
using NUnit.Framework;
using NzbDrone.Common.EnvironmentInfo;
using NzbDrone.Core.Profiles.Qualities;
using NzbDrone.Core.RootFolders;
using NzbDrone.Core.Tv;
using NzbDrone.Test.Common;
using Sonarr.Api.V3.NflMeta;

namespace NzbDrone.Api.Test.v3.NflMeta
{
    [TestFixture]
    public class NflMetaControllerFixture : TestBase<NflMetaController>
    {
        private string _catalogPath;

        [SetUp]
        public void Setup()
        {
            _catalogPath = Path.Combine(TempFolder, "catalog.json");
            File.WriteAllText(_catalogPath, @"{
  ""games"": [
    { ""key"": ""game-reg-1"", ""year"": 2025, ""title"": ""Away One at Home One"", ""date"": ""2025-09-01"", ""filename"": ""NFL 2025/Season 01/NFL 2025 - S01E01 - 2025-09-01 - AW1 at HM1.mkv"" },
    { ""key"": ""game-reg-2"", ""year"": 2026, ""title"": ""Away Two at Home Two"", ""date"": ""2026-09-01"", ""filename"": ""NFL 2026/Season 01/NFL 2026 - S01E01 - 2026-09-01 - AW2 at HM2.mkv"" }
  ]
}");

            Environment.SetEnvironmentVariable("GRIDIRONARR_API_KEY_FILE", null);
            Environment.SetEnvironmentVariable("GRIDIRONARR_CATALOG_FILE", _catalogPath);
            Mocker.GetMock<IAppFolderInfo>().SetupGet(service => service.AppDataFolder).Returns(TempFolder);
            Mocker.GetMock<ISeriesService>().Setup(service => service.GetAllSeries()).Returns(new List<Series>());
            Mocker.GetMock<IRootFolderService>().Setup(service => service.All()).Returns(new List<RootFolder>());
            Mocker.GetMock<IQualityProfileService>().Setup(service => service.All()).Returns(new List<QualityProfile> { new QualityProfile { Id = 7 } });
            Mocker.GetMock<IAddSeriesService>()
                .Setup(service => service.AddSeries(It.IsAny<List<Series>>(), true))
                .Returns((List<Series> series, bool _) => series);
        }

        [TearDown]
        public void TearDown()
        {
            Environment.SetEnvironmentVariable("GRIDIRONARR_CATALOG_FILE", null);
        }

        [Test]
        public void should_populate_every_catalogue_season_unmonitored_and_create_a_local_root()
        {
            var result = Subject.SyncSeasons();

            Assert.That(result, Is.TypeOf<OkObjectResult>());
            Mocker.GetMock<IAddSeriesService>().Verify(service => service.AddSeries(
                It.Is<List<Series>>(series => series.Select(item => item.TvdbId).OrderBy(id => id).SequenceEqual(new[] { -2026, -2025 }) &&
                                              series.All(item => item.QualityProfileId == 7 && item.AddOptions.Monitor == MonitorTypes.None) &&
                                              series.All(item => item.RootFolderPath == Path.Combine(TempFolder, "library"))),
                true), Times.Once);
            Mocker.GetMock<IRootFolderService>().Verify(service => service.Add(
                It.Is<RootFolder>(folder => folder.Path == Path.Combine(TempFolder, "library"))), Times.Once);
        }

        [Test]
        public void should_only_add_catalogue_seasons_that_are_missing()
        {
            Mocker.GetMock<ISeriesService>().Setup(service => service.GetAllSeries()).Returns(new List<Series>
            {
                new Series { TvdbId = -2025, RootFolderPath = TempFolder }
            });

            Subject.SyncSeasons();

            Mocker.GetMock<IAddSeriesService>().Verify(service => service.AddSeries(
                It.Is<List<Series>>(series => series.Count == 1 && series[0].TvdbId == -2026),
                true), Times.Once);
        }
    }
}
