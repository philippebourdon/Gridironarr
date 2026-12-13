import formatTime from 'Utilities/Date/formatTime';

export default function formatCalendarTime(
  start: string,
  end: string,
  timeFormat: string,
  dateOnly: boolean,
  kickoff?: string
) {
  if (dateOnly) {
    return 'Kickoff time unavailable';
  }

  if (kickoff) {
    return formatTime(kickoff, timeFormat);
  }

  return `${formatTime(start, timeFormat)} - ${formatTime(end, timeFormat, {
    includeMinuteZero: true,
  })}`;
}
