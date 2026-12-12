import React from 'react';
import DescriptionList from 'Components/DescriptionList/DescriptionList';
import DescriptionListItemDescription from 'Components/DescriptionList/DescriptionListItemDescription';
import DescriptionListItemTitle from 'Components/DescriptionList/DescriptionListItemTitle';
import FieldSet from 'Components/FieldSet';
import Link from 'Components/Link/Link';
import translate from 'Utilities/String/translate';

function MoreInfo() {
  return (
    <FieldSet legend={translate('MoreInfo')}>
      <DescriptionList>
        <DescriptionListItemTitle>Gridironarr source</DescriptionListItemTitle>
        <DescriptionListItemDescription>
          <Link to="https://github.com/philippebourdon/Gridironarr">
            github.com/philippebourdon/Gridironarr
          </Link>
        </DescriptionListItemDescription>
        <DescriptionListItemTitle>User guide</DescriptionListItemTitle>
        <DescriptionListItemDescription>
          <Link to="https://github.com/philippebourdon/Gridironarr/blob/gridironarr/docs/gridironarr/USER_GUIDE.md">
            Gridironarr user guide
          </Link>
        </DescriptionListItemDescription>
        <DescriptionListItemTitle>Get help</DescriptionListItemTitle>
        <DescriptionListItemDescription>
          <Link to="/settings/nflmeta">Download a support summary</Link>
          {' · '}
          <Link to="https://github.com/philippebourdon/Gridironarr/issues">
            Preview issues (repository access required)
          </Link>
        </DescriptionListItemDescription>
        <DescriptionListItemTitle>Football metadata</DescriptionListItemTitle>
        <DescriptionListItemDescription>
          <Link to="https://nflmeta.org">NFLMeta</Link>
        </DescriptionListItemDescription>
        <DescriptionListItemTitle>Upstream project</DescriptionListItemTitle>
        <DescriptionListItemDescription>
          Built on <Link to="https://github.com/Sonarr/Sonarr">Sonarr</Link> ·{' '}
          <Link to="https://wiki.servarr.com/sonarr">Sonarr documentation</Link>
        </DescriptionListItemDescription>
      </DescriptionList>
    </FieldSet>
  );
}

export default MoreInfo;
