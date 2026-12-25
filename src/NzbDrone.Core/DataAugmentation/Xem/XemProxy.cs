using System.Collections.Generic;
using NzbDrone.Core.DataAugmentation.Scene;
using NzbDrone.Core.DataAugmentation.Xem.Model;

namespace NzbDrone.Core.DataAugmentation.Xem
{
    public interface IXemProxy
    {
        List<int> GetXemSeriesIds();
        List<XemSceneTvdbMapping> GetSceneTvdbMappings(int id);
        List<SceneMapping> GetSceneTvdbNames();
    }

    // Gridironarr: TheXEM maps TV scene numbering, which NFL games do not use,
    // so no request is made to thexem.info.
    public class XemProxy : IXemProxy
    {
        public List<int> GetXemSeriesIds() => new List<int>();

        public List<XemSceneTvdbMapping> GetSceneTvdbMappings(int id) => new List<XemSceneTvdbMapping>();

        public List<SceneMapping> GetSceneTvdbNames() => new List<SceneMapping>();
    }
}
