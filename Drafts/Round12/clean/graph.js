// Reads only. Which files the two scenes reach by guid, checked with the list of the last real build. node graph.js -> graph.json
const fs = require('fs'), path = require('path');
const root = path.resolve(__dirname, '../../..'); process.chdir(root);
const walk = d => fs.readdirSync(d, { withFileTypes: true }).flatMap(e => e.isDirectory() ? walk(d + '/' + e.name) : [d + '/' + e.name]);
const files = walk('Assets').filter(f => !f.endsWith('.meta'));
const byGuid = {}, size = {};
for (const f of files) { size[f] = fs.statSync(f).size; if (fs.existsSync(f + '.meta')) byGuid[fs.readFileSync(f + '.meta', 'utf8').match(/^guid: (\w+)/m)[1]] = f; }
const refs = {};
const yaml = /\.(unity|prefab|asset|mat|shader|hlsl|renderTexture|lighting)$/;
function refsOf(f) {
  const out = new Set(), h = fs.openSync(f, 'r'), b = Buffer.alloc(1 << 24); let rest = '', n;
  while ((n = fs.readSync(h, b, 0, b.length, null)) > 0) {
    const t = rest + b.toString('latin1', 0, n);
    for (const m of t.matchAll(/\b[0-9a-f]{32}\b/g)) if (byGuid[m[0]] && byGuid[m[0]] !== f) out.add(byGuid[m[0]]);
    if (/\.(shader|hlsl)$/.test(f)) for (const m of t.matchAll(/#include\w* "([^"]+)"/g)) { const p = path.posix.join(path.posix.dirname(f), m[1]); if (size[p] != null) out.add(p); }
    rest = t.slice(-40);
  }
  fs.closeSync(h); return [...out];
}
for (const f of files) if (yaml.test(f)) refs[f] = refsOf(f);
const settings = walk('ProjectSettings').filter(f => !f.includes('EditorBuildSettings'));
const always = new Set();
for (const f of settings) for (const m of fs.readFileSync(f, 'latin1').matchAll(/\b[0-9a-f]{32}\b/g)) if (byGuid[m[0]]) always.add(byGuid[m[0]]);
function reach(roots, scenes = false) { const from = {}, q = []; for (const r of roots) { from[r] = null; q.push(r); } while (q.length) { const f = q.shift(); for (const t of refs[f] || []) if (!(t in from) && (scenes || !t.endsWith('.unity'))) { from[t] = f; q.push(t); } } return from; }
const S = n => `Assets/Scenes/${n}.unity`;
const resources = files.filter(f => f.startsWith('Assets/Resources/'));
const out = { size, refs, always: [...always], resources, build: reach([S('Menu'), S('Night'), ...resources, ...always]), per: {} };
for (const f of files.filter(f => f.endsWith('.unity'))) out.per[path.basename(f, '.unity')] = Object.keys(reach([f]));
out.chain = reach([S('Menu'), S('Night')], true);
const report = fs.readFileSync(path.join(__dirname, 'build-report.txt'), 'utf8').split('\n').map(l => l.match(/^ ([\d.]+) (\w+)\t.*?% (.*)$/)).filter(Boolean);
out.report = Object.fromEntries(report.map(m => [m[3], m[1] * ({ kb: 1024, mb: 1048576, gb: 2 ** 30, b: 1 })[m[2]]]));
fs.writeFileSync(path.join(__dirname, 'graph.json'), JSON.stringify(out));
const inReport = Object.keys(out.report).filter(f => f.startsWith('Assets/')), g = new Set(Object.keys(out.build));
console.log('reached', g.size, 'in report', inReport.length);
console.log('in report, not reached:', inReport.filter(f => !g.has(f) && !f.endsWith('.cs')));
console.log('reached, not in report:', [...g].filter(f => !(f in out.report) && !/\.cs$/.test(f)).slice(0, 80));
let c = S('Hall'), chain = [c]; while (out.chain[c]) chain.unshift(c = out.chain[c]); console.log('chain', chain, 'Hall names Story', refs[S('Hall')].includes('Assets/Scripts/Story.cs'));
