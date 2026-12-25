using System;
using System.Collections.Generic;
using System.Linq;
using NLog;
using NzbDrone.Core.Configuration;
using NzbDrone.Core.IndexerSearch;
using NzbDrone.Core.MediaFiles;
using NzbDrone.Core.MediaFiles.Events;
using NzbDrone.Core.Messaging.Commands;
using NzbDrone.Core.Messaging.Events;
using NzbDrone.Core.Tv;
using NzbDrone.Core.Tv.Events;

namespace NzbDrone.Core.MetadataSource.NflMeta.Monitoring
{
    public interface INflMonitoringService
    {
        List<NflMonitoringRule> All();
        NflMonitoringRule Add(NflMonitoringRule rule);
        void Remove(int id);
        void SetGames(IEnumerable<int> episodeIds, bool monitored);
        void SetScope(int year, int? week, string team, bool monitored);
        void ApplyAll();
        void Apply(Series season);
        List<string> Sources(NflGameInfo game);
    }

    // Monitoring for NFL games is derived from saved rules. A game is monitored
    // when any include rule matches it and no exclusion names it. Rules are
    // re-evaluated whenever NFLMeta adds or updates games, so playoff games and
    // newly published seasons follow the owner's choices without user action.
    public class NflMonitoringService : INflMonitoringService,
                                        IHandle<EpisodeInfoRefreshedEvent>,
                                        IHandle<EpisodeFileDeletedEvent>
    {
        private readonly INflMonitoringRuleRepository _rules;
        private readonly ISeriesService _seriesService;
        private readonly IEpisodeService _episodeService;
        private readonly IManageCommandQueue _commandQueue;
        private readonly IConfigService _config;
        private readonly Logger _logger;
        private readonly object _lock = new object();

        public NflMonitoringService(INflMonitoringRuleRepository rules,
                                    ISeriesService seriesService,
                                    IEpisodeService episodeService,
                                    IManageCommandQueue commandQueue,
                                    IConfigService config,
                                    Logger logger)
        {
            _config = config;
            _rules = rules;
            _seriesService = seriesService;
            _episodeService = episodeService;
            _commandQueue = commandQueue;
            _logger = logger;
        }

        public List<NflMonitoringRule> All() => _rules.All().ToList();

        public NflMonitoringRule Add(NflMonitoringRule rule)
        {
            Validate(rule);

            lock (_lock)
            {
                var existing = _rules.All().FirstOrDefault(r => r.SameScope(rule));
                if (existing != null)
                {
                    return existing;
                }

                if (rule.Kind != NflMonitoringRuleKind.Exclude)
                {
                    // Turning a game back on removes an older exclusion for it.
                    var probe = GamesFor(rule).ToList();
                    foreach (var exclusion in _rules.All().Where(r => r.Kind == NflMonitoringRuleKind.Exclude && probe.Any(g => g.GameKey == r.GameKey)))
                    {
                        _rules.Delete(exclusion.Id);
                    }
                }

                rule.Added = DateTime.UtcNow;
                _rules.Insert(rule);
            }

            ApplyAll();
            return rule;
        }

        public void Remove(int id)
        {
            _rules.Delete(id);
            ApplyAll();
        }

        public void SetGames(IEnumerable<int> episodeIds, bool monitored)
        {
            var ids = episodeIds.ToList();
            var episodes = _episodeService.GetEpisodes(ids).Where(e => !string.IsNullOrEmpty(e.NflMetaGameKey)).ToList();

            lock (_lock)
            {
                var rules = _rules.All().ToList();
                foreach (var episode in episodes)
                {
                    var key = episode.NflMetaGameKey;
                    var game = Info(episode);
                    if (monitored)
                    {
                        foreach (var rule in rules.Where(r => r.Kind == NflMonitoringRuleKind.Exclude && r.GameKey == key))
                        {
                            _rules.Delete(rule.Id);
                        }

                        if (game != null && !rules.Any(r => r.Kind == NflMonitoringRuleKind.Games && r.Matches(game)) &&
                            !rules.Any(r => r.Kind == NflMonitoringRuleKind.Game && r.GameKey == key))
                        {
                            _rules.Insert(new NflMonitoringRule { Kind = NflMonitoringRuleKind.Game, GameKey = key, Added = DateTime.UtcNow });
                        }
                    }
                    else
                    {
                        foreach (var rule in rules.Where(r => r.Kind == NflMonitoringRuleKind.Game && r.GameKey == key))
                        {
                            _rules.Delete(rule.Id);
                        }

                        if (game != null && rules.Any(r => r.Kind == NflMonitoringRuleKind.Games && r.Matches(game)) &&
                            !rules.Any(r => r.Kind == NflMonitoringRuleKind.Exclude && r.GameKey == key))
                        {
                            _rules.Insert(new NflMonitoringRule { Kind = NflMonitoringRuleKind.Exclude, GameKey = key, Added = DateTime.UtcNow });
                        }
                    }
                }
            }

            foreach (var seriesId in episodes.Select(e => e.SeriesId).Distinct())
            {
                Apply(_seriesService.GetSeries(seriesId));
            }
        }

        // Season, week or team switches. Turning a scope off removes rules for
        // exactly that scope and excludes any of its games that a broader rule
        // still covers, so the switch reflects what the owner sees.
        public void SetScope(int year, int? week, string team, bool monitored)
        {
            var scope = new NflMonitoringRule { Kind = NflMonitoringRuleKind.Games, FromYear = year, ToYear = year, Week = week, Team = team };
            Validate(scope);

            if (monitored)
            {
                Add(scope);
                return;
            }

            lock (_lock)
            {
                var games = GamesFor(scope).ToList();
                var rules = _rules.All().ToList();

                foreach (var rule in rules.Where(r => r.SameScope(scope) ||
                                                      (r.Kind == NflMonitoringRuleKind.Game && games.Any(g => g.GameKey == r.GameKey)) ||
                                                      (r.Kind == NflMonitoringRuleKind.Games && r.FromYear == year && r.ToYear == year && Narrower(r, scope))))
                {
                    _rules.Delete(rule.Id);
                }

                rules = _rules.All().ToList();
                foreach (var game in games.Where(g => Desired(rules, g)))
                {
                    _rules.Insert(new NflMonitoringRule { Kind = NflMonitoringRuleKind.Exclude, GameKey = game.GameKey, Added = DateTime.UtcNow });
                }
            }

            ApplyAll();
        }

        private static bool Narrower(NflMonitoringRule rule, NflMonitoringRule scope)
        {
            return (!scope.Week.HasValue || rule.Week == scope.Week) &&
                   (string.IsNullOrEmpty(scope.Team) || string.Equals(rule.Team, scope.Team, StringComparison.OrdinalIgnoreCase));
        }

        public void ApplyAll()
        {
            foreach (var season in _seriesService.GetAllSeries().Where(s => NflMetaCatalog.IsSeason(s.TvdbId)))
            {
                Apply(season);
            }
        }

        public void Apply(Series season)
        {
            if (season == null || !NflMetaCatalog.IsSeason(season.TvdbId))
            {
                return;
            }

            var rules = _rules.All().ToList();
            var episodes = _episodeService.GetEpisodeBySeries(season.Id);
            var changed = new List<Episode>();
            var newlyMonitored = false;

            foreach (var episode in episodes)
            {
                var desired = Desired(rules, Info(episode, season));
                if (episode.Monitored != desired)
                {
                    episode.Monitored = desired;
                    changed.Add(episode);
                    newlyMonitored |= desired && episode.EpisodeFileId == 0;
                }
            }

            if (changed.Any())
            {
                _episodeService.UpdateEpisodes(changed);
            }

            var seasonMonitored = episodes.Any(e => e.Monitored);
            var weeksChanged = false;
            foreach (var week in season.Seasons)
            {
                var weekMonitored = episodes.Any(e => e.SeasonNumber == week.SeasonNumber && e.Monitored);
                if (week.Monitored != weekMonitored)
                {
                    week.Monitored = weekMonitored;
                    weeksChanged = true;
                }
            }

            if (season.Monitored != seasonMonitored || weeksChanged)
            {
                season.Monitored = seasonMonitored;
                _seriesService.UpdateSeries(season, false);
            }

            if (changed.Any())
            {
                _logger.Info("NFL {0}: {1} game selection changes from saved rules", Year(season), changed.Count);
            }

            if (newlyMonitored)
            {
                // Never search the whole selection at once. The NFL backlog sends one
                // game-date request per run, on its cooldown and daily budget.
                _commandQueue.Push(new SearchNflBacklogCommand());
            }
        }

        public List<string> Sources(NflGameInfo game)
        {
            return _rules.All().Where(r => r.Kind != NflMonitoringRuleKind.Exclude && r.Matches(game)).Select(Describe).ToList();
        }

        public void Handle(EpisodeInfoRefreshedEvent message)
        {
            if (message.Added.Any() || message.Updated.Any())
            {
                Apply(_seriesService.GetSeries(message.Series.Id));
            }
        }

        // With "Unmonitor deleted games" on, a game the owner deletes gets an
        // exclusion. Otherwise its saved selection would monitor it again on the
        // next refresh and download it again. Files missing from disk are left
        // alone, because an unavailable mount must not turn off a whole library.
        public void Handle(EpisodeFileDeletedEvent message)
        {
            if (!_config.AutoUnmonitorPreviouslyDownloadedEpisodes ||
                message.Reason == DeleteMediaFileReason.Upgrade ||
                message.Reason == DeleteMediaFileReason.ManualOverride ||
                message.Reason == DeleteMediaFileReason.MissingFromDisk)
            {
                return;
            }

            var file = message.EpisodeFile;
            var episodes = file.Episodes != null && file.Episodes.IsLoaded ? file.Episodes.Value : _episodeService.GetEpisodesByFileId(file.Id);
            var ids = episodes.Where(e => !string.IsNullOrEmpty(e.NflMetaGameKey)).Select(e => e.Id).ToList();
            if (ids.Any())
            {
                SetGames(ids, false);
            }
        }

        public static bool Desired(IEnumerable<NflMonitoringRule> rules, NflGameInfo game)
        {
            if (game == null)
            {
                return false;
            }

            var list = rules as IList<NflMonitoringRule> ?? rules.ToList();
            return list.Any(r => r.Kind != NflMonitoringRuleKind.Exclude && r.Matches(game)) &&
                   !list.Any(r => r.Kind == NflMonitoringRuleKind.Exclude && r.Matches(game));
        }

        public static string Describe(NflMonitoringRule rule)
        {
            if (rule.Kind == NflMonitoringRuleKind.Game)
            {
                return "This game";
            }

            var years = rule.FromYear.HasValue && rule.FromYear == rule.ToYear
                ? rule.FromYear.Value.ToString()
                : rule.FromYear.HasValue && !rule.ToYear.HasValue ? $"{rule.FromYear}+" : $"{rule.FromYear}–{rule.ToYear}";
            var scope = string.IsNullOrEmpty(rule.Team) ? "All games" : rule.Team;
            return rule.Week.HasValue ? $"{scope} {years} {NflWeekName(rule.Week.Value)}" : $"{scope} {years}";
        }

        public static string NflWeekName(int week)
        {
            switch (week)
            {
                case 89: return "Tiebreaker";
                case 90: return "Wild Card";
                case 91: return "Divisional";
                case 92: return "Conference Championships";
                case 93: return "Super Bowl";
                case 94: return "Championship";
                default: return $"Week {week}";
            }
        }

        public static int Year(Series season) => -season.TvdbId;

        private NflGameInfo Info(Episode episode, Series season = null)
        {
            season ??= _seriesService.GetSeries(episode.SeriesId);
            return NflGameInfo.From(episode, Year(season));
        }

        private IEnumerable<NflGameInfo> GamesFor(NflMonitoringRule rule)
        {
            foreach (var season in _seriesService.GetAllSeries().Where(s => NflMetaCatalog.IsSeason(s.TvdbId)))
            {
                var year = Year(season);
                if ((rule.FromYear.HasValue && year < rule.FromYear) || (rule.ToYear.HasValue && year > rule.ToYear))
                {
                    continue;
                }

                foreach (var episode in _episodeService.GetEpisodeBySeries(season.Id))
                {
                    var game = NflGameInfo.From(episode, year);
                    if (game != null && rule.Matches(game))
                    {
                        yield return game;
                    }
                }
            }
        }

        private static void Validate(NflMonitoringRule rule)
        {
            if (rule == null)
            {
                throw new ArgumentException("A selection rule is required.");
            }

            if (rule.Kind == NflMonitoringRuleKind.Games)
            {
                if (!rule.FromYear.HasValue)
                {
                    throw new ArgumentException("Choose the first season for this selection.");
                }

                if (rule.FromYear < 1920 || rule.FromYear > 2100 || (rule.ToYear.HasValue && rule.ToYear < rule.FromYear))
                {
                    throw new ArgumentException("The season range is invalid.");
                }

                if (rule.Week.HasValue && (rule.FromYear != rule.ToYear || rule.Week < 1 || (rule.Week > 30 && rule.Week < 89) || rule.Week > 94))
                {
                    throw new ArgumentException("A week selection applies to one season.");
                }

                rule.Team = string.IsNullOrWhiteSpace(rule.Team) ? null : rule.Team.Trim().ToUpperInvariant();
                rule.GameKey = null;
            }
            else
            {
                if (string.IsNullOrWhiteSpace(rule.GameKey))
                {
                    throw new ArgumentException("A game selection requires an NFLMeta game key.");
                }

                rule.FromYear = null;
                rule.ToYear = null;
                rule.Week = null;
                rule.Team = null;
            }
        }
    }
}
