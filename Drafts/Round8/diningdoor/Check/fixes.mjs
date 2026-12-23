// Makes FIXES.md out of FIXES.src: node Check/fixes.mjs
import fs from 'node:fs';
const here = import.meta.dirname, out = ['# The dining hall behind the big red doors, always on the right of the great hall', ''];
for (const part of fs.readFileSync(here + '/../FIXES.src', 'utf8').replaceAll('\r', '').split(/^@/m).slice(1)) {
  const cut = part.indexOf('\n'); 
  for (const pair of part.slice(cut + 1).split(/^--\n/m)) {
    const [a, b] = pair.split(/^=>\n/m);
    out.push(part.slice(0, cut), 'OLD', '```', a.replace(/\n$/, ''), '```', 'NEW', '```', b.replace(/\n$/, ''), '```', '');
  }
}
fs.writeFileSync(here + '/../FIXES.md', out.join('\n'));
