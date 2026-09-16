using System;
using System.Collections.Generic;
using Moq;
using NUnit.Framework;
using NzbDrone.Common.Disk;
using NzbDrone.Core.HealthCheck;
using NzbDrone.Core.HealthCheck.Checks;
using NzbDrone.Core.Test.Framework;
using NzbDrone.Core.Tv;

namespace NzbDrone.Core.Test.HealthCheck.Checks
{
    [TestFixture]
    [NonParallelizable]
    public class MountCheckFixture : CoreTest<MountCheck>
    {
        private string _originalRoot;

        [SetUp]
        public void Setup()
        {
            _originalRoot = Environment.GetEnvironmentVariable("GRIDIRONARR_READ_ONLY_LIBRARY");
            Environment.SetEnvironmentVariable("GRIDIRONARR_READ_ONLY_LIBRARY", "/nfl-library");
            var mount = new Mock<IMount>();
            mount.SetupGet(m => m.MountOptions).Returns(new MountOptions(new Dictionary<string, string> { { "ro", "" } }));
            mount.SetupGet(m => m.RootDirectory).Returns("/");
            mount.SetupGet(m => m.Name).Returns("fixture");
            Mocker.GetMock<IDiskProvider>().Setup(d => d.GetMount(It.IsAny<string>())).Returns(mount.Object);
        }

        [TearDown]
        public void Cleanup()
        {
            Environment.SetEnvironmentVariable("GRIDIRONARR_READ_ONLY_LIBRARY", _originalRoot);
        }

        [TestCase("/nfl-library/NFL 2026", HealthCheckResult.Notice)]
        [TestCase("/nfl-library-other/NFL 2026", HealthCheckResult.Error)]
        [TestCase("/library/NFL 2026", HealthCheckResult.Error)]
        [TestCase("/nfl-library/../library/NFL 2026", HealthCheckResult.Error)]
        public void only_designated_browse_root_should_be_informational(string path, HealthCheckResult expected)
        {
            Mocker.GetMock<ISeriesService>().Setup(s => s.GetAllSeriesPaths()).Returns(new Dictionary<int, string> { { 1, path } });
            Assert.That(Subject.Check().Type, Is.EqualTo(expected));
        }

        [Test]
        public void shared_mount_should_not_hide_an_unexpected_readonly_destination()
        {
            Mocker.GetMock<ISeriesService>().Setup(s => s.GetAllSeriesPaths()).Returns(new Dictionary<int, string> { { 1, "/nfl-library/NFL 2025" }, { 2, "/library/NFL 2026" } });
            Assert.That(Subject.Check().Type, Is.EqualTo(HealthCheckResult.Error));
        }

        [Test]
        public void missing_designation_should_remain_error()
        {
            Environment.SetEnvironmentVariable("GRIDIRONARR_READ_ONLY_LIBRARY", null);
            Mocker.GetMock<ISeriesService>().Setup(s => s.GetAllSeriesPaths()).Returns(new Dictionary<int, string> { { 1, "/nfl-library/NFL 2025" } });
            Assert.That(Subject.Check().Type, Is.EqualTo(HealthCheckResult.Error));
        }
    }
}
