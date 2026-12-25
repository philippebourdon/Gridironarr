import React, { useCallback, useEffect, useMemo, useState } from 'react';
import Link from 'Components/Link/Link';
import PageContent from 'Components/Page/PageContent';
import PageContentBody from 'Components/Page/PageContentBody';
import createAjaxRequest from 'Utilities/createAjaxRequest';
import NflTeamPicker from './NflTeamPicker';
import styles from './NflBrowse.css';

function request(url, method = 'GET', data) {
  return createAjaxRequest({
    url,
    method,
    dataType: 'json',
    data: data === undefined ? undefined : JSON.stringify(data)
  }).request;
}

function errorMessage(xhr, fallback) {
  return (xhr && xhr.responseJSON && xhr.responseJSON.message) || fallback;
}

function percent(part, total) {
  return total ? `${Math.round((part / total) * 100)}%` : '0%';
}

function decadeOf(year) {
  return Math.floor(year / 10) * 10;
}

function NflSeasonsPage() {
  const [seasons, setSeasons] = useState([]);
  const [rules, setRules] = useState([]);
  const [selected, setSelected] = useState([]);
  const [decade, setDecade] = useState(null);
  const [futureSeasons, setFutureSeasons] = useState(false);
  const [isPickingTeams, setIsPickingTeams] = useState(false);
  const [isSaving, setIsSaving] = useState(false);
  const [isLoading, setIsLoading] = useState(true);
  const [error, setError] = useState(null);

  const load = useCallback(() => {
    return Promise.all([
      request('/nflmeta/browse').done(setSeasons),
      request('/nflmeta/rules').done(setRules)
    ]).catch((xhr) => {
      setError(errorMessage(xhr, 'Seasons could not be loaded.'));
    }).finally(() => setIsLoading(false));
  }, []);

  useEffect(() => {
    load();
  }, [load]);

  const decades = useMemo(() => {
    return [...new Set(seasons.map((s) => decadeOf(s.year)))].sort((a, b) => b - a);
  }, [seasons]);

  const visible = useMemo(() => {
    return decade == null ? seasons : seasons.filter((s) => decadeOf(s.year) === decade);
  }, [seasons, decade]);

  const toggleYear = useCallback((year) => {
    setSelected((current) => (current.includes(year) ? current.filter((y) => y !== year) : [...current, year]));
  }, []);

  const save = useCallback((promise) => {
    setIsSaving(true);
    setError(null);

    return Promise.resolve(promise)
      .then(() => {
        setSelected([]);
        setIsPickingTeams(false);
        setFutureSeasons(false);
        return load();
      })
      .catch((xhr) => setError(errorMessage(xhr, 'The selection could not be saved.')))
      .finally(() => setIsSaving(false));
  }, [load]);

  const monitorAll = useCallback(() => {
    save(request('/nflmeta/rules', 'POST', { years: selected, futureSeasons }));
  }, [save, selected, futureSeasons]);

  const monitorTeams = useCallback((teams) => {
    save(request('/nflmeta/rules', 'POST', { years: selected, teams, futureSeasons }));
  }, [save, selected, futureSeasons]);

  const stopMonitoring = useCallback(() => {
    save(selected.reduce((chain, year) => {
      return chain.then(() => request('/nflmeta/scope', 'POST', { year, monitored: false }));
    }, Promise.resolve()));
  }, [save, selected]);

  const removeRule = useCallback((id) => {
    save(request(`/nflmeta/rules/${id}`, 'DELETE'));
  }, [save]);

  const gameRules = rules.filter((r) => r.kind === 'game');
  const scopeRules = rules.filter((r) => r.kind !== 'game');

  return (
    <PageContent title="NFL Seasons">
      <PageContentBody>
        <p className={styles.intro}>
          Choose which games Gridironarr downloads. Select one or more seasons
          to monitor every game or only certain teams, or open a season to pick
          weeks and individual games. Gridironarr finds and downloads monitored
          games automatically after they air.
        </p>

        {error ? <div className={styles.message}>{error}</div> : null}

        <div className={styles.panel}>
          <div className={styles.panelTitle}>Current selections</div>
          {scopeRules.length === 0 && gameRules.length === 0 ? (
            <div className={styles.meta}>Nothing is monitored yet.</div>
          ) : (
            <div className={styles.chips}>
              {scopeRules.map((rule) => (
                <span key={rule.id} className={styles.chipActive}>
                  {rule.description}
                  <button
                    type="button"
                    className={styles.chipRemove}
                    title="Remove this selection"
                    disabled={isSaving}
                    onClick={() => removeRule(rule.id)}
                  >
                    ×
                  </button>
                </span>
              ))}
              {gameRules.length ? (
                <span className={styles.chip}>
                  {gameRules.length} individually selected {gameRules.length === 1 ? 'game' : 'games'}
                </span>
              ) : null}
            </div>
          )}
        </div>

        {selected.length ? (
          <div className={styles.actionBar}>
            <strong>{selected.length} {selected.length === 1 ? 'season' : 'seasons'} selected</strong>
            <button type="button" className={styles.primary}
              disabled={isSaving} onClick={monitorAll}
            >
              Monitor all games
            </button>
            <button type="button" className={styles.primary}
              disabled={isSaving} onClick={() => setIsPickingTeams(true)}
            >
              Monitor teams…
            </button>
            <button type="button" className={styles.danger}
              disabled={isSaving} onClick={stopMonitoring}
            >
              Stop monitoring
            </button>
            <label className={styles.chip}>
              <input
                type="checkbox"
                className={styles.check}
                checked={futureSeasons}
                onChange={() => setFutureSeasons(!futureSeasons)}
              />
              Also future seasons
            </label>
            <button type="button" className={styles.button}
              onClick={() => setSelected([])}
            >
              Clear selection
            </button>
          </div>
        ) : null}

        {isPickingTeams ? (
          <NflTeamPicker
            years={selected}
            isSaving={isSaving}
            onApply={monitorTeams}
            onCancel={() => setIsPickingTeams(false)}
          />
        ) : null}

        <div className={styles.toolbar}>
          <button
            type="button"
            className={decade == null ? styles.chipActive : styles.chip}
            onClick={() => setDecade(null)}
          >
            All years
          </button>
          {decades.map((d) => (
            <button
              key={d}
              type="button"
              className={decade === d ? styles.chipActive : styles.chip}
              onClick={() => setDecade(d)}
            >
              {d}s
            </button>
          ))}
          <button
            type="button"
            className={styles.button}
            disabled={!visible.length}
            onClick={() => setSelected([...new Set([...selected, ...visible.map((s) => s.year)])])}
          >
            Select shown years
          </button>
        </div>

        {isLoading ? <div className={styles.meta}>Loading seasons…</div> : null}

        {!isLoading && !seasons.length ? (
          <div className={styles.panel}>
            No seasons yet. Connect NFLMeta and confirm your library under{' '}
            <Link to="/settings/nflmeta">Settings → NFLMeta</Link>.
          </div>
        ) : null}

        <div className={styles.grid}>
          {visible.map((season) => {
            const isSelected = selected.includes(season.year);

            return (
              <div key={season.year} className={isSelected ? styles.cardSelected : styles.card}>
                <div className={styles.cardHeader}>
                  <Link className={styles.year} to={`/nflmeta/season/${season.year}`}>
                    {season.year}
                  </Link>
                  <input
                    type="checkbox"
                    className={styles.check}
                    title={`Select ${season.year}`}
                    checked={isSelected}
                    onChange={() => toggleYear(season.year)}
                  />
                </div>
                <div className={styles.meta}>
                  {season.monitoredGames} of {season.totalGames} games monitored
                </div>
                <div className={styles.bar}>
                  <div className={styles.barMonitored} style={{ width: percent(season.monitoredGames, season.totalGames) }} />
                </div>
                <div className={styles.meta}>
                  {season.downloadedGames} downloaded
                  {season.missingGames ? ` · ${season.missingGames} waiting` : ''}
                </div>
                <div className={styles.bar}>
                  <div className={styles.barDownloaded} style={{ width: percent(season.downloadedGames, season.totalGames) }} />
                </div>
              </div>
            );
          })}
        </div>
      </PageContentBody>
    </PageContent>
  );
}

export default NflSeasonsPage;
