import translate from 'Utilities/String/translate';
import formatNflWeek from './formatNflWeek';

export default function formatSeason(seasonNumber: number) {
  if (seasonNumber === 0) {
    return translate('Specials');
  }

  if (seasonNumber > 0) {
    return formatNflWeek(seasonNumber);
  }

  return null;
}
