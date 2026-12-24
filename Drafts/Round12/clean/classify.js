// Reads only. Sorts everything in Assets by what uses it: node classify.js -> list.json (needs graph.json, run.json, make.json, film.json)
const fs = require('fs'), path = require('path');
const g = require('./graph.json'), run = require('./run.json'), make = require('./make.json'), film = require('./film.json');
process.chdir(path.resolve(__dirname, '../../..'));
const S = n => `Assets/Scenes/${n}.unity`, base = f => path.basename(f).replace(/\.[^.]+$/, '');
const reach = roots => { const s = new Set(roots.filter(f => g.size[f] != null)), q = [...s]; while (q.length) for (const t of g.refs[q.shift()] || []) if (!s.has(t) && !t.endsWith('.unity')) { s.add(t); q.push(t); } return s; };
const wordsOf = (j, on = () => true) => { const w = new Map(); for (const f in j) if (on(f)) for (const x of j[f].words) if (!w.has(x)) w.set(x, f); return w; };
// "Night ropes \u0001" fits "Night ropes 2". A piece without four real letters fits everything and says nothing.
const matcher = w => { const plain = new Map(), forms = []; for (const [x, f] of w) if (x.includes('\u0001')) { if (x.replace(/\u0001/g, '').replace(/[^A-Za-z]/g, '').length >= 4) forms.push([new RegExp('^' + x.split('\u0001').map(p => p.replace(/[.*+?^${}()|[\]\\]/g, '\\$&')).join('.+') + '$'), f, x]); } else plain.set(x, f); return n => plain.has(n) ? plain.get(n) : (forms.find(r => r[0].test(n)) || [])[1]; };
// "Step " + the floor
const starts = w => { const s = [...w].filter(([x]) => /^[A-Z][a-z]{2,} $/.test(x)); return n => (s.find(([x]) => n.startsWith(x)) || [])[1]; };
const group = n => n.replace(/[ 1234]+$/, '');

// ---- what the build holds, and what is needed to make the two scenes again
const build = new Set(Object.keys(g.build));
const rooms = ['Bedroom', 'Arched corridor', 'Library', 'BathHouse', 'Chair room', 'Portrait gallery', 'Dining hall'].map(n => `Assets/Rooms/${n}.prefab`);
const maker = matcher(wordsOf(make, f => f.startsWith('Assets/Editor'))), exact = matcher(wordsOf(run)), begun = starts(wordsOf(run)), player = n => exact(n) || begun(n);
const recipe = reach([S('Hall'), S('Lineup'), ...rooms]);
// Resources go along always; the mixer takes every sound along. So those two are judged by who asks for them.
const isVoice = f => f.startsWith('Assets/Resources/Voices/'), isSound = f => f.startsWith('Assets/Sounds/'), isModel = f => f.startsWith('Assets/Models/');

// ---- sounds
const guid = f => fs.readFileSync(f + '.meta', 'utf8').match(/^guid: (\w+)/m)[1];
const sounds = Object.keys(g.size).filter(isSound), byGuid = Object.fromEntries(sounds.map(f => [guid(f), f])), mixer = guid('Assets/Scripts/Mixer.cs');
const placed = new Map(), said = new Map();
for (const f of [S('Menu'), S('Night'), ...[...build].filter(f => f.endsWith('.prefab'))]) for (const part of fs.readFileSync(f, 'utf8').split(/^--- /m)) {
  if (!part.includes(mixer)) for (const m of part.matchAll(/guid: (\w{32})/g)) if (byGuid[m[1]]) placed.set(byGuid[m[1]], f);
  // Words that a component keeps: Heard: Creak
  if (part.startsWith('!u!114')) for (const m of part.matchAll(/^\s+(?:- )?(\w+): '?"?([A-Z][A-Za-z' ]+?\d?)'?"?\s*$/gm)) if (m[1] !== 'm_Name' && m[1] !== 'm_Text' && !said.has(m[2])) said.set(m[2], `${base(f)}: ${m[1]}`);
}
const soundWhy = f => placed.has(f) ? 'on a source in ' + base(placed.get(f)) : player(base(f)) || player(group(base(f))) ? 'asked by ' + base(player(base(f)) || player(group(base(f)))) : said.has(base(f)) || said.has(group(base(f))) ? 'kept in ' + (said.get(base(f)) || said.get(group(base(f)))) : null;

