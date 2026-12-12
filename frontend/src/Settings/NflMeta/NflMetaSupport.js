import React, { useCallback, useEffect, useRef, useState } from 'react';
import Alert from 'Components/Alert';
import Button from 'Components/Link/Button';
import Link from 'Components/Link/Link';
import { kinds } from 'Helpers/Props';
import createAjaxRequest from 'Utilities/createAjaxRequest';
import styles from './NflMetaSettings.css';

const storageStates = {
  verified: 'Library marker verified',
  selectionMissing: 'Choose an available library and quality profile above.',
  unconfigured: 'Confirm your library and quality profile above.',
  unavailable: 'Check the library mount and its .gridironarr-root file before importing.'
};

function NflMetaSupport() {
  const [report, setReport] = useState(null);
  const [failed, setFailed] = useState(false);
  const [busy, setBusy] = useState(false);
  const request = useRef();

  const refresh = useCallback(() => {
    setBusy(true);
    setReport(null);
    setFailed(false);
    request.current = createAjaxRequest({ url: '/nflmeta/diagnostics', dataType: 'json' });
    request.current.request.done((data) => {
      setReport(data);
      setBusy(false);
    }).fail((xhr) => {
      if (!xhr.aborted) {
        setFailed(true);
        setBusy(false);
      }
    });
  }, []);

  useEffect(() => {
    refresh();
    return () => request.current?.abortRequest();
  }, [refresh]);

  const download = useCallback(() => {
    const file = new Blob([JSON.stringify(report, null, 2)], { type: 'application/json' });
    const link = document.createElement('a');
    link.href = URL.createObjectURL(file);
    link.download = 'gridironarr-support.json';
    link.click();
    setTimeout(() => URL.revokeObjectURL(link.href), 1000);
  }, [report]);

  return (
    <section className={styles.section}>
      <h2>Downloads and support</h2>
      <p>For a catalogue only, leave indexers and download clients unconfigured. Enabling RSS or automatic search can start downloads for monitored games.</p>
      {failed && <Alert kind={kinds.WARNING}>Could not load the support summary. Refresh to retry.</Alert>}
      {report &&
        <div>
          <p>{storageStates[report.storage]}</p>
          <ul className={styles.summary}>
            <li><Link to="/settings/indexers">Indexers</Link> · {report.interactiveIndexers} interactive · {report.automaticIndexers} automatic · {report.rssIndexers} RSS</li>
            <li><Link to="/settings/downloadclients">Download clients</Link> · {report.downloadClients} enabled</li>
            <li><Link to="/system/status">System status</Link> · {report.warnings} warnings · {report.errors} errors</li>
          </ul>
          <Alert kind={report.completedHandling ? kinds.WARNING : kinds.INFO}>
            {report.completedHandling ?
              'Completed Download Handling is on. Successful moves can remove the original download. Turn it off in Download Clients to review files before importing.' :
              'Completed Download Handling is off. Review completed recordings in Activity → Queue.'}
          </Alert>
          <p>The support summary includes build details, storage status, last catalogue refresh, enabled features and counts. It excludes logs, credentials, paths and game titles. Review it before sharing. Nothing is sent automatically.</p>
        </div>}
      <div className={styles.actions}>
        <Button isDisabled={busy} onPress={refresh}>{busy ? 'Checking…' : 'Refresh summary'}</Button>
        <Button isDisabled={!report} onPress={download}>Download support summary</Button>
      </div>
    </section>
  );
}

export default NflMetaSupport;
