import React, { useEffect, useMemo, useState } from 'react';
import PageContent from 'Components/Page/PageContent';
import PageContentBody from 'Components/Page/PageContentBody';
import createAjaxRequest from 'Utilities/createAjaxRequest';

const teams = [
  'Arizona Cardinals', 'Atlanta Falcons', 'Baltimore Ravens', 'Buffalo Bills',
  'Carolina Panthers', 'Chicago Bears', 'Cincinnati Bengals', 'Cleveland Browns',
  'Dallas Cowboys', 'Denver Broncos', 'Detroit Lions', 'Green Bay Packers',
  'Houston Texans', 'Indianapolis Colts', 'Jacksonville Jaguars', 'Kansas City Chiefs',
  'Las Vegas Raiders', 'Los Angeles Chargers', 'Los Angeles Rams', 'Miami Dolphins',
  'Minnesota Vikings', 'New England Patriots', 'New Orleans Saints', 'New York Giants',
  'New York Jets', 'Philadelphia Eagles', 'Pittsburgh Steelers', 'San Francisco 49ers',
  'Seattle Seahawks', 'Tampa Bay Buccaneers', 'Tennessee Titans', 'Washington Commanders'
];

const teamColors = {
  'Arizona Cardinals': '#97233f', 'Atlanta Falcons': '#a71930', 'Baltimore Ravens': '#241773',
  'Buffalo Bills': '#00338d', 'Carolina Panthers': '#0085ca', 'Chicago Bears': '#0b162a',
  'Cincinnati Bengals': '#fb4f14', 'Cleveland Browns': '#311d00', 'Dallas Cowboys': '#003594',
  'Denver Broncos': '#fb4f14', 'Detroit Lions': '#0076b6', 'Green Bay Packers': '#203731',
  'Houston Texans': '#03202f', 'Indianapolis Colts': '#002c5f', 'Jacksonville Jaguars': '#006778',
  'Kansas City Chiefs': '#e31837', 'Las Vegas Raiders': '#a5acaf', 'Los Angeles Chargers': '#0080c6',
  'Los Angeles Rams': '#003594', 'Miami Dolphins': '#008e97', 'Minnesota Vikings': '#4f2683',
  'New England Patriots': '#002244', 'New Orleans Saints': '#d3bc8d', 'New York Giants': '#0b2265',
  'New York Jets': '#125740', 'Philadelphia Eagles': '#004c54', 'Pittsburgh Steelers': '#ffb612',
  'San Francisco 49ers': '#aa0000', 'Seattle Seahawks': '#69be28', 'Tampa Bay Buccaneers': '#d50a0a',
  'Tennessee Titans': '#4b92db', 'Washington Commanders': '#5a1414'
};

function teamTextColor(color) {
  const value = color.replace('#', '');
  const red = parseInt(value.substring(0, 2), 16);
  const green = parseInt(value.substring(2, 4), 16);
  const blue = parseInt(value.substring(4, 6), 16);
  return ((red * 299) + (green * 587) + (blue * 114)) / 1000 > 155 ? '#111' : '#fff';
}

function getTeamColor(team) {
  return teamColors[team] || '#35c5f4';
}

function readJson(key, fallback) {
  try {
    return JSON.parse(window.localStorage.getItem(key) || JSON.stringify(fallback));
  } catch (error) {
    return fallback;
  }
}

