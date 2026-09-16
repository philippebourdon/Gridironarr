using System.Collections.Generic;
using Moq;
using NUnit.Framework;
using NzbDrone.Core.MediaFiles.Events;
using NzbDrone.Core.Messaging.Commands;
using NzbDrone.Core.Test.Framework;
using NzbDrone.Core.Tv;

namespace NzbDrone.Core.Test.TvTests
{
    [TestFixture]
    public class NflMetaSingleGameScanFixture : CoreTest<SeriesScannedHandler>
    {
        [TestCase(true)]
        [TestCase(false)]
        public void single_game_scan_must_never_enqueue_bulk_search_even_with_stale_flags(bool skipped)
        {
            var options = new AddSeriesOptions
            {
                NflMetaGameKey = "game-reg-selected",
                SearchForMissingEpisodes = true,
                SearchForCutoffUnmetEpisodes = true
            };
            var series = new Series { Id = 1, TvdbId = -1968, AddOptions = options };
            if (skipped)
            {
                Subject.Handle(new SeriesScanSkippedEvent(series, SeriesScanSkippedReason.RootFolderIsEmpty));
            }
            else
            {
                Subject.Handle(new SeriesScannedEvent(series, new List<string>()));
            }

            Mocker.GetMock<IEpisodeMonitoredService>().Verify(s => s.SetEpisodeMonitoredStatus(series, options), Times.Once());
            Mocker.GetMock<IManageCommandQueue>().VerifyNoOtherCalls();
            Assert.That(series.AddOptions, Is.Null);
            Mocker.GetMock<ISeriesService>().Verify(s => s.RemoveAddOptions(series), Times.Once());
        }
    }
}
