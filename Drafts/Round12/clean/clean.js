// Moves nothing and deletes nothing. It says what may go, for whoever does it.
//   node Drafts/Round12/clean/clean.js              dry run: how much, what is in the way, what has to be done with it
//   node Drafts/Round12/clean/clean.js sure         the exact paths, each with its .meta, one on a line
//   node Drafts/Round12/clean/clean.js film         the same for the old film and trailer; only together with sure
//   node Drafts/Round12/clean/clean.js doubt        the same for what somebody has to decide about
// What moved in between is looked up again every time: a file that something needs now is left out and named.
const fs = require('fs'), path = require('path'), { execFileSync } = require('child_process');
const root = path.resolve(__dirname, '../../..'), file = path.join(__dirname, 'list.json'), word = process.argv[2];
const kinds = ['sure', 'film', 'doubt'];
if (word && !kinds.includes(word)) { console.error(`unknown word ${word}: sure, film or doubt`); process.exit(1); }
process.chdir(root);
const made = fs.statSync(file).mtimeMs, list = JSON.parse(fs.readFileSync(file)), walk = d => fs.readdirSync(d, { withFileTypes: true }).flatMap(e => e.isDirectory() ? walk(d + '/' + e.name) : [d + '/' + e.name]);
const base = f => path.basename(f).replace(/\.[^.]+$/, ''), note = s => console.error(s);

const gone = list.filter(x => kinds.includes(x.kind) && fs.existsSync(x.f)), byPath = new Map(gone.map(x => [x.f, x])), byGuid = new Map();
for (const x of gone) if (fs.existsSync(x.f + '.meta')) byGuid.set(fs.readFileSync(x.f + '.meta', 'utf8').match(/^guid: (\w+)/m)[1], x);
const guidOf = f => fs.readFileSync(f + '.meta', 'utf8').match(/^guid: (\w+)/m)[1];
const mixer = guidOf('Assets/Scripts/Mixer.cs'), needed = new Map(), all = walk('Assets').filter(f => !f.endsWith('.meta'));
// Who needs it: a later group may name an earlier one, not the other way round.
const rank = x => x ? kinds.indexOf(x.kind) : 9;
// A file that nobody has judged yet counts as staying.
for (const f of all.filter(f => /\.(unity|prefab|asset|mat)$/.test(f))) {
  const me = byPath.get(f);
  if (f === 'Assets/Settings/LightingData-0.asset') continue;
  for (const part of fs.readFileSync(f, 'latin1').split(/^--- /m)) {
    // The mixer holds every sound there is; it gets a new list, see the dry run.
    if (part.includes(mixer)) continue;
    for (const m of part.matchAll(/guid: ([0-9a-f]{32})/g)) { const x = byGuid.get(m[1]); if (x && rank(me) > rank(x)) needed.set(x.f, f); }
  }
}
// Code that came or changed after the list was made.
const names = new Map(); for (const x of gone) for (const n of [base(x.f), base(x.f).replace(/ meshes$/, ''), base(x.f).replace(/ [1-4]$/, '')]) names.set(n, [...(names.get(n) || []), x]);
const later = all.filter(f => f.endsWith('.cs') && !byPath.has(f) && fs.statSync(f).mtimeMs > made);
for (const f of later) for (const m of fs.readFileSync(f, 'utf8').matchAll(/"([^"\\\n]{3,60})"|\b([A-Z]\w+)\b/g)) for (const x of names.get(m[1] || m[2]) || []) if (m[1] ? !x.f.endsWith('.cs') : x.f.endsWith('.cs')) needed.set(x.f, f);
// A line that came back in a file that stays wants its voice.
for (const f of all.filter(f => /^Assets\/Resources\/Parts\/.*\.json$/.test(f) && !byPath.has(f))) { const ids = new Set(JSON.parse(fs.readFileSync(f)).lines.map(l => l.id)); for (const x of gone) if (x.group === 'voices' && ids.has(base(x.f).replace(/ \d+$/, ''))) needed.set(x.f, f); }
// What is needed keeps its other half.
for (const f of [...needed.keys()]) for (const g of [f.replace(/\.prefab$/, ' meshes.asset'), f.replace(/ meshes\.asset$/, '.prefab')]) if (byPath.has(g) && !needed.has(g)) needed.set(g, needed.get(f));

const of = k => gone.filter(x => x.kind === k && !needed.has(x.f));
if (word) {
  for (const [f, by] of needed) if (byPath.get(f).kind === word) note(`left out, ${by} needs it: ${f}`);
  for (const x of of(word)) { console.log(x.f); if (fs.existsSync(x.f + '.meta')) console.log(x.f + '.meta'); }
  process.exit(0);
}

const mb = n => (n / 1048576).toFixed(1).padStart(7) + ' MB';
console.log('DRY RUN: nothing is moved, not now and not with a word behind it.\n');
for (const k of kinds) {
  console.log(k);
  for (const g of [...new Set(of(k).map(x => x.group))]) { const l = of(k).filter(x => x.group === g); console.log(`  ${g.padEnd(9)} ${String(l.length).padStart(4)} files ${mb(l.reduce((a, x) => a + x.size, 0))} on disk ${mb(l.reduce((a, x) => a + x.built, 0))} in the build`); }
}
console.log(`\nleft out because something needs it now: ${needed.size}`); for (const [f, by] of [...needed].slice(0, 20)) console.log(`  ${f} < ${by}`);
console.log(`code that changed after the list was made: ${later.length}` + (later.length ? '. New parts were put in: run reach.sh, graph.js, code.js and classify.js again.' : ''));
const changed = execFileSync('git', ['-c', 'core.quotepath=off', 'status', '--porcelain', '-uall', '--', 'Assets'], { maxBuffer: 1 << 28 }).toString().split('\n').filter(Boolean).map(l => [l.slice(0, 2), l.slice(3).replace(/^"|"$/g, '')]);
const loose = changed.filter(([, f]) => byPath.has(f) && !needed.has(f)), fresh = loose.filter(([s]) => s === '??');
console.log(`of all these in no commit at all: ${fresh.length}, changed since the last commit: ${loose.length - fresh.length}`); for (const [, f] of fresh) console.log('  only here: ' + f);
console.log(`
In this order:
  1. Commit first: ${changed.filter(([s, f]) => s === '??' && !f.endsWith('.meta')).length} other new files of the night are in no commit either.
  2. Move the files with their .meta to a folder outside Assets, so that they can come back with the same number.
  3. Take the scenes that went out of ProjectSettings/EditorBuildSettings.asset: MixerSetup.Refresh opens all of them.
  4. MixerSetup.Refresh() or night.sh scene. Until then the mixer of Night holds sounds that are gone, and Mixer.Awake asks each one for its name.
  5. Another version number: the lines go over the network by their place in Lines.All, and that place changes.
  6. go.sh, ForFriends.Problem, night-loop.sh.
Voices and lines go together: with only the voices gone, VoiceSound.MakeNew makes them all again.`);
