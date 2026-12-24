// node blocks.mjs <file with @@file / <<< / === / >>> > : writes FIXES.md, and says when an old text does not occur exactly once in the game with all other parts.
import fs from 'fs'; import os from 'os'; import path from 'path';
const base = path.resolve(import.meta.dirname, '../../Merged'), out = ['# look-library: changes to existing files (made by Check/blocks.mjs from Check/changes.txt)', '', 'New file: `Assets/Editor/Models/Scars.cs`.'];
let file = '', text = '';
for (const part of fs.readFileSync(new URL('changes.txt', import.meta.url), 'utf8').replace(/\r/g, '').split(/^(?=@@|<<<$)/m)) {
    if (part.startsWith('@@')) { file = part.slice(2).trim().split('\n')[0]; text = fs.readFileSync(path.join(base, file), 'utf8').replace(/\r/g, ''); out.push('', '## ' + file); continue; }
    const m = /^<<<\n([\s\S]*?)\n===\n([\s\S]*?)\n?>>>/.exec(part);
    if (!m) { if (part.trim()) console.log('? ' + part.slice(0, 80)); continue; }
    const n = text.split(m[1]).length - 1;
    if (n !== 1) console.log(n + ' times in ' + file + ': ' + m[1].slice(0, 120));
    text = text.replace(m[1], () => m[2]);
    out.push('OLD', '```', m[1], '```', 'NEW', '```', m[2], '```');
}
fs.writeFileSync(new URL('../FIXES.md', import.meta.url), out.join('\n') + '\n');
