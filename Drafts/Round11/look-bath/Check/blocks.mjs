// node blocks.mjs : makes FIXES.md out of changes.txt and says when an old text is not there exactly once in Merged.
import fs from 'fs';
const here = new URL('.', import.meta.url), out = ['# look-bath: changes to existing files (made by Check/blocks.mjs from Check/changes.txt)', '', 'New file: `Assets/Editor/Models/Shrouded.cs`.'];
let text = '', file = '';
for (const part of fs.readFileSync(new URL('changes.txt', here), 'utf8').replace(/\r/g, '').split(/^(?=@@|<<<$)/m)) {
    if (part.startsWith('@@')) { file = part.slice(2).trim(); text = fs.readFileSync(new URL('../../Merged/' + file, here), 'utf8').replace(/\r/g, ''); out.push('', '## ' + file); continue; }
    const m = /^<<<\n([\s\S]*?)\n===\n([\s\S]*?)\n?>>>/.exec(part);
    if (!m) { console.log('? ' + part.slice(0, 80)); continue; }
    if (text.split(m[1]).length !== 2) console.log(text.split(m[1]).length - 1 + ' times in ' + file + ': ' + m[1].slice(0, 100));
    text = text.replace(m[1], () => m[2]);
    out.push('OLD', '```', m[1], '```', 'NEW', '```', m[2], '```');
}
fs.writeFileSync(new URL('../FIXES.md', here), out.join('\n') + '\n');
