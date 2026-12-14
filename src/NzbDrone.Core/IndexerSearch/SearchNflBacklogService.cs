using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using NLog;
using NzbDrone.Common.Instrumentation.Extensions;
using NzbDrone.Core.Configuration;
using NzbDrone.Core.DecisionEngine;
using NzbDrone.Core.Download;
using NzbDrone.Core.Http;
using NzbDrone.Core.Indexers;
using NzbDrone.Core.Indexers.Newznab;
using NzbDrone.Core.IndexerSearch.Definitions;
using NzbDrone.Core.Messaging.Commands;
using NzbDrone.Core.MetadataSource.NflMeta;
using NzbDrone.Core.Queue;
using NzbDrone.Core.Tv;

namespace NzbDrone.Core.IndexerSearch
{
    public class SearchNflBacklogCommand : Command
    {
        public const int IntervalMinutes = 15;
        public override bool IsLongRunning => true;
    }

    public class SearchNflBacklogService : IExecute<SearchNflBacklogCommand>
    {
        private const string LastAttempt = "nflbackloglastattempt";
        private const string LastProvider = "nflbackloglastprovider";
        private static readonly object Gate = new object();

        private readonly ISeriesService _series;
        private readonly IEpisodeService _episodes;
        private readonly IQueueService _queue;
        private readonly IIndexerFactory _indexers;
        private readonly IDownloadClientFactory _clients;
        private readonly IConfigRepository _config;
        private readonly IMakeDownloadDecision _decisions;
        private readonly IPrioritizeDownloadDecision _priority;
        private readonly IProcessDownloadDecisions _processor;
        private readonly Logger _logger;

        public SearchNflBacklogService(ISeriesService series,
                                       IEpisodeService episodes,
                                       IQueueService queue,
                                       IIndexerFactory indexers,
                                       IDownloadClientFactory clients,
                                       IConfigRepository config,
                                       IMakeDownloadDecision decisions,
                                       IPrioritizeDownloadDecision priority,
                                       IProcessDownloadDecisions processor,
                                       Logger logger)
        {
            _series = series;
            _episodes = episodes;
            _queue = queue;
            _indexers = indexers;
            _clients = clients;
            _config = config;
            _decisions = decisions;
            _priority = priority;
            _processor = processor;
            _logger = logger;
        }

        private static TimeSpan RetryInterval(Episode game, DateTime now)
        {
            if (!NflSchedule.RecentMissing(game, now))
            {
                return TimeSpan.FromDays(7);
            }

            return game.AirDateUtc > now.AddHours(-48) ? TimeSpan.FromHours(3) : TimeSpan.FromDays(1);
        }

        internal static List<Episode> SelectGames(IEnumerable<Episode> games, ISet<int> queued, DateTime now)
        {
            var eligible = games.Where(e => e.Series.Monitored && NflMetaCatalog.IsSeason(e.Series.TvdbId) &&
                    e.Monitored && !queued.Contains(e.Id) && NflSchedule.CanGrab(e, now) &&
                    (!e.LastSearchTime.HasValue || e.LastSearchTime <= now - RetryInterval(e, now)) &&
                    (!e.HasFile || NflResolution.CanUpgrade(e, e.Series.QualityProfile?.Value)))
                .OrderByDescending(e => NflSchedule.RecentMissing(e, now))
                .ThenBy(e => e.HasFile)
                .ThenBy(e => e.LastSearchTime ?? DateTime.MinValue)
                .ThenByDescending(e => e.AirDateUtc)
                .ThenBy(e => e.Id)
                .ToList();

            // One exact-date request can cover multiple games in the same football season.
            var first = eligible.FirstOrDefault();
            return eligible.Where(e => e.SeriesId == first.SeriesId && e.AirDate == first.AirDate &&
                NflSchedule.RecentMissing(e, now) == NflSchedule.RecentMissing(first, now)).ToList();
        }

        private HashSet<int> Queued() => _queue.GetQueue().Where(q => q.Episode != null).Select(q => q.Episode.Id).ToHashSet();

        public void Execute(SearchNflBacklogCommand message)
        {
            lock (Gate)
            {
                try
                {
                    Search();
                }
                catch (IndexerBudgetExceededException ex)
                {
                    _logger.ProgressInfo(ex.Message);
                }
            }
        }

