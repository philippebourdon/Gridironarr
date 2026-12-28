import PropTypes from 'prop-types';
import React, { useCallback, useEffect, useState } from 'react';
import createAjaxRequest from 'Utilities/createAjaxRequest';
import styles from './NflBrowse.css';

function NflRescanButton({ library = false, seriesId, disabled, onComplete }) {
  const [scanning, setScanning] = useState(false);
  const [message, setMessage] = useState('');

  const [commandId, setCommandId] = useState(null);
  const label = library ? 'Rescan library' : 'Rescan season';
  const validScope = library || (Number.isInteger(seriesId) && seriesId > 0);

  const start = useCallback(() => {
    // An omitted seriesId means every series, so never submit an invalid season.
    if (!validScope || scanning) {
      return;
    }

    setMessage('');
    setScanning(true);
    const data = library ? { name: 'RescanSeries' } : { name: 'RescanSeries', seriesId };

    createAjaxRequest({ url: '/command', method: 'POST', dataType: 'json', data: JSON.stringify(data) }).request
      .done((command) => setCommandId(command.id))
      .fail(() => {
        setScanning(false);
        setMessage('Could not start the rescan. Check System → Logs.');
      });
  }, [validScope, scanning, library, seriesId]);

  useEffect(() => {
    if (!commandId) {
      return undefined;
    }

    let disposed = false;
    let timer = null;

    function finish(text) {
      if (!disposed) {
        setCommandId(null);
        setScanning(false);
        setMessage(text);
      }
    }

    function poll() {
      createAjaxRequest({ url: `/command/${commandId}`, dataType: 'json' }).request
        .done(({ status }) => {
          if (disposed) {
            return;
          }

          if (status === 'completed') {
            finish('Rescan finished.');
            onComplete();
          } else if (status === 'queued' || status === 'started') {
            timer = setTimeout(poll, 1000);
          } else {
            finish('Rescan did not finish. Check System → Logs.');
          }
        })
        .fail(() => finish('Could not check the rescan. See System → Tasks.'));
    }

    poll();

    return () => {
      disposed = true;
      clearTimeout(timer);
    };
  }, [commandId, onComplete]);

  return (
    <>
      <button
        type="button"
        className={styles.button}
        disabled={disabled || scanning || !validScope}
        title={library ? 'Check all seasons for recordings on disk' : 'Check this entire season for recordings on disk'}
        onClick={start}
      >
        {scanning ? 'Rescanning…' : label}
      </button>
      <span role="status" className={styles.meta}>{message}</span>
    </>
  );
}

NflRescanButton.propTypes = {
  library: PropTypes.bool,
  seriesId: PropTypes.number,
  disabled: PropTypes.bool,
  onComplete: PropTypes.func.isRequired
};

export default NflRescanButton;
