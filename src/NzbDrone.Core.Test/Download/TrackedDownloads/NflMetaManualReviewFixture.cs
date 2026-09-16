using System.Collections.Generic;
using Moq;
using NUnit.Framework;
using NzbDrone.Core.Configuration;
using NzbDrone.Core.Download;
using NzbDrone.Core.Download.TrackedDownloads;
using NzbDrone.Core.Parser.Model;
using NzbDrone.Core.Test.Framework;
using NzbDrone.Core.Tv;

namespace NzbDrone.Core.Test.Download.TrackedDownloads
{
    [TestFixture]
    public class NflMetaManualReviewFixture : CoreTest<DownloadMonitoringService>
    {
        [TestCase(-2025, false, TrackedDownloadState.ImportBlocked, 1)]
        [TestCase(123, false, TrackedDownloadState.ImportBlocked, 0)]
        [TestCase(123, true, TrackedDownloadState.ImportBlocked, 1)]
        [TestCase(-2025, false, TrackedDownloadState.Imported, 0)]
        [TestCase(-2025, false, TrackedDownloadState.Ignored, 0)]
        public void completed_download_visibility_should_respect_manual_nfl_review(int tvdbId, bool automaticHandling, TrackedDownloadState state, int expectedCount)
        {
            var definition = new DownloadClientDefinition { Id = 1, Name = "Fixture" };
            var item = new DownloadClientItem { DownloadId = "fixture", Status = DownloadItemStatus.Completed };
            var tracked = new TrackedDownload
            {
                State = state,
                DownloadItem = item,
                RemoteEpisode = new RemoteEpisode { Series = new Series { TvdbId = tvdbId } }
            };
            var client = Mocker.GetMock<IDownloadClient>();
            client.SetupGet(c => c.Definition).Returns(definition);
            client.Setup(c => c.GetItems()).Returns(new List<DownloadClientItem> { item });
            Mocker.GetMock<IDownloadClientFactory>().Setup(f => f.DownloadHandlingEnabled(true))
                .Returns(new List<IDownloadClient> { client.Object });
            Mocker.GetMock<ITrackedDownloadService>().Setup(t => t.TrackDownload(definition, item)).Returns(tracked);
            Mocker.GetMock<IConfigService>().SetupGet(c => c.EnableCompletedDownloadHandling).Returns(automaticHandling);

            Subject.Execute(new RefreshMonitoredDownloadsCommand());

            Mocker.GetMock<ITrackedDownloadService>().Verify(t => t.UpdateTrackable(It.Is<List<TrackedDownload>>(items => items.Count == expectedCount)), Times.Once());
            Mocker.GetMock<ICompletedDownloadService>().Verify(s => s.Import(It.IsAny<TrackedDownload>()), Times.Never());
        }
    }
}
