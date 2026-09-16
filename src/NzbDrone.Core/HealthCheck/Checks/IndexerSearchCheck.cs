using System.Linq;
using NzbDrone.Common.Extensions;
using NzbDrone.Core.Indexers;
using NzbDrone.Core.Localization;
using NzbDrone.Core.MetadataSource.NflMeta;
using NzbDrone.Core.ThingiProvider.Events;
using NzbDrone.Core.Tv;

namespace NzbDrone.Core.HealthCheck.Checks
{
    [CheckOn(typeof(ProviderAddedEvent<IIndexer>))]
    [CheckOn(typeof(ProviderUpdatedEvent<IIndexer>))]
    [CheckOn(typeof(ProviderDeletedEvent<IIndexer>))]
    [CheckOn(typeof(ProviderStatusChangedEvent<IIndexer>))]
    public class IndexerSearchCheck : HealthCheckBase
    {
        private readonly IIndexerFactory _indexerFactory;

        private readonly ISeriesService _seriesService;

        public IndexerSearchCheck(IIndexerFactory indexerFactory, ILocalizationService localizationService, ISeriesService seriesService)
            : base(localizationService)
        {
            _seriesService = seriesService;
            _indexerFactory = indexerFactory;
        }

        public override HealthCheck Check()
        {
            var interactiveSearchEnabled = _indexerFactory.InteractiveSearchEnabled(false);

            if (interactiveSearchEnabled.Empty())
            {
                return new HealthCheck(GetType(), HealthCheckResult.Warning, _localizationService.GetLocalizedString("IndexerSearchNoInteractiveHealthCheckMessage"), "#no-indexers-available-with-interactive-search-enabled");
            }

            if (_indexerFactory.InteractiveSearchEnabled(true).Empty())
            {
                return new HealthCheck(GetType(), HealthCheckResult.Warning, _localizationService.GetLocalizedString("IndexerSearchNoAvailableIndexersHealthCheckMessage"), "#indexers-are-unavailable-due-to-failures");
            }

            var automaticSearchEnabled = _indexerFactory.AutomaticSearchEnabled(false);
            if (automaticSearchEnabled.Empty())
            {
                var seasons = _seriesService.GetAllSeries();
                if (seasons?.Any() == true && seasons.All(s => NflMetaCatalog.IsSeason(s.TvdbId)))
                {
                    return new HealthCheck(GetType(), HealthCheckResult.Notice, "Manual search mode: interactive indexers are available. Automatic searches are disabled; use a game's interactive search to choose a release.");
                }

                return new HealthCheck(GetType(), HealthCheckResult.Warning, _localizationService.GetLocalizedString("IndexerSearchNoAutomaticHealthCheckMessage"), "#no-indexers-available-with-automatic-search-enabled-sonarr-will-not-provide-any-automatic-search-results");
            }

            var active = _indexerFactory.AutomaticSearchEnabled(true);

            if (active.Empty())
            {
                return new HealthCheck(GetType(), HealthCheckResult.Warning, _localizationService.GetLocalizedString("IndexerSearchNoAvailableIndexersHealthCheckMessage"), "#indexers-are-unavailable-due-to-failures");
            }

            return new HealthCheck(GetType());
        }
    }
}
