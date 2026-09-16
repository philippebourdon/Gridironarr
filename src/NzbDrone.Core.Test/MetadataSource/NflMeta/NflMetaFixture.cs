using System;
using System.Collections.Generic;
using System.IO;
using Moq;
using Newtonsoft.Json;
using NUnit.Framework;
using NzbDrone.Core.MetadataSource.NflMeta;
using NzbDrone.Core.Test.Framework;
using NzbDrone.Core.Tv;

namespace NzbDrone.Core.Test.MetadataSource.NflMeta
{
    [TestFixture]
    public class NflMetaFixture : CoreTest<RefreshEpisodeService>
    {
        private static NflMetaGame Game() => new NflMetaGame
        {
            Key = "game-reg-476",
            Year = 2025,
            Date = "2025-12-07",
            Title = "Pittsburgh Steelers at Baltimore Ravens",
            Filename = "NFL 2025/Season 14/NFL 2025 - S14E07 - 2025-12-07 - PIT at BAL.mkv"
        };

        [Test]
        public void copies_published_slot_and_independent_identity()
        {
            var episode = Game().ToEpisode();
            Assert.That(episode.NflMetaGameKey, Is.EqualTo("game-reg-476"));
            Assert.That(episode.SeasonNumber, Is.EqualTo(14));
            Assert.That(episode.EpisodeNumber, Is.EqualTo(7));
        }

        [TestCase("../escape.mkv")]
        [TestCase("NFL 2025/Season 14/NFL 2025 - S14E00 - 2025-12-07 - PIT at BAL.mkv")]
        [TestCase("NFL 2025/Season 14/NFL 2025 - S14E07 - 2025-12-08 - PIT at BAL.mkv")]
        public void rejects_invalid_provider_filename(string filename)
        {
            var game = Game();
            game.Filename = filename;
            Assert.Throws<InvalidDataException>(() => game.ToEpisode());
        }

        [TestCase(" at Baltimore Ravens")]
        [TestCase("Pittsburgh Steelers at ")]
        public void rejects_catalogue_with_missing_team_name(string title)
        {
            var game = Game();
            game.Title = title;
            Assert.Throws<InvalidDataException>(() => game.ToEpisode());
        }

        [Test]
        public void rejects_duplicate_identity_even_with_different_slot()
        {
            var other = Game();
            other.Filename = other.Filename.Replace("E07", "E08");
            var catalog = new NflMetaCatalog { Games = new System.Collections.Generic.List<NflMetaGame> { Game(), other } };
            Assert.Throws<InvalidDataException>(() => catalog.ToEpisodes(2025));
        }

        [TestCase("NFL.2025.12.07.PIT.at.BAL.1080p.WEB-DL", true)]
        [TestCase("NFL 2025-12-07 Baltimore Ravens vs Pittsburgh Steelers 720p HDTV", true)]
        [TestCase("NFL 2025-12-08 Ravens @ Steelers 1080p", true)]
        [TestCase("NFL 2025-12-09 Ravens @ Steelers 1080p", false)]
        [TestCase("NFL 2025-12-07 1080p", false)]
        [TestCase("NFL 2025-12-07 Steelers at Browns 1080p", false)]
        [TestCase("NFL 2025-12-07 Steelers at Ravens highlights 1080p", false)]
        [TestCase("NFL 2025-12-07 Steelers at Ravens condensed 1080p", false)]
        public void requires_both_teams_and_date_and_separates_editions(string title, bool matches)
        {
            var parsed = NflMetaReleaseParser.Parse(title, new Series { Title = "NFL 2025", Year = 2025 }, new[] { Game().ToEpisode() });
            Assert.That(parsed != null, Is.EqualTo(matches));
        }

        [Test]
        public void refuses_ambiguous_match()
        {
            var parsed = NflMetaReleaseParser.Parse("NFL 2025-12-07 PIT at BAL", new Series { Title = "NFL 2025" }, new[] { Game().ToEpisode(), Game().ToEpisode() });
            Assert.That(parsed, Is.Null);
        }

        [Test]
        public void preserves_source_and_recovers_after_file_publish_before_database_commit()
        {
            WithFiles((source, destination, journal) =>
            {
                NflMetaImport.Copy(source, destination, "game-reg-476", journal);
                NflMetaImport.Copy(source, destination, "game-reg-476", journal);
                Assert.That(File.ReadAllText(source), Is.EqualTo("disposable recording"));
                Assert.That(File.ReadAllText(destination), Is.EqualTo(File.ReadAllText(source)));
                Assert.That(Directory.GetFiles(journal, "*.json").Length, Is.EqualTo(1));
            });
        }

