// Reads only. Which C# files need which: by the names of the types they declare. node code.js -> code.json
const fs = require('fs'), path = require('path');
const root = path.resolve(__dirname, '../../..'); process.chdir(root);
const walk = d => fs.readdirSync(d, { withFileTypes: true }).flatMap(e => e.isDirectory() ? walk(d + '/' + e.name) : [d + '/' + e.name]);
const files = [...walk('Assets/Scripts'), ...walk('Assets/Editor')].filter(f => f.endsWith('.cs'));
const agent = fs.readdirSync('AgentScripts').filter(f => f.endsWith('.cs')).map(f => 'AgentScripts/' + f);
const strip = t => t.replace(/\/\*[\s\S]*?\*\//g, ' ').replace(/^\s*\/\/.*$/gm, ' ').replace(/([;{},)\s])\/\/.*$/gm, '$1');
// Names inside $"{...}" count, other text does not.
const noStrings = t => t.replace(/\$@?"((?:[^"\\]|\\.)*)"/g, (_, s) => ' ' + (s.match(/\{[^{}]*\}/g) || []).join(' ') + ' ').replace(/@?"(?:[^"\\]|\\.)*"/g, ' ');
const src = {}, code = {}, decl = {};
for (const f of [...files, ...agent]) { src[f] = strip(fs.readFileSync(f, 'utf8')); code[f] = noStrings(src[f]); }
const isEditor = f => !f.startsWith('Assets/Scripts');
const agents = new Set(agent);
for (const f of files) for (const m of code[f].matchAll(/\b(?:class|struct|interface|enum|record)\s+([A-Z]\w*)|\bdelegate\s+[\w<>\[\],. ]+?\s+(\w+)\s*[(<]/g)) (decl[m[1] || m[2]] ??= new Set()).add(f);
// Nested types: only of their own file, unless another file says Outer.Inner; the outer name is then there too.
const top = {}; for (const f of files) { let depth = 0; const names = []; for (const m of code[f].matchAll(/[{}]|\b(?:class|struct|interface|enum)\s+([A-Z]\w*)|\bdelegate\s+[\w<>\[\],. ]+?\s+(\w+)\s*[(<]/g)) { if (m[0] === '{') depth++; else if (m[0] === '}') depth--; else if (depth === 0) names.push(m[1] || m[2]); } top[f] = names; }
const owner = {}; for (const f of files) for (const n of top[f]) (owner[n] ??= []).push(f);
// Extension methods are used without the name of their class.
const ext = {}; for (const f of files) for (const m of code[f].matchAll(/static\s+[\w<>\[\],.? ]+?\s+(\w+)\s*(?:<[^>]*>)?\s*\(\s*this\s/g)) (ext[m[1]] ??= []).push(f);
const uses = {}, why = {};
for (const f of [...files, ...agent]) {
  const set = {}; for (const m of code[f].matchAll(/(\.?)\b([A-Za-z_]\w*)/g)) {
    // .Name is a member, unless it comes after a type; for safety only own members with the name of a type are skipped.
    for (const o of owner[m[2]] || []) if (o !== f && (isEditor(f) || !isEditor(o)) && !m[1]) set[o] ??= m[2];
    if (m[1]) for (const o of ext[m[2]] || []) if (o !== f && (isEditor(f) || !isEditor(o))) set[o] ??= '.' + m[2];
  } uses[f] = set;
}
const boot = files.filter(f => /RuntimeInitializeOnLoad/.test(code[f]) && !isEditor(f));
fs.writeFileSync(path.join(__dirname, 'code.json'), JSON.stringify({ files, agent, uses, top, boot, src }));
if (require.main === module) {
  const g = require('./graph.json');
  const attached = Object.keys(g.build).filter(f => f.endsWith('.cs'));
  const reach = r => { const s = {}; const q = [...r]; q.forEach(f => s[f] = null); while (q.length) { const f = q.shift(); for (const t in uses[f]) if (!(t in s)) { s[t] = f; q.push(t); } } return s; };
  const a = reach(attached), b = reach([...attached, ...boot]);
  const run = files.filter(f => !isEditor(f)), lines = f => src[f].split('\n').length;
  console.log('scripts', run.length, 'attached', attached.length, 'closure attached', Object.keys(a).length, '+boot', Object.keys(b).length);
  console.log('outside:', run.filter(f => !(f in b)).map(f => f.slice(15, -3)).join(' '));
  const at = new Set(attached);
  console.log('kept, not attached (via):', Object.keys(b).filter(f => !at.has(f)).map(f => f.slice(15, -3) + '<' + (b[f] ? path.basename(b[f], '.cs') : 'boot')).join(' '));
}
