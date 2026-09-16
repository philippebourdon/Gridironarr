const rounds: Record<number, string> = {
  89: 'Tiebreaker',
  90: 'Wild Card',
  91: 'Divis. Round',
  92: 'Conf. Champ',
  93: 'Super Bowl',
  94: 'Championship',
};

export default function formatNflWeek(number: number) {
  return rounds[number] || `Week ${number}`;
}
