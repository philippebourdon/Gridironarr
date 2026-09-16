import React, { useCallback, useEffect, useRef, useState } from 'react';
import Alert from 'Components/Alert';
import PasswordInput from 'Components/Form/PasswordInput';
import Button from 'Components/Link/Button';
import PageContent from 'Components/Page/PageContent';
import PageContentBody from 'Components/Page/PageContentBody';
import { kinds } from 'Helpers/Props';
import createAjaxRequest from 'Utilities/createAjaxRequest';
import getErrorMessage from 'Utilities/Object/getErrorMessage';

function NflMetaSettings() {
  const [apiKey, setApiKey] = useState('');
  const [status, setStatus] = useState({ message: 'Checking NFLMeta connection…', connected: false, hasApiKey: false });
  const [busy, setBusy] = useState(false);
  const statusRequest = useRef();
  const saveRequest = useRef();

  const refreshStatus = useCallback(() => {
    statusRequest.current = createAjaxRequest({ url: '/nflmeta/status' });
    statusRequest.current.request.done(setStatus).fail((xhr) => {
      if (!xhr.aborted) {
        setStatus((previous) => ({ ...previous, connected: false, message: 'Unable to check NFLMeta connection.' }));
      }
    });
  }, []);

  useEffect(() => {
    refreshStatus();
    return () => {
      statusRequest.current?.abortRequest();
      saveRequest.current?.abortRequest();
    };
  }, [refreshStatus]);

  const onApiKeyChange = useCallback(({ value }) => setApiKey(value), []);

  const onSave = useCallback(() => {
    setBusy(true);
    saveRequest.current = createAjaxRequest({
      url: '/nflmeta/connection',
      method: 'POST',
      dataType: 'json',
      data: JSON.stringify({ apiKey })
    });
    saveRequest.current.request.done(() => {
      setApiKey('');
      setBusy(false);
      refreshStatus();
    }).fail((xhr) => {
      if (!xhr.aborted) {
        setBusy(false);
        setStatus((previous) => ({ ...previous, connected: false, message: getErrorMessage(xhr) }));
      }
    });
  }, [apiKey, refreshStatus]);

  return (
    <PageContent title="NFLMeta Settings">
      <PageContentBody>
        <h2>NFLMeta</h2>
        <Alert kind={status.connected ? kinds.SUCCESS : kinds.WARNING}>{status.message}</Alert>
        <p>Connect with your NFLMeta API key to search NFL seasons and teams.</p>
        <label>
          NFLMeta API Key
          <PasswordInput
            name="apiKey"
            value={apiKey}
            placeholder={status.hasApiKey ? 'Key saved — leave blank to test it, or enter a replacement' : 'Enter your NFLMeta API key'}
            onChange={onApiKeyChange}
          />
        </label>
        <p>Your key is stored privately on this server and is never displayed again.</p>
        <Button
          kind={kinds.PRIMARY}
          isDisabled={busy || (!apiKey.trim() && !status.hasApiKey)}
          onPress={onSave}
        >
          {busy ? 'Verifying…' : 'Test and Save'}
        </Button>
        <h2>NFL episode naming</h2>
        <Alert kind={kinds.INFO}>
          NFL games use the NFLMeta published filename so Plex can identify the
          season, week, date, and matchup. The standard Sonarr episode naming
          settings do not override NFL files.
        </Alert>
        <p>Example: <code>NFL 2025 - S01E01 - 2025-09-04 - Dallas Cowboys at Philadelphia Eagles.mkv</code></p>
      </PageContentBody>
    </PageContent>
  );
}

export default NflMetaSettings;
