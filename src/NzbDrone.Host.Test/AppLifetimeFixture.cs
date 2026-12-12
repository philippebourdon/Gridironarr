using System.Threading;
using Microsoft.Extensions.Hosting;
using Moq;
using NUnit.Framework;
using NzbDrone.Common.EnvironmentInfo;
using NzbDrone.Core.Lifecycle;
using NzbDrone.Core.Messaging.Events;
using NzbDrone.Test.Common;

namespace NzbDrone.Host.Test
{
    [TestFixture]
    public class AppLifetimeFixture : TestBase<AppLifetime>
    {
        [TestCase(false, 1)]
        [TestCase(true, 0)]
        public void should_notify_workers_only_for_external_shutdown(bool exiting, int notifications)
        {
            using var stop = new CancellationTokenSource();
            Mocker.GetMock<IHostApplicationLifetime>().SetupGet(h => h.ApplicationStopping).Returns(stop.Token);
            Mocker.GetMock<IRuntimeInfo>().SetupProperty(r => r.IsExiting, exiting);
            _ = Subject;
            stop.Cancel();

            Mocker.GetMock<IEventAggregator>().Verify(e => e.PublishEvent(It.IsAny<ApplicationShutdownRequested>()), Times.Exactly(notifications));
            Assert.That(Mocker.GetMock<IRuntimeInfo>().Object.IsExiting, Is.True);
        }
    }
}