        [Test]
        public void refuses_unowned_destination_even_when_byte_identical()
        {
            WithFiles((source, destination, journal) =>
            {
                File.Copy(source, destination);
                Assert.Throws<IOException>(() => NflMetaImport.Copy(source, destination, "game-reg-476", journal));
                Assert.That(File.ReadAllText(destination), Is.EqualTo("disposable recording"));
            });
        }

        [Test]
        public void refuses_changed_destination_or_changed_source_on_retry()
        {
            WithFiles((source, destination, journal) =>
            {
                NflMetaImport.Copy(source, destination, "game-reg-476", journal);
                File.WriteAllText(destination, "another edition");
                Assert.Throws<IOException>(() => NflMetaImport.Copy(source, destination, "game-reg-476", journal));
                Assert.That(File.ReadAllText(destination), Is.EqualTo("another edition"));
                File.WriteAllText(source, "new source");
                Assert.Throws<IOException>(() => NflMetaImport.Copy(source, destination, "game-reg-476", journal));
            });
        }

        [Test]
        public void resumes_receipt_written_before_file_copy()
        {
            WithFiles((source, destination, journal) =>
            {
                NflMetaImport.Copy(source, destination, "game-reg-476", journal);
                File.Delete(destination);
                NflMetaImport.Copy(source, destination, "game-reg-476", journal);
                Assert.That(File.ReadAllText(destination), Is.EqualTo(File.ReadAllText(source)));
                Assert.That(JsonConvert.DeserializeObject(File.ReadAllText(Directory.GetFiles(journal)[0])), Is.Not.Null);
            });
        }

        [Test]
        public void rejects_refresh_that_moves_or_loses_persisted_game()
        {
            var old = Game().ToEpisode();
            var series = new Series { Id = 1, TvdbId = -2025 };
            Mocker.GetMock<IEpisodeService>().Setup(s => s.GetEpisodeBySeries(1)).Returns(new List<Episode> { old });
            var moved = Game().ToEpisode();
            moved.EpisodeNumber = 8;
            Assert.Throws<InvalidDataException>(() => Subject.RefreshEpisodeInfo(series, new List<Episode> { moved }));
            Assert.Throws<InvalidDataException>(() => Subject.RefreshEpisodeInfo(series, new List<Episode>()));
            Mocker.GetMock<IEpisodeService>().Verify(s => s.UpdateMany(It.IsAny<List<Episode>>()), Times.Never());
            Mocker.GetMock<IEpisodeService>().Verify(s => s.DeleteMany(It.IsAny<List<Episode>>()), Times.Never());
        }

        [Test]
        public void canonical_naming_ignores_tv_naming_settings()
        {
            var series = new Series { TvdbId = -2025, Path = Path.Combine(Path.GetTempPath(), "NFL 2025") };
            var path = Mocker.Resolve<NzbDrone.Core.Organizer.FileNameBuilder>().BuildFilePath(
                new List<Episode> { Game().ToEpisode() }, series, new NzbDrone.Core.MediaFiles.EpisodeFile(), ".mp4");
            Assert.That(path, Is.EqualTo(Path.Combine(series.Path, "Season 14", "NFL 2025 - S14E07 - 2025-12-07 - PIT at BAL.mp4")));
        }

        [Test]
        public void keeps_january_playoffs_in_previous_nfl_season()
        {
            var game = Game();
            game.Key = "game-post-476";
            game.Date = "2026-01-11";
            game.Filename = "NFL 2025/Season 90/NFL 2025 - S90E03 - 2026-01-11 - PIT at BAL.mkv";
            var episode = game.ToEpisode();
            Assert.That(episode.NflMetaGameKey, Is.EqualTo("game-post-476"));
            Assert.That(episode.SeasonNumber, Is.EqualTo(90));
        }

        private static void WithFiles(Action<string, string, string> test)
        {
            var root = Path.Combine(Path.GetTempPath(), "gridironarr-test-" + Guid.NewGuid().ToString("N"));
            Directory.CreateDirectory(root);
            try
            {
                var source = Path.Combine(root, "source.mkv");
                File.WriteAllText(source, "disposable recording");
                test(source, Path.Combine(root, "destination.mkv"), Path.Combine(root, "journal"));
            }
            finally
            {
                Directory.Delete(root, true);
            }
        }
    }
}
