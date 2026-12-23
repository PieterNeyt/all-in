// How many blocks of a file are in Assets: node Check/state.mjs FIXES.md
import fs from 'fs';
const t = fs.readFileSync(new URL('../' + process.argv[2], import.meta.url), 'utf8');
let on = 0, off = 0;
for (const [, file, now] of t.matchAll(/^## (Assets\/\S+)\nOLD\n```\n[\s\S]*?\n```\nNEW\n```\n([\s\S]*?)\n```$/gm))
    if (fs.readFileSync(new URL('../../../../' + file, import.meta.url), 'utf8').replace(/\r/g, '').includes(now)) on++; else { off++; console.log('not in', file, now.slice(0, 160)); }
console.log(process.argv[2], on, 'in,', off, 'not in');
