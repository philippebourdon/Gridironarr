import PropTypes from 'prop-types';
import React, { useCallback, useEffect, useRef, useState } from 'react';
import { useSelector } from 'react-redux';
import { useHistory } from 'react-router-dom';
import Icon from 'Components/Icon';
import Link from 'Components/Link/Link';
import PageContent from 'Components/Page/PageContent';
import PageContentBody from 'Components/Page/PageContentBody';
import { icons } from 'Helpers/Props';
import createAjaxRequest from 'Utilities/createAjaxRequest';
import { absoluteFolder, downloadFolder, exactMapping, folderKey, parentFolder, trailing, windowsPath } from './libraryPaths';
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

export function setupErrorMessage(xhr, fallback) {
  const body = xhr && xhr.responseJSON;

  if (Array.isArray(body) && body.length) {
    return body.map((e) => e.errorMessage).filter(Boolean).join(' ') || fallback;
  }

  return (body && body.message) || fallback;
}

function fromSchema(schemas, implementation, values, extra) {
  const schema = schemas.find((s) => s.implementation === implementation);

  if (!schema) {
    throw new Error(`${implementation} is not available in this build.`);
  }

  const resource = JSON.parse(JSON.stringify(schema));
  delete resource.presets;
  Object.assign(resource, extra);
  resource.fields = resource.fields.map((f) => (f.name in values ? { ...f, value: values[f.name] } : f));

  return resource;
}

export const clientOn = (c) => c.enable;
export const indexerOn = (i) => i.enableRss || i.enableAutomaticSearch || i.enableInteractiveSearch;

const STEPS = ['NFLMeta', 'Library', 'Download client', 'Indexers', 'Plex', 'Pick games'];

function Field({ label, children, help }) {
  return (
    <label className={styles.field}>
      <span className={styles.fieldLabel}>{label}</span>
      {children}
      {help ? <span className={styles.meta}>{help}</span> : null}
    </label>
  );
}

Field.propTypes = {
  label: PropTypes.string.isRequired,
  children: PropTypes.node.isRequired,
  help: PropTypes.string
};

function TextInput({ label, value, onChange, secret, placeholder, help }) {
  return (
    <Field label={label} help={help}>
      <input
        className={styles.input}
        type={secret ? 'password' : 'text'}
        autoComplete="off"
        value={value}
        placeholder={placeholder}
        onChange={(e) => onChange(e.target.value)}
      />
    </Field>
  );
}

TextInput.propTypes = {
  label: PropTypes.string.isRequired,
  value: PropTypes.string.isRequired,
  onChange: PropTypes.func.isRequired,
  secret: PropTypes.bool,
  placeholder: PropTypes.string,
  help: PropTypes.string
};

function Actions({ busy, canSave, saveLabel, onSave, isDone, onNext, nextLabel = 'Next' }) {
  return (
    <div className={styles.toolbar} style={{ marginTop: 12 }}>
      {onSave ? (
        <button
          type="button"
          className={styles.primary}
          disabled={busy || !canSave}
          onClick={onSave}
        >
          {saveLabel}
        </button>
      ) : null}
      {isDone ? (
        <button
          type="button"
          className={styles.button}
          onClick={onNext}
        >
          {nextLabel}
        </button>
      ) : null}
    </div>
  );
}

Actions.propTypes = {
  busy: PropTypes.bool.isRequired,
  canSave: PropTypes.bool,
  saveLabel: PropTypes.string,
  onSave: PropTypes.func,
  isDone: PropTypes.bool,
  onNext: PropTypes.func,
  nextLabel: PropTypes.string
};

function InfoButton({ label, children }) {
  const [isOpen, setIsOpen] = useState(false);

  return (
    <>
      <button
        type="button"
        className={styles.info}
        aria-expanded={isOpen}
        aria-label={label}
        title={label}
        onClick={() => setIsOpen(!isOpen)}
      >
        i
      </button>
      {isOpen ? <div className={styles.infoPanel}>{children}</div> : null}
    </>
  );
}

InfoButton.propTypes = {
  label: PropTypes.string.isRequired,
  children: PropTypes.node.isRequired
};

// Operating-system folders that are never an NFL library.
const SYSTEM_FOLDERS = new Set(['bin', 'boot', 'config', 'dev', 'etc', 'lib', 'lib32', 'lib64', 'libx32',
  'opt', 'proc', 'root', 'run', 'sbin', 'srv', 'sys', 'tmp', 'usr', 'var', 'app', 'home', 'lost+found', 'snap',
  'cdrom', 'boot.efi']);

export function folderSuggestions(directories, typed) {
  const parent = parentFolder(typed);
  const partial = typed.slice(parent.length).toLowerCase();

  return directories
    .filter((d) => parent !== '/' || !(SYSTEM_FOLDERS.has(d.name) || d.name.endsWith('.usr-is-merged')))
    .filter((d) => d.name.toLowerCase().startsWith(partial) || (!parent && d.path?.toLowerCase().startsWith(partial)))
    .slice(0, 50);
}

export function mountSuggestions(mounts, typed) {
  const lower = typed.toLowerCase();

  return mounts.filter((m) => `${m.path}/`.toLowerCase().startsWith(lower));
}

function formatFree(bytes) {
  return bytes == null ? '' : `${(bytes / 1073741824).toFixed(0)} GiB free`;
}

