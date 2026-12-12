import React, { useCallback, useEffect, useRef, useState } from 'react';
import Alert from 'Components/Alert';
import PasswordInput from 'Components/Form/PasswordInput';
import Button from 'Components/Link/Button';
import Link from 'Components/Link/Link';
import PageContent from 'Components/Page/PageContent';
import PageContentBody from 'Components/Page/PageContentBody';
import { kinds } from 'Helpers/Props';
import createAjaxRequest from 'Utilities/createAjaxRequest';
import getErrorMessage from 'Utilities/Object/getErrorMessage';
import NflMetaSupport from './NflMetaSupport';
import styles from './NflMetaSettings.css';

function NflMetaSettings() {
  const [revision, setRevision] = useState(0);
  const [apiKey, setApiKey] = useState('');
  const [status, setStatus] = useState({ message: 'Checking NFLMeta connection…' });
  const [busy, setBusy] = useState(false);
  const [roots, setRoots] = useState([]);
  const [profiles, setProfiles] = useState([]);
  const [storage, setStorage] = useState({});
  const [path, setPath] = useState('');
  const [profile, setProfile] = useState('');
  const [feedback, setFeedback] = useState(null);
  const statusRequest = useRef();
  const saveRequest = useRef();

  const refreshStatus = useCallback(() => {
    statusRequest.current?.abortRequest();
    statusRequest.current = createAjaxRequest({ url: '/nflmeta/status' });
    statusRequest.current.request.done(setStatus).fail((xhr) => {
      if (!xhr.aborted) {
        setStatus({ message: 'Unable to check NFLMeta connection.' });
      }
    });
  }, []);

  useEffect(() => {
    refreshStatus();
    const requests = [
      ['/rootfolder', setRoots],
      ['/qualityprofile', setProfiles],
      ['/nflmeta/storage', (saved) => {
        setStorage(saved);
        setPath(saved.root || '');
        setProfile(saved.qualityProfileId || '');
      }]
    ].map(([url, onSuccess]) => {
      const request = createAjaxRequest({ url });
      request.request.done(onSuccess).fail((xhr) => {
        if (!xhr.aborted) {
          setFeedback({ kind: kinds.WARNING, message: 'Could not load library settings. Refresh to retry.' });
        }
      });
      return request;
    });

    return () => {
      requests.forEach((request) => request.abortRequest());
      statusRequest.current?.abortRequest();
      saveRequest.current?.abortRequest();
    };
  }, [refreshStatus]);

  const root = roots.find((item) => item.path === path);
  const validProfile = profiles.some((item) => item.id === Number(profile));

  function save(sync) {
    setBusy(true);
    setFeedback(null);
    saveRequest.current = createAjaxRequest({
      url: sync ? '/nflmeta/seasons/sync' : '/nflmeta/connection',
      method: 'POST',
      dataType: 'json',
      data: JSON.stringify(sync ? { rootFolderId: root.id, qualityProfileId: Number(profile) } : { apiKey })
    });
    saveRequest.current.request.done((result) => {
      setBusy(false);
      setRevision((value) => value + 1);
      if (sync) {
        setFeedback({ kind: kinds.SUCCESS, message: `Storage confirmed. Added ${result.added.length} unmonitored seasons.` });
      } else {
        setApiKey('');
        refreshStatus();
        setFeedback({ kind: kinds.SUCCESS, message: result.message });
      }
    }).fail((xhr) => {
      if (!xhr.aborted) {
        setBusy(false);
        setFeedback({ kind: kinds.WARNING, message: getErrorMessage(xhr, 'Unable to save. Check your connection and retry.') });
      }
    });
  }

  return (
    <PageContent title="NFLMeta Settings">
      <PageContentBody>
        <div className={styles.settings}>
          <h2>Connect NFLMeta</h2>
          <p>Verify your key, then choose where to store new seasons. Syncing the catalogue leaves new seasons unmonitored.</p>
          <Alert kind={status.connected ? kinds.SUCCESS : kinds.WARNING}>{status.message}</Alert>
          {status.lastSuccess && <p>Last successful refresh {new Date(status.lastSuccess).toLocaleString()}</p>}
          <label className={styles.field}>
            NFLMeta API Key
            <PasswordInput
              name="apiKey"
              value={apiKey}
              placeholder={status.hasApiKey ? 'Key saved — leave blank to test it, or enter a replacement' : 'Enter your NFLMeta API key'}
              onChange={({ value }) => setApiKey(value)}
            />
          </label>
          <p>Keep your key for recovery. The built-in backup excludes it.</p>
          <Button kind={kinds.PRIMARY} isDisabled={busy || (!apiKey.trim() && !status.hasApiKey)}
            onPress={() => save(false)}
          >
            Test and Save
          </Button>
          <section className={styles.section}>
            <h2>Season storage</h2>
            {storage.unsafeSeasons?.length > 0 &&
              <Alert kind={kinds.WARNING}>Imports are blocked for seasons in app data. Review their paths before importing. Affected seasons include {storage.unsafeSeasons.join(', ')}.</Alert>}
            <p>Add a writable root in <Link to="/settings/mediamanagement">Media Management</Link>. These choices apply to new seasons only. Existing files stay in place.</p>
            <p>
              <label className={styles.field}>
                Library{' '}
                <select className={styles.select} value={root ? path : ''}
                  disabled={busy}
                  onChange={(event) => setPath(event.target.value)}
                >
                  <option value="">Choose a library</option>
                  {roots.map((item) => <option key={item.id} value={item.path}>{item.path}</option>)}
                </select>
              </label>
            </p>
            <p>
              <label className={styles.field}>
                Quality profile{' '}
                <select className={styles.select} value={validProfile ? profile : ''}
                  disabled={busy}
                  onChange={(event) => setProfile(event.target.value)}
                >
                  <option value="">Choose a profile</option>
                  {profiles.map((item) => <option key={item.id} value={item.id}>{item.name}</option>)}
                </select>
              </label>
            </p>
            {root && <p>{root.freeSpace == null ? 'Free space unavailable' : `${(root.freeSpace / 1073741824).toFixed(1)} GiB free`}</p>}
            {root && status.example && <p>Example recording <code>{path.replace(/[\\/]$/, '')}/{status.example}</code></p>}
            <p>Confirming writes a small .gridironarr-root file to verify the mount and adds missing seasons without monitoring them.</p>
            <Button kind={kinds.PRIMARY} isDisabled={busy || !status.connected || !root || !validProfile}
              onPress={() => save(true)}
            >
              Confirm Storage and Sync
            </Button>
          </section>
          <div role="status">
            {busy && <p>Saving…</p>}
            {feedback && <Alert kind={feedback.kind}>{feedback.message}</Alert>}
          </div>
          <NflMetaSupport key={revision} />
        </div>
      </PageContentBody>
    </PageContent>
  );
}

export default NflMetaSettings;
