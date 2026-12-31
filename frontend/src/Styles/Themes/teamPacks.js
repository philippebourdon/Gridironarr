// Team-color theme packs. Colors are inspired by each club's palette; no logos
// or club marks are used. Values are adjusted at load so text stays readable.
//
// Code, city, division, light mode, [background tint, accent, secondary,
// button, header], [artwork colors].
const teams = [
  ['BUF', 'Buffalo', 'AFC East', false, ['#00338D', '#C60C30', '#4F86E0', '#C60C30', '#00338D'], ['#00338D', '#C60C30', '#FFFFFF']],
  ['MIA', 'Miami', 'AFC East', true, ['#008E97', '#008E97', '#FC4C02', '#008E97', '#005778'], ['#008E97', '#FC4C02', '#005778']],
  ['NE', 'New England', 'AFC East', false, ['#002244', '#C60C30', '#B0B7BC', '#C60C30', '#002244'], ['#002244', '#C60C30', '#B0B7BC']],
  ['NYJ', 'New York', 'AFC East', false, ['#125740', '#5FCB9A', '#D5DBD8', '#125740', '#0C3B2B'], ['#125740', '#FFFFFF', '#000000']],
  ['BAL', 'Baltimore', 'AFC North', false, ['#241773', '#9E7C0C', '#9A8BE0', '#4B36B5', '#241773'], ['#241773', '#9E7C0C', '#000000']],
  ['CIN', 'Cincinnati', 'AFC North', false, ['#3A1205', '#FB4F14', '#F4E4DA', '#C83A0A', '#120806'], ['#FB4F14', '#000000', '#FFFFFF']],
  ['CLE', 'Cleveland', 'AFC North', false, ['#311D00', '#FF3C00', '#E8D7C3', '#C42E00', '#311D00'], ['#311D00', '#FF3C00', '#FFFFFF']],
  ['PIT', 'Pittsburgh', 'AFC North', false, ['#101820', '#FFB612', '#A5ACAF', '#9A6700', '#101820'], ['#101820', '#FFB612', '#FFFFFF']],
  ['HOU', 'Houston', 'AFC South', false, ['#03202F', '#A71930', '#6FA8C9', '#A71930', '#03202F'], ['#03202F', '#A71930', '#FFFFFF']],
  ['IND', 'Indianapolis', 'AFC South', true, ['#002C5F', '#002C5F', '#5B6770', '#002C5F', '#002C5F'], ['#002C5F', '#A2AAAD', '#FFFFFF']],
  ['JAX', 'Jacksonville', 'AFC South', false, ['#006778', '#D7A22A', '#4FC0D0', '#006778', '#003842'], ['#006778', '#D7A22A', '#101820']],
  ['TEN', 'Tennessee', 'AFC South', false, ['#0C2340', '#4B92DB', '#C8102E', '#2B6CB0', '#0C2340'], ['#0C2340', '#4B92DB', '#C8102E']],
  ['DEN', 'Denver', 'AFC West', false, ['#002244', '#FB4F14', '#A9C2E0', '#C8400F', '#002244'], ['#002244', '#FB4F14', '#FFFFFF']],
  ['KC', 'Kansas City', 'AFC West', false, ['#E31837', '#FFB81C', '#FF7A8C', '#C8102E', '#7A0B1C'], ['#E31837', '#FFB81C', '#FFFFFF']],
  ['LV', 'Las Vegas', 'AFC West', false, ['#000000', '#C9CED0', '#8B9396', '#4A5053', '#000000'], ['#000000', '#A5ACAF', '#FFFFFF']],
  ['LAC', 'Los Angeles', 'AFC West', true, ['#0080C6', '#0080C6', '#002A5E', '#0072B0', '#002A5E'], ['#0080C6', '#FFC20E', '#002A5E']],
  ['DAL', 'Dallas', 'NFC East', true, ['#003594', '#003594', '#5F6B71', '#003594', '#041E42'], ['#041E42', '#869397', '#003594']],
  ['NYG', 'New York', 'NFC East', false, ['#0B2265', '#A71930', '#A5ACAF', '#A71930', '#0B2265'], ['#0B2265', '#A71930', '#A5ACAF']],
  ['PHI', 'Philadelphia', 'NFC East', false, ['#004C54', '#ACC0C6', '#4CB648', '#00676F', '#00353A'], ['#004C54', '#A5ACAF', '#ACC0C6']],
  ['WAS', 'Washington', 'NFC East', false, ['#5A1414', '#FFB612', '#E08A8A', '#8B1E1E', '#5A1414'], ['#5A1414', '#FFB612', '#FFFFFF']],
  ['CHI', 'Chicago', 'NFC North', false, ['#0B162A', '#C83803', '#9FB3D9', '#C83803', '#0B162A'], ['#0B162A', '#C83803', '#FFFFFF']],
  ['DET', 'Detroit', 'NFC North', true, ['#0076B6', '#0076B6', '#5F6870', '#0068A1', '#005A8C'], ['#0076B6', '#B0B7BC', '#000000']],
  ['GB', 'Green Bay', 'NFC North', false, ['#203731', '#FFB612', '#8FC2A8', '#2E6B4F', '#203731'], ['#203731', '#FFB612', '#FFFFFF']],
  ['MIN', 'Minnesota', 'NFC North', false, ['#4F2683', '#FFC62F', '#B89AE8', '#4F2683', '#3A1C63'], ['#4F2683', '#FFC62F', '#FFFFFF']],
  ['ATL', 'Atlanta', 'NFC South', false, ['#2A0A10', '#E03A4E', '#A5ACAF', '#A71930', '#1A0508'], ['#A71930', '#000000', '#A5ACAF']],
  ['CAR', 'Carolina', 'NFC South', false, ['#0B2A3D', '#0085CA', '#BFC0BF', '#0072AD', '#101820'], ['#0085CA', '#101820', '#BFC0BF']],
  ['NO', 'New Orleans', 'NFC South', false, ['#1E1A12', '#D3BC8D', '#9AA3AC', '#7A6534', '#101820'], ['#101820', '#D3BC8D', '#FFFFFF']],
  ['TB', 'Tampa Bay', 'NFC South', false, ['#34302B', '#FF7900', '#F0575B', '#D50A0A', '#34302B'], ['#D50A0A', '#FF7900', '#34302B']],
  ['ARI', 'Arizona', 'NFC West', false, ['#97233F', '#FFB612', '#E8667F', '#97233F', '#5A1426'], ['#97233F', '#FFB612', '#000000']],
  ['LAR', 'Los Angeles', 'NFC West', false, ['#003594', '#FFD100', '#FFA300', '#003594', '#002266'], ['#003594', '#FFD100', '#FFA300']],
  ['SF', 'San Francisco', 'NFC West', true, ['#B3995D', '#AA0000', '#7A6533', '#AA0000', '#8A0000'], ['#AA0000', '#B3995D', '#000000']],
  ['SEA', 'Seattle', 'NFC West', false, ['#002244', '#69BE28', '#A5ACAF', '#3D7A16', '#002244'], ['#002244', '#69BE28', '#A5ACAF']]
];

