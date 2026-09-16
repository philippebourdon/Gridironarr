namespace NzbDrone.Core.Tv
{
    public class AddSeriesOptions : MonitoringOptions
    {
        public string NflMetaGameKey { get; set; }
        public bool SearchForMissingEpisodes { get; set; }
        public bool SearchForCutoffUnmetEpisodes { get; set; }
    }
}
