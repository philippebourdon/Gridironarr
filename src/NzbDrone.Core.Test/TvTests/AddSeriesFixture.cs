using System;
using System.Collections.Generic;
using System.IO;
using FizzWare.NBuilder;
using FluentAssertions;
using FluentValidation;
using FluentValidation.Results;
using Moq;
using NUnit.Framework;
using NzbDrone.Core.Exceptions;
using NzbDrone.Core.MetadataSource;
using NzbDrone.Core.Organizer;
using NzbDrone.Core.Test.Framework;
using NzbDrone.Core.Tv;
using NzbDrone.Test.Common;

namespace NzbDrone.Core.Test.TvTests
{
    [TestFixture]
    public class AddSeriesFixture : CoreTest<AddSeriesService>
    {
        private Series _fakeSeries;

        [SetUp]
        public void Setup()
        {
            _fakeSeries = Builder<Series>
                .CreateNew()
                .With(s => s.Path = null)
                .Build();
        }

        private void GivenValidSeries(int tvdbId)
        {
            Mocker.GetMock<IProvideSeriesInfo>()
                  .Setup(s => s.GetSeriesInfo(tvdbId))
                  .Returns(new Tuple<Series, List<Episode>>(_fakeSeries, new List<Episode>()));
        }

        private void GivenValidPath()
        {
            Mocker.GetMock<IBuildFileNames>()
                  .Setup(s => s.GetSeriesFolder(It.IsAny<Series>(), null))
                  .Returns<Series, NamingConfig>((c, n) => c.Title);

            Mocker.GetMock<IAddSeriesValidator>()
                  .Setup(s => s.Validate(It.IsAny<Series>()))
                  .Returns(new ValidationResult());
        }

        [TestCase("game-reg-selected", true)]
        [TestCase("game-reg-other-year", false)]
        [TestCase("", false)]
        public void single_game_add_must_validate_identity_and_override_bulk_defaults(string key, bool valid)
        {
            _fakeSeries.TvdbId = -1968;
            _fakeSeries.Seasons = new List<Season> { new Season { SeasonNumber = 1, Monitored = true } };
            Mocker.GetMock<IProvideSeriesInfo>().Setup(s => s.GetSeriesInfo(-1968))
                .Returns(Tuple.Create(_fakeSeries, new List<Episode> { new Episode { NflMetaGameKey = "game-reg-selected" } }));
            GivenValidPath();
            var request = new Series
            {
                TvdbId = -1968,
                SeriesType = SeriesTypes.Anime,
                RootFolderPath = @"C:\Test\TV",
                AddOptions = new AddSeriesOptions
                {
                    NflMetaGameKey = key,
                    Monitor = MonitorTypes.All,
                    SearchForMissingEpisodes = true,
                    SearchForCutoffUnmetEpisodes = true
                }
            };
            if (!valid)
            {
                Assert.Throws<ValidationException>(() => Subject.AddSeries(request));
                Mocker.GetMock<ISeriesService>().Verify(s => s.AddSeries(It.IsAny<Series>()), Times.Never());
                return;
            }

            var added = Subject.AddSeries(request);
            added.Monitored.Should().BeTrue();
            added.SeriesType.Should().Be(SeriesTypes.Standard);
            added.MonitorNewItems.Should().Be(NewItemMonitorTypes.None);
            added.Seasons.Should().OnlyContain(s => !s.Monitored);
            added.AddOptions.Monitor.Should().Be(MonitorTypes.None);
            added.AddOptions.SearchForMissingEpisodes.Should().BeFalse();
            added.AddOptions.SearchForCutoffUnmetEpisodes.Should().BeFalse();
        }

        [Test]
        public void should_be_able_to_add_a_series_without_passing_in_title()
        {
            var newSeries = new Series
            {
                TvdbId = 1,
                RootFolderPath = @"C:\Test\TV"
            };

            GivenValidSeries(newSeries.TvdbId);
            GivenValidPath();

            var series = Subject.AddSeries(newSeries);

            series.Title.Should().Be(_fakeSeries.Title);
        }

        [Test]
        public void should_have_proper_path()
        {
            var newSeries = new Series
                            {
                                TvdbId = 1,
                                RootFolderPath = @"C:\Test\TV"
                            };

            GivenValidSeries(newSeries.TvdbId);
            GivenValidPath();

            var series = Subject.AddSeries(newSeries);

            series.Path.Should().Be(Path.Combine(newSeries.RootFolderPath, _fakeSeries.Title));
        }

        [Test]
        public void should_throw_if_series_validation_fails()
        {
            var newSeries = new Series
            {
                TvdbId = 1,
                Path = @"C:\Test\TV\Title1"
            };

            GivenValidSeries(newSeries.TvdbId);

            Mocker.GetMock<IAddSeriesValidator>()
                  .Setup(s => s.Validate(It.IsAny<Series>()))
                  .Returns(new ValidationResult(new List<ValidationFailure>
                                                {
                                                    new ValidationFailure("Path", "Test validation failure")
                                                }));

            Assert.Throws<ValidationException>(() => Subject.AddSeries(newSeries));
        }

        [Test]
        public void should_return_validation_error_when_path_and_root_folder_are_missing()
        {
            var newSeries = new Series { TvdbId = 1 };

            GivenValidSeries(newSeries.TvdbId);

            var exception = Assert.Throws<ValidationException>(() => Subject.AddSeries(newSeries));

            exception.Errors.Should().ContainSingle(error =>
                error.PropertyName == nameof(Series.RootFolderPath) &&
                error.ErrorMessage == "A root folder or series path is required.");
            Mocker.GetMock<IBuildFileNames>().Verify(s => s.GetSeriesFolder(It.IsAny<Series>(), null), Times.Never());
            Mocker.GetMock<ISeriesService>().Verify(s => s.AddSeries(It.IsAny<Series>()), Times.Never());
        }

        [Test]
        public void bulk_add_should_skip_missing_paths_when_ignoring_errors()
        {
            var newSeries = new Series { TvdbId = 1 };

            GivenValidSeries(newSeries.TvdbId);
            Mocker.GetMock<ISeriesService>()
                  .Setup(s => s.AddSeries(It.IsAny<List<Series>>()))
                  .Returns<List<Series>>(series => series);

            var result = Subject.AddSeries(new List<Series> { newSeries }, true);

            result.Should().BeEmpty();
        }

        [Test]
        public void should_throw_if_series_cannot_be_found()
        {
            var newSeries = new Series
            {
                TvdbId = 1,
                Path = @"C:\Test\TV\Title1"
            };

            Mocker.GetMock<IProvideSeriesInfo>()
                  .Setup(s => s.GetSeriesInfo(newSeries.TvdbId))
                  .Throws(new SeriesNotFoundException(newSeries.TvdbId));

            Mocker.GetMock<IAddSeriesValidator>()
                  .Setup(s => s.Validate(It.IsAny<Series>()))
                  .Returns(new ValidationResult(new List<ValidationFailure>
                                                {
                                                    new ValidationFailure("Path", "Test validation failure")
                                                }));

            Assert.Throws<ValidationException>(() => Subject.AddSeries(newSeries));

            ExceptionVerification.ExpectedErrors(1);
        }
    }
}
