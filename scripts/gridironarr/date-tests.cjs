// Run with node scripts/gridironarr/date-tests.cjs after installing frontend dependencies.
const assert = require('node:assert/strict');
const fs = require('node:fs');
const path = require('node:path');
const ts = require('typescript');
const moment = require('moment');

function load(relativePath) {
  const filename = path.resolve(__dirname, '../../frontend/src', relativePath);
  const compiled = ts.transpileModule(fs.readFileSync(filename, 'utf8'), {
    compilerOptions: { module: ts.ModuleKind.CommonJS, esModuleInterop: true },
  }).outputText;
  const module = { exports: {} };
  new Function('require', 'module', 'exports', compiled)(require, module, module.exports);
  return module.exports.default;
}

const getDate = load('Utilities/Date/getEpisodeDisplayDate.ts');
const getStatus = load('Calendar/getStatusStyle.ts');
for (const zone of ['America/New_York', 'America/Los_Angeles', 'UTC', 'Pacific/Auckland']) {
  process.env.TZ = zone;
  const nfl = { airDate: '2026-09-13', airDateUtc: '2026-09-13T00:00:00Z', nflMetaGameKey: 'game-reg-22775' };
  assert.equal(moment(getDate(nfl)).format('YYYY-MM-DD'), '2026-09-13', zone);
  assert.equal(getDate({ airDate: nfl.airDate, airDateUtc: nfl.airDateUtc }), nfl.airDateUtc);
  const timed = { ...nfl, nflKickoffUtc: "2026-09-14T00:00:00Z", airDateUtc: "2026-09-14T00:00:00Z" };
  assert.equal(getDate(timed), timed.nflKickoffUtc, zone);
  const day = moment(getDate(nfl));
  const originalNow = moment.now;
  for (const [state, expected] of Object.entries({inProgress:'onAir',scheduled:'unaired',unknown:'unaired',final:'missing',result:'missing'})) {
    assert.equal(getStatus(false, false, day, day.clone().add(3, 'hours'), true, false, state), expected);
  }
  moment.now = () => day.clone().hour(12).valueOf();
  assert.equal(getStatus(false, false, day, day.clone().endOf('day'), true, true), 'unaired');
  assert.equal(getStatus(false, false, day, day.clone().endOf('day'), false, true), 'unmonitored');
  assert.equal(getStatus(true, false, day, day.clone().endOf('day'), true, true), 'downloaded');
  moment.now = () => day.clone().add(1, 'day').hour(12).valueOf();
  assert.equal(getStatus(false, false, day, day.clone().endOf('day'), true, true), 'missing');
  moment.now = originalNow;
  const start = day.clone().startOf('day');
  const end = day.clone().endOf('day');
  // The expanded API request includes UTC midnight at both timezone extremes.
  assert(moment(nfl.airDateUtc).isBetween(start.clone().subtract(1, 'day'), end.clone().add(1, 'day')));
  assert(moment(getDate(nfl)).isBetween(start, end, undefined, '[]'));
  console.log(`${zone}: date, range boundaries, and unknown-kickoff status passed`);
}
