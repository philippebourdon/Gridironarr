using NzbDrone.Core.Datastore;
using NzbDrone.Core.Messaging.Events;

namespace NzbDrone.Core.MetadataSource.NflMeta.Monitoring
{
    public interface INflMonitoringRuleRepository : IBasicRepository<NflMonitoringRule>
    {
    }

    public class NflMonitoringRuleRepository : BasicRepository<NflMonitoringRule>, INflMonitoringRuleRepository
    {
        public NflMonitoringRuleRepository(IMainDatabase database, IEventAggregator eventAggregator)
            : base(database, eventAggregator)
        {
        }
    }
}
