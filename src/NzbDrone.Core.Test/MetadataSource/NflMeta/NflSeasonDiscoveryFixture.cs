using System;
using System.Collections.Generic;
using System.IO;
using Moq;
using NUnit.Framework;
using NzbDrone.Common.EnvironmentInfo;
using NzbDrone.Core.Configuration;
using NzbDrone.Core.MetadataSource.NflMeta;
using NzbDrone.Core.Profiles.Qualities;
using NzbDrone.Core.RootFolders;
using NzbDrone.Core.Tv;
using NzbDrone.Test.Common;

namespace NzbDrone.Core.Test.MetadataSource.NflMeta
{
    [TestFixture]
    public class NflSeasonDiscoveryFixture : TestBase<NflSeasonDiscovery>
    {
        private string _root;
        private List<int> _existing;

        [SetUp]
        public void Setup()
        {
            _root = Directory.CreateTempSubdirectory().FullName;
            _existing = new List<int> { -2025 };
            Mocker.GetMock<ISeriesService>().Setup(x => x.AllSeriesTvdbIds()).Returns(_existing);
            Mocker.GetMock<IRootFolderService>().Setup(x => x.All()).Returns(new List<RootFolder> { new RootFolder { Path = _root } });
            Mocker.GetMock<IQualityProfileService>().Setup(x => x.All()).Returns(new List<QualityProfile> { new QualityProfile { Id = 5 } });
            Mocker.GetMock<IAppFolderInfo>().SetupGet(x => x.AppDataFolder).Returns(Path.Combine(_root, "config"));
            var config = Mocker.GetMock<IConfigService>();
            config.SetupProperty(x => x.NflLibrary);
            new NflLibrary { Root = _root, QualityProfileId = 5 }.Confirm(config.Object);
        }

        [TearDown]
        public void Cleanup()
        {
            Directory.Delete(_root, true);
        }

        [TestCase(1, 2026, true, true)]
        [TestCase(2, 2026, true, true)]
        [TestCase(3, 2027, false, false)]
        [TestCase(4, 2027, false, false)]
        [TestCase(5, 2027, true, false)]
        [TestCase(7, 2027, true, false)]
        [TestCase(8, 2027, true, true)]
        [TestCase(12, 2027, true, true)]
        public void probes_only_when_due(int month, int year, bool probe, bool active)
        {
            var now = new DateTime(2027, month, 1);
            var calls = new List<int>();
            Subject.Discover(now, false, season =>
            {
                calls.Add(season);
                return false;
            });
            Assert.That(calls, Is.EqualTo(probe ? new[] { year } : Array.Empty<int>()));
            Assert.That(NflSeasonDiscovery.InSeason(now), Is.EqualTo(active));
            Mocker.GetMock<IAddSeriesService>().Verify(x => x.AddSeries(It.IsAny<Series>()), Times.Never());
        }

        [Test]
        public void imports_once_without_monitoring_or_searching()
        {
            var today = new DateTime(2027, 5, 15);
            Mocker.GetMock<IAddSeriesService>().Setup(x => x.AddSeries(It.IsAny<Series>()))
                .Callback<Series>(s => _existing.Add(s.TvdbId));
            Subject.Discover(today, false, _ => true);
            Subject.Discover(today.AddDays(1), false, _ => throw new Exception("Already imported"));
            Mocker.GetMock<IAddSeriesService>().Verify(x => x.AddSeries(It.Is<Series>(s =>
                s.TvdbId == -2027 && s.RootFolderPath == _root && s.QualityProfileId == 5 && !s.Monitored &&
                s.MonitorNewItems == NewItemMonitorTypes.None && s.AddOptions.Monitor == MonitorTypes.None &&
                !s.AddOptions.SearchForMissingEpisodes && !s.AddOptions.SearchForCutoffUnmetEpisodes)), Times.Once());
        }

        [Test]
        public void manual_discovery_obeys_storage_verification_in_the_offseason()
        {
            var now = new DateTime(2027, 4, 15);
            var called = false;
            Subject.Discover(now, true, _ => called = true);
            Assert.That(called, Is.True);
            _existing.Clear();
            File.Delete(Path.Combine(_root, ".gridironarr-root"));
            Assert.Throws<IOException>(() => Subject.Discover(now, true, _ => throw new Exception("Unexpected request")));
        }
    }
}
