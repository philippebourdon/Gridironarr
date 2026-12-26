import React from 'react';
import IconButton from 'Components/Link/IconButton';
import TableRowCell from 'Components/Table/Cells/TableRowCell';
import { EpisodeEntities } from 'Episode/useEpisode';
import useModalOpenState from 'Helpers/Hooks/useModalOpenState';
import { icons } from 'Helpers/Props';
import translate from 'Utilities/String/translate';
import EpisodeDetailsModal from './EpisodeDetailsModal';
import styles from './EpisodeSearchCell.css';

interface EpisodeSearchCellProps {
  episodeId: number;
  episodeEntity: EpisodeEntities;
  seriesId: number;
  episodeTitle: string;
  showOpenSeriesButton?: boolean;
}

// Game details plus the owner-driven release search. There is no one-click
// automatic search here; picked games are searched by the NFL backlog.
function EpisodeSearchCell(props: EpisodeSearchCellProps) {
  const {
    episodeId,
    episodeEntity,
    seriesId,
    episodeTitle,
    showOpenSeriesButton = false,
  } = props;

  const [isDetailsModalOpen, setDetailsModalOpen, setDetailsModalClosed] =
    useModalOpenState(false);
  const [isSearchModalOpen, setSearchModalOpen, setSearchModalClosed] =
    useModalOpenState(false);

  return (
    <TableRowCell className={styles.episodeSearchCell}>
      <IconButton
        name={icons.INFO}
        title="Game details"
        onPress={setDetailsModalOpen}
      />

      <IconButton
        name={icons.INTERACTIVE}
        title={translate('InteractiveSearch')}
        onPress={setSearchModalOpen}
      />

      <EpisodeDetailsModal
        isOpen={isDetailsModalOpen}
        episodeId={episodeId}
        episodeEntity={episodeEntity}
        seriesId={seriesId}
        episodeTitle={episodeTitle}
        selectedTab="details"
        showOpenSeriesButton={showOpenSeriesButton}
        onModalClose={setDetailsModalClosed}
      />

      <EpisodeDetailsModal
        isOpen={isSearchModalOpen}
        episodeId={episodeId}
        episodeEntity={episodeEntity}
        seriesId={seriesId}
        episodeTitle={episodeTitle}
        selectedTab="search"
        startInteractiveSearch={true}
        showOpenSeriesButton={showOpenSeriesButton}
        onModalClose={setSearchModalClosed}
      />
    </TableRowCell>
  );
}

export default EpisodeSearchCell;