function FolderInput({ label, value, onChange, placeholder, help }) {
  const windows = useSelector((state) => state.system.status.item?.isWindows);
  const [folders, setFolders] = useState([]);
  const [mounts, setMounts] = useState(null);
  const [isOpen, setIsOpen] = useState(false);
  const [loaded, setLoaded] = useState(false);
  const pending = useRef(null);

  useEffect(() => {
    if (isOpen && mounts == null) {
      createAjaxRequest({ url: '/nflmeta/mounts' }).request
        .done(setMounts)
        .fail(() => setMounts([]));
    }
  }, [isOpen, mounts]);

  useEffect(() => {
    if (!isOpen || mounts == null) {
      return undefined;
    }

    const typed = windows || value.startsWith('/') ? value : `/${value}`;
    const parent = parentFolder(typed);

    // At the top level, offer the folders mounted into the container rather
    // than the container's own (mostly empty) filesystem.
    if (parent === '/' && mounts.length) {
      setFolders(mountSuggestions(mounts, typed).map((m) => ({ ...m, path: `${m.path}/`, isMount: true })));
      setLoaded(true);
      return undefined;
    }

    const timer = setTimeout(() => {
      if (pending.current) {
        pending.current.abortRequest();
      }

      pending.current = createAjaxRequest({ url: `/filesystem?path=${encodeURIComponent(parent)}&includeFiles=false` });
      pending.current.request
        .done((result) => {
          setFolders(folderSuggestions(result.directories || [], typed));
          setLoaded(true);
        })
        .fail((xhr) => {
          if (!xhr.aborted) {
            setFolders([]);
            setLoaded(true);
          }
        });
    }, 200);

    return () => clearTimeout(timer);
  }, [value, isOpen, mounts, windows]);

  return (
    <Field label={label} help={help}>
      <div className={styles.folderBox}>
        <input
          className={styles.input}
          type="text"
          autoComplete="off"
          spellCheck={false}
          value={value}
          placeholder={placeholder}
          onFocus={() => {
            setIsOpen(true);

            if (!windows && !value) {
              onChange('/');
            }
          }}
          onBlur={() => setTimeout(() => setIsOpen(false), 150)}
          onChange={(e) => onChange(e.target.value)}
        />
        {isOpen && loaded ? (
          <div className={styles.folderList} role="listbox">
            {folders.length && folders[0].isMount ? <div className={styles.folderHeading}>Folders mounted into this container</div> : null}
            {folders.length ? folders.map((folder) => (
              <button
                key={folder.path}
                type="button"
                className={styles.folderItem}
                onMouseDown={(e) => e.preventDefault()}
                onClick={() => onChange(folder.path)}
              >
                <Icon name={icons.FOLDER} /> {folder.path}
                {folder.isMount ? (
                  <span className={styles.folderMeta}>
                    {folder.readOnly ? 'read-only · ' : ''}{formatFree(folder.freeSpace)}
                  </span>
                ) : null}
              </button>
            )) : <div className={styles.folderEmpty}>No folders here</div>}
          </div>
        ) : null}
      </div>
    </Field>
  );
}

FolderInput.propTypes = {
  label: PropTypes.string.isRequired,
  value: PropTypes.string.isRequired,
  onChange: PropTypes.func.isRequired,
  placeholder: PropTypes.string,
  help: PropTypes.string
};

const MOUNT_HELP = 'Recordings must be on a folder you mounted into the container. ' +
  'On Unraid: Docker → Gridironarr → Edit, set NFL library to your NFL folder (for example /mnt/user/TV Shows/NFL), then Apply. ' +
  'With Docker Compose: add the folder under volumes, for example "/srv/media/NFL:/library", then recreate the container.';

function otherVideosNote(check) {
  const inSeasons = check.otherInSeasonFolders || 0;
  const elsewhere = check.otherVideos - inSeasons;
  let note = '';

  if (inSeasons > 0) {
    note += ` ${inSeasons} ${inSeasons === 1 ? 'file is' : 'files are'} inside NFL season folders: those whose names include both teams and the game date are matched after the sync, and Rename all on NFL Seasons (or Preview Rename on a season) gives them Gridironarr names.`;
  }

  if (elsewhere > 0) {
    note += ` ${elsewhere} ${elsewhere === 1 ? 'file is' : 'files are'} outside NFL season folders (named like "NFL 2025") and will not be recognized.`;
  }

  return note;
}

function LibraryCheck({ path, onResult }) {
  const windows = useSelector((state) => state.system.status.item?.isWindows);
  const [check, setCheck] = useState(null);

  useEffect(() => {
    const trimmed = path.trim();
    setCheck(null);
    onResult(null);
    if (!absoluteFolder(trimmed, windows)) {
      return undefined;
    }

    // Wait until typing pauses before reading the folder.
    let ajax = null;
    const timer = setTimeout(() => {
      ajax = createAjaxRequest({ url: '/nflmeta/library/check', data: { path: trimmed } }).request;
      ajax.done((result) => {
        setCheck(result);
        onResult(result);
      });
    }, 400);

    return () => {
      clearTimeout(timer);
      if (ajax && ajax.abort) {
        ajax.abort();
      }
    };
  }, [path, onResult, windows]);

  if (!check) {
    return null;
  }

  if (!check.exists) {
    return <div className={styles.warning}>{windows ? 'Choose an existing folder your Windows account can access.' : <>This folder does not exist in the container. {MOUNT_HELP}</>}</div>;
  }

  if (!check.onMountedVolume) {
    return (
      <div className={styles.warning}>
        This folder is inside the container itself, not on your server. Recordings saved here are lost
        when the container is updated or recreated. {MOUNT_HELP}
      </div>
    );
  }

  if (check.readOnly) {
    return <div className={styles.warning}>This folder is mounted read-only, so Gridironarr cannot save games to it. Mount it read and write.</div>;
  }

  const more = check.truncated ? ' (stopped counting after a large number of files)' : '';

  if (check.recordings > 0) {
    return (
      <div className={styles.notice}>
        Found {check.recordings} {check.recordings === 1 ? 'recording' : 'recordings'} in {check.seasonFolders} NFL
        season {check.seasonFolders === 1 ? 'folder' : 'folders'}{more}. They will show as downloaded after the sync.
        {otherVideosNote(check)}
      </div>
    );
  }

  return (
    <div className={styles.notice}>
      {check.otherVideos > 0 ? (
        <>
          Found {check.otherVideos} video files{more}, none named the Gridironarr way (for example
          NFL 2025/Season 14/NFL 2025 - S14E07 - 2025-12-07 - PIT at BAL.mkv), such as {check.otherExamples[0]}.
          {otherVideosNote(check)} New games are saved here with Gridironarr names.
        </>
      ) : (
        <>
          This folder is empty, which is fine if you are starting fresh. If you already have NFL
          recordings, {windows ? 'check the folder path and permissions.' : <>they are not visible in the container yet. {MOUNT_HELP}</>}
        </>
      )}
    </div>
  );
}

