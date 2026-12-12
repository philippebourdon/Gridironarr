using Moq;
using NUnit.Framework;
using NzbDrone.Common.Cache;
using NzbDrone.Core.Configuration.Events;
using NzbDrone.Core.Jobs;
using NzbDrone.Test.Common;

namespace NzbDrone.Core.Test.JobTests
{
    public class TaskManagerFixture : TestBase<TaskManager>
    {
        [Test]
        public void should_defer_interval_changes_until_tasks_have_initialized()
        {
            Mocker.SetConstant<ICacheManager>(Mocker.Resolve<CacheManager>());
            Subject.HandleAsync(new ConfigSavedEvent());
            Mocker.GetMock<IScheduledTaskRepository>().Verify(r => r.GetDefinition(It.IsAny<System.Type>()), Times.Never());
        }
    }
}