function FollowTeamsPage() {
  const [seasons, setSeasons] = useState([]);
  const [selectedSeasons, setSelectedSeasons] = useState(() => readJson('gridironarr.followedSeasonsV2', []));
  const [seasonTeams, setSeasonTeams] = useState(() => readJson('gridironarr.followedTeamsBySeason', {}));
  const [availableTeamsBySeason, setAvailableTeamsBySeason] = useState({});
  const [monitoringStatuses, setMonitoringStatuses] = useState({});
  const [activeSeasonId, setActiveSeasonId] = useState(null);
  const [draftTeams, setDraftTeams] = useState([]);
  const [saving, setSaving] = useState(false);
  const [expandedMonitoring, setExpandedMonitoring] = useState({});

  useEffect(() => {
    const loadSeasons = () => createAjaxRequest({ url: '/series', method: 'GET', dataType: 'json' }).request.done((items) => {
      const nflSeasons = items
        .filter((series) => series.tvdbId <= -1920 && series.tvdbId >= -2100)
        .sort((a, b) => a.year - b.year);
      setSeasons(nflSeasons);
      const storedSeasons = readJson('gridironarr.followedSeasonsV2', null);
      const initial = storedSeasons && storedSeasons.length ?
        storedSeasons :
        nflSeasons.filter((season) => season.year === new Date().getFullYear()).map((season) => season.id);
      setSelectedSeasons(initial);
      setActiveSeasonId(initial[0] || nflSeasons[0]?.id || null);
      window.localStorage.setItem('gridironarr.followedSeasonsV2', JSON.stringify(initial));
      Promise.all(nflSeasons.map((season) => createAjaxRequest({
        url: `/nflmeta/series/${season.id}/follow-team`, method: 'GET', dataType: 'json'
      }).request)).then((statuses) => {
        const nextAvailable = {};
        const nextStatuses = {};
        statuses.forEach((status, index) => {
          nextStatuses[nflSeasons[index].id] = status;
          if (status.availableTeams?.length) {
            nextAvailable[nflSeasons[index].id] = status.availableTeams;
          }
        });
        setAvailableTeamsBySeason(nextAvailable);
        setMonitoringStatuses(nextStatuses);
      });
    });
    createAjaxRequest({ url: '/nflmeta/seasons/sync', method: 'POST', data: JSON.stringify({}), dataType: 'json' }).request.always(loadSeasons);
  }, []);

  const activeTeams = draftTeams;
  const availableTeams = availableTeamsBySeason[activeSeasonId] || teams;
  const monitoredSeasons = useMemo(() => seasons
    .filter((season) => (seasonTeams[season.id] || []).length)
    .map((season) => ({ ...season, teams: seasonTeams[season.id] })), [seasons, seasonTeams]);
  const fullSeasonMonitoring = seasons.filter((season) => {
    const status = monitoringStatuses[season.id];
    return status && status.monitoredGames === status.totalGames && !seasonTeams[season.id];
  });
  const individualGames = seasons.flatMap((season) => {
    const status = monitoringStatuses[season.id];
    if (!status || !status.games?.length || seasonTeams[season.id] || status.monitoredGames === status.totalGames) {
      return [];
    }
    return status.games.map((game) => ({ ...game, seasonId: season.id, year: season.year }));
  });

  const saveSeasonTeams = (seasonId, nextTeams) => {
    const nextMap = { ...seasonTeams, [seasonId]: nextTeams };
    if (!nextTeams.length) {
      delete nextMap[seasonId];
    }
    setSeasonTeams(nextMap);
    window.localStorage.setItem('gridironarr.followedTeamsBySeason', JSON.stringify(nextMap));
    setSaving(true);
    createAjaxRequest({
      url: `/nflmeta/series/${seasonId}/follow-team`, method: 'POST',
      data: JSON.stringify({ teams: nextTeams }), dataType: 'json'
    }).request.always(() => setSaving(false));
  };

  const toggleSeason = (seasonId) => {
    const next = selectedSeasons.includes(seasonId) ?
      selectedSeasons.filter((id) => id !== seasonId) :
      [...selectedSeasons, seasonId];
    setSelectedSeasons(next);
    window.localStorage.setItem('gridironarr.followedSeasonsV2', JSON.stringify(next));
    if (next.includes(seasonId)) {
      setActiveSeasonId(seasonId);
      setDraftTeams(seasonTeams[seasonId] || []);
    }
  };

  const selectAllSeasons = () => {
    const next = seasons.map((season) => season.id);
    setSelectedSeasons(next);
    window.localStorage.setItem('gridironarr.followedSeasonsV2', JSON.stringify(next));
    setActiveSeasonId(next[0] || null);
    setDraftTeams(seasonTeams[next[0]] || []);
  };

  const clearAllSeasons = () => {
    selectedSeasons.forEach((seasonId) => saveSeasonTeams(seasonId, []));
    setSelectedSeasons([]);
    window.localStorage.setItem('gridironarr.followedSeasonsV2', '[]');
    setActiveSeasonId(null);
    setDraftTeams([]);
  };

  const toggleTeam = (team) => {
    if (!activeSeasonId) {
      return;
    }
    const next = draftTeams.includes(team) ?
      draftTeams.filter((item) => item !== team) :
      [...draftTeams, team];
    setDraftTeams(next);
  };

  const applyActiveToSelected = () => {
    if (!selectedSeasons.length || !activeSeasonId || !draftTeams.length) {
      return;
    }
    const nextMap = { ...seasonTeams };
    selectedSeasons.forEach((seasonId) => {
      nextMap[seasonId] = draftTeams;
    });
    setSeasonTeams(nextMap);
    window.localStorage.setItem('gridironarr.followedTeamsBySeason', JSON.stringify(nextMap));
    setSaving(true);
    Promise.all(selectedSeasons.map((seasonId) => createAjaxRequest({
      url: `/nflmeta/series/${seasonId}/follow-team`, method: 'POST',
      data: JSON.stringify({ teams: draftTeams }), dataType: 'json'
    }).request)).finally(() => setSaving(false));
    setSelectedSeasons([]);
    setActiveSeasonId(null);
    setDraftTeams([]);
    window.localStorage.setItem('gridironarr.followedSeasonsV2', '[]');
  };

  const selectAllTeams = () => setDraftTeams(availableTeams);

  const clearAllTeams = () => setDraftTeams([]);

  const clearAllMonitoring = () => {
    Object.keys(seasonTeams).forEach((seasonId) => saveSeasonTeams(Number(seasonId), []));
    setSeasonTeams({});
    window.localStorage.setItem('gridironarr.followedTeamsBySeason', '{}');
  };

  const clearSeasonMonitoring = (seasonId) => saveSeasonTeams(seasonId, []);

  const setAllMonitoringExpanded = (expanded) => {
    const next = {};
    monitoredSeasons.forEach((season) => {
      next[season.id] = expanded;
    });
    setExpandedMonitoring(next);
  };

  const removeMonitoring = (seasonId, team) => {
    const remaining = (seasonTeams[seasonId] || []).filter((item) => item !== team);
    saveSeasonTeams(seasonId, remaining);
    if (!remaining.length) {
      const nextSeasons = selectedSeasons.filter((id) => id !== seasonId);
      setSelectedSeasons(nextSeasons);
      window.localStorage.setItem('gridironarr.followedSeasonsV2', JSON.stringify(nextSeasons));
    }
  };

  const removeIndividualGame = (game) => {
    createAjaxRequest({
      url: `/episode/${game.id}`, method: 'PUT',
      data: JSON.stringify({ monitored: false }), dataType: 'json'
    }).request.done(() => {
      const current = monitoringStatuses[game.seasonId];
      if (!current) {
        return;
      }
      setMonitoringStatuses({
        ...monitoringStatuses,
        [game.seasonId]: {
          ...current,
          monitoredGames: current.monitoredGames - 1,
          games: current.games.filter((item) => item.id !== game.id)
        }
      });
    });
  };

  return (
    <PageContent title="Follow NFL Teams">
      <PageContentBody>
        <p>Build one selection on the left, then click Apply. The selection controls clear and the saved team-season follow appears on the right.</p>
        {saving && <p>Updating monitored games…</p>}
        <div style={{ display: 'flex', alignItems: 'flex-start', gap: '24px', flexWrap: 'wrap', background: 'var(--themeDarkColor)', padding: '20px', border: '1px solid var(--borderColor)', borderRadius: '8px' }}>
          <div style={{ flex: '1 1 650px', minWidth: '320px' }}>
            <h3 style={{ color: 'var(--sonarrBlue)', borderBottom: '2px solid var(--themeAlternateBlue)', paddingBottom: '6px' }}>Seasons</h3>
            <div style={{ display: 'flex', gap: '8px', marginBottom: '12px' }}>
              <button className="btn" style={{ background: '#1f78b4', borderColor: '#35c5f4', color: '#fff' }}
                type="button"
                onClick={selectAllSeasons}
              >Select all years</button>
              <button className="btn" style={{ background: '#9b3030', borderColor: '#e05a5a', color: '#fff' }}
                type="button"
                onClick={clearAllSeasons}
              >Clear all years</button>
            </div>
            <div style={{ display: 'flex', flexWrap: 'wrap', gap: '8px', maxWidth: '900px', marginBottom: '24px' }}>
              {seasons.map((season) => (
                <label key={season.id} style={{ display: 'flex', alignItems: 'center', gap: '6px', padding: '8px 10px', background: selectedSeasons.includes(season.id) ? 'var(--themeAlternateBlue)' : 'var(--themeLightColor)', border: `1px solid ${selectedSeasons.includes(season.id) ? 'var(--sonarrBlue)' : 'var(--dimColor)'}`, borderRadius: '5px', color: 'var(--defaultColor)' }}>
                  <input type="checkbox" style={{ accentColor: 'var(--sonarrBlue)' }}
                    checked={selectedSeasons.includes(season.id)}
                    onChange={() => toggleSeason(season.id)}
                  />
                  <button type="button" className="btn-link"
                    style={{ color: 'var(--defaultColor)', background: 'transparent', border: 0, padding: 0 }}
                    onClick={() => {
                      setActiveSeasonId(season.id);
                      setDraftTeams(seasonTeams[season.id] || []);
                    }}
                  >{season.year}</button>
                </label>
              ))}
            </div>
            <h3 style={{ color: 'var(--sonarrBlue)', borderBottom: '2px solid var(--themeAlternateBlue)', paddingBottom: '6px' }}>Teams for {seasons.find((season) => season.id === activeSeasonId)?.year || 'selected season'}</h3>
            <p>Choose a season and its teams. To use the same teams in several checked seasons, select them here and choose “Apply to selected years.”</p>
            <div style={{ display: 'flex', gap: '8px', marginBottom: '10px' }}>
              <button className="btn" style={{ background: '#7a43b6', borderColor: '#a77bd4', color: '#fff' }}
                type="button" onClick={selectAllTeams}
              >Select all teams</button>
              <button className="btn btn-default" type="button"
                onClick={clearAllTeams}
              >Clear all teams</button>
            </div>
            <button className="btn" style={{ background: '#238636', borderColor: '#3fb950', color: '#fff' }}
              type="button"
              onClick={applyActiveToSelected} disabled={!selectedSeasons.length || !activeSeasonId}
            >Apply selection</button>
            <div style={{ display: 'grid', gridTemplateColumns: 'repeat(auto-fit, minmax(220px, 1fr))', gap: '12px', maxWidth: '900px', marginTop: '12px' }}>
              {availableTeams.map((team) => (
                <label key={team} style={{ display: 'flex', alignItems: 'center', gap: '8px', padding: '10px', background: activeTeams.includes(team) ? getTeamColor(team) : 'var(--inputBackgroundColor)', border: `1px solid ${activeTeams.includes(team) ? getTeamColor(team) : 'var(--borderColor)'}`, borderRadius: '5px', color: activeTeams.includes(team) ? teamTextColor(getTeamColor(team)) : 'var(--defaultColor)' }}>
                  <input type="checkbox" checked={activeTeams.includes(team)}
                    onChange={() => toggleTeam(team)}
                  />
                  {team}
                </label>
              ))}
            </div>
          </div>
          <aside style={{ flex: '0 1 320px', minWidth: '280px', background: 'var(--themeLightColor)', border: '1px solid var(--successColor)', borderRadius: '8px', padding: '16px', color: 'var(--defaultColor)' }}>
            <h3 style={{ color: 'var(--successColor)', borderBottom: '2px solid var(--successColor)', paddingBottom: '6px' }}>Currently monitoring</h3>
            <p>Uncheck a card to stop following that team in that season.</p>
            <button className="btn" style={{ background: '#9b3030', borderColor: '#e05a5a', color: '#fff', marginBottom: '10px' }}
              type="button" onClick={clearAllMonitoring}
            >Clear all monitoring</button>
            <div style={{ display: 'flex', gap: '6px', marginBottom: '10px' }}>
              <button className="btn btn-default" type="button"
                onClick={() => setAllMonitoringExpanded(true)}
              >Expand all</button>
              <button className="btn btn-default" type="button"
                onClick={() => setAllMonitoringExpanded(false)}
              >Collapse all</button>
            </div>
            <h4>Season and team follows</h4>
            {fullSeasonMonitoring.map((season) => (
              <div key={`full-${season.id}`} style={{ padding: '9px', marginBottom: '6px', background: 'var(--inputBackgroundColor)', border: '1px solid var(--borderColor)', borderRadius: '5px' }}>
                {season.year} — all games monitored
              </div>
            ))}
            {monitoredSeasons.length ? monitoredSeasons.map((season) => {
              const expanded = expandedMonitoring[season.id];
              return (
                <div key={season.id} style={{ marginBottom: '8px', background: 'var(--inputBackgroundColor)', border: '1px solid var(--borderColor)', borderRadius: '5px', overflow: 'hidden' }}>
                  <div style={{ display: 'flex', alignItems: 'center', gap: '8px', padding: '9px' }}>
                    <button className="btn btn-link" type="button"
                      onClick={() => setExpandedMonitoring({ ...expandedMonitoring, [season.id]: !expanded })}
                    >
                      {expanded ? '▾' : '▸'} {season.year} ({season.teams.length} teams)
                    </button>
                    <button className="btn btn-default" type="button"
                      onClick={() => clearSeasonMonitoring(season.id)}
                    >Clear season</button>
                  </div>
                  {expanded && <div style={{ display: 'flex', flexWrap: 'wrap', gap: '6px', padding: '0 9px 9px' }}>
                    {season.teams.map((team) => (
                      <label key={`${season.id}-${team}`} style={{ display: 'flex', alignItems: 'center', gap: '5px', padding: '6px 8px', background: getTeamColor(team), border: `1px solid ${getTeamColor(team)}`, borderRadius: '4px', color: teamTextColor(getTeamColor(team)) }}>
                        <input type="checkbox" checked={true}
                          onChange={() => removeMonitoring(season.id, team)}
                        />
                        {team}
                      </label>
                    ))}
                  </div>}
                </div>
              );
            }) : null}
            {!fullSeasonMonitoring.length && !monitoredSeasons.length && <p>No season or team follows selected yet.</p>}
            <h4>Individual games</h4>
            {individualGames.length ? individualGames.map((game) => (
              <div key={game.id} style={{ display: 'flex', alignItems: 'center', gap: '7px', padding: '8px', marginBottom: '5px', background: 'var(--inputBackgroundColor)', border: '1px solid var(--borderColor)', borderRadius: '5px' }}>
                <input type="checkbox" checked={true}
                  onChange={() => removeIndividualGame(game)}
                />
                <span>{game.year} · Week {game.week} · {game.title}</span>
              </div>
            )) : <p>No individual games monitored.</p>}
          </aside>
        </div>
      </PageContentBody>
    </PageContent>
  );
}

export default FollowTeamsPage;