const fonts = ['anton', 'graduate', 'barlow-condensed', 'orbitron', 'archivo-black', 'bungee'];

const channels = (hex) => [1, 3, 5].map((i) => parseInt(hex.slice(i, i + 2), 16) / 255);
const toHex = (rgb) => `#${rgb.map((v) => Math.round(v * 255).toString(16).padStart(2, '0')).join('')}`;
const mixHex = (a, b, t) => toHex(channels(a).map((v, i) => v * (1 - t) + channels(b)[i] * t));

function luminance(hex) {
  const [r, g, b] = channels(hex).map((v) => (v <= 0.04045 ? v / 12.92 : ((v + 0.055) / 1.055) ** 2.4));
  return 0.2126 * r + 0.7152 * g + 0.0722 * b;
}

export function contrast(a, b) {
  const [x, y] = [luminance(a), luminance(b)].sort((m, n) => n - m);
  return (x + 0.05) / (y + 0.05);
}

// Move a color toward white or black until it reaches the contrast target.
function readable(color, background, target, toward) {
  for (let step = 0; step <= 50; step++) {
    const candidate = mixHex(color, toward, step / 50);
    if (contrast(candidate, background) >= target) {
      return candidate;
    }
  }
  return toward;
}

const repeat = (n, draw) => Array.from({ length: n }, (_, i) => draw(i)).join('');

// Four field and uniform motifs, rotated within each division.
function artwork(motif, colors, card) {
  // Use the team colors that stand out on this card; fall back to a tint.
  const visible = colors.filter((color) => contrast(color, card) >= 1.6);
  const [a, b, c] = [...visible, ...colors.map((color) => mixHex(color, '#FFFFFF', 0.45))];
  const shapes = [
    repeat(3, (i) => `<path fill="${[a, b, a][i]}" d="M${150 + i * 46} 180L${250 + i * 46} 0h30L${180 + i * 46} 180Z"/>`),
    `<g fill="none"><circle cx="300" cy="150" r="128" stroke="${a}" stroke-width="40"/><path stroke="${b}" stroke-width="16" d="M300 22V180"/><path stroke="${c}" stroke-width="6" d="M276 22V180M324 22V180"/></g>`,
    `<rect x="290" width="70" height="180" fill="${a}"/>${repeat(5, (i) => `<path stroke="${i === 2 ? b : c}" stroke-width="${i === 2 ? 6 : 3}" d="M${120 + i * 34} 0V180"/>`)}${repeat(4, (i) => `<path stroke="${c}" stroke-width="3" d="M${137 + i * 34} 70v10M${137 + i * 34} 100v10"/>`)}`,
    repeat(4, (i) => `<path fill="none" stroke="${i % 2 ? b : a}" stroke-width="14" d="M${170 + i * 34} 10l50 80-50 80"/>`)
  ];
  const svg = `<svg xmlns="http://www.w3.org/2000/svg" viewBox="0 0 360 180">${shapes[motif]}</svg>`;

  return `url("data:image/svg+xml,${encodeURIComponent(svg)}")`;
}

export const teamDesigns = teams.map(([code, city, division, light, [tint, accentSrc, secondarySrc, buttonSrc, headerSrc], art], index) => {
  const page = light ? mixHex(tint, '#FFFFFF', 0.88) : mixHex(tint, '#000000', 0.84);
  const card = light ? mixHex(tint, '#FFFFFF', 0.96) : mixHex(tint, '#000000', 0.7);
  const ink = light ? readable(mixHex(headerSrc, '#000000', 0.35), card, 11, '#000000') : mixHex('#FFFFFF', tint, 0.05);
  const edge = light ? '#000000' : '#FFFFFF';

  return {
    code, city, division, light,
    name: city,
    label: `${city} · ${code}`,
    font: fonts[index % fonts.length],
    page, card, ink,
    accent: readable(accentSrc, card, 4.5, edge),
    secondary: readable(secondarySrc, card, light ? 4.5 : 3.5, edge),
    action: readable(buttonSrc, '#FFFFFF', 4.5, '#000000'),
    header: readable(headerSrc, '#FFFFFF', 7, '#000000'),
    art: () => artwork(index % 4, art, card)
  };
});
