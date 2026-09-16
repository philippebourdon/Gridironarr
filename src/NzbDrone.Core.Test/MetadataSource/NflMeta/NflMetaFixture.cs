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
        public void game_queries_accept_both_team_orders_without_literal_at_or_exact_date()
        {
            var queries = NflMetaSearchQueries.Game(Game().ToEpisode());
            Assert.That(queries, Is.EquivalentTo(new[]
            {
                "NFL 2025 Steelers Ravens", "NFL 2025 Ravens Steelers", "NFL 2025 PIT BAL", "NFL 2025 BAL PIT"
            }));
        }

        [Test]
        public void playoff_queries_use_broadcast_year_and_dates_not_slot_90()
        {
            var game = Game().ToEpisode();
            game.SeasonNumber = 90;
            game.AirDate = "2026-01-12";
            Assert.That(NflMetaSearchQueries.Game(game)[0], Is.EqualTo("NFL 2026 Steelers Ravens"));
            Assert.That(NflMetaSearchQueries.Week(new[] { game, game }), Is.EqualTo(new[]
            {
                "NFL 2026.01.11", "NFL 2026.01.12", "NFL 2026.01.13"
            }));
        }

        [TestCase("NFL.2025.12.07.Ravens.Vs.Steelers.720p.WEB.H264-GROUP")]
        [TestCase("NFL.2025.12.08.PIT.v.BAL.1080p.HDTV-GROUP")]
        public void maps_indexer_matchup_titles_to_published_game(string title)
        {
            var game = Game().ToEpisode();
            var result = NflMetaReleaseParser.Parse(title, new Series { Title = "NFL 2025", Year = 2025 }, new[] { game });
            Assert.That(result, Is.Not.Null);
            Assert.That(result.SeasonNumber, Is.EqualTo(14));
            Assert.That(result.EpisodeNumbers, Is.EqualTo(new[] { 7 }));
        }

        [Test]
        public void carries_provider_artwork_through_search_without_changing_slots()
        {
            var url = "https://plex.nflmeta.org/api/artwork/" + new string('a', 64) + ".jpg";
            var catalog = new NflMetaCatalog
            {
                Games = new List<NflMetaGame> { Game() },
                Seasons = new List<NflMetaSeasonArtwork>
                {
                    new NflMetaSeasonArtwork
                    {
                        Year = 2025, Poster = url,
                        Groups = new List<NflMetaGroupArtwork> { new NflMetaGroupArtwork { Number = 14, Poster = url } }
                    }
                }
            };
            var season = catalog.Search("PIT 2025")[0];
            Assert.That(season.Images[0].RemoteUrl, Is.EqualTo(url));
            Assert.That(season.Seasons[0].Images[0].RemoteUrl, Is.EqualTo(url));
            Assert.That(catalog.CreateSeason(2025).Item2[0].SeasonNumber, Is.EqualTo(14));
        }

        [TestCase("http://127.0.0.1/secret")]
        [TestCase("https://plex.nflmeta.org.evil.test/api/artwork/image.jpg")]
        [TestCase("https://plex.nflmeta.org/api/artwork/../../config")]
        public void refuses_untrusted_artwork_urls(string url)
        {
            Assert.Throws<InvalidDataException>(() => new NflMetaArtwork { Poster = url }.ToImages());
        }

        [TestCase("2025", 1)]
        [TestCase("NFL 2025", 1)]
        [TestCase("nfl:2025", 1)]
        [TestCase("Steelers", 1)]
        [TestCase("PIT 2025", 1)]
        [TestCase("Ravens Steelers 2025", 1)]
        [TestCase("Breaking Bad", 0)]
        [TestCase("tvdb:75978", 0)]
        [TestCase("2024", 0)]
        public void discovers_seasons_by_football_terms(string query, int count)
        {
            var catalog = new NflMetaCatalog { Games = new List<NflMetaGame> { Game() } };
            var results = catalog.Search(query);
            Assert.That(results.Count, Is.EqualTo(count));
            if (count > 0)
            {
                Assert.That(results[0].TvdbId, Is.EqualTo(-2025));
            }
        }

        [Test]
        public void season_search_does_not_match_next_calendar_year_playoffs()
        {
            var january = Game();
            january.Key = "game-post-477";
            january.Year = 2024;
            january.Date = "2025-01-11";
            january.Filename = "NFL 2024/Season 90/NFL 2024 - S90E01 - 2025-01-11 - PIT at BAL.mkv";
            var catalog = new NflMetaCatalog { Games = new List<NflMetaGame> { Game(), january } };
            Assert.That(catalog.Search("PIT 2025").Count, Is.EqualTo(1));
            Assert.That(catalog.Search("PIT 2025")[0].TvdbId, Is.EqualTo(-2025));
            Assert.That(catalog.Search("PIT 2024")[0].TvdbId, Is.EqualTo(-2024));
        }

        [Test]
        public void matchup_search_returns_only_games_with_both_teams()
        {
            var other = Game();
            other.Key = "game-reg-478";
            other.Title = "Atlanta Falcons at Pittsburgh Steelers";
            other.Filename = other.Filename.Replace("E07", "E08").Replace("PIT at BAL", "ATL at PIT");
            var catalog = new NflMetaCatalog { Games = new List<NflMetaGame> { Game(), other } };
            Assert.That(catalog.SearchGames("Steelers Atlanta 2025").Count, Is.EqualTo(1));
            Assert.That(catalog.SearchGames("Steelers Atlanta 2025")[0].Key, Is.EqualTo("game-reg-478"));
            Assert.That(catalog.SearchGames("PIT ATL 2025")[0].Key, Is.EqualTo("game-reg-478"));
            Assert.That(catalog.SearchGames("Steelers 2025").Count, Is.EqualTo(2));
            Assert.That(catalog.SearchGames("Steelers Atlanta 2024"), Is.Empty);
            Assert.That(catalog.CreateSeason(2025).Item2.Count, Is.EqualTo(2));
        }

        [Test]
        public void team_search_keeps_other_games_in_the_season()
        {
            var other = Game();
            other.Key = "game-reg-477";
            other.Title = "Dallas Cowboys at New York Giants";
            other.Filename = other.Filename.Replace("E07", "E08").Replace("PIT at BAL", "DAL at NYG");
            var catalog = new NflMetaCatalog { Games = new List<NflMetaGame> { Game(), other } };
            Assert.That(catalog.Search("Steelers").Count, Is.EqualTo(1));
            Assert.That(catalog.CreateSeason(2025).Item2.Count, Is.EqualTo(2));
        }

        [TestCase("")]
        [TestCase("   ")]
        [TestCase("private-secret\r\nInjected: header")]
        public void rejects_invalid_api_keys_without_echoing_secret(string apiKey)
        {
            var error = Assert.Throws<InvalidOperationException>(() => NflMetaCatalogSource.FetchApiKey(apiKey));
            Assert.That(error.Message, Does.Not.Contain("private-secret"));
        }

        [Test]
        public void uses_fixed_key_authenticated_catalogue_endpoint()
        {
            Assert.That(NflMetaCatalogSource.CatalogEndpoint().AbsoluteUri,
                Is.EqualTo("https://plex.nflmeta.org/api/catalog"));
        }

        [Test]
        public void invalid_provider_json_does_not_echo_response()
        {
            var error = Assert.Throws<InvalidDataException>(() => NflMetaCatalogSource.Parse("private-secret is not json"));
            Assert.That(error.Message, Does.Not.Contain("private-secret"));
            Assert.That(error.InnerException, Is.Null);
        }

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
        public void move_publishes_verified_recording_then_removes_source()
        {
            WithFiles((source, destination, journal) =>
            {
                NflMetaImport.Move(source, destination, "game-reg-476", journal);
                Assert.That(File.Exists(source), Is.False);
                Assert.That(File.ReadAllText(destination), Is.EqualTo("disposable recording"));
            });
        }

        [Test]
        public void move_refuses_collision_and_preserves_both_files()
        {
            WithFiles((source, destination, journal) =>
            {
                Directory.CreateDirectory(Path.GetDirectoryName(destination));
                File.WriteAllText(destination, "existing recording");
                Assert.Throws<IOException>(() => NflMetaImport.Move(source, destination, "game-reg-476", journal));
                Assert.That(File.ReadAllText(source), Is.EqualTo("disposable recording"));
                Assert.That(File.ReadAllText(destination), Is.EqualTo("existing recording"));
            });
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
        public void recovers_stale_receipt_when_sab_renames_source_folder()
        {
            WithFiles((source, destination, journal) =>
            {
                NflMetaImport.Copy(source, destination, "game-reg-476", journal);
                File.Delete(destination);
                var retrySource = source + ".1";
                File.Move(source, retrySource);
                File.WriteAllText(destination + ".gridironarr-stale.partial", "partial recording");

                NflMetaImport.Copy(retrySource, destination, "game-reg-476", journal);

                Assert.That(File.Exists(destination), Is.True);
                Assert.That(File.Exists(destination + ".gridironarr-stale.partial"), Is.False);
                Assert.That(File.ReadAllText(destination), Is.EqualTo("disposable recording"));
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
