import React from 'react';
import { useSelector } from 'react-redux';
import Label from 'Components/Label';
import { kinds, sizes } from 'Helpers/Props';
import createSeriesQueueItemsDetailsSelector, {
  SeriesQueueDetails,
} from 'Series/Index/createSeriesQueueDetailsSelector';

function getEpisodeCountKind(
  monitored: boolean,
  episodeFileCount: number,
  episodeCount: number,
  isDownloading: boolean,
  isNfl: boolean
) {
  if (isDownloading) {
    return kinds.PURPLE;
  }

  if (episodeFileCount === episodeCount && episodeCount > 0) {
    return kinds.SUCCESS;
  }

  // NFL weeks are real game collections. An empty monitored week is missing
  // everything and must never inherit the theme's green warning color.
  if (isNfl && monitored && episodeCount > 0 && episodeFileCount === 0) {
    return kinds.DANGER;
  }

  if (!monitored || (isNfl && episodeFileCount > 0)) {
    return kinds.WARNING;
  }

  return kinds.DANGER;
}

interface SeasonProgressLabelProps {
  seriesId: number;
  seasonNumber: number;
  monitored: boolean;
  isNfl?: boolean;
  episodeCount: number;
  episodeFileCount: number;
}

function SeasonProgressLabel({
  seriesId,
  seasonNumber,
  monitored,
  isNfl = false,
  episodeCount,
  episodeFileCount,
}: SeasonProgressLabelProps) {
  const queueDetails: SeriesQueueDetails = useSelector(
    createSeriesQueueItemsDetailsSelector(seriesId, seasonNumber)
  );

  const newDownloads = queueDetails.count - queueDetails.episodesWithFiles;
  const text = newDownloads
    ? `${episodeFileCount} + ${newDownloads} / ${episodeCount}`
    : `${episodeFileCount} / ${episodeCount}`;

  let nflProgressStyle: React.CSSProperties | undefined = undefined;

  if (
    isNfl &&
    !queueDetails.count &&
    episodeCount > 0 &&
    episodeFileCount < episodeCount
  ) {
    nflProgressStyle =
      episodeFileCount === 0
        ? {
            backgroundColor: '#f05050',
            borderColor: '#f05050',
            color: '#ffffff',
          }
        : {
            backgroundColor: '#f4c542',
            borderColor: '#f4c542',
            color: '#202020',
          };
  }

  return (
    <Label
      kind={getEpisodeCountKind(
        monitored,
        episodeFileCount,
        episodeCount,
        queueDetails.count > 0,
        isNfl
      )}
      style={nflProgressStyle}
      size={sizes.LARGE}
    >
      <span>{text}</span>
    </Label>
  );
}

export default SeasonProgressLabel;
