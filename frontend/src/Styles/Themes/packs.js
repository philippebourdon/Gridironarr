import { teamDesigns } from './teamPacks';

// Name, lettering, canvas, surface, ink, highlight, secondary, solid action, light mode.
const designs = [
  ['Afterglow', 'anton', '#150f28', '#251940', '#fff4ee', '#ff89b2', '#ffbc63', '#a62261'],
  ['Playbook', 'graduate', '#0b3028', '#124238', '#fffcef', '#c3fa81', '#ffc65e', '#21623f'],
  ['Red Zone', 'barlow-condensed', '#100f12', '#211f23', '#fffafa', '#ff7679', '#ffb3a0', '#bd1835'],
  ['Sunday Press', 'graduate', '#ede4ce', '#fff9e9', '#262a36', '#9e3223', '#235978', '#982e22', true],
  ['Polar Night', 'orbitron', '#07192b', '#102c46', '#effaff', '#72e6ff', '#a692ff', '#11648a'],
  ['Motor City', 'anton', '#131a22', '#222f3e', '#f7faff', '#ffba47', '#81baff', '#945006'],
  ['South Beach', 'archivo-black', '#d4f3f0', '#f4fffc', '#063942', '#006963', '#ba285c', '#006963', true],
  ['Overtime', 'bungee', '#100c21', '#251549', '#fbf6ff', '#ba98ff', '#4af3df', '#692fc0'],
  ['Champagne', 'barlow-condensed', '#171610', '#28251c', '#fff9de', '#ecc778', '#f4eacf', '#79511c'],
  ['Blueprint', 'orbitron', '#e0ebfa', '#f9fcff', '#133062', '#1747ac', '#b53b18', '#1747ac', true],
  ['Fourth Down', 'bungee', '#301810', '#48241a', '#fff0cf', '#ffab57', '#83dfcf', '#a23c14'],
  ['Blackout', 'archivo-black', '#080a09', '#171a19', '#f6faf8', '#d1ff36', '#95aba5', '#465e08']
];

const repeat = (n, draw) => Array.from({ length: n }, (_, i) => draw(i)).join('');

function artwork(id, a, b, bg) {
  const art = {
    afterglow: `<defs><linearGradient id="sun" x2="0" y2="1"><stop stop-color="${b}"/><stop offset="1" stop-color="${a}"/></linearGradient></defs>
      <circle cx="235" cy="91" r="76" fill="url(#sun)"/>
      ${repeat(9, (i) => `<rect x="150" y="${82+i*10}" width="170" height="${1+i*0.8}" fill="${bg}"/>`)}
      <path fill="${bg}" d="M0 165L135 110 192 142 270 122 301 87 360 129V180H0Z"/>
      <path stroke="${a}" fill="none" d="M98 125L135 110 192 142 270 122 301 87 360 129M135 110L159 147M301 87L290 121"/> `,
    playbook: `<g fill="none" stroke-width="3" stroke="${a}"><path d="M120 123V56H240m-12 -10 12 10-12 10M279 127V35l-10 12m10-12 10 12"/>
      ${repeat(5, (i) => `<circle cx="${151+i*26}" cy="130" r="8" stroke="white"/>`)}
      <path stroke="${b}" d="M203 160Q125 154 174 82l-14 4m14-4 2 14"/>
      ${repeat(4, (i) => `<path stroke="white" d="M${198+i*22} 86l12 12m0-12-12 12"/>`)}</g>`,
    redzone: repeat(6, (i) => `<path fill="${i===4?b:'#f5203f'}" opacity="${0.16+i*0.16}" d="M${30+i*40} 180l110-180h29L${59+i*40} 180Z"/>`),
    sundaypress: `<g transform="rotate(-32 222 90)" fill="none" stroke="${b}">${repeat(5, (i) => `<ellipse cx="222" cy="90" rx="${104-i*4}" ry="${54-i*4}" stroke-width="2"/>`)}
      <path d="M132 90H312M170 50V130M274 50V130" stroke-width="5"/>${repeat(6, (i) => `<path stroke="${a}" stroke-width="5" d="M${192+i*12} 76v28"/>`)}</g>`,
    polarnight: `<circle fill="${b}" cx="230" cy="65" r="47"/><path fill="${a}" d="M48 180L163 69 184 90 222 46 262 101 289 77 360 160V180Z"/><path fill="${bg}" d="M102 180L163 69 155 110 184 90 181 127 222 46 215 100 231 87 262 126 289 77 280 130 360 165V180Z"/>`,
    motorcity: repeat(12, (i) => `<g transform="translate(${117+i*22} ${i%2?0:22}) skewX(-15)" fill="${i<6?a:b}">${repeat(5, (j) => `<rect y="${j*44}" width="22" height="22"/>`)}</g>`),
    southbeach: `<circle cx="249" cy="68" r="47" fill="${b}"/>${repeat(8, (i) => `<path fill="none" stroke="${a}" stroke-width="5" d="M50 ${95+i*12}q28 -22 56 0t56 0 56 0 56 0 56 0 56 0"/>`)}`,
    overtime: `<g fill="none" stroke-width="4" transform="rotate(35 230 90)">${repeat(9, (i) => `<rect x="${220-i*10}" y="${80-i*10}" width="${20+i*20}" height="${20+i*20}" stroke="${i%3? a:b}" opacity="${1-i*0.08}"/>`)}</g>`,
    champagne: `<g stroke="${a}" fill="none">${repeat(11, (i) => `<path d="M${83+i*8} 190L235 ${5+i*13} 387 190"/>`)}<path fill="${b}" d="M235 34l6 29 25 5-25 5-6 29-6-29-25-5 25-5Z"/></g>`,
    blueprint: `<g transform="translate(92 15) rotate(-14 130 75)" fill="none" stroke="${a}" stroke-width="2"><rect width="260" height="150"/>${repeat(11, (i) => `<path d="M${20+i*22} 0v150"/>`)}<path stroke-dasharray="2 4" stroke-width="9" d="M20 54h220M20 96h220"/><path stroke="${b}" stroke-width="4" d="M50 117L95 66H201l-15-13m15 13-15 13"/></g>`,
    fourthdown: repeat(6, (i) => `<path d="M40 ${180-i*16}H146Q${249-i*16} ${180-i*16} ${249-i*16} 65V-10" stroke="${[b, '#f7e3ae', a, '#f67929', '#d33c1b', '#85261f'][i]}" stroke-width="16" fill="none"/>`),
    blackout: `<path fill="${a}" d="M240 0h69l-77 69h67L143 180l64-84h-53Z"/>`
  };

  return `url("data:image/svg+xml,${encodeURIComponent(`<svg xmlns="http://www.w3.org/2000/svg" viewBox="0 0 360 180">${art[id]}</svg>`)}")`;
}

