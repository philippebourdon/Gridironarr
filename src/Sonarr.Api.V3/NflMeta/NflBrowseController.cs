using System;
using System.Collections.Generic;
using System.Linq;
using Microsoft.AspNetCore.Mvc;
using NzbDrone.Core.MediaFiles;
using NzbDrone.Core.MetadataSource.NflMeta;
using NzbDrone.Core.MetadataSource.NflMeta.Monitoring;
using NzbDrone.Core.Tv;
using Sonarr.Http;

namespace Sonarr.Api.V3.NflMeta
{
    // Browsing and game selection for Gridironarr. There is no search: every
    // season, week and game comes from the synced NFLMeta catalogue.
    [V3ApiController("nflmeta")]
    public class NflBrowseController : Controller
    {
        private readonly ISeriesService _seriesService;
        private readonly IEpisodeService _episodeService;
        private readonly INflMonitoringService _monitoring;
        private readonly IRenameEpisodeFileService _renameService;

        public NflBrowseController(ISeriesService seriesService,
                                   IEpisodeService episodeService,
                                   INflMonitoringService monitoring,
                                   IRenameEpisodeFileService renameService)
        {
            _seriesService = seriesService;
            _episodeService = episodeService;
            _monitoring = monitoring;
            _renameService = renameService;
        }

        // Library-wide rename preview. Only lists what would change; renaming
        // happens when the owner confirms (RenameSeries command).
        [HttpGet("rename")]
        public IActionResult RenamePreview()
        {
            var seasons = NflSeasons()
                .Select(season => new { Season = season, Files = _renameService.GetRenamePreviews(season.Id) })
                .Where(s => s.Files.Count > 0)
                .OrderByDescending(s => NflMonitoringService.Year(s.Season))
                .Select(s => new
                {
                    SeriesId = s.Season.Id,
                    Year = NflMonitoringService.Year(s.Season),
                    Files = s.Files.Count,
                    Examples = s.Files.Take(3).Select(f => new { f.ExistingPath, f.NewPath }).ToList()
                })
                .ToList();

            return Ok(new { Files = seasons.Sum(s => s.Files), Seasons = seasons });
        }

        [HttpGet("browse")]
        public IActionResult Seasons()
        {
            var seasons = NflSeasons().Select(season =>
            {
                var games = _episodeService.GetEpisodeBySeries(season.Id);
                return new
                {
                    SeriesId = season.Id,
                    Year = NflMonitoringService.Year(season),
                    season.TitleSlug,
                    TotalGames = games.Count,
                    MonitoredGames = games.Count(g => g.Monitored),
                    DownloadedGames = games.Count(g => g.HasFile),
                    MissingGames = games.Count(g => g.Monitored && !g.HasFile && Aired(g)),
                    PlayoffGames = games.Count(g => g.SeasonNumber >= 89)
                };
            }).OrderByDescending(s => s.Year).ToList();

            return Ok(seasons);
        }

