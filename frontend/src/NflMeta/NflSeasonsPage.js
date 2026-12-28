import React, { useCallback, useEffect, useMemo, useState } from 'react';
import { Redirect } from 'react-router-dom';
import Link from 'Components/Link/Link';
import PageContent from 'Components/Page/PageContent';
import PageContentBody from 'Components/Page/PageContentBody';
import createAjaxRequest from 'Utilities/createAjaxRequest';
import NflRescanButton from './NflRescanButton';
import { clientOn, indexerOn } from './NflSetupWizard';
import NflTeamPicker from './NflTeamPicker';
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

function percent(part, total) {
  return total ? `${Math.round((part / total) * 100)}%` : '0%';
}

function decadeOf(year) {
  return Math.floor(year / 10) * 10;
}

export function selectionWarning(seasons, years, teams) {
  const chosen = seasons.filter((s) => years.includes(s.year));
  const games = chosen.reduce((sum, s) => sum + s.totalGames, 0);
  const scope = teams && teams.length ? `the selected teams' games in ${chosen.length === 1 ? 'this season' : `${chosen.length} seasons`}` : `${games} games`;

  return `Monitor ${scope}? Each game is a large download (often 5–10 GB). ` +
    'Already-aired games are searched one game day at a time, so they fill in gradually.';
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
  const [setup, setSetup] = useState(null);
  const [renamePreview, setRenamePreview] = useState(null);
  const [isRenaming, setIsRenaming] = useState(false);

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
    Promise.all([request('/downloadclient'), request('/indexer')])
      .then(([clients, indexers]) => setSetup({ clients: clients.filter(clientOn).length, indexers: indexers.filter(indexerOn).length }))
      .catch(() => setSetup(null));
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
    // eslint-disable-next-line no-alert
    if (!window.confirm(selectionWarning(seasons, selected))) {
      return;
    }

    save(request('/nflmeta/rules', 'POST', { years: selected, futureSeasons }));
  }, [save, seasons, selected, futureSeasons]);

  const monitorTeams = useCallback((teams) => {
    // eslint-disable-next-line no-alert
    if (!window.confirm(selectionWarning(seasons, selected, teams))) {
      return;
    }

    save(request('/nflmeta/rules', 'POST', { years: selected, teams, futureSeasons }));
  }, [save, seasons, selected, futureSeasons]);

  const stopMonitoring = useCallback(() => {
    save(selected.reduce((chain, year) => {
      return chain.then(() => request('/nflmeta/scope', 'POST', { year, monitored: false }));
    }, Promise.resolve()));
  }, [save, selected]);

  const removeRule = useCallback((id) => {
    save(request(`/nflmeta/rules/${id}`, 'DELETE'));
  }, [save]);

  const previewRenameAll = useCallback(() => {
    setError(null);
    setRenamePreview({ isLoading: true });
    request('/nflmeta/rename')
      .done(setRenamePreview)
      .fail((xhr) => {
        setRenamePreview(null);
        setError(errorMessage(xhr, 'The rename preview could not be loaded.'));
      });
  }, []);

  const renameAll = useCallback(() => {
    const seriesIds = renamePreview.seasons.map((s) => s.seriesId);
    setIsRenaming(true);
    setError(null);

    const waitFor = (id) => new Promise((resolve, reject) => {
      const poll = () => request(`/command/${id}`)
        .done((command) => {
          if (command.status === 'completed') {
            resolve();
          } else if (command.status === 'failed' || command.status === 'aborted' || command.status === 'cancelled') {
            reject({ responseJSON: { message: command.exception || command.message || 'Renaming did not finish. Check System → Logs.' } });
          } else {
            setTimeout(poll, 1000);
          }
        })
        .fail(reject);
      poll();
    });

    request('/command', 'POST', { name: 'RenameSeries', seriesIds })
      .then((command) => waitFor(command.id))
      .then(() => request('/nflmeta/rename').done(setRenamePreview))
      .catch((xhr) => setError(errorMessage(xhr, 'Renaming could not be started.')))
      .finally(() => setIsRenaming(false));
  }, [renamePreview]);

  const gameRules = rules.filter((r) => r.kind === 'game');
  const scopeRules = rules.filter((r) => r.kind !== 'game');

  if (!isLoading && !error && !seasons.length) {
    return <Redirect to="/setup" />;
  }

  const setupIncomplete = setup && (setup.clients === 0 || setup.indexers === 0);

  return (
    <PageContent title="NFL Seasons">
      <PageContentBody>
        {(/setup=(complete|later)/).test(window.location.search) && !setupIncomplete ? (
          <div className={styles.notice}>
            {seasons.some((s) => s.monitoredGames > 0) ? (
              <>
                Setup is complete. Gridironarr checks your indexers about every 15 minutes and downloads
                selected games once they are released. Progress appears under Activity.
              </>
            ) : (
              <>
                Setup is complete. No games are selected yet, so nothing will download. When you are
                ready, tick a season, a team, a week or a single game below.
              </>
            )}
          </div>
        ) : null}

        {setupIncomplete ? (
          <div className={styles.setupBanner}>
            Setup isn't finished. {setup.clients === 0 ? 'Connect or turn on SABnzbd or NZBGet' : 'Add or turn on a Usenet indexer'} so
            Gridironarr can download games. <Link to="/setup">Continue setup</Link>
          </div>
        ) : null}

        <p className={styles.intro}>
          Choose which games Gridironarr downloads. Tick season cards to monitor
          whole seasons or only certain teams. To pick weeks or single games, use
          Pick weeks and games on a season. Monitored games download automatically
          after they air.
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
          <NflRescanButton
            library={true}
            disabled={isLoading || Boolean(renamePreview)}
            onComplete={load}
          />
          <button
            type="button"
            className={styles.button}
            title="Show every recording whose name doesn't match your naming format"
            disabled={isRenaming || (renamePreview && renamePreview.isLoading)}
            onClick={previewRenameAll}
          >
            Rename all…
          </button>
        </div>

        {renamePreview ? (
          <div className={styles.panel}>
            <div className={styles.panelTitle}>Rename all recordings</div>
            {renamePreview.isLoading ? (
              <div className={styles.meta}>Checking every season…</div>
            ) : null}
            {!renamePreview.isLoading && renamePreview.files === 0 ? (
              <div className={styles.meta}>Every recording already follows your naming format.</div>
            ) : null}
            {!renamePreview.isLoading && renamePreview.files > 0 ? (
              <>
                <div className={styles.meta}>
                  {renamePreview.files} {renamePreview.files === 1 ? 'recording' : 'recordings'} in{' '}
                  {renamePreview.seasons.length} {renamePreview.seasons.length === 1 ? 'season' : 'seasons'} will be
                  renamed to match Settings → Media Management. Files stay in your library; only names and season
                  folders change.
                </div>
                {renamePreview.seasons.map((season) => (
                  <div key={season.seriesId} className={styles.renameSeason}>
                    <strong>{season.year}</strong>: {season.files} {season.files === 1 ? 'file' : 'files'}
                    {season.examples.map((example) => (
                      <div key={example.existingPath} className={styles.renameExample}>
                        {example.existingPath} → {example.newPath}
                      </div>
                    ))}
                    {season.files > season.examples.length ? (
                      <div className={styles.renameExample}>
                        <Link to={`/series/${seasons.find((s) => s.seriesId === season.seriesId)?.titleSlug || ''}`}>
                          See all {season.files} in NFL {season.year} (Preview Rename)
                        </Link>
                      </div>
                    ) : null}
                  </div>
                ))}
              </>
            ) : null}
            <div className={styles.chips}>
              {!renamePreview.isLoading && renamePreview.files > 0 ? (
                <button type="button" className={styles.primary}
                  disabled={isRenaming} onClick={renameAll}
                >
                  {isRenaming ? 'Renaming…' : `Rename ${renamePreview.files} ${renamePreview.files === 1 ? 'file' : 'files'}`}
                </button>
              ) : null}
              <button type="button" className={styles.button}
                disabled={isRenaming} onClick={() => setRenamePreview(null)}
              >
                Close
              </button>
            </div>
          </div>
        ) : null}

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
                <Link className={styles.cardLink} to={`/nflmeta/season/${season.year}`}>
                  Pick weeks and games →
                </Link>
              </div>
            );
          })}
        </div>
      </PageContentBody>
    </PageContent>
  );
}

export default NflSeasonsPage;