// Said only by a component that stands in neither scene and that nobody makes: nobody can hear it.
const absent = f => run[f] && run[f].isBehaviour && !build.has(f) && !run[f].made.includes(base(f));
const here2 = matcher(wordsOf(run, f => !absent(f))), begun2 = starts(wordsOf(run, f => !absent(f))), present = n => here2(n) || begun2(n);

// ---- voices: by the group and the trigger of the line
const lines = {}; for (const f of [...fs.readdirSync('Assets/Resources/Parts').filter(f => f.endsWith('.json')).map(f => 'Assets/Resources/Parts/' + f), 'Assets/Resources/lines.json', 'Assets/Resources/hunt.json']) for (const l of JSON.parse(fs.readFileSync(f)).lines) lines[l.id] = { ...l, file: f };
const isAsked = l => l && (/^night\.locked\./.test(l.id) || /^gerald\.read\./.test(l.id) || /^gerald\./.test(l.trigger || ''));

// ---- film and trailer
const plan = [...fs.readdirSync('AgentScripts/trailer').filter(f => /\.(json|mjs|html)$/.test(f)).map(f => 'AgentScripts/trailer/' + f)];
const walk = d => fs.readdirSync(d, { withFileTypes: true }).flatMap(e => e.isDirectory() ? walk(d + '/' + e.name) : [d + '/' + e.name]);
const text = fs2 => fs2.map(f => fs.readFileSync(f, 'utf8')).join('\n');
const trailerText = text([...plan, ...walk('Assets/Editor/Trailer').filter(f => f.endsWith('.cs')), ...['trailer', 'trailer-music'].filter(d => fs.existsSync('Drafts/Round11/' + d)).flatMap(d => walk('Drafts/Round11/' + d)).filter(f => /\.(cs|mjs|json|html|md)$/.test(f))]);
const quoted = (t, n) => t.includes(`"${n}"`) || t.includes(`'${n}'`) || t.includes("`" + n + "`");
const filmReach = reach([S('Arrival'), S('Start')]), filmWords = matcher(wordsOf(film, f => /Arrival|OpeningSound|Reviewer|Trailer|Score|Music/.test(f)));
// Drafts that are not put in yet.
const parts = fs.readFileSync('Drafts/Round11/parts.txt', 'utf8').trim().split(/\s+/);
const open = fs.readdirSync('Drafts/Round11', { withFileTypes: true }).filter(e => e.isDirectory() && !parts.includes(e.name) && !/^(Assets|Base|Merged|StandIn|Contract|trailer|trailer-music|run|firstplay|secondplay|thirdplay|fourthplay|document)$/.test(e.name)).map(e => 'Drafts/Round11/' + e.name);
if (fs.existsSync('Drafts/Round12')) for (const e of fs.readdirSync('Drafts/Round12', { withFileTypes: true })) if (e.isDirectory() && e.name !== 'clean') open.push('Drafts/Round12/' + e.name);
const openText = open.map(d => [d, text(walk(d).filter(f => /\.(cs|md|sh|json)$/.test(f) && fs.statSync(f).size < 2e6 && !/\/(copy|obj|bin|Base)\//.test(f)))]);
const draft = n => (openText.find(([, t]) => quoted(t, n)) || [])[0];

// ---- files that are no code
const out = []; const add = (f, kind, group, why) => out.push({ f, size: g.size[f], built: g.report[f] || 0, kind, group, why });
const rootOf = f => base(f).replace(/ meshes$/, '');
const sceneOf = f => Object.keys(g.per).filter(s => !['Menu', 'Night', 'Hall', 'Lineup'].includes(s) && g.per[s].includes(f));
const roomOf = f => Object.keys(g.refs).filter(r => r.startsWith('Assets/Rooms/') && r.endsWith('.prefab') && !rooms.includes(r) && reach([r]).has(f)).map(base);
for (const f in g.size) {
  if (f.endsWith('.cs') || /\.(asmdef|asmref)$/.test(f)) continue;
  const n = rootOf(f);
  if (isVoice(f)) {
    const l = lines[base(f).replace(/ \d+$/, '')];
    if (isAsked(l)) add(f, 'keep', 'voices', 'said in the night'); else if (!l) add(f, 'sure', 'voices', 'its line does not exist any more');
    else add(f, quoted(trailerText, base(f)) ? 'film' : 'sure', 'voices', `${base(l.file)}.json; nothing that runs asks for ${l.id}`);
  } else if (isSound(f)) {
    const why = soundWhy(f), m = maker(base(f)) || maker(group(base(f)));
    if (reach([S('Hall')]).has(f) && fs.readFileSync(S('Hall'), 'utf8').split(/^--- /m).some(p => !p.includes(mixer) && p.includes(guid(f)))) add(f, 'keep', 'sounds', 'on a source in Hall, the source of Night');
    else if (why && why.startsWith('asked') && !present(base(f)) && !present(group(base(f))) && !said.has(base(f)) && !said.has(group(base(f)))) add(f, 'doubt', 'sounds', why + ', which is in neither scene');
    else if (why) add(f, 'keep', 'sounds', why);
    else if (quoted(trailerText, base(f)) || filmReach.has(f) || filmWords(base(f)) && /^Opening/.test(base(f))) add(f, 'film', 'sounds', 'only the opening or the trailer');
    else if (draft(base(f)) || draft(group(base(f)))) add(f, 'doubt', 'sounds', 'named in ' + (draft(base(f)) || draft(group(base(f)))));
    else if (m && !/Sounds\//.test(m)) add(f, 'doubt', 'sounds', 'named by the maker ' + base(m));
    else add(f, 'sure', 'sounds', 'only in the list of the mixer; no code that runs says its name');
  } else if (f.startsWith('Assets/Scenes/')) {
    const s = base(f);
    if (['Menu', 'Night'].includes(s)) add(f, 'keep', 'scenes', 'built'); else if (s === 'Hall') add(f, 'keep', 'scenes', 'NightSetup copies it'); else if (s === 'Lineup') add(f, 'keep', 'scenes', 'the models are made in it');
    else if (['Arrival', 'Start'].includes(s)) add(f, 'film', 'scenes', s === 'Start' ? 'plays the opening film' : 'the opening is recorded in it');
    else add(f, quoted(trailerText, s) ? 'film' : 'sure', 'scenes', quoted(trailerText, s) ? 'a set of the trailer' : 'not built; only old code goes there');
  } else if (/^Assets\/Resources\/(Parts\/|hunt|lines)/.test(f)) {
    const mine = Object.values(lines).filter(l => l.file === f), asked = mine.filter(isAsked).length;
    add(f, asked ? 'keep' : base(f) === 'lines' ? 'doubt' : 'sure', 'lines', `${asked} of ${mine.length} lines are said in the night` + (base(f) === 'lines' && !asked ? '; Lines.All reads it by name, so the file must exist' : ''));
  } else {
    const kind = isModel(f) ? 'models' : f.startsWith('Assets/Rooms/') ? 'rooms' : f.split('/')[1].toLowerCase();
    if (build.has(f)) add(f, 'keep', kind, 'in the build');
    else if (f === 'Assets/DefaultNetworkPrefabs.asset') add(f, 'keep', 'net', 'Netcode makes and fills it by itself');
    else if (recipe.has(f)) add(f, 'keep', kind, 'in Hall, Lineup or a room, from which Night is made');
    else if (f === 'Assets/Film/Opening.mp4') add(f, 'film', 'film', 'only Start.unity');
    else {
      const trailer = quoted(trailerText, n), isFilm = / film$/.test(n) || n === 'Review photo', m = kind === 'models' && maker(n), scenes = sceneOf(f), old = roomOf(f), d = draft(n);
      const where = [scenes.length ? 'scenes ' + scenes.join(', ') : '', old.length ? 'rooms ' + old.join(', ') : ''].filter(Boolean).join('; ') || 'nothing refers to it';
      const twin = isModel(f) && f.endsWith('.asset') && out.length ? null : null;
      if (isFilm || trailer || scenes.length && scenes.every(s => ['Arrival', 'Start'].includes(s))) add(f, 'film', kind, isFilm ? 'made for the opening; ' + where : trailer ? 'named by the trailer; ' + where : where);
      else if (d) add(f, 'doubt', kind, `named in ${d}, not put in yet; ${where}`);
      else if (m) add(f, 'doubt', kind, `made or named by ${base(m)}, that also makes things of the night; ${where}`);
      else add(f, kind === 'settings' && !scenes.length ? 'doubt' : 'sure', kind, where);
    }
  }
}
// A prefab and its meshes go together.
const at = Object.fromEntries(out.map(x => [x.f, x])), order = ['keep', 'doubt', 'film', 'sure'];
for (const x of out) if (isModel(x.f) && x.f.endsWith('.prefab')) { const y = at[x.f.replace('.prefab', ' meshes.asset')]; if (y && y.kind !== x.kind) { const k = order.find(k => k === x.kind || k === y.kind); const [a, b] = x.kind === k ? [x, y] : [y, x]; if (k === 'keep' && a === y) { x.kind = 'keep'; x.why = 'its meshes are in use'; } else { b.kind = k; b.why = a.why; } } }

// What a doubtful thing or a thing of the film holds, goes no sooner than that thing. The list of a mixer does not count.
const holds = f => /\.unity$/.test(f) ? [...new Set(fs.readFileSync(f, 'utf8').split(/^--- /m).filter(p => !p.includes(mixer)).flatMap(p => [...p.matchAll(/guid: (\w{32})/g)].map(m => guids[m[1]]).filter(Boolean)))] : g.refs[f] || [];
const guids = {}; for (const f in g.size) if (fs.existsSync(f + '.meta')) guids[guid(f)] = f;
for (const k of ['doubt', 'film']) { const q = out.filter(x => x.kind === k).map(x => x.f); while (q.length) { const f = q.pop(); for (const t of holds(f)) { const x = at[t]; if (x && order.indexOf(x.kind) > order.indexOf(k)) { x.kind = k; x.why = 'used by ' + base(f) + (k === 'film' ? ', a set of the film or the trailer' : ', which is doubtful'); q.push(t); } } } }
// Four of the same sound go together.
const four = {}; for (const x of out) if (isSound(x.f)) (four[group(base(x.f))] ??= []).push(x);
for (const g4 of Object.values(four)) { const k = order.find(k => g4.some(x => x.kind === k)), why = g4.find(x => x.kind === k).why; for (const x of g4) if (x.kind !== k) { x.kind = k; x.why = why; } }

// ---- code
const agents = fs.readdirSync('AgentScripts').filter(f => f.endsWith('.cs'));
const newTests = ['Make', 'Interior', 'Shot', 'ForFriends', 'TourBuild', 'TryNightLoop', 'NightLook', 'NightCost', 'RoomCheck', 'Flat', 'Fl', 'Loose', 'Grit', 'Lineup', 'Outside', 'Table', 'Trailer', 'Film', 'Close', 'Steady', 'Open', 'Triangles', 'SoundCost', 'Weigh', 'PictureLevels', 'ShadowQuality', 'BuildTry', 'Logo', 'Play', 'Listen', 'Listen2', 'Listen3', 'HallShadows', 'BakeTest', 'BakeFind', 'NoMesh', 'Keys', 'Compare', 'Speed'];
const { uses, top } = require('./code.json');
const keepCode = new Map(); const q = [];
const need = (f, why) => { if (f && !keepCode.has(f)) { keepCode.set(f, why); q.push(f); } };
const all = Object.keys(make);
for (const f of all) {
  if (run[f]?.live || build.has(f)) need(f, 'runs in the game');
  else if (make[f].live) need(f, 'makes the two scenes');
  else if (/NightHands|NightTour|ExeTour|PerfTour|DevMenu|DevTools|DevShow/.test(f)) need(f, 'tests and tuning of the new game');
}
const alive = new Set(keepCode.keys());
for (const a of agents) if (newTests.includes(base(a)) && !['Outside', 'Table', 'Trailer', 'Film', 'Close', 'Steady'].includes(base(a))) for (const t in uses['AgentScripts/' + a]) need(t, 'AgentScripts/' + a);
const closure = () => { while (q.length) { const f = q.shift(); for (const t in make[f].needs) if (!(f.startsWith('Assets/Scripts') && t.startsWith('Assets/Editor'))) need(t, `named (${make[f].needs[t]}) in ${base(f)}`); } };
closure();
// A maker that nothing starts any more, of an asset that stays: its recipe.
const src = require('./code.json').src, kept = new Set(out.filter(x => x.kind === 'keep' && /^(Assets\/Models|Assets\/Sounds)/.test(x.f)).map(x => rootOf(x.f)));
const recipes = {}; for (const f of all) if (f.startsWith('Assets/Editor') && !keepCode.has(f)) { const made = [...src[f].matchAll(/new Model\(\$?"([^"]+)"|\.Save\(\$?"Assets\/Sounds\/([^"]+)\.wav"|"([A-Z][A-Za-z ']+\d?)"/g)].map(m => m[1] || m[2] || m[3]).filter(n => kept.has(n) || kept.has(n + ' 1')); if (made.length) recipes[f] = [...new Set(made)]; }
const filmCode = new Set(), fq = Object.keys(film).filter(f => film[f].live && !keepCode.has(f)); fq.forEach(f => filmCode.add(f)); while (fq.length) for (const t in make[fq.shift()].needs) if (!keepCode.has(t) && !filmCode.has(t)) { filmCode.add(t); fq.push(t); }
for (const f of all) {
  const size = g.size[f]; let kind, why;
  if (keepCode.has(f)) { kind = alive.has(f) ? 'keep' : 'stuck'; why = keepCode.get(f); }
  else if (filmCode.has(f)) { kind = 'film'; why = 'only for the opening or the trailer'; }
  else if (/PassageSetup/.test(f)) { kind = 'doubt'; why = 'nothing starts it, but it makes Assets/Resources/Passage.prefab, that stays'; }
  else if (recipes[f] && /Sounds\/|Models\/|Props|Things|EndingModels|EndingSound|ScareSound/.test(f)) { kind = 'doubt'; why = 'nothing starts it, but it names things that stay: ' + recipes[f].slice(0, 5).join(', '); }
  else { kind = 'sure'; why = 'no code that stays names it'; }
  out.push({ f, size, built: 0, kind, group: f.startsWith('Assets/Editor') ? 'makers' : 'scripts', why, lines: make[f].lines });
}
// What stays needs may not go: a doubtful or film file pulls the files it names along.
for (const k of ['film']) for (const s of out.filter(x => x.kind === k && x.group === 'scenes' || x.kind === k && x.group === 'rooms')) for (const t of holds(s.f)) { const x = out.find(x => x.f === t); if (x && x.kind === 'sure' && t.endsWith('.cs')) { x.kind = k; x.why = 'stands in ' + base(s.f); } }
const typeAt = {}; for (const f of all) for (const n of top[f] || []) typeAt[n] ??= f;
const wanted = {}; for (const d of open) for (const f of walk(d).filter(f => f.endsWith('.cs') && !/\/(copy|obj|bin|Base|Check)\//.test(f))) { const mine = new Set([...fs.readFileSync(f, 'utf8').matchAll(/\b(?:class|struct|enum|interface)\s+(\w+)/g)].map(m => m[1])); for (const m of fs.readFileSync(f, 'utf8').replace(/"(?:[^"\\]|\\.)*"|\/\/.*$/gm, '').matchAll(/(?<!\.)\b[A-Z]\w+/g)) if (typeAt[m[0]] && !mine.has(m[0]) && fs.statSync(f).isFile()) wanted[typeAt[m[0]]] ??= [m[0], f]; }
for (const x of out) if ((x.kind === 'sure' || x.kind === 'film') && wanted[x.f]) { x.kind = 'doubt'; x.why = `the draft ${wanted[x.f][1].slice(7)} names ${wanted[x.f][0]}`; }
const kindOf = Object.fromEntries(out.map(x => [x.f, x]));
for (let again = true; again;) { again = false; for (const f of all) { const k = kindOf[f].kind; if (k === 'doubt' || k === 'film') for (const t in make[f].needs) if (kindOf[t] && kindOf[t].kind === 'sure' && !(f.startsWith('Assets/Scripts') && t.startsWith('Assets/Editor'))) { kindOf[t].kind = k; kindOf[t].why = `named in ${base(f)}, which is ${k === 'film' ? 'for the film' : 'doubtful'}`; again = true; } } }
fs.writeFileSync(path.join(__dirname, 'list.json'), JSON.stringify(out));
const mb = x => (x / 1048576).toFixed(1).padStart(7), sum = (l, k) => l.reduce((a, x) => a + x[k], 0);
for (const k of ['sure', 'film', 'doubt', 'stuck', 'keep']) { console.log('\n' + k); const l = out.filter(x => x.kind === k); for (const gr of [...new Set(l.map(x => x.group))]) { const m = l.filter(x => x.group === gr); console.log(`  ${gr.padEnd(10)} ${String(m.length).padStart(4)} files ${mb(sum(m, 'size'))} MB on disk ${mb(sum(m, 'built'))} MB in the build${m[0].lines ? '  ' + sum(m, 'lines') + ' lines' : ''}`); } }
