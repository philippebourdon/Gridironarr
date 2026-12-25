using System.Collections.Generic;

namespace NzbDrone.Core.DataAugmentation.Scene
{
    public interface ISceneMappingProxy
    {
        List<SceneMapping> Fetch();
    }

    // Gridironarr: Sonarr's TV scene-name list does not apply to NFL games,
    // so no request is made to services.sonarr.tv.
    public class SceneMappingProxy : ISceneMappingProxy
    {
        public List<SceneMapping> Fetch()
        {
            return new List<SceneMapping>();
        }
    }
}
