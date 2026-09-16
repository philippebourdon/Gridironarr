const rounds: Record<number, string> = {
  89: 'Tiebreaker',
  90: 'Wild Card',
  91: 'Divisional Round',
  92: 'Conference Championships',
  93: 'Super Bowl',
  94: 'Championship',
};

export default function formatNflWeek(number: number) {
  return rounds[number] || `Week ${number}`;
}
