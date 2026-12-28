import PropTypes from 'prop-types';
import React, { useCallback, useEffect, useMemo, useState } from 'react';
import Link from 'Components/Link/Link';
import PageContent from 'Components/Page/PageContent';
import PageContentBody from 'Components/Page/PageContentBody';
import createAjaxRequest from 'Utilities/createAjaxRequest';
import NflGameSearchModal from './NflGameSearchModal';
import NflRescanButton from './NflRescanButton';
import styles from './NflBrowse.css';

function request(url, method = 'GET', data) {
  return createAjaxRequest({
    url,
    method,
    dataType: 'json',
    data: data === undefined ? undefined : JSON.stringify(data),
    // An empty success body must not be treated as a failed save.
    converters: { 'text json': (raw) => (raw ? JSON.parse(raw) : null) }
  }).request;
}

function errorMessage(xhr, fallback) {
  return (xhr && xhr.responseJSON && xhr.responseJSON.message) || fallback;
}

function statusText(game, today) {
  if (game.hasFile) {
    return 'Downloaded';
  }

  if (game.status === 'inProgress') {
    return 'Live';
  }

  const aired = game.status === 'final' || game.status === 'result' || (game.airDate && game.airDate < today);

  if (aired) {
    return game.monitored ? 'Waiting for a release' : 'Aired';
  }

  return game.monitored ? 'Upcoming' : '';
}