        [HttpGet("browse/{year:int}")]
        public IActionResult Season(int year)
        {
            var season = NflSeasons().FirstOrDefault(s => NflMonitoringService.Year(s) == year);
            if (season == null)
            {
                return NotFound(new { Message = $"NFL {year} is not in your library yet." });
            }

            var rules = _monitoring.All();
            var names = TeamNames();
            var weeks = _episodeService.GetEpisodeBySeries(season.Id)
                .GroupBy(g => g.SeasonNumber)
                .OrderBy(w => w.Key)
                .Select(week => new
                {
                    Week = week.Key,
                    Name = NflMonitoringService.NflWeekName(week.Key),
                    Games = week.OrderBy(g => g.AirDateUtc).ThenBy(g => g.EpisodeNumber).Select(g =>
                    {
                        var info = NflGameInfo.From(g, year);
                        return new
                        {
                            EpisodeId = g.Id,
                            GameKey = g.NflMetaGameKey,
                            g.Title,
                            g.AirDate,
                            Kickoff = g.NflKickoffUtc,
                            Status = g.NflGameStatus,
                            g.Monitored,
                            g.HasFile,
                            Away = info?.AwayTeam,
                            Home = info?.HomeTeam,
                            AwayName = info?.AwayName,
                            HomeName = info?.HomeName,
                            Sources = info == null ? new List<string>() : rules.Where(r => r.Kind != NflMonitoringRuleKind.Exclude && r.Matches(info)).Select(r => Label(r, names)).ToList(),
                            Excluded = info != null && rules.Any(r => r.Kind == NflMonitoringRuleKind.Exclude && r.Matches(info))
                        };
                    }).ToList()
                }).ToList();

            var teams = weeks.SelectMany(w => w.Games)
                .SelectMany(g => new[] { (Code: g.Away, Name: g.AwayName), (Code: g.Home, Name: g.HomeName) })
                .Where(t => !string.IsNullOrEmpty(t.Code))
                .GroupBy(t => t.Code)
                .Select(t => new { Code = t.Key, Name = t.First().Name })
                .OrderBy(t => t.Name)
                .ToList();

            return Ok(new { SeriesId = season.Id, Year = year, season.TitleSlug, Teams = teams, Weeks = weeks });
        }

        [HttpGet("browse/teams")]
        public IActionResult Teams([FromQuery] List<int> years)
        {
            var selected = NflSeasons().Where(s => years == null || years.Count == 0 || years.Contains(NflMonitoringService.Year(s)));
            var teams = new Dictionary<string, (string Name, int Year, SortedSet<int> Years)>(StringComparer.OrdinalIgnoreCase);

            foreach (var season in selected)
            {
                var year = NflMonitoringService.Year(season);
                foreach (var info in _episodeService.GetEpisodeBySeries(season.Id).Select(g => NflGameInfo.From(g, year)).Where(i => i != null))
                {
                    foreach (var (code, name) in new[] { (info.AwayTeam, info.AwayName), (info.HomeTeam, info.HomeName) })
                    {
                        if (string.IsNullOrEmpty(code))
                        {
                            continue;
                        }

                        if (!teams.TryGetValue(code, out var team))
                        {
                            team = (name, year, new SortedSet<int>());
                        }

                        // Show the most recent name for franchises that moved or renamed.
                        if (year >= team.Year)
                        {
                            team = (name, year, team.Years);
                        }

                        team.Years.Add(year);
                        teams[code] = team;
                    }
                }
            }

            return Ok(teams.Select(t => new { Code = t.Key, t.Value.Name, Years = t.Value.Years.ToList() }).OrderBy(t => t.Name).ToList());
        }

        [HttpGet("rules")]
        public IActionResult Rules()
        {
            var names = TeamNames();
            return Ok(_monitoring.All()
                .Where(r => r.Kind != NflMonitoringRuleKind.Exclude)
                .OrderBy(r => r.Kind)
                .ThenByDescending(r => r.FromYear)
                .ThenBy(r => r.Team)
                .Select(r => new
                {
                    r.Id,
                    r.Kind,
                    r.FromYear,
                    r.ToYear,
                    r.Week,
                    r.Team,
                    r.GameKey,
                    Description = Label(r, names)
                }).ToList());
        }

