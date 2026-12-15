using System;
using System.Collections.Generic;
using System.IO;
using Moq;
using NUnit.Framework;
using NzbDrone.Common.Disk;
using NzbDrone.Core.Download;
using NzbDrone.Core.MediaFiles;
using NzbDrone.Core.MediaFiles.MediaInfo;
using NzbDrone.Core.Parser.Model;
using NzbDrone.Core.Profiles.Qualities;
using NzbDrone.Core.Qualities;
using NzbDrone.Core.Test.Framework;
using NzbDrone.Core.Tv;

namespace NzbDrone.Core.Test.MediaFiles
{
    [TestFixture]
    public class NflRecordingUpgradeFixture : CoreTest<NflRecordingUpgradeService>
    {
        private const string Title = "NFL.2025.12.07.PIT.at.BAL.1080p.WEB-DL";
        private string _folder;
        private string _target;
        private LocalEpisode _local;
        private EpisodeFile _file;
        private DownloadClientItem _download;
        private MediaInfoModel _candidate;

        [SetUp]
        public void Setup()
        {
            _folder = Directory.CreateTempSubdirectory().FullName;
            _target = Path.Combine(_folder, "game.mkv");
            File.WriteAllText(_target, "old");
            var old = new EpisodeFile { Id = 8, SeriesId = 3, RelativePath = "game.mkv", Size = 3, Quality = new QualityModel(Quality.HDTV720p) };
            var game = new Episode
            {
                Id = 5, SeriesId = 3, AirDate = "2025-12-07", Title = "Pittsburgh Steelers at Baltimore Ravens",
                NflMetaGameKey = "game", NflMetaFilename = "NFL 2025 - PIT at BAL.mkv", EpisodeFileId = old.Id, EpisodeFile = old
            };
            var profile = new QualityProfile
            {
                UpgradeAllowed = true,
                Items = new List<QualityProfileQualityItem> { new QualityProfileQualityItem { Allowed = true, Quality = Quality.WEBDL1080p } }
            };
            _local = new LocalEpisode
            {
                Series = new Series { Id = 3, TvdbId = -2025, Title = "NFL 2025", Path = _folder, QualityProfile = profile },
                Episodes = new List<Episode> { game }
            };
            _file = new EpisodeFile { Path = Path.Combine(_folder, Title + ".mkv"), Size = 7, Quality = new QualityModel(Quality.WEBDL1080p) };
            File.WriteAllText(_file.Path, "upgrade");
            _download = new DownloadClientItem { Title = Title, Status = DownloadItemStatus.Completed };
            _candidate = new MediaInfoModel { Height = 1080, Width = 1920, VideoFps = 25, AudioStreamCount = 1, RunTime = TimeSpan.FromMinutes(115) };
            Mocker.GetMock<IEpisodeService>().Setup(s => s.GetEpisodesByFileId(old.Id)).Returns(_local.Episodes);
            Mocker.GetMock<IMoveEpisodeFiles>().Setup(s => s.GetImportPath(_file, _local)).Returns(_target);
            Mocker.GetMock<IVideoFileInfoReader>().Setup(s => s.GetMediaInfo(_target))
                .Returns(new MediaInfoModel { Height = 720, Width = 1280, VideoFps = 30, RunTime = TimeSpan.FromMinutes(180) });
            Mocker.GetMock<IVideoFileInfoReader>().Setup(s => s.GetMediaInfo(_file.Path)).Returns(_candidate);
            PrepareCopy("upgrade");
        }

        private void PrepareCopy(string contents)
        {
            Mocker.GetMock<IDiskTransferService>().Setup(s => s.TransferFile(_file.Path, It.IsAny<string>(), TransferMode.Copy, false))
                .Callback<string, string, TransferMode, bool>((src, dest, mode, overwrite) => File.WriteAllText(dest, contents))
                .Returns(TransferMode.Copy);
        }

        [TearDown]
        public void Cleanup()
        {
            Directory.Delete(_folder, true);
        }