function NflSeasonPage({ match }) {
  const year = parseInt(match.params.year);
  const today = new Date().toISOString().substring(0, 10);
  const [season, setSeason] = useState(null);
  const [team, setTeam] = useState(null);
  const [expanded, setExpanded] = useState({});
  const [isSaving, setIsSaving] = useState(false);
  const [error, setError] = useState(null);
  const [searchGame, setSearchGame] = useState(null);

  const load = useCallback(() => {
    return request(`/nflmeta/browse/${year}`)
      .done(setSeason)
      .fail((xhr) => setError(errorMessage(xhr, `NFL ${year} could not be loaded.`)));
  }, [year]);

  useEffect(() => {
    load();
  }, [load]);

  const save = useCallback((url, data, affects) => {
    setIsSaving(true);
    setError(null);

    // Show the change immediately; the reload confirms it or puts it back.
    if (affects) {
      setSeason((current) => current && {
        ...current,
        weeks: current.weeks.map((w) => ({
          ...w,
          games: w.games.map((g) => (affects(g, w) ? { ...g, monitored: data.monitored } : g))
        }))
      });
    }

    return request(url, 'POST', data)
      .then(load)
      .fail((xhr) => {
        setError(errorMessage(xhr, 'The selection could not be saved.'));
        load();
      })
      .always(() => setIsSaving(false));
  }, [load]);

  const weeks = useMemo(() => {
    if (!season) {
      return [];
    }

    return season.weeks.map((week) => ({
      ...week,
      games: team ? week.games.filter((g) => g.away === team || g.home === team) : week.games
    })).filter((week) => week.games.length);
  }, [season, team]);

  const allGames = weeks.flatMap((w) => w.games);
  const allMonitored = allGames.length > 0 && allGames.every((g) => g.monitored);
  const teamName = team && season ? (season.teams.find((t) => t.code === team) || {}).name : null;

  return (
    <PageContent title={`NFL ${year}`}>
      <PageContentBody>
        <div className={styles.toolbar}>
          <Link to="/">← All seasons</Link>
          {season && season.year === year ? (
            <NflRescanButton
              key={year}
              seriesId={season.seriesId}
              onComplete={load}
            />
          ) : null}
          {season ? <Link to={`/series/${season.titleSlug}`}>Files and history</Link> : null}
        </div>

        {error ? <div className={styles.message}>{error}</div> : null}

        {season ? (
          <>
            <div className={styles.panel}>
              <div className={styles.toolbar}>
                <span className={styles.panelTitle} style={{ margin: 0 }}>
                  {teamName ? `${teamName} games in ${year}` : `All games in ${year}`}
                </span>
                <label className={styles.chip}>
                  <input
                    type="checkbox"
                    className={styles.check}
                    checked={allMonitored}
                    disabled={isSaving}
                    onChange={() => {
                      const count = allGames.length;
                      // eslint-disable-next-line no-alert
                      if (!allMonitored && !window.confirm(`Monitor all ${count} games? Each game is a large download (often 5–10 GB). Already-aired games are searched one game day at a time.`)) {
                        return;
                      }

                      save('/nflmeta/scope', { year, team, monitored: !allMonitored }, (g) => !team || g.away === team || g.home === team);
                    }}
                  />
                  {allMonitored ? 'Monitored' : 'Monitor all'}
                </label>
              </div>

              <label className={styles.meta}>
                Team{' '}
                <select
                  className={styles.select}
                  value={team || ''}
                  onChange={(event) => setTeam(event.target.value || null)}
                >
                  <option value="">All teams</option>
                  {season.teams.map((t) => (
                    <option key={t.code} value={t.code}>{t.name}</option>
                  ))}
                </select>
              </label>
            </div>

            {weeks.map((week) => {
              const monitored = week.games.filter((g) => g.monitored).length;
              const downloaded = week.games.filter((g) => g.hasFile).length;
              const isOpen = expanded[week.week] || team != null;
              const whole = monitored === week.games.length;

              return (
                <div key={week.week} className={styles.week}>
                  <div className={styles.weekHeader}>
                    <input
                      type="checkbox"
                      className={styles.check}
                      title={whole ? `Stop monitoring ${week.name}` : `Monitor all of ${week.name}`}
                      checked={whole}
                      disabled={isSaving}
                      onChange={() => {
                        const ids = week.games.map((g) => g.episodeId);
                        const inWeek = (g) => ids.includes(g.episodeId);

                        if (team) {
                          save('/nflmeta/games', { episodeIds: ids, monitored: !whole }, inWeek);
                        } else {
                          save('/nflmeta/scope', { year, week: week.week, monitored: !whole }, inWeek);
                        }
                      }}
                    />
                    <button
                      type="button"
                      className={styles.weekName}
                      onClick={() => setExpanded({ ...expanded, [week.week]: !expanded[week.week] })}
                    >
                      {isOpen ? '▾' : '▸'} {week.name}{isOpen ? '' : ' · show games'}
                    </button>
                    <span className={styles.meta} style={{ margin: 0 }}>
                      {monitored}/{week.games.length} monitored · {downloaded} downloaded
                    </span>
                  </div>

                  {isOpen ? (
                    <div className={styles.games}>
                      {week.games.map((game) => (
                        <div key={game.episodeId} className={styles.game}>
                          <input
                            type="checkbox"
                            className={styles.check}
                            checked={game.monitored}
                            disabled={isSaving}
                            onChange={() => save('/nflmeta/games', { episodeIds: [game.episodeId], monitored: !game.monitored }, (g) => g.episodeId === game.episodeId)}
                          />
                          <span className={styles.meta} style={{ margin: 0 }}>{game.airDate}</span>
                          <span>
                            <div className={styles.matchup}>{game.title}</div>
                            {game.monitored && game.sources.length ? (
                              <div className={styles.sources}>Monitored by: {game.sources.join(', ')}</div>
                            ) : null}
                            {game.excluded ? <div className={styles.sources}>Turned off for this game</div> : null}
                          </span>
                          <span className={game.hasFile ? styles.downloaded : styles.status}>{statusText(game, today)}</span>
                          {game.airDate <= today ? (
                            <button
                              type="button"
                              className={styles.linkButton}
                              title="Search your indexers for this game and choose a release"
                              onClick={() => setSearchGame(game)}
                            >
                              Search
                            </button>
                          ) : null}
                        </div>
                      ))}
                    </div>
                  ) : null}
                </div>
              );
            })}
          </>
        ) : null}
        <NflGameSearchModal game={searchGame} onModalClose={() => setSearchGame(null)} />
      </PageContentBody>
    </PageContent>
  );
}

NflSeasonPage.propTypes = {
  match: PropTypes.object.isRequired
};

export default NflSeasonPage;