function build({ id, name, label, group, font, page, card, ink, accent, secondary, action, header, light, art }) {
  const mix = (percent) => `color-mix(in srgb, ${ink} ${percent}%, ${card})`;
  const line = mix(22);
  const hover = mix(10);

  return {
    id, name, label: label || name, group, light,
    colors: {
      packArt: art, packFont: font, packNav: accent, packSecondary: secondary, packHeader: header,
      packRadius: ['graduate', 'anton', 'barlow-condensed'].includes(font) ? '3px' : '14px',
      pageBackground: page, pageFooterBackground: page, pageHeaderBackgroundColor: card,
      textColor: ink, defaultColor: ink, helpTextColor: mix(75), disabledColor: mix(64),
      sidebarBackgroundColor: card, sidebarActiveBackgroundColor: hover, sidebarColor: ink,
      themeBlue: accent, themeAlternateBlue: action, sonarrBlue: accent, themeDarkColor: line,
      linkColor: accent, linkHoverColor: secondary, primaryColor: accent, selectedColor: secondary,
      primaryBackgroundColor: action, primaryBorderColor: action,
      primaryHoverBackgroundColor: `color-mix(in srgb, ${action}, black 20%)`,
      defaultButtonTextColor: ink, defaultBackgroundColor: card, defaultHoverBackgroundColor: hover,
      defaultBorderColor: line, borderColor: line, inputBorderColor: mix(40),
      inputBackgroundColor: card, inputFocusBorderColor: accent, inputReadOnlyBackgroundColor: page,
      cardBackgroundColor: card, cardAlternateBackgroundColor: hover, cardCenterBackgroundColor: card,
      modalBackgroundColor: card, tableRowHoverBackgroundColor: hover,
      menuItemColor: ink, menuItemHoverColor: accent, menuItemHoverBackgroundColor: hover,
      toolbarBackgroundColor: card, toolbarColor: ink, toolbarLabelColor: ink,
      toolbarMenuItemBackgroundColor: card, toolbarMenuItemHoverBackgroundColor: hover,
      popoverTitleBackgroundColor: hover, popoverBodyBackgroundColor: card,
      calendarBackgroundColor: card, calendarBorderColor: line, calendarTodayBackgroundColor: hover,
      seriesBackgroundColor: page, seasonBackgroundColor: card, episodesBackgroundColor: card
    }
  };
}

const studioPacks = designs.map(([name, font, page, card, ink, accent, secondary, action, light]) => {
  const id = name.toLowerCase().replace(/ /g, '');

  return build({
    id, name, group: 'Theme packs', font, page, card, ink, accent, secondary, action, light,
    header: light ? ink : page,
    art: artwork(id, accent, secondary, card)
  });
});

const teamPacks = teamDesigns.map((team) => build({
  ...team,
  id: `team-${team.code.toLowerCase()}`,
  group: team.division,
  art: team.art()
}));

export const packs = [...studioPacks, ...teamPacks];

// Ordered sections for the theme grid: the studio packs, then each division.
export const groups = [...new Set(packs.map(({ group }) => group))];

export const defaults = [
  { id: 'auto', name: 'Auto' },
  { id: 'light', name: 'Light' },
  { id: 'dark', name: 'Dark' }
];

export const choices = [...packs, ...defaults];