LibraryCheck.propTypes = {
  path: PropTypes.string.isRequired,
  onResult: PropTypes.func.isRequired
};

// After a download client is connected, confirm Gridironarr can see the folder
// where that client puts finished games for its category. If not, offer to map
// it to one of the folders mounted into this container.
function DownloadFolderCheck({ client, onResult, onRetry }) {
  const windows = useSelector((state) => state.system.status.item?.isWindows);
  const [check, setCheck] = useState(null);
  const [choice, setChoice] = useState('');
  const [editing, setEditing] = useState(false);
  const [isSaving, setIsSaving] = useState(false);
  const [error, setError] = useState(null);

  const mounted = useRef(false);

  const load = useCallback(async() => {
    setError(null);
    setCheck(null);
    onResult(client.id, null);
    try {
      const result = await request(`/nflmeta/downloadclient/${client.id}/check`);
      if (!mounted.current) {
        return;
      }
      setCheck(result);
      setChoice((result.mapped && result.localPath) || result.candidates?.[0] || '');
      setEditing(false);
      onResult(client.id, result);
    } catch (xhr) {
      setError(setupErrorMessage(xhr, 'The download folder could not be checked.'));
    }
  }, [client.id, onResult]);

  useEffect(() => {
    mounted.current = true;
    load();
    return () => {
      mounted.current = false;
    };
  }, [load]);

  const map = async() => {
    setIsSaving(true);
    setError(null);
    try {
      const mappings = await request('/remotepathmapping');
      const existing = exactMapping(mappings, check.host, check.remotePath);
      const localPath = trailing(windows ? windowsPath(choice.trim()) : choice.trim());

      if (existing) {
        await request(`/remotepathmapping/${existing.id}`, 'PUT', { ...existing, localPath });
      } else {
        if (check.mapped) {
          throw new Error('A different mapping applies to this path. Review it under Settings → Download Clients.');
        }
        await request('/remotepathmapping', 'POST', { host: check.host, remotePath: trailing(check.remotePath), localPath });
      }
      onRetry();
      await load();
    } catch (xhr) {
      setError(xhr instanceof Error ? xhr.message : setupErrorMessage(xhr, 'The folder mapping could not be saved.'));
    } finally {
      setIsSaving(false);
    }
  };

  const recheck = () => {
    onRetry();
    load();
  };

  const retry = (
    <button type="button" className={styles.button}
      disabled={isSaving} onClick={recheck}
    >
      Check again
    </button>
  );

  const changeChoice = (e) => {
    setError(null);
    setChoice(e.target.value);
  };

  if (!check) {
    if (error) {
      return <div role="alert" className={styles.warning}>{error} {retry}</div>;
    }

    return <div className={styles.meta}>Checking where {client.name} saves finished downloads…</div>;
  }

  if (!check.reachable) {
    return <div className={styles.warning}>{client.name} could not be reached: {check.message} {retry}</div>;
  }

  if (!check.categoryFound) {
    return (
      <div className={styles.warning}>
        {client.name} has no category named “{check.category}” and no default folder. Create the category
        in {client.name}, then check again. {retry}
      </div>
    );
  }

  if (folderUsable(check) && !editing) {
    return (
      <div className={styles.notice}>
        <span className={styles.stepDone}>✓</span>{' '}
        {client.name} saves category “{check.category}” to {check.remotePath}
        {check.mapped ? <span> (local folder <strong>{check.localPath}</strong>)</span> : null}.
        {check.pending ? ' The parent folder is writable. The client will create the folder on the first download.' :
          ' Gridironarr can read and write here.'}
        {' '}
        <button type="button" className={styles.button}
          onClick={() => setEditing(true)}
        >
          Change folder
        </button>
      </div>
    );
  }

  const candidates = check.candidates || [];
  const roots = (check.mounts || []).filter((m) => !m.readOnly && !candidates.includes(m.path)).map((m) => m.path);
  const where = check.visible ?
    <>Gridironarr can see <strong>{check.localPath}</strong> but cannot write there. Check write permissions or correct the folder below.</> :
    <>Gridironarr cannot find the finished downloads folder at <strong>{check.localPath}</strong>.</>;

  return (
    <div className={styles.warning}>
      <p style={{ marginTop: 0 }}>
        {client.name} saves category “{check.category}” to <strong>{check.remotePath}</strong>.
        {' '}{editing ? null : where}
      </p>
      <p>
        Enter the path on this {windows ? 'PC' : 'server'} to the same finished downloads folder.
        This changes how Gridironarr finds the files. It does not move them or change {client.name} settings.
        {candidates.length ? ' The suggestion below has a matching name.' : ''}
      </p>
      {error ? <div role="alert" className={styles.message}>{error}</div> : null}
      <div className={styles.toolbar}>
        {candidates.length || roots.length ? (
          <select className={styles.select} value={candidates.concat(roots).includes(choice) ? choice : ''}
            onChange={changeChoice}
          >
            <option value="">Choose a folder…</option>
            {candidates.length ? (
              <optgroup label="Matching folders">
                {candidates.map((p) => <option key={p} value={p}>{p}</option>)}
              </optgroup>
            ) : null}
            {roots.length ? (
              <optgroup label="Mapped folders">
                {roots.map((p) => <option key={p} value={p}>{p}</option>)}
              </optgroup>
            ) : null}
          </select>
        ) : null}
        <input
          className={styles.input}
          aria-label="Local finished downloads folder"
          disabled={isSaving}
          value={choice}
          placeholder={windows ? 'D:\\Downloads\\Gridironarr' : '/downloads/complete/gridironarr'}
          onChange={changeChoice}
        />
        <button type="button" className={styles.primary}
          disabled={!downloadFolder(choice, windows) || isSaving} onClick={map}
        >
          Use this folder
        </button>
        {retry}
      </div>
      {choice && !downloadFolder(choice, windows) ? (
        <p role="alert">Choose a specific downloads folder using its full path. A drive or share root cannot be used.</p>
      ) : null}
      <p style={{ marginBottom: 0 }}>
        {check.inContainer ? (
          <>If it is not there, map {client.name}&apos;s folder into Gridironarr (Unraid: Docker → Gridironarr → Edit →
            Downloads) or use a {client.name} category whose folder is already mapped, then reopen this step.</>
        ) : (
          <>Or use a {client.name} category whose folder Gridironarr can already see.</>
        )}
      </p>
    </div>
  );
}

