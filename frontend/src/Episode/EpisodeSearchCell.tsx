import React from 'react';
import IconButton from 'Components/Link/IconButton';
import TableRowCell from 'Components/Table/Cells/TableRowCell';
import { EpisodeEntities } from 'Episode/useEpisode';
import useModalOpenState from 'Helpers/Hooks/useModalOpenState';
import { icons } from 'Helpers/Props';
import EpisodeDetailsModal from './EpisodeDetailsModal';
import styles from './EpisodeSearchCell.css';

interface EpisodeSearchCellProps {
  episodeId: number;
  episodeEntity: EpisodeEntities;
  seriesId: number;
  episodeTitle: string;
  showOpenSeriesButton?: boolean;
}

// Gridironarr searches automatically, so this cell only opens game details.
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

  return (
    <TableRowCell className={styles.episodeSearchCell}>
      <IconButton
        name={icons.INFO}
        title="Game details"
        onPress={setDetailsModalOpen}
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
    </TableRowCell>
  );
}

export default EpisodeSearchCell;
