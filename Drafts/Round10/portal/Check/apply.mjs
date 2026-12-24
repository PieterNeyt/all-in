// The present files with the blocks of FIXES.md in them, and RoomRays without the part that needs Unity: node apply.mjs <folder> [old]
import fs from 'node:fs';
import path from 'node:path';
const root = path.resolve(import.meta.dirname, '../../../..'), out = process.argv[2], text = {};
fs.rmSync(out, { recursive: true, force: true });
const read = f => fs.readFileSync(`${root}/${f}`, 'utf8').replaceAll('\r', '');
const fixes = `${import.meta.dirname}/../FIXES.md`;
if (process.argv[3] !== 'old' && fs.existsSync(fixes)) {
  let n = 0;
  for (const [, file, old, now] of fs.readFileSync(fixes, 'utf8').replaceAll('\r', '').matchAll(/^(Assets\/\S.*?)\nOLD\n```\n([\s\S]*?)\n```\nNEW\n```\n([\s\S]*?)\n?```/gm)) {
    text[file] ??= read(file);
    const c = text[file].split(old).length - 1;
    if (c !== 1) { console.log(`MISS ${c} in ${file}: ${old.slice(0, 90)}`); process.exitCode = 1; continue; }
    text[file] = text[file].replace(old, () => now); n++;
  }
  console.log(`${n} blocks`);
}
const mine = `${import.meta.dirname}/../Assets/Editor/Models/DiningPortal.cs`;
if (process.argv[3] !== 'old') text['Assets/Editor/Models/DiningPortal.cs'] = fs.readFileSync(mine, 'utf8');
const rays = read('Assets/Editor/Models/RoomRays.cs'), a = rays.indexOf('    // In the space of the root'), b = rays.indexOf('    public RoomRays(List<Vector3>');
text['Assets/Editor/Models/RoomRays.cs'] = rays.slice(0, a) + rays.slice(b);
for (const f in text) { fs.mkdirSync(path.dirname(`${out}/${f}`), { recursive: true }); fs.writeFileSync(`${out}/${f}`, text[f]); }