        [HttpPost("rules")]
        public IActionResult AddRules([FromBody] NflSelectionResource selection)
        {
            var years = selection?.Years?.Distinct().OrderBy(y => y).ToList() ?? new List<int>();
            var teams = selection?.Teams?.Where(t => !string.IsNullOrWhiteSpace(t)).Select(t => t.Trim().ToUpperInvariant()).Distinct().ToList() ?? new List<string>();
            if (!years.Any() && !(selection?.FutureSeasons ?? false))
            {
                return BadRequest(new { Message = "Choose at least one season." });
            }

            var scopes = teams.Any() ? teams.Cast<string>().ToList() : new List<string> { null };

            try
            {
                foreach (var team in scopes)
                {
                    foreach (var year in years)
                    {
                        _monitoring.Add(new NflMonitoringRule { Kind = NflMonitoringRuleKind.Games, FromYear = year, ToYear = year, Week = selection.Week, Team = team });
                    }

                    if (selection.FutureSeasons)
                    {
                        var current = NflSeasonDiscovery.SeasonYear(DateTime.UtcNow);
                        var from = Math.Max(years.Any() ? years.Max() : current, current) + 1;
                        _monitoring.Add(new NflMonitoringRule { Kind = NflMonitoringRuleKind.Games, FromYear = from, Team = team });
                    }
                }
            }
            catch (ArgumentException ex)
            {
                return BadRequest(new { ex.Message });
            }

            return Ok(new { Rules = _monitoring.All().Count(r => r.Kind != NflMonitoringRuleKind.Exclude) });
        }

        [HttpDelete("rules/{id:int}")]
        public IActionResult RemoveRule(int id)
        {
            _monitoring.Remove(id);
            return Ok(new { Saved = true });
        }

        [HttpPost("scope")]
        public IActionResult SetScope([FromBody] NflScopeResource scope)
        {
            try
            {
                _monitoring.SetScope(scope.Year, scope.Week, scope.Team, scope.Monitored);
            }
            catch (ArgumentException ex)
            {
                return BadRequest(new { ex.Message });
            }

            return Ok(new { Saved = true });
        }

        [HttpPost("games")]
        public IActionResult SetGames([FromBody] NflGamesResource games)
        {
            if (games?.EpisodeIds == null || !games.EpisodeIds.Any())
            {
                return BadRequest(new { Message = "Choose at least one game." });
            }

            _monitoring.SetGames(games.EpisodeIds, games.Monitored);
            return Ok(new { Saved = true });
        }

        private static string Label(NflMonitoringRule rule, Dictionary<string, string> names)
        {
            var description = NflMonitoringService.Describe(rule);
            return !string.IsNullOrEmpty(rule.Team) && names.TryGetValue(rule.Team, out var name)
                ? string.Concat(name, description.AsSpan(rule.Team.Length))
                : description;
        }

        // The most recent name for each franchise code, such as LV = Las Vegas Raiders.
        private Dictionary<string, string> TeamNames()
        {
            var names = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
            foreach (var season in NflSeasons().OrderByDescending(NflMonitoringService.Year).Take(3))
            {
                var year = NflMonitoringService.Year(season);
                foreach (var info in _episodeService.GetEpisodeBySeries(season.Id).Select(g => NflGameInfo.From(g, year)).Where(i => i != null))
                {
                    if (!string.IsNullOrEmpty(info.AwayTeam))
                    {
                        names.TryAdd(info.AwayTeam, info.AwayName);
                    }

                    if (!string.IsNullOrEmpty(info.HomeTeam))
                    {
                        names.TryAdd(info.HomeTeam, info.HomeName);
                    }
                }
            }

            return names;
        }

        private IEnumerable<NzbDrone.Core.Tv.Series> NflSeasons() => _seriesService.GetAllSeries().Where(s => NflMetaCatalog.IsSeason(s.TvdbId));

        private static bool Aired(Episode game) => game.AirDateUtc.HasValue && game.AirDateUtc.Value <= DateTime.UtcNow;
    }

    public class NflSelectionResource
    {
        public List<int> Years { get; set; }
        public List<string> Teams { get; set; }
        public int? Week { get; set; }
        public bool FutureSeasons { get; set; }
    }

    public class NflScopeResource
    {
        public int Year { get; set; }
        public int? Week { get; set; }
        public string Team { get; set; }
        public bool Monitored { get; set; }
    }

    public class NflGamesResource
    {
        public List<int> EpisodeIds { get; set; }
        public bool Monitored { get; set; }
    }
}
