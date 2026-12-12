import React from 'react';
import FieldSet from 'Components/FieldSet';
import translate from 'Utilities/String/translate';

function UpdateSettings() {
  return (
    <FieldSet legend={translate('Updates')}>
      <p>Gridironarr uses external updates. Back up your app data before replacing the container image or application folder. Keep your NFLMeta key available for recovery.</p>
    </FieldSet>
  );
}

export default UpdateSettings;
