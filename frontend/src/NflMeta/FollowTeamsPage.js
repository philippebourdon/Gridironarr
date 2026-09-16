import React, { useEffect, useState } from 'react';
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

function FollowTeamsPage() {
  const [selected, setSelected] = useState(() => JSON.parse(window.localStorage.getItem('gridironarr.followedTeams') || '[]'));
  const [seasons, setSeasons] = useState([]);
  const [selectedSeasons, setSelectedSeasons] = useState(() => JSON.parse(window.localStorage.getItem('gridironarr.followedSeasons') || '[]'));
  const [saving, setSaving] = useState(false);

  useEffect(() => {
    createAjaxRequest({ url: '/series', method: 'GET', dataType: 'json' }).request.done((items) => {
      setSeasons(items.filter((series) => series.tvdbId <= -1920 && series.tvdbId >= -2100));
    });
  }, []);

  useEffect(() => {
    if (!selectedSeasons.length && seasons.length) {
      const all = seasons.map((season) => season.id);
      setSelectedSeasons(all);
      window.localStorage.setItem('gridironarr.followedSeasons', JSON.stringify(all));
    }
  }, [seasons, selectedSeasons.length]);

  const applySelection = (nextTeams, nextSeasons) => {
    setSaving(true);
    Promise.all(seasons.map((season) => createAjaxRequest({
      url: `/nflmeta/series/${season.id}/follow-team`,
      method: 'POST',
      data: JSON.stringify({ teams: nextSeasons.includes(season.id) ? nextTeams : [] }),
      dataType: 'json'
    }).request)).finally(() => setSaving(false));
  };

  const onTeamChange = (team) => {
    const next = selected.includes(team) ? selected.filter((item) => item !== team) : [...selected, team];
    setSelected(next);
    window.localStorage.setItem('gridironarr.followedTeams', JSON.stringify(next));
    applySelection(next, selectedSeasons);
  };

  const onSeasonChange = (seasonId) => {
    const next = selectedSeasons.includes(seasonId) ? selectedSeasons.filter((id) => id !== seasonId) : [...selectedSeasons, seasonId];
    setSelectedSeasons(next);
    window.localStorage.setItem('gridironarr.followedSeasons', JSON.stringify(next));
    applySelection(selected, next);
  };

  return (
    <PageContent title="Follow NFL Teams">
      <PageContentBody>
        <p>Choose seasons first, then choose the teams you want to follow in those seasons. Changes apply immediately.</p>
        <p>
          {selected.length ?
            `Following ${selected.length} team${selected.length === 1 ? '' : 's'} in ${selectedSeasons.length} selected season${selectedSeasons.length === 1 ? '' : 's'}.` :
            'No teams are currently selected.'}
        </p>
        {saving && <p>Updating monitored games…</p>}
        <h3>Seasons</h3>
        <p>Choose which NFL seasons the selected teams should follow.</p>
        <div style={{ display: 'flex', flexWrap: 'wrap', gap: '8px', maxWidth: '900px', marginBottom: '24px' }}>
          {seasons.sort((a, b) => a.year - b.year).map((season) => (
            <label key={season.id} style={{ display: 'flex', alignItems: 'center', gap: '6px', padding: '8px 10px', border: '1px solid var(--borderColor)', borderRadius: '4px' }}>
              <input
                type="checkbox"
                checked={selectedSeasons.includes(season.id)}
                onChange={() => onSeasonChange(season.id)}
              />
              {season.year}
            </label>
          ))}
        </div>
        <h3>Teams</h3>
        <div style={{ display: 'grid', gridTemplateColumns: 'repeat(auto-fit, minmax(220px, 1fr))', gap: '12px', maxWidth: '900px' }}>
          {teams.map((team) => (
            <label key={team} style={{ display: 'flex', alignItems: 'center', gap: '8px', padding: '10px', border: '1px solid var(--borderColor)', borderRadius: '4px' }}>
              <input
                type="checkbox"
                checked={selected.includes(team)}
                onChange={() => onTeamChange(team)}
              />
              {team}
            </label>
          ))}
        </div>
      </PageContentBody>
    </PageContent>
  );
}

export default FollowTeamsPage;
