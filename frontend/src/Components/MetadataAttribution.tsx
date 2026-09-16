import React from 'react';
import Link from 'Components/Link/Link';
import translate from 'Utilities/String/translate';
import styles from './MetadataAttribution.css';

interface MetadataAttributionProps {
  provider?: string;
  to?: string;
}

export default function MetadataAttribution({
  provider = 'TheTVDB',
  to = '/settings/metadatasource',
}: MetadataAttributionProps) {
  return (
    <div className={styles.container}>
      <Link className={styles.attribution} to={to}>
        {translate('MetadataProvidedBy', { provider })}
      </Link>
    </div>
  );
}
