using System;
using System.Collections.Generic;

namespace NzbDrone.Core.DataAugmentation.DailySeries
{
    public interface IDailySeriesDataProxy
    {
        IEnumerable<int> GetDailySeriesIds();
    }

    // Gridironarr: NFL seasons are not daily TV series, so no request is made
    // to services.sonarr.tv.
    public class DailySeriesDataProxy : IDailySeriesDataProxy
    {
        public IEnumerable<int> GetDailySeriesIds()
        {
            return Array.Empty<int>();
        }
    }
}
