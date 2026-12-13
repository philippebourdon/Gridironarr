import moment from 'moment';
import { CalendarStatus } from 'typings/Calendar';

function getStatusStyle(
  hasFile: boolean,
  downloading: boolean,
  startTime: moment.Moment,
  endTime: moment.Moment,
  isMonitored: boolean,
  dateOnly = false,
  gameStatus?: string
): CalendarStatus {
  const currentTime = moment();

  if (hasFile) {
    return 'downloaded';
  }

  if (downloading) {
    return 'downloading';
  }

  if (!isMonitored) {
    return 'unmonitored';
  }

  if (gameStatus) {
    if (gameStatus === 'inProgress') {
      return 'onAir';
    }
    return gameStatus === 'final' || gameStatus === 'result'
      ? 'missing'
      : 'unaired';
  }

  if (
    !dateOnly &&
    currentTime.isAfter(startTime) &&
    currentTime.isBefore(endTime)
  ) {
    return 'onAir';
  }

  if (endTime.isBefore(currentTime) && !hasFile) {
    return 'missing';
  }

  return 'unaired';
}

export default getStatusStyle;