        private void Search()
        {
            var now = DateTime.UtcNow;
            var stamp = _config.Get(LastAttempt)?.Value;
            if (stamp != null && (!long.TryParse(stamp, out var ticks) || ticks > now.AddMinutes(-SearchNflBacklogCommand.IntervalMinutes).Ticks))
            {
                _logger.ProgressInfo("NFL backlog search skipped during the 15-minute cooldown.");
                return;
            }

            var providers = _indexers.AutomaticSearchEnabled()
                .Where(i => i.Definition.Implementation == "Newznab" && i.Definition.Settings is NewznabSettings { NflBacklog: true })
                .OrderBy(i => i.Definition.Id).ToList();
            if (providers.Count == 0 || !_clients.DownloadHandlingEnabled().Any(c => c.Protocol == DownloadProtocol.Usenet))
            {
                _logger.ProgressInfo("NFL backlog idle. No opted-in Newznab indexer or available Usenet client.");
                return;
            }

            var games = new List<Episode>();
            foreach (var season in _series.GetAllSeries().Where(s => s.Monitored && NflMetaCatalog.IsSeason(s.TvdbId)))
            {
                if (!providers.Any(p => MatchesTags(p, season)))
                {
                    continue;
                }

                foreach (var game in _episodes.GetEpisodeBySeries(season.Id))
                {
                    game.Series = season;
                    games.Add(game);
                }
            }

            var queuedIds = Queued();
            var meteredProviders = providers.Where(IsMetered).ToList();
            if (games.Any(g => g.Monitored && !queuedIds.Contains(g.Id) && NflSchedule.RecentMissing(g, now) &&
                g.AirDateUtc <= now.AddDays(1) && meteredProviders.Any(p => MatchesTags(p, g.Series))))
            {
                IndexerBudgetInterceptor.ProtectRecentGames(_config, now);
            }

            var batch = SelectGames(games, queuedIds, now);
            if (batch.Count == 0)
            {
                _logger.ProgressInfo("No monitored NFL games due for backlog search.");
                return;
            }

            var series = batch[0].Series;
            var available = providers.Where(p => MatchesTags(p, series)).ToList();
            var recentGame = NflSchedule.RecentMissing(batch[0], now);
            var providerKey = recentGame ? "nflrecentlastprovider" : LastProvider;
            int.TryParse(_config.Get(providerKey)?.Value, out var previous);
            var provider = available.FirstOrDefault(p => p.Definition.Id > previous) ?? available.First();
            var metered = meteredProviders.Contains(provider);
            if (metered)
            {
                IndexerBudgetInterceptor.Check(_config, now, recentGame, search: true);
            }

            var criteria = new SpecialEpisodeSearchCriteria
            {
                Series = series,
                Episodes = batch,
                SceneTitles = new List<string> { series.Title },
                EpisodeQueryTitles = NflMetaSearchQueries.Week(batch),
                MonitoredEpisodesOnly = true,
                NflBacklog = true,
                RecentNflGame = recentGame
            };

            // Persist the attempt before sending anything. Restarts and manual task runs share this limit.
            _config.Upsert(LastAttempt, now.Ticks.ToString(CultureInfo.InvariantCulture));
            _config.Upsert(providerKey, provider.Definition.Id.ToString(CultureInfo.InvariantCulture));
            var reports = provider.Fetch(criteria).GetAwaiter().GetResult();
            if (!_indexers.AutomaticSearchEnabled().Any(i => i.Definition.Id == provider.Definition.Id))
            {
                _logger.ProgressInfo("NFL backlog stopped because the indexer is unavailable.");
                return;
            }

            var queued = Queued();
            var ids = batch.Select(e => e.Id).ToHashSet();
            var approved = _decisions.GetSearchDecision(reports.ToList(), criteria)
                .Where(d => d.Approved && d.RemoteEpisode.Episodes.Count == 1 &&
                    ids.Contains(d.RemoteEpisode.Episodes[0].Id) && !queued.Contains(d.RemoteEpisode.Episodes[0].Id)).ToList();
            var matches = _priority.PrioritizeDecisions(approved)
                .OrderBy(d => d.RemoteEpisode.Episodes[0].HasFile)
                .DistinctBy(d => d.RemoteEpisode.Episodes[0].Id).ToList();
            var pending = matches.Select(d => d.RemoteEpisode.Episodes[0].Id).ToHashSet();
            var grabbed = 0;
            try
            {
                foreach (var match in matches)
                {
                    if (metered)
                    {
                        IndexerBudgetInterceptor.Check(_config, DateTime.UtcNow, recentGame);
                    }

                    if (_processor.ProcessDecision(match, null).GetAwaiter().GetResult() != ProcessedDecisionResult.Grabbed)
                    {
                        break;
                    }

                    pending.Remove(match.RemoteEpisode.Episodes[0].Id);
                    grabbed++;
                }
            }
            finally
            {
                // Keep unprocessed matches eligible if the shared budget ran out mid-date.
                var checkedGames = batch.Where(e => !pending.Contains(e.Id)).ToList();
                if (checkedGames.Count > 0)
                {
                    checkedGames.ForEach(e => e.LastSearchTime = now);
                    _episodes.UpdateLastSearchTime(checkedGames);
                }
            }

            _logger.ProgressInfo("NFL backlog checked {0} games on {1} and grabbed {2}.", batch.Count, batch[0].AirDate, grabbed);
        }

        private static bool IsMetered(IIndexer provider) =>
            IndexerBudgetInterceptor.Metered(new Uri(((NewznabSettings)provider.Definition.Settings).BaseUrl).Host);

        private static bool MatchesTags(IIndexer provider, Series series) =>
            provider.Definition.Tags.Count == 0 || provider.Definition.Tags.Overlaps(series.Tags);
    }
}