        [TestCase(true)]
        [TestCase(false)]
        public void verifies_before_replacing_and_respects_copy_mode(bool copy)
        {
            Assert.That(Subject.TryUpgrade(_file, _local, _download, copy), Is.Null);
            Assert.That(File.ReadAllText(_target), Is.EqualTo("upgrade"));
            Assert.That(_local.OldFiles[0].RecycleBinPath, Is.Null);
            Assert.That(Directory.GetFiles(_folder, "*.bak"), Is.Empty);
            Assert.That(Directory.GetFiles(_folder, "*.pending"), Is.Empty);
            Assert.That(File.Exists(_file.Path), Is.EqualTo(copy));
            Assert.That(_file.Id, Is.EqualTo(8));
            Mocker.GetMock<IMediaFileService>().Verify(s => s.Update(_file), Times.Once());
        }

        [TestCase(false)]
        [TestCase(true)]
        public void extension_change_keeps_only_the_committed_recording(bool failUpdate)
        {
            var target = Path.ChangeExtension(_target, ".mp4");
            Mocker.GetMock<IMoveEpisodeFiles>().Setup(s => s.GetImportPath(_file, _local)).Returns(target);
            _file.Path = Path.ChangeExtension(_file.Path, ".mp4");
            File.Move(Path.ChangeExtension(_file.Path, ".mkv"), _file.Path);
            Mocker.GetMock<IVideoFileInfoReader>().Setup(s => s.GetMediaInfo(_file.Path)).Returns(_candidate);
            PrepareCopy("upgrade");
            if (failUpdate)
            {
                Mocker.GetMock<IMediaFileService>().Setup(s => s.Update(_file)).Throws(new IOException());
                Assert.Throws<IOException>(() => Subject.TryUpgrade(_file, _local, _download, false));
                AssertOriginals();
                return;
            }

            Assert.That(Subject.TryUpgrade(_file, _local, _download, false), Is.Null);
            Assert.That(_file.RelativePath, Is.EqualTo("game.mp4"));
            Assert.That(File.ReadAllText(target), Is.EqualTo("upgrade"));
            Assert.That(Directory.GetFiles(_folder), Is.EquivalentTo(new[] { target }));
        }

        [Test]
        public void refuses_to_overwrite_untracked_alternate_extension()
        {
            var target = Path.ChangeExtension(_target, ".mp4");
            File.WriteAllText(target, "unrelated");
            Mocker.GetMock<IMoveEpisodeFiles>().Setup(s => s.GetImportPath(_file, _local)).Returns(target);
            Assert.That(Subject.TryUpgrade(_file, _local, _download, false), Is.Not.Empty);
            Assert.That(File.ReadAllText(target), Is.EqualTo("unrelated"));
            Assert.That(File.ReadAllText(_target), Is.EqualTo("old"));
            Assert.That(File.Exists(_file.Path), Is.True);
        }

        [TestCase("short")]
        [TestCase("silent")]
        [TestCase("fps")]
        [TestCase("resolution")]
        [TestCase("match")]
        [TestCase("disabled")]
        public void suspicious_downloads_remain_staged(string reason)
        {
            switch (reason)
            {
                case "short": _candidate.RunTime = TimeSpan.FromMinutes(95); break;
                case "silent": _candidate.AudioStreamCount = 0; break;
                case "fps": _candidate.VideoFps = 15; break;
                case "resolution": _candidate.Height = 720; break;
                case "match": _download.Title = Title.Replace("PIT", "DEN"); break;
                case "disabled": _local.Series.QualityProfile.Value.UpgradeAllowed = false; break;
            }

            Assert.That(Subject.TryUpgrade(_file, _local, _download, false), Is.Not.Empty);
            AssertOriginals();
        }

        [TestCase(true)]
        [TestCase(false)]
        public void corrupt_copy_or_failed_database_write_preserves_both_files(bool corrupt)
        {
            if (corrupt)
            {
                PrepareCopy("corrupt");
            }
            else
            {
                Mocker.GetMock<IMediaFileService>().Setup(s => s.Update(_file)).Throws(new IOException());
            }

            Assert.Throws<IOException>(() => Subject.TryUpgrade(_file, _local, _download, false));
            AssertOriginals();
        }

        private void AssertOriginals()
        {
            Assert.That(File.ReadAllText(_target), Is.EqualTo("old"));
            Assert.That(File.ReadAllText(_file.Path), Is.EqualTo("upgrade"));
            Assert.That(Directory.GetFiles(_folder).Length, Is.EqualTo(2));
        }
    }
}