DownloadFolderCheck.propTypes = {
  onRetry: PropTypes.func.isRequired,
  client: PropTypes.object.isRequired,
  onResult: PropTypes.func.isRequired
};

// After Plex is connected, confirm which Plex library holds the NFL library.
// Docker apps usually see the same folder at different paths (for example
// /library here and /tv/NFL in Plex), so offer to save the path mapping.
function PlexLibraryCheck({ notification }) {
  const [check, setCheck] = useState(null);
  const [choice, setChoice] = useState('');
  const [isSaving, setIsSaving] = useState(false);
  const [error, setError] = useState(null);

  const load = useCallback(() => {
    setError(null);
    return createAjaxRequest({ url: `/nflmeta/plex/${notification.id}/check` }).request
      .done((result) => {
        setCheck(result);
        const suggestion = result.result && result.result.suggestion;
        setChoice((current) => current || (suggestion ? suggestion.path : ''));
      })
      .fail((xhr) => setError(setupErrorMessage(xhr, 'The Plex library could not be checked.')));
  }, [notification.id]);

  useEffect(() => {
    load();
  }, [load]);

  const map = () => {
    setIsSaving(true);
    setError(null);
    createAjaxRequest({ url: `/notification/${notification.id}`, dataType: 'json' }).request
      .then((current) => {
        const fields = current.fields.map((f) => {
          if (f.name === 'mapFrom') {
            return { ...f, value: check.result.libraryRoot };
          }

          return f.name === 'mapTo' ? { ...f, value: choice } : f;
        });

        return createAjaxRequest({
          url: `/notification/${notification.id}?forceSave=true`,
          method: 'PUT',
          dataType: 'json',
          contentType: 'application/json',
          data: JSON.stringify({ ...current, fields })
        }).request;
      })
      .then(() => load())
      .fail((xhr) => setError(setupErrorMessage(xhr, 'The Plex path mapping could not be saved.')))
      .always(() => setIsSaving(false));
  };

  if (error) {
    return <div className={styles.warning}>{error}</div>;
  }

  if (!check) {
    return <div className={styles.meta}>Checking which Plex library holds your NFL games…</div>;
  }

  if (!check.reachable) {
    return <div className={styles.warning}>Plex could not be reached: {check.message}</div>;
  }

  const result = check.result;

  if (!result.libraryRoot) {
    return <div className={styles.meta}>Confirm your library first, then reopen this step.</div>;
  }

  if (result.matchedTitle) {
    return (
      <div className={styles.notice}>
        Plex library “{result.matchedTitle}” ({result.mappedRoot}) is refreshed after each import.
      </div>
    );
  }

  return (
    <div className={styles.warning}>
      <p style={{ marginTop: 0 }}>
        No Plex TV library uses {result.mappedRoot}, so Plex would not refresh after imports. Plex
        usually sees the same folder under another path. Which Plex library holds your NFL games?
      </p>
      <div className={styles.toolbar}>
        <select className={styles.select} value={choice}
          onChange={(e) => setChoice(e.target.value)}
        >
          <option value="">Choose a Plex library…</option>
          {result.libraries.map((l) => (
            <option key={`${l.title}-${l.path}`} value={l.path}>{l.title} ({l.path})</option>
          ))}
        </select>
        <button type="button" className={styles.primary}
          disabled={!choice || isSaving} onClick={map}
        >
          Use this library
        </button>
      </div>
    </div>
  );
}

PlexLibraryCheck.propTypes = {
  notification: PropTypes.object.isRequired
};

function folderUsable(check) {
  return Boolean(check && check.reachable && check.categoryFound && (check.visible || check.pending) && check.writable);
}

// An empty folder is a valid fresh start; only block folders that cannot hold recordings.
function libraryUsable(check) {
  return Boolean(check && check.exists && check.onMountedVolume && !check.readOnly);
}

