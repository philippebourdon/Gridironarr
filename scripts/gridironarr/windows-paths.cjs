const assert = require('node:assert/strict');
const fs = require('node:fs');
const path = require('node:path');
const ts = require('typescript');

const src = fs.readFileSync(path.resolve(__dirname, '../../frontend/src/NflMeta/libraryPaths.js'), 'utf8');
const result = ts.transpileModule(src, { compilerOptions: { module: ts.ModuleKind.CommonJS } });
const paths = {};
new Function('exports', result.outputText)(paths);

for (const value of ['D:\\NFL', 'D:/My games/NFL', '\\\\nas\\video\\NFL', '\\\\nas\\NFL']) {
  assert.equal(paths.absoluteFolder(value, true), true);
  assert.equal(paths.absoluteFolder(value, false), false);
}
for (const value of ['', 'D:', 'D:foo', 'foo', '\\\\nas', '\\\\nas\\', '\\\\?\\device', '/library']) {
  assert.equal(paths.absoluteFolder(value, true), false);
}
assert.equal(paths.absoluteFolder('/library', false), true);
assert.equal(paths.folderKey('d:/Games/', true), paths.folderKey('D:\\games', true));
assert.notEqual(paths.folderKey('/Games', false), paths.folderKey('/games', false));
assert.equal(paths.parentFolder('D:\\Games\\N'), 'D:\\Games\\');
assert.equal(paths.parentFolder('/library/N'), '/library/');
assert.equal(paths.trailing('D:\\Games'), 'D:\\Games\\');
assert.equal(paths.trailing('/downloads'), '/downloads/');
console.log('Windows and Linux folder checks passed');

for (const value of ['C:\\', 'C:/', '\\\\nas\\share', 'D:\\Games\\..', 'C:\\.']) {
  assert.equal(paths.downloadFolder(value, true), false);
}
assert.equal(paths.downloadFolder('D:\\Downloads\\Complete', true), true);
assert.equal(paths.downloadFolder('\\\\nas\\share\\finished', true), true);
assert.equal(paths.downloadFolder('/', false), false);
assert.equal(paths.downloadFolder('/downloads/complete', false), true);
const mapping = { id: 42, host: 'SAB.local', remotePath: '/Complete/' };
assert.equal(paths.exactMapping([mapping], 'sab.local', '/Complete'), mapping);
assert.equal(paths.exactMapping([mapping], 'sab.local', '/complete'), undefined);
assert.equal(paths.exactMapping([mapping], 'other', '/Complete/'), undefined);
assert.equal(paths.exactMapping([mapping], 'sab.local', '/Complete/category'), undefined);
assert.throws(() => paths.exactMapping([mapping, mapping], 'sab.local', '/Complete'));
const drive = { ...mapping, remotePath: 'C:\\Complete\\' };
assert.equal(paths.exactMapping([drive], 'sab.local', 'c:/complete'), drive);
console.log('Download folder and mapping checks passed');
