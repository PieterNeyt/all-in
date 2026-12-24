// Reads only the list. Writes the full list at the end of UNUSED.md, below the line FULL LIST.
const fs = require('fs'), path = require('path'), file = path.join(__dirname, 'UNUSED.md');
const list = require('./list.json'), base = f => path.basename(f).replace(/\.[^.]+$/, ''), mb = n => n >= 104858 ? (n / 1048576).toFixed(1) + ' MB' : Math.max(1, Math.round(n / 1024)) + ' kB';
const names = { sure: 'SURE', film: 'ONLY THE OLD FILM OR TRAILER', doubt: 'DOUBTFUL', stuck: 'CODE THAT DOES NOTHING BUT STILL HOLDS ON' };
const nameOf = x => x.group === 'voices' ? base(x.f).replace(/\.\S+ \d+$/, '.*') : x.group === 'sounds' ? base(x.f).replace(/[ 1-4]+$/, '') : x.group === 'models' ? base(x.f).replace(/ meshes$/, '') : path.basename(x.f);
let out = '';
for (const k in names) {
  const all = list.filter(x => x.kind === k); out += `\n## ${names[k]}: ${all.length} files, ${mb(all.reduce((a, x) => a + x.size, 0))} on disk, ${mb(all.reduce((a, x) => a + x.built, 0))} in the build\n`;
  for (const g of [...new Set(all.map(x => x.group))]) {
    const l = all.filter(x => x.group === g), lines = l.reduce((a, x) => a + (x.lines || 0), 0);
    out += `\n### ${g}: ${l.length} files, ${mb(l.reduce((a, x) => a + x.size, 0))}${lines ? `, ${lines} lines` : ''}\n`;
    const by = {}; for (const x of l) { const why = g === 'voices' ? x.why.replace(/; nothing.*/, ', and nothing that runs asks for these lines') : x.why; ((by[why] ??= {})[nameOf(x)] ??= []).push(x); }
    for (const [why, things] of Object.entries(by).sort((a, b) => Object.keys(b[1]).length - Object.keys(a[1]).length)) out += `- ${why}: ${Object.entries(things).map(([n, xs]) => `${n} (${mb(xs.reduce((a, x) => a + x.size, 0))})`).join(', ')}\n`;
  }
}
const text = fs.readFileSync(file, 'utf8'), at = text.indexOf('\n# FULL LIST'); fs.writeFileSync(file, text.slice(0, at) + '\n# FULL LIST\nMade by unused.js from list.json. A model is its prefab and its meshes together; 1 to 4 of a sound together.\n' + out);
