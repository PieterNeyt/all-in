// Every sound that a script asks for by its name has to exist: names.mjs <folder with Assets/Scripts> <folders with wavs...>
import fs from 'fs'; import path from 'path';
const [root, ...dirs] = process.argv.slice(2), trim = n => n.replace(/[ 1234]+$/, '');
const have = new Set(dirs.flatMap(d => fs.readdirSync(d)).filter(f => f.endsWith('.wav')).map(f => trim(f.slice(0, -4))));
const walk = d => fs.readdirSync(d, { withFileTypes: true }).flatMap(e => e.isDirectory() ? walk(path.join(d, e.name)) : e.name.endsWith('.cs') ? [path.join(d, e.name)] : []);
let asked = 0;
for (const f of walk(path.join(root, 'Assets/Scripts'))) {
    const text = fs.readFileSync(f, 'utf8');
    text.split('\n').forEach((line, i) => {
        if (!/\b(Play|Loop|Keep|Sting|Frighten|Piece|Credits|Sound|FollowAir|PlayFar)\(|Sound = |sounds = |(Layer|Far)Names = /.test(line) || /GameObject\(|Tune\./.test(line)) return;
        const names = [...line.matchAll(/"([A-Z][a-z]+(?: [a-z0-9]+)*)"/g)].map(m => m[1]);
        for (const n of names) { asked++; if (!have.has(n)) console.log(`${path.basename(f)}:${i + 1}: ${n}`); }
    });
}
console.log(asked, 'names asked,', have.size, 'groups');
