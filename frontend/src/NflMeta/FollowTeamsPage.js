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
  const [saving, setSaving] = useState(false);

  useEffect(() => {
    createAjaxRequest({ url: '/series', method: 'GET', dataType: 'json' }).request.done((items) => {
      setSeasons(items.filter((series) => series.tvdbId <= -1920 && series.tvdbId >= -2100));
    });
  }, []);

  const onTeamChange = (team) => {
    const next = selected.includes(team) ? selected.filter((item) => item !== team) : [...selected, team];
    setSelected(next);
    window.localStorage.setItem('gridironarr.followedTeams', JSON.stringify(next));
    setSaving(true);
    Promise.all(seasons.map((season) => createAjaxRequest({
      url: `/nflmeta/series/${season.id}/follow-team`,
      method: 'POST',
      data: JSON.stringify({ teams: next }),
      dataType: 'json'
    }).request)).finally(() => setSaving(false));
  };

  return (
    <PageContent title="Follow NFL Teams">
      <PageContentBody>
        <p>Select one or more teams. Their games will be monitored across every NFL season in your library; clearing a team stops monitoring its games.</p>
        {saving && <p>Updating monitored games…</p>}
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