function NflSetupWizard() {
  const windows = useSelector((state) => state.system.status.item?.isWindows);
  const history = useHistory();
  const [step, setStep] = useState(0);
  const [state, setState] = useState(null);
  const [busy, setBusy] = useState(false);
  const [error, setError] = useState(null);
  const [notice, setNotice] = useState(null);

  const [shareSetupDiagnostics, setShareSetupDiagnostics] = useState(false);
  const [apiKey, setApiKey] = useState('');
  const [libraryPath, setLibraryPath] = useState('');
  const [libraryCheck, setLibraryCheck] = useState(null);
  const [folderChecks, setFolderChecks] = useState({});
  const onFolderResult = useCallback((id, result) => setFolderChecks((current) => ({ ...current, [id]: result })), []);
  const [clientAttempt, setClientAttempt] = useState(null);
  const advanceClient = useRef(null);
  const [testedClient, setTestedClient] = useState(null);
  const [clientRevision, setClientRevision] = useState(0);
  const [profileId, setProfileId] = useState('');
  const [client, setClient] = useState({ kind: 'Sabnzbd', host: '', port: '8080', apiKey: '', username: '', password: '', category: 'gridironarr' });
  const [indexer, setIndexer] = useState({ name: '', baseUrl: '', apiKey: '', nflBacklog: true });
  const [plex, setPlex] = useState({ host: '', port: '32400', authToken: '' });

  const load = useCallback(() => {
    return Promise.all([
      request('/nflmeta/status'),
      request('/nflmeta/storage'),
      request('/rootfolder'),
      request('/qualityprofile'),
      request('/downloadclient'),
      request('/indexer'),
      request('/notification'),
      request('/nflmeta/browse')
    ]).then(([status, storage, roots, profiles, clients, indexers, notifications, seasons]) => {
      const next = { status, storage, roots, profiles, clients, indexers, notifications, seasons };
      setState(next);
      setLibraryPath((current) => current || storage.root || (roots[0] && roots[0].path) || '');
      setProfileId((current) => current || storage.qualityProfileId || (profiles[0] && profiles[0].id) || '');
      // Returning to setup shows the saved client, so saving again does not
      // replace working values with defaults. Saved secrets stay masked and are
      // kept by the server unless a new one is typed.
      const saved = clients.find((c) => clientOn(c) && (c.implementation === 'Sabnzbd' || c.implementation === 'Nzbget')) ||
        clients.find((c) => c.implementation === 'Sabnzbd' || c.implementation === 'Nzbget');
      if (saved) {
        const field = (name) => {
          const f = saved.fields.find((x) => x.name === name);
          return f && f.value != null ? String(f.value) : '';
        };
        setClient((current) => (current.host ? current : {
          kind: saved.implementation,
          host: field('host'),
          port: field('port'),
          apiKey: field('apiKey'),
          username: field('username'),
          password: field('password'),
          category: field('tvCategory') || 'gridironarr'
        }));
      }
      return next;
    }).catch((xhr) => setError(setupErrorMessage(xhr, 'Setup status could not be loaded. Refresh to retry.')));
  }, []);

  useEffect(() => {
    load().then((loaded) => {
      if (!loaded) {
        return;
      }

      // Open at the first unfinished step.
      const done = [
        loaded.status.connected,
        loaded.seasons.length > 0,
        loaded.clients.some(clientOn),
        loaded.indexers.some(indexerOn)
      ];
      const first = done.indexOf(false);
      setStep(first === -1 ? 4 : first);
    });
  }, [load]);

  const run = useCallback((work, success, advance = true) => {
    setBusy(true);
    setError(null);
    setNotice(null);

    return Promise.resolve()
      .then(work)
      .then(() => load())
      .then(() => {
        setNotice(success);

        if (advance) {
          setStep((s) => Math.min(s + 1, STEPS.length - 1));
        }
      })
      .catch((err) => setError(err instanceof Error ? err.message : setupErrorMessage(err, 'That did not work. Check the details and try again.')))
      .finally(() => setBusy(false));
  }, [load]);

  const clientConfirmation = client.kind === 'Sabnzbd' ? 'SABnzbd API key verified. Connection saved. ' : 'NZBGet credentials verified. Connection saved. ';

  // Every enabled client must deliver to a folder Gridironarr can see, including
  // clients added under Settings → Download Clients.
  const activeClients = state ? state.clients.filter(clientOn) : [];
  const foldersUsable = activeClients.length > 0 && activeClients.every((c) => folderUsable(folderChecks[c.id]));

  useEffect(() => {
    if (step === 2 && advanceClient.current === client && !busy && !error && foldersUsable) {
      advanceClient.current = null;
      setStep(3);
      setNotice(
        <>
          <span className={styles.stepDone}>✓</span>{' '}
          {testedClient === client ? clientConfirmation : null}
          Finished downloads folder verified.
        </>
      );
    }
  }, [step, client, busy, error, foldersUsable, testedClient, clientConfirmation]);

  if (!state) {
    return (
      <PageContent title="Set up Gridironarr">
        <PageContentBody>
          {error ? <div className={styles.message}>{error}</div> : <div className={styles.meta}>Loading setup…</div>}
        </PageContentBody>
      </PageContent>
    );
  }

  const complete = [
    state.status.connected,
    state.seasons.length > 0,
    foldersUsable,
    state.indexers.some(indexerOn),
    state.notifications.some((n) => n.implementation === 'PlexServer'),
    state.seasons.some((s) => s.monitoredGames > 0)
  ];

  const requiredDone = complete.slice(0, 4).every(Boolean);
  const monitoredGames = state.seasons.reduce((sum, season) => sum + season.monitoredGames, 0);

  const saveKey = () => run(() => request('/nflmeta/connection', 'POST', { apiKey, shareSetupDiagnostics }), 'NFLMeta key verified and saved.');

  const saveLibrary = () => run(() => {
    const existing = state.roots.find((r) => folderKey(r.path, windows) === folderKey(libraryPath.trim(), windows));
    const root = existing ? Promise.resolve(existing) : request('/rootfolder', 'POST', { path: libraryPath.trim() });

    return root.then((r) => request('/nflmeta/seasons/sync', 'POST', { rootFolderId: r.id, qualityProfileId: Number(profileId) }));
  }, 'Library confirmed and seasons synced. Nothing is monitored yet.');

  const saveClient = () => run(() => {
    advanceClient.current = client;
    setClientAttempt(client);
    setTestedClient(null);
    return request('/downloadclient/schema').then(async(schemas) => {
      const values = client.kind === 'Sabnzbd' ?
        { host: client.host, port: Number(client.port), apiKey: client.apiKey, tvCategory: client.category } :
        { host: client.host, port: Number(client.port), username: client.username, password: client.password, tvCategory: client.category };
      const name = client.kind === 'Sabnzbd' ? 'SABnzbd' : 'NZBGet';

      const body = fromSchema(schemas, client.kind, values, { name, enable: true, priority: 1, tags: [], removeCompletedDownloads: true, removeFailedDownloads: true });
      // Saving again (for example with another category) updates the client instead of adding a second one.
      const existing = state.clients.find((c) => c.implementation === client.kind);
      if (existing) {
        const updated = { ...existing, enable: true, fields: existing.fields.map((f) => (f.name in values ? { ...f, value: values[f.name] } : f)) };

        // An unchanged PUT skips provider validation. Always test saved credentials.
        await request('/downloadclient/test', 'POST', updated);
        await request(`/downloadclient/${existing.id}`, 'PUT', updated);
      } else {
        // Creation tests enabled clients before saving them.
        await request('/downloadclient', 'POST', body);
      }

      setFolderChecks({});
      setTestedClient(client);
      setClientRevision((r) => r + 1);
    });
  }, null, false);

  const saveIndexer = () => run(() => request('/indexer/schema').then((schemas) => {
    const values = { baseUrl: indexer.baseUrl.trim(), apiKey: indexer.apiKey.trim(), nflBacklog: indexer.nflBacklog };

    return request('/indexer', 'POST', fromSchema(schemas, 'Newznab', values, { name: indexer.name.trim() || 'Newznab', enableRss: true, enableAutomaticSearch: true, enableInteractiveSearch: true, priority: 25, tags: [] }));
  }).then(() => setIndexer({ name: '', baseUrl: '', apiKey: '', nflBacklog: true })), 'Indexer added. Add another or continue.', false);

  const savePlex = () => run(() => request('/notification/schema').then((schemas) => {
    const values = { host: plex.host.trim(), port: Number(plex.port), authToken: plex.authToken.trim(), updateLibrary: true };

    return request('/notification?forceSave=true', 'POST', fromSchema(schemas, 'PlexServer', values, { name: 'Plex', onDownload: true, onUpgrade: true, onRename: true, onEpisodeFileDelete: true, onEpisodeFileDeleteForUpgrade: true, tags: [] }));
  }), 'Plex connected. New games will trigger a library refresh.');

  const next = (i) => () => {
    advanceClient.current = null;
    setNotice(null);
    setStep(i);
  };

  const retryFolder = () => {
    if (step === 2 && (!clientAttempt || testedClient === client)) {
      advanceClient.current = client;
    }
  };

  return (
    <PageContent title="Set up Gridironarr">
      <PageContentBody>
        <p className={styles.intro}>
          Connect the services Gridironarr needs, then choose the games you want.
          Nothing downloads until you pick games in the last step.
        </p>

        <div className={styles.steps}>
          {STEPS.map((name, i) => (
            <button
              key={name}
              type="button"
              className={i === step ? styles.stepActive : styles.step}
              onClick={next(i)}
            >
              <span className={complete[i] ? styles.stepDone : styles.stepNumber}>{complete[i] ? '✓' : i + 1}</span>
              {name}
            </button>
          ))}
        </div>

        {error && !(step === 2 && clientAttempt === client && !testedClient) ? <div className={styles.message}>{error}</div> : null}
        {notice ? <div className={styles.notice}>{notice}</div> : null}

        <div className={styles.panel}>
          {step === 0 ? (
            <>
              <div className={styles.panelTitle}>
                Connect NFLMeta{' '}
                <InfoButton label="Where do I get an NFLMeta API key?">
                  Gridironarr needs a free NFLMeta API key for the NFL schedule, game names and artwork.{' '}
                  <a href="https://nflmeta.org/sign-up" target="_blank"
                    rel="noopener noreferrer"
                  >Create a free NFLMeta account</a>.
                  Your key is created after your first verified sign-in. Copy it from your{' '}
                  <a href="https://nflmeta.org/customer-portal" target="_blank"
                    rel="noopener noreferrer"
                  >NFLMeta customer portal</a> and paste it here.{' '}
                  <a href="https://nflmeta.org/gridironarr/docs" target="_blank"
                    rel="noopener noreferrer"
                  >How Gridironarr uses NFLMeta</a>
                </InfoButton>
              </div>
              <p className={styles.meta}>
                {state.status.hasApiKey ? state.status.message : 'Sign in to NFLMeta, then copy your API key from the customer portal for schedules and game names.'}
              </p>
              {!state.status.connected && (
                <div className={styles.accountLinks}>
                  <a className={styles.signup} href="https://nflmeta.org/sign-up"
                    target="_blank" rel="noopener noreferrer"
                  >
                    Create a free NFLMeta account
                  </a>
                  <a href="https://nflmeta.org/customer-portal" target="_blank"
                    rel="noopener noreferrer"
                  >
                    Find my API key ↗
                  </a>
                </div>
              )}
              <TextInput
                label="NFLMeta API key"
                secret={true}
                value={apiKey}
                placeholder={state.status.hasApiKey ? 'Saved. Enter a new key to replace it.' : 'Paste your NFLMeta API key'}
                onChange={setApiKey}
              />
              <label className={styles.diagnostics}>
                <input
                  type="checkbox"
                  checked={shareSetupDiagnostics}
                  onChange={(event) => {
                    const enabled = event.target.checked;
                    setShareSetupDiagnostics(enabled);
                    if (enabled) {
                      Promise.resolve(request('/nflmeta/setup-diagnostics', 'POST', { shareSetupDiagnostics: true })).catch(() => {});
                    }
                  }}
                />
                <span>
                  Share optional setup diagnostics with NFLMeta during this visit.
                  Report your platform and setup start now, then test results while checked.
                  Once per milestone. No keys, account details or file paths.
                </span>
              </label>
              <Actions
                busy={busy}
                canSave={Boolean(apiKey.trim() || state.status.hasApiKey)}
                saveLabel="Test and save"
                onSave={saveKey}
                isDone={complete[0]}
                onNext={next(1)}
              />
            </>
          ) : null}

          {step === 1 ? (
            <>
              <div className={styles.panelTitle}>Choose your NFL library</div>
              <p className={styles.meta}>
                The folder where your NFL recordings live and new games are saved. If you already have
                recordings, choose their folder so Gridironarr recognizes them. Point Plex at the same folder
                on your server. Gridironarr writes a small .gridironarr-root file there.
              </p>
              <FolderInput
                label="Library folder"
                value={libraryPath}
                placeholder={windows ? 'D:\\NFL' : '/'}
                help={windows ? 'Choose an existing folder on this PC or enter a network share accessible to your Windows account.' : 'Choose the folder that holds your NFL recordings. Only folders mounted into the container are listed. To use another folder, mount it first (in Unraid: Docker → Gridironarr → Edit), then choose it here.'}
                onChange={(value) => setLibraryPath(windows ? windowsPath(value) : value)}
              />
              <LibraryCheck path={libraryPath} onResult={setLibraryCheck} />
              <Field label="Quality">
                <select
                  className={styles.select}
                  value={profileId}
                  onChange={(e) => setProfileId(e.target.value)}
                >
                  {state.profiles.map((p) => <option key={p.id} value={p.id}>{p.name}</option>)}
                </select>
              </Field>
              {state.seasons.length ? <p className={styles.meta}>{state.seasons.length} seasons are synced.</p> : null}
              {state.status.connected ? null : <p className={styles.meta}>Connect NFLMeta first.</p>}
              <Actions
                busy={busy}
                canSave={Boolean(state.status.connected && libraryPath.trim() && profileId && libraryUsable(libraryCheck))}
                saveLabel="Confirm and sync seasons"
                onSave={saveLibrary}
                isDone={complete[1]}
                onNext={next(2)}
              />
            </>
          ) : null}

          {step === 2 ? (
            <>
              <div className={styles.panelTitle}>Connect SABnzbd or NZBGet</div>
              {state.clients.length ? (
                <p className={styles.meta}>Connected: {state.clients.map((c) => (clientOn(c) ? c.name : `${c.name} (turned off)`)).join(', ')}.
                  {state.clients.some(clientOn) ? null : <> Turn it on in <Link to="/settings/downloadclients">Settings → Download Clients</Link>, or add one below.</>}</p>
              ) : null}
              <Field label="Download client">
                <select
                  className={styles.select}
                  value={client.kind}
                  onChange={(e) => setClient({ ...client, kind: e.target.value, port: e.target.value === 'Sabnzbd' ? '8080' : '6789' })}
                >
                  <option value="Sabnzbd">SABnzbd</option>
                  <option value="Nzbget">NZBGet</option>
                </select>
              </Field>
              <TextInput
                label="Host"
                value={client.host}
                placeholder="192.168.1.10"
                onChange={(v) => setClient({ ...client, host: v })}
              />
              <TextInput
                label="Port"
                value={client.port}
                onChange={(v) => setClient({ ...client, port: v })}
              />
              {client.kind === 'Sabnzbd' ? (
                <TextInput
                  label="API key"
                  secret={true}
                  value={client.apiKey}
                  help="In SABnzbd: Config → General → API Key."
                  onChange={(v) => setClient({ ...client, apiKey: v })}
                />
              ) : (
                <>
                  <TextInput
                    label="Username"
                    value={client.username}
                    onChange={(v) => setClient({ ...client, username: v })}
                  />
                  <TextInput
                    label="Password"
                    secret={true}
                    value={client.password}
                    onChange={(v) => setClient({ ...client, password: v })}
                  />
                </>
              )}
              <TextInput
                label="Category"
                value={client.category}
                help="Use a category only Gridironarr uses. After saving, setup checks that Gridironarr can see the folder where this category's finished downloads go."
                onChange={(v) => setClient({ ...client, category: v })}
              />
              <Actions
                busy={busy}
                canSave={Boolean(client.host.trim() && client.port)}
                saveLabel="Test and save"
                onSave={saveClient}
                isDone={complete[2] && !busy && (!clientAttempt || testedClient === client)}
                onNext={next(3)}
              />
              {clientAttempt === client && !testedClient && error ? <div role="alert" className={styles.message}>{error}</div> : null}
              {testedClient === client ? (
                <div role="status" className={styles.notice}>
                  <span className={styles.stepDone}>✓</span>{' '}
                  {client.kind === 'Sabnzbd' ? 'SABnzbd API key verified. Connection saved.' : 'NZBGet credentials verified. Connection saved.'}
                </div>
              ) : null}
            </>
          ) : null}

          {step === 3 ? (
            <>
              <div className={styles.panelTitle}>Add your Usenet indexers</div>
              {state.indexers.length ? (
                <p className={styles.meta}>Added: {state.indexers.map((i) => (indexerOn(i) ? i.name : `${i.name} (turned off)`)).join(', ')}.
                  {state.indexers.some(indexerOn) ? null : <> Turn them on in <Link to="/settings/indexers">Settings → Indexers</Link>, or add one below.</>}</p>
              ) : null}
              <TextInput
                label="Name"
                value={indexer.name}
                placeholder="My indexer"
                onChange={(v) => setIndexer({ ...indexer, name: v })}
              />
              <TextInput
                label="Newznab URL"
                value={indexer.baseUrl}
                placeholder="https://api.example.com"
                onChange={(v) => setIndexer({ ...indexer, baseUrl: v })}
              />
              <TextInput
                label="API key"
                secret={true}
                value={indexer.apiKey}
                onChange={(v) => setIndexer({ ...indexer, apiKey: v })}
              />
              <label className={styles.chip}>
                <input
                  type="checkbox"
                  className={styles.check}
                  checked={indexer.nflBacklog}
                  onChange={() => setIndexer({ ...indexer, nflBacklog: !indexer.nflBacklog })}
                />
                Also look for older games (one request at most every 15 minutes)
              </label>
              <Actions
                busy={busy}
                canSave={Boolean(indexer.baseUrl.trim() && indexer.apiKey.trim())}
                saveLabel="Test and add"
                onSave={saveIndexer}
                isDone={complete[3]}
                onNext={next(4)}
              />
            </>
          ) : null}

          {step === 4 ? (
            <>
              <div className={styles.panelTitle}>Connect Plex (optional)</div>
              <p className={styles.meta}>
                Gridironarr asks Plex to refresh the library after each game is imported. You can
                also sign in with Plex under <Link to="/settings/connect">Settings → Plex</Link>.
              </p>
              {complete[4] ? (
                <>
                  <p className={styles.meta}>Plex is connected.</p>
                  {state.notifications.filter((n) => n.implementation === 'PlexServer').map((n) => (
                    <PlexLibraryCheck key={n.id} notification={n} />
                  ))}
                </>
              ) : (
                <>
                  <TextInput
                    label="Plex host"
                    value={plex.host}
                    placeholder="192.168.1.10"
                    onChange={(v) => setPlex({ ...plex, host: v })}
                  />
                  <TextInput
                    label="Port"
                    value={plex.port}
                    onChange={(v) => setPlex({ ...plex, port: v })}
                  />
                  <details className={styles.meta}>
                    <summary>Where do I find my Plex token?</summary>
                    <p>
                      Use Plex Web in a desktop browser for any server, including Windows, macOS, Linux, Docker and NAS.
                      Sign in as the server owner at{' '}
                      <a href="https://app.plex.tv/desktop/" target="_blank"
                        rel="noreferrer"
                      >
                        Plex Web
                      </a>.
                    </p>
                    <ol>
                      <li>Open a movie or episode from your server. Choose More (…) → Get Info → View XML.</li>
                      <li>In the new tab’s address bar, copy only the value after <code>X-Plex-Token=</code> up to the next &amp; or the end.</li>
                      <li>Paste it below. Keep the token and full URL private.</li>
                    </ol>
                    <p>This token can expire. For ongoing use, sign in through <Link to="/settings/connect">Settings → Plex</Link>.</p>
                  </details>
                  <TextInput
                    label="Plex token"
                    secret={true}
                    value={plex.authToken}
                    onChange={(v) => setPlex({ ...plex, authToken: v })}
                  />
                </>
              )}
              <Actions
                busy={busy}
                canSave={Boolean(plex.host.trim() && plex.authToken.trim())}
                saveLabel="Test and save"
                onSave={complete[4] ? null : savePlex}
                isDone={true}
                nextLabel={complete[4] ? 'Next' : 'Skip'}
                onNext={next(5)}
              />
            </>
          ) : null}

          {step === 5 ? (
            <>
              <div className={styles.panelTitle}>Pick your games and finish</div>
              <ul className={styles.checklist}>
                {STEPS.slice(0, 5).map((name, i) => (
                  <li key={name}>
                    <span className={complete[i] ? styles.stepDone : styles.stepNumber}>{complete[i] ? '✓' : i + 1}</span>
                    {name}{i === 4 ? ' (optional)' : ''}
                    {complete[i] || i === 4 ? null : (
                      <button type="button" className={styles.linkButton}
                        onClick={next(i)}
                      >Finish this step</button>
                    )}
                  </li>
                ))}
                <li>
                  <span className={complete[5] ? styles.stepDone : styles.stepNumber}>{complete[5] ? '✓' : 6}</span>
                  {complete[5] ? `${monitoredGames} ${monitoredGames === 1 ? 'game' : 'games'} selected` : 'No games selected yet'}
                </li>
              </ul>
              <p>You can choose games three ways on the NFL Seasons page:</p>
              <ul>
                <li>Whole seasons or teams: tick one or more season cards, then choose Monitor all games or Monitor teams.</li>
                <li>Weeks: choose Pick weeks and games on a season, then tick a week.</li>
                <li>Single games: open a week on that page and tick individual games.</li>
              </ul>
              <p className={styles.meta}>
                Upcoming games download after they air. Games that already aired are searched
                gradually, one game day at a time, so a large selection fills in over time instead
                of all at once.
              </p>
              {complete[5] ? (
                <div className={styles.toolbar}>
                  <Link className={styles.button} to="/">Pick more games</Link>
                  <button
                    type="button"
                    className={styles.primary}
                    disabled={!requiredDone}
                    onClick={() => history.push('/?setup=complete')}
                  >
                    Finish setup
                  </button>
                </div>
              ) : (
                <>
                  <p className={styles.meta}>
                    Not ready to decide? Pick later finishes setup with no games selected, so
                    nothing downloads. Pick games on the NFL Seasons page whenever you like.
                  </p>
                  <div className={styles.toolbar}>
                    <button
                      type="button"
                      className={styles.primary}
                      disabled={!requiredDone}
                      onClick={() => history.push('/?setup=complete')}
                    >
                      Finish and pick games now
                    </button>
                    <button
                      type="button"
                      className={styles.button}
                      disabled={!requiredDone}
                      onClick={() => history.push('/?setup=later')}
                    >
                      Pick later
                    </button>
                  </div>
                </>
              )}
              {requiredDone ? null : <p className={styles.meta}>Finish NFLMeta, Library, Download client (including its finished downloads folder) and Indexers to complete setup.</p>}
            </>
          ) : null}
        </div>

        {activeClients.length ? (
          <div className={styles.panel} style={step === 2 || (step === 5 && !foldersUsable) ? undefined : { display: 'none' }}>
            <div className={styles.panelTitle}>Finished downloads folder</div>
            {activeClients.map((c) => (
              <DownloadFolderCheck key={`${c.id}-${clientRevision}`} client={c}
                onResult={onFolderResult}
                onRetry={retryFolder}
              />
            ))}
          </div>
        ) : null}
      </PageContentBody>
    </PageContent>
  );
}

export default NflSetupWizard;
