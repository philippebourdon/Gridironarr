using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using Microsoft.AspNetCore.Mvc;
using Moq;
using NUnit.Framework;
using NzbDrone.Common.Disk;
using NzbDrone.Common.EnvironmentInfo;
using NzbDrone.Core.Configuration;
using NzbDrone.Core.Profiles.Qualities;
using NzbDrone.Core.RootFolders;
using NzbDrone.Core.Tv;
using NzbDrone.Test.Common;
using Sonarr.Api.V3.NflMeta;

namespace NzbDrone.Api.Test.v3.NflMeta
{
    [TestFixture]
    [NonParallelizable]
    public class NflMetaControllerFixture : TestBase<NflMetaController>
    {
        private readonly NflLibrarySelection _selection = new NflLibrarySelection { RootFolderId = 2, QualityProfileId = 7 };
        private string _catalogPath;
        private string _originalKeyFile;
        private string _originalCatalog;
        private string _root;

        [SetUp]
        public void Setup()
        {
            _originalKeyFile = Environment.GetEnvironmentVariable("GRIDIRONARR_API_KEY_FILE");
            _originalCatalog = Environment.GetEnvironmentVariable("GRIDIRONARR_CATALOG_FILE");
            _catalogPath = Path.Combine(TempFolder, "catalog.json");
            File.WriteAllText(_catalogPath, @"{
  ""games"": [
    { ""key"": ""game-reg-1"", ""year"": 2025, ""title"": ""Away One at Home One"", ""date"": ""2025-09-01"", ""filename"": ""NFL 2025/Season 01/NFL 2025 - S01E01 - 2025-09-01 - AW1 at HM1.mkv"" },
    { ""key"": ""game-reg-2"", ""year"": 2026, ""title"": ""Away Two at Home Two"", ""date"": ""2026-09-01"", ""filename"": ""NFL 2026/Season 01/NFL 2026 - S01E01 - 2026-09-01 - AW2 at HM2.mkv"" }
  ]
}");

            Environment.SetEnvironmentVariable("GRIDIRONARR_API_KEY_FILE", null);
            Environment.SetEnvironmentVariable("GRIDIRONARR_CATALOG_FILE", _catalogPath);
            _root = Directory.CreateDirectory(Path.Combine(TempFolder, "library")).FullName;
            var appData = Directory.CreateDirectory(Path.Combine(TempFolder, "config")).FullName;
            Mocker.GetMock<IAppFolderInfo>().SetupGet(service => service.AppDataFolder).Returns(appData);
            Mocker.GetMock<IDiskProvider>().Setup(d => d.FolderExists(It.IsAny<string>())).Returns<string>(Directory.Exists);
            Mocker.GetMock<IConfigService>().SetupProperty(c => c.NflLibrary);
            Mocker.GetMock<ISeriesService>().Setup(service => service.GetAllSeries()).Returns(new List<Series>());
            Mocker.GetMock<IRootFolderService>().Setup(service => service.All()).Returns(new List<RootFolder>
            {
                new RootFolder { Id = 1, Path = appData },
                new RootFolder { Id = 2, Path = _root }
            });
            Mocker.GetMock<IQualityProfileService>().Setup(service => service.All()).Returns(new List<QualityProfile> { new QualityProfile { Id = 7 } });
            Mocker.GetMock<IAddSeriesService>()
                .Setup(service => service.AddSeries(It.IsAny<List<Series>>(), true))
                .Returns((List<Series> series, bool _) => series);
        }

        [TearDown]
        public void TearDown()
        {
            Environment.SetEnvironmentVariable("GRIDIRONARR_CATALOG_FILE", _originalCatalog);
            Environment.SetEnvironmentVariable("GRIDIRONARR_API_KEY_FILE", _originalKeyFile);
        }

        [Test]
        public void should_populate_unmonitored_seasons_only_in_the_confirmed_root()
        {
            var result = Subject.SyncSeasons(_selection);

            Assert.That(result, Is.TypeOf<OkObjectResult>());
            Mocker.GetMock<IAddSeriesService>().Verify(service => service.AddSeries(
                It.Is<List<Series>>(series => series.Select(item => item.TvdbId).OrderBy(id => id).SequenceEqual(new[] { -2026, -2025 }) &&
                                              series.All(item => item.QualityProfileId == 7 && item.AddOptions.Monitor == MonitorTypes.None) &&
                                              series.All(item => item.RootFolderPath == Path.Combine(TempFolder, "library"))),
                true), Times.Once);
            Mocker.GetMock<IRootFolderService>().Verify(service => service.Add(It.IsAny<RootFolder>()), Times.Never);
        }

        [Test]
        public void should_require_confirmation_and_reject_appdata_or_unknown_profile()
        {
            Assert.That(Subject.SyncSeasons(), Is.TypeOf<BadRequestObjectResult>());
            Assert.That(Subject.SyncSeasons(new NflLibrarySelection { RootFolderId = 1, QualityProfileId = 7 }), Is.TypeOf<BadRequestObjectResult>());
            Assert.That(Subject.SyncSeasons(new NflLibrarySelection { RootFolderId = 2, QualityProfileId = 9 }), Is.TypeOf<BadRequestObjectResult>());
            Mocker.GetMock<IRootFolderService>().Setup(service => service.All()).Returns(new List<RootFolder>());
            Assert.That(Subject.SyncSeasons(_selection), Is.TypeOf<BadRequestObjectResult>());
            Mocker.GetMock<IAddSeriesService>().VerifyNoOtherCalls();
        }

        [Test]
        public void should_not_assume_the_only_root_is_the_library()
        {
            Mocker.GetMock<IRootFolderService>().Setup(service => service.All()).Returns(new List<RootFolder>
            {
                new RootFolder { Id = 2, Path = _root }
            });
            Assert.That(Subject.SyncSeasons(), Is.TypeOf<BadRequestObjectResult>());
            Assert.That(File.Exists(Path.Combine(_root, ".gridironarr-root")), Is.False);
            Mocker.GetMock<IAddSeriesService>().VerifyNoOtherCalls();
        }

        [Test]
        public void should_reject_a_missing_or_replaced_mount_and_recover_when_restored()
        {
            Assert.That(Subject.SyncSeasons(_selection), Is.TypeOf<OkObjectResult>());
            Directory.Move(_root, _root + "-offline");
            Assert.That(Subject.SyncSeasons(), Is.TypeOf<BadRequestObjectResult>());
            Assert.That(Directory.Exists(_root), Is.False);
            Directory.CreateDirectory(_root);
            Assert.That(Subject.SyncSeasons(), Is.TypeOf<BadRequestObjectResult>());
            Directory.Delete(_root);
            Directory.Move(_root + "-offline", _root);
            Assert.That(Subject.SyncSeasons(), Is.TypeOf<OkObjectResult>());
        }

        [Test]
        public void should_only_add_catalogue_seasons_that_are_missing()
        {
            Mocker.GetMock<ISeriesService>().Setup(service => service.GetAllSeries()).Returns(new List<Series>
            {
                new Series { TvdbId = -2025, RootFolderPath = TempFolder }
            });

            Subject.SyncSeasons(_selection);

            Mocker.GetMock<IAddSeriesService>().Verify(service => service.AddSeries(
                It.Is<List<Series>>(series => series.Count == 1 && series[0].TvdbId == -2026),
                true), Times.Once);
        }
    }
}
