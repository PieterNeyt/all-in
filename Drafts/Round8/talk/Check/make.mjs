// Writes FIXES.md from code.mjs and words.mjs, and LATER.md from later.mjs: node Check/make.mjs
import fs from 'fs';
import path from 'path';
import { fileURLToPath } from 'url';
import { code } from './code.mjs';
import { words } from './words.mjs';
import { later } from './later.mjs';

const here = path.dirname(fileURLToPath(import.meta.url)), root = path.resolve(here, '../../../..');
let out;
let isBack = false;
const edit = (file, a, b) => {
    const [old, now] = isBack ? [b, a] : [a, b];
    out += `\n## Assets/${file}\nOLD\n\`\`\`\n${old}\n\`\`\`\nNEW\n\`\`\`\n${now}\n\`\`\`\n`;
};
// Also right when the blocks are in already: own lines do not count.
const own = new Set(), parts = {};
const note = (part, id, group, scene, ...lines) => lines.forEach(l => own.add(JSON.stringify(l.split('|')[1])));
words(note, () => { });
later(note, () => { });
let added;
const read = part => parts[part] ??= fs.readFileSync(`${root}/Assets/Resources/Parts/${part}.json`, 'utf8').replace(/\r/g, '').split('\n').filter(l => ![...own].some(t => l.includes('"text":' + t)));
// After the line with this id. Every line is "Who|words", numbered on from what the group already has.
const after = (part, id, group, scene, ...lines) => {
    const old = read(part).find(l => l.includes(`"id":"${part}.${id}"`));
    if (!old || !old.endsWith(',')) throw new Error('no such line, or the last one: ' + id);
    const first = 1 + read(part).filter(l => l.includes(`"id":"${part}.${group}.`)).length;
    const now = lines.map((line, i) => {
        const [speaker, text] = line.split('|');
        return '    ' + JSON.stringify({ id: `${part}.${group}.${first + i}`, speaker, scene, trigger: '', text, variants: [] }) + ',';
    });
    (added[part + id] ??= { part, old, now: [] }).now.push(...now);
};
function write(file, title, make) {
    out = title + '\n\nMade by `node Check/make.mjs`.\n';
    added = {};
    make();
    for (const { part, old, now } of Object.values(added)) edit(`Resources/Parts/${part}.json`, old, [old, ...now].join('\n'));
    fs.writeFileSync(path.join(here, '..', file), out);
}
write('FIXES.md', '# Talk: exact blocks. Copy Chats.cs of this folder first', () => { code(edit); words(after, edit); });
write('LATER.md', '# Talk, parked: the way back, night, cellar and below. Only after FIXES.md', () => later(after, edit));
isBack = true;
write('BACK.md', '# Talk: takes the parked parts of LATER.md out again', () => later(after, edit));
