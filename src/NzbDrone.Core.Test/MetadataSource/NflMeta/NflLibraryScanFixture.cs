using System.Collections.Generic;
using System.IO;
using FluentAssertions;
using NUnit.Framework;
using NzbDrone.Core.MetadataSource.NflMeta;

namespace NzbDrone.Core.Test.MetadataSource.NflMeta
{
    [TestFixture]
    public class NflLibraryScanFixture
    {
        private string _root;

        [SetUp]
        public void SetUp()
        {
            _root = Path.Combine(Path.GetTempPath(), "gridironarr-scan-" + Path.GetRandomFileName());
            Directory.CreateDirectory(_root);
        }

        [TearDown]
        public void TearDown()
        {
            Directory.Delete(_root, true);
        }

        private void Touch(string relative)
        {
            var path = Path.Combine(_root, relative);
            Directory.CreateDirectory(Path.GetDirectoryName(path));
            File.WriteAllText(path, string.Empty);
        }

        private List<NflMount> MountedAtRoot(bool readOnly = false) => new List<NflMount> { new NflMount { Path = _root, ReadOnly = readOnly } };

        [Test]
        public void counts_recordings_in_gridironarr_layout()
        {
            Touch("NFL 2025/Season 14/NFL 2025 - S14E07 - 2025-12-07 - PIT at BAL.mkv");
            Touch("NFL 2025/Season 90/NFL 2025 - S90E01 - 2026-01-10 - LAR at CAR.mp4");
            Touch("NFL 2025/Season 14/NFL 2025 - S14E07 - 2025-12-07 - PIT at BAL.nfo");
            Directory.CreateDirectory(Path.Combine(_root, "NFL 2026"));

            var result = NflLibraryScan.Scan(_root, MountedAtRoot());

            result.Exists.Should().BeTrue();
            result.OnMountedVolume.Should().BeTrue();
            result.SeasonFolders.Should().Be(2);
            result.Recordings.Should().Be(2);
            result.OtherVideos.Should().Be(0);
        }

        [Test]
        public void reports_videos_with_other_names()
        {
            Touch("old/NFL.2025.12.07.Pittsburgh.Steelers.at.Baltimore.Ravens.720p.mkv");

            var result = NflLibraryScan.Scan(_root, MountedAtRoot());

            result.Recordings.Should().Be(0);
            result.OtherVideos.Should().Be(1);
            result.OtherExamples.Should().Equal("NFL.2025.12.07.Pittsburgh.Steelers.at.Baltimore.Ravens.720p.mkv");
            result.OtherInSeasonFolders.Should().Be(0);
        }

        [Test]
        public void counts_misnamed_videos_inside_season_folders()
        {
            Touch("NFL 2025/Season 14/Steelers vs Ravens 2025-12-07.mkv");
            Touch("NFL 2025/PIT at BAL 2025-12-07.mkv");
            Touch("Misc/Steelers vs Ravens.mkv");

            var result = NflLibraryScan.Scan(_root, MountedAtRoot());

            result.OtherVideos.Should().Be(3);
            result.OtherInSeasonFolders.Should().Be(2);
        }

        [Test]
        public void empty_folder_has_nothing()
        {
            var result = NflLibraryScan.Scan(_root + "/", MountedAtRoot());

            result.Exists.Should().BeTrue();
            result.SeasonFolders.Should().Be(0);
            result.Recordings.Should().Be(0);
            result.OtherVideos.Should().Be(0);
        }

        [Test]
        public void folder_outside_any_mount_is_flagged()
        {
            var result = NflLibraryScan.Scan(_root, new List<NflMount> { new NflMount { Path = "/library" } });

            result.OnMountedVolume.Should().BeFalse();
        }

        [Test]
        public void subfolder_of_a_read_only_mount_is_read_only()
        {
            Directory.CreateDirectory(Path.Combine(_root, "NFL 2025"));

            var result = NflLibraryScan.Scan(Path.Combine(_root, "NFL 2025"), MountedAtRoot(readOnly: true));

            result.OnMountedVolume.Should().BeTrue();
            result.ReadOnly.Should().BeTrue();
        }

        [Test]
        public void missing_folder_does_not_exist()
        {
            NflLibraryScan.Scan(Path.Combine(_root, "missing"), MountedAtRoot()).Exists.Should().BeFalse();
        }
    }
}
